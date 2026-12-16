using System.Collections.Generic;
using UnityEngine;

// Auto Play (feedback da alpha, 2026-12-06): com a opção ligada (toggle no painel de Skills), a IA mira no
// monstro mais perto, ataca só com monstro no alcance, solta a Ultimate em grupo/chefe e usa o Shift de
// cada herói (regras em AutoPlayRules). O jogador só anda. Desligada, tudo manual como antes.
public abstract partial class HeroController
{
    // 3 toggles (alpha, 2026-12-06): cada habilidade automática liga sozinha. A varredura de inimigos
    // roda se QUALQUER um estiver ligado; a mira da IA só com o ataque automático (desligado = mouse).
    public static bool AutoAttackOn => DisplaySettings.GetInt(DisplayOption.AutoAttack) == 1;
    public static bool AutoUltimateOn => DisplaySettings.GetInt(DisplayOption.AutoUltimate) == 1;
    public static bool AutoShiftOn => DisplaySettings.GetInt(DisplayOption.AutoShift) == 1;
    public static bool AutoPlayOn => AutoAttackOn || AutoUltimateOn || AutoShiftOn;

    // Resultado da última varredura (10x por segundo, ver AutoPlayRules.ScanInterval).
    protected struct AutoPlayScan
    {
        public bool HasTarget;
        public EnemyController Target; // o mais perto (seguido frame a frame pra estimar a velocidade)
        public Vector2 Nearest;       // posição do monstro mais perto
        public float NearestSqr;
        public int UltCount;          // monstros no raio da Ultimate
        public int CloseCount;        // monstros colados (Fúria / Camuflagem)
        public int SurroundCount;     // monstros cercando (Teleporte)
        public Vector2 SurroundCenter;
        public bool BossNear;
        public bool BossOnScreen;    // chefe/mini-chefe em qualquer ponto da tela
    }

    protected AutoPlayScan autoScan;
    private float autoScanTimer;
    private readonly Collider2D[] autoScanHits = new Collider2D[512];
    private ContactFilter2D autoScanFilter;
    private readonly List<EnemyController> autoScanEnemies = new List<EnemyController>(128);
    private readonly List<Vector2> autoScanPositions = new List<Vector2>(128);
    private readonly List<EnemyController> autoScanAlive = new List<EnemyController>(128); // paralela a autoScanPositions
    protected IReadOnlyList<EnemyController> AutoScanOnScreen => autoScanAlive; // monstros vivos na tela (Blood Mage: quantos sangram)
    // Posições dos monstros vivos da última varredura (teleporte do Mage escolhe o lado vazio).
    protected IReadOnlyList<Vector2> AutoScanPositions => autoScanPositions;
    // Os monstros dessas posições, no mesmo índice (Assassin Executor escolhe pela vida).
    protected IReadOnlyList<EnemyController> AutoScanEnemies => autoScanAlive;

    // Trava de segurança: quem disparou o Shift em andamento. Shift automático fica com a mira presa no
    // vetor da IA (shiftAutoAim) até acabar — o mouse nunca influencia a trajetória dele.
    protected AbilitySource ShiftSource { get; private set; } = AbilitySource.Player;
    private Vector2 shiftAutoAim;
    // Shift que depende da mira (teleporte, investida...) — só nesses a trava segura a mira. Buff sem mira
    // (Fúria, Camuflagem) devolve false, senão os golpes durante o buff ficariam presos numa direção velha.
    protected virtual bool ShiftUsesAim => true;
    // Ultimate/Shift querendo sair: o primário automático segura o próximo golpe pra abrir a janela
    // (as duas exigem !isAttacking, e o auto-ataque emendaria um golpe no outro pra sempre).
    private bool autoAbilityPending;

    // Alcance do primário de cada herói (unidades do mundo) — só decide QUANDO a IA ataca.
    protected virtual float AutoPlayPrimaryRange => 3f;
    // Clone (carta): para a esta distância do monstro para atacar — o mesmo alcance do Auto Play do herói.
    public virtual float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(AutoPlayPrimaryRange);

    // Clone: monstros colados e chefe perto em volta de `center` (mesmos raios do Auto Play do herói).
    private static readonly List<EnemyController> cloneScan = new(64);
    protected static (int close, bool bossNear) CountAround(Vector2 center)
    {
        CardEffectsUtil.Nearby(center, AutoPlayRules.BossNearRadius, null, cloneScan);
        int close = 0; bool boss = false;
        float closeSqr = AutoPlayRules.CloseRadius * AutoPlayRules.CloseRadius;
        foreach (var e in cloneScan)
        {
            if (e == null || e.IsDead) continue;
            if (((Vector2)e.transform.position - center).sqrMagnitude <= closeSqr) close++;
            if (e.IsBoss || e.IsMiniBoss) boss = true;
        }
        return (close, boss);
    }
    // Cada herói diz quando o próprio Shift vale a pena (default: nunca).
    protected virtual bool AutoPlayWantsShift() => false;
    // Quando a Ultimate automática sai (default: grupo colado ou chefe perto). O Druid da Floresta sobrescreve (Folhas = tela toda).
    protected virtual bool AutoPlayWantsUltimate() => AutoPlayRules.ShouldUseUltimate(autoScan.UltCount, autoScan.BossNear);
    // Monstros vivos que a última varredura viu (raio ScanRadius, ~a tela).
    protected int AutoScanCount => autoScanPositions.Count;
    // Pra onde mirar a Ultimate automática: no monstro mais perto (chefe perto = o chefe costuma ser o mais perto).
    protected virtual Vector2 AutoPlayUltimateAim() => autoScan.HasTarget ? autoScan.Nearest - (Vector2)transform.position : RawAimDirection;
    // Pra onde mirar o Shift (default: no monstro mais perto). O Mage sobrescreve pra fugir.
    protected virtual Vector2 AutoPlayShiftAim() => autoScan.Nearest - (Vector2)transform.position;

    protected float HealthFraction => EffectiveMaxHealth > 0f ? stats.health / EffectiveMaxHealth : 1f;

    private bool AutoEnemyInPrimaryRange =>
        autoScan.HasTarget && AutoPlayRules.InRange(autoScan.NearestSqr, AutoPlayRules.CapRange(AutoPlayPrimaryRange));

    private void UpdateAutoPlayScan()
    {
        if (!AutoPlayOn) { autoScan = default; autoScanPositions.Clear(); autoTarget = null; return; }
        TrackAutoTarget();
        autoScanTimer -= Time.deltaTime;
        if (autoScanTimer > 0f) return;
        autoScanTimer = AutoPlayRules.ScanInterval;

        Vector2 pos = transform.position;
        // A IA enxerga a tela visível inteira (2026-12-12): quem está fora da tela é ignorado.
        WorldSpawnUtility.GetViewExtents(out Vector2 viewCenter, out float halfW, out float halfH);
        AutoPlayRules.SetView(halfW, halfH);
        // Só a camada dos monstros: o círculo da tela inteira pega muito cenário e encheria o buffer.
        if (autoScanFilter.layerMask.value == 0)
            autoScanFilter = new ContactFilter2D { useLayerMask = true, layerMask = 1 << LayerMask.NameToLayer("Enemy"), useTriggers = true };
        int count = Physics2D.OverlapCircle(viewCenter, AutoPlayRules.ScanRadius, autoScanFilter, autoScanHits);
        EnemyController.CollectDistinct(autoScanHits, count, autoScanEnemies);

        var s = new AutoPlayScan { NearestSqr = float.MaxValue };
        float ultSqr = AutoPlayRules.UltCrowdRadius * AutoPlayRules.UltCrowdRadius;
        float closeSqr = AutoPlayRules.CloseRadius * AutoPlayRules.CloseRadius;
        float surroundSqr = AutoPlayRules.SurroundRadius * AutoPlayRules.SurroundRadius;
        float bossSqr = AutoPlayRules.BossNearRadius * AutoPlayRules.BossNearRadius;
        Vector2 surroundSum = Vector2.zero;
        autoScanPositions.Clear();
        autoScanAlive.Clear();
        for (int i = 0; i < autoScanEnemies.Count; i++)
        {
            var e = autoScanEnemies[i];
            if (e == null || e.IsDead) continue;
            Vector2 p = e.transform.position;
            if (!AutoPlayRules.OnScreen(p - viewCenter)) continue;
            autoScanPositions.Add(p);
            autoScanAlive.Add(e);
            float d = (p - pos).sqrMagnitude;
            if (d < s.NearestSqr) { s.NearestSqr = d; s.Nearest = p; s.HasTarget = true; s.Target = e; }
            if (d <= ultSqr) s.UltCount++;
            if (d <= closeSqr) s.CloseCount++;
            if (d <= surroundSqr) { s.SurroundCount++; surroundSum += p; }
            if (e.IsBoss || e.IsMiniBoss)
            {
                s.BossOnScreen = true;
                if (d <= bossSqr) s.BossNear = true;
            }
        }
        if (s.SurroundCount > 0) s.SurroundCenter = surroundSum / s.SurroundCount;
        // Alvo da mira (seguido frame a frame): o mais perto, ou quem o herói preferir (Bombardier = grupo).
        int pick = AutoPlayPickTargetIndex(autoScanPositions);
        if (pick >= 0 && pick < autoScanAlive.Count) s.Target = autoScanAlive[pick];
        autoScan = s;
    }

    // Alvo seguido frame a frame: posição ao vivo (a varredura é só 10x/s) e velocidade estimada pela variação
    // de posição (monstro anda por Translate, não tem Rigidbody com velocidade). Estimativa = mira não perfeita.
    private EnemyController autoTarget;
    private Vector2 autoTargetLastPos, autoTargetVelocity;

    private void TrackAutoTarget()
    {
        var t = autoScan.Target;
        if (t == null || t.IsDead) { autoTarget = null; autoTargetVelocity = Vector2.zero; return; }
        Vector2 p = t.transform.position;
        if (t != autoTarget) { autoTarget = t; autoTargetLastPos = p; autoTargetVelocity = Vector2.zero; return; }
        if (Time.deltaTime > 0f) autoTargetVelocity = Vector2.Lerp(autoTargetVelocity, (p - autoTargetLastPos) / Time.deltaTime, 0.25f); // 🔢 suavização
        autoTargetLastPos = p;
    }

    protected Vector2 AutoTargetPosition => autoTarget != null ? (Vector2)autoTarget.transform.position : autoScan.Nearest;
    protected Vector2 AutoTargetVelocity => autoTarget != null ? autoTargetVelocity : Vector2.zero;

    // Índice (em AutoScanPositions) do monstro que a mira segue; -1 = o mais perto (default).
    protected virtual int AutoPlayPickTargetIndex(IReadOnlyList<Vector2> positions) => -1;

    // Ponto pra onde a IA mira (default: o alvo). O Ranger sobrescreve com antecipação.
    protected virtual Vector2 AutoPlayAimPoint() => AutoTargetPosition;
    // Graus por segundo que a mira automática gira (0 = vira na hora). O Mage gira como um mouse.
    protected virtual float AutoPlayAimTurnSpeed => 0f;

    // Primário em andamento veio do Auto Play (não do botão)? Decide se o tiro usa a mira inteligente.
    protected bool PrimaryFromAuto { get; private set; }
    // Ultimate em andamento veio do Auto Play ou da carta Ultimate Automática (mira da IA, não do mouse)?
    protected bool UltimateFromAuto { get; private set; }

    // Direção do tiro automático com antecipação + desvio humano (AutoPlayRules.AimErrorDegrees).
    protected bool TryAutoLeadDirection(Vector2 origin, float projectileSpeed, out Vector2 direction)
    {
        direction = Vector2.zero;
        if (!autoScan.HasTarget) return false;
        Vector2 target = AutoTargetPosition;
        if (!AutoPlayRules.TryIntercept(origin, target, AutoTargetVelocity, projectileSpeed, out direction))
        {
            direction = target - origin;
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();
        }
        direction = AutoPlayRules.ApplyAimError(direction, Random.value);
        return true;
    }

    // Chamado no começo de UpdateAimFromInput: com Auto Play, a IA mira (monstro mais perto; sem monstro,
    // olha pra onde anda) e o mouse/analógico de mira são ignorados.
    private bool TryAutoAim()
    {
        var shiftOwner = AutoPlayRules.ShiftAimOwner(isUsingSecondaryAbility, ShiftUsesAim, ShiftSource);
        if (shiftOwner == AbilitySource.Auto)
        {
            if (shiftAutoAim.sqrMagnitude > 0.0001f) ApplyAim(shiftAutoAim); // trava: nunca o mouse
            return true;
        }
        if (shiftOwner == AbilitySource.Player) return false; // Shift à mão: mouse manda, a IA não mira por cima
        if (!AutoAttackOn) return false;
        Vector2 pos = transform.position;
        Vector2 desired;
        if (autoScan.HasTarget) desired = AutoPlayAimPoint() - pos;
        else if (moveInput.sqrMagnitude > 0.0001f) desired = moveInput;
        else return true;
        float turn = AutoPlayAimTurnSpeed;
        if (turn > 0f && desired.sqrMagnitude > 0.0001f)
            desired = AutoPlayRules.RotateToward(RawAimDirection, desired, turn * Time.deltaTime) * desired.magnitude;
        ApplyAim(desired);
        return true;
    }

    // Ultimate e Shift automáticos — roda antes do primário no Update().
    private void RunAutoPlayAbilities()
    {
        autoAbilityPending = false;
        if (!AutoPlayOn || isTrapped) return;

        bool wantsUlt = AutoUltimateOn && UltimateEnergyReady && !IsUltimateActive
            && AutoPlayWantsUltimate();
        bool wantsShift = AutoShiftOn && !wantsUlt && !isUsingSecondaryAbility && secondaryAbilityCooldown.IsReady && AutoPlayWantsShift();
        if (!wantsUlt && !wantsShift) return;

        // Ultimate por clone (2026-12-11): sai na hora, sem esperar o golpe atual (o herói não para).
        if (wantsUlt && UsesUltimateClone) { TryUseUltimate(AbilitySource.Auto, AutoPlayUltimateAim()); return; }
        if (isAttacking) { autoAbilityPending = true; return; } // espera o golpe atual acabar

        if (wantsUlt) { TryUseUltimate(AbilitySource.Auto, AutoPlayUltimateAim()); return; }

        TryUseSecondaryAbility(AbilitySource.Auto, AutoPlayShiftAim());
    }
}
