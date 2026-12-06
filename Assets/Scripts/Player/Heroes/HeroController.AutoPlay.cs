using System.Collections.Generic;
using UnityEngine;

// Auto Play (feedback da alpha, 2026-12-06): com a opção ligada (toggle no painel de Skills), a IA mira no
// monstro mais perto, ataca só com monstro no alcance, solta a Ultimate em grupo/chefe e usa o Shift de
// cada herói (regras em AutoPlayRules). O jogador só anda. Desligada, tudo manual como antes.
public abstract partial class HeroController
{
    public static bool AutoPlayOn => DisplaySettings.GetInt(DisplayOption.AutoPlay) == 1;

    // Resultado da última varredura (10x por segundo, ver AutoPlayRules.ScanInterval).
    protected struct AutoPlayScan
    {
        public bool HasTarget;
        public Vector2 Nearest;       // posição do monstro mais perto
        public float NearestSqr;
        public int UltCount;          // monstros no raio da Ultimate
        public int CloseCount;        // monstros colados (Fúria / Camuflagem)
        public int SurroundCount;     // monstros cercando (Teleporte)
        public Vector2 SurroundCenter;
        public bool BossNear;
    }

    protected AutoPlayScan autoScan;
    private float autoScanTimer;
    private readonly Collider2D[] autoScanHits = new Collider2D[256];
    private readonly List<EnemyController> autoScanEnemies = new List<EnemyController>(128);
    private readonly List<Vector2> autoScanPositions = new List<Vector2>(128);
    // Posições dos monstros vivos da última varredura (teleporte do Mage escolhe o lado vazio).
    protected IReadOnlyList<Vector2> AutoScanPositions => autoScanPositions;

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
    // Cada herói diz quando o próprio Shift vale a pena (default: nunca).
    protected virtual bool AutoPlayWantsShift() => false;
    // Pra onde mirar a Ultimate automática: no monstro mais perto (chefe perto = o chefe costuma ser o mais perto).
    protected virtual Vector2 AutoPlayUltimateAim() => autoScan.HasTarget ? autoScan.Nearest - (Vector2)transform.position : RawAimDirection;
    // Pra onde mirar o Shift (default: no monstro mais perto). O Mage sobrescreve pra fugir.
    protected virtual Vector2 AutoPlayShiftAim() => autoScan.Nearest - (Vector2)transform.position;

    protected float HealthFraction => EffectiveMaxHealth > 0f ? stats.health / EffectiveMaxHealth : 1f;

    private bool AutoEnemyInPrimaryRange =>
        autoScan.HasTarget && AutoPlayRules.InRange(autoScan.NearestSqr, AutoPlayRules.CapRange(AutoPlayPrimaryRange));

    private void UpdateAutoPlayScan()
    {
        if (!AutoPlayOn) { autoScan = default; autoScanPositions.Clear(); return; }
        autoScanTimer -= Time.deltaTime;
        if (autoScanTimer > 0f) return;
        autoScanTimer = AutoPlayRules.ScanInterval;

        Vector2 pos = transform.position;
        int count = Physics2D.OverlapCircle(pos, AutoPlayRules.ScanRadius, ContactFilter2D.noFilter, autoScanHits);
        EnemyController.CollectDistinct(autoScanHits, count, autoScanEnemies);

        var s = new AutoPlayScan { NearestSqr = float.MaxValue };
        float ultSqr = AutoPlayRules.UltCrowdRadius * AutoPlayRules.UltCrowdRadius;
        float closeSqr = AutoPlayRules.CloseRadius * AutoPlayRules.CloseRadius;
        float surroundSqr = AutoPlayRules.SurroundRadius * AutoPlayRules.SurroundRadius;
        float bossSqr = AutoPlayRules.BossNearRadius * AutoPlayRules.BossNearRadius;
        Vector2 surroundSum = Vector2.zero;
        autoScanPositions.Clear();
        for (int i = 0; i < autoScanEnemies.Count; i++)
        {
            var e = autoScanEnemies[i];
            if (e == null || e.IsDead) continue;
            Vector2 p = e.transform.position;
            autoScanPositions.Add(p);
            float d = (p - pos).sqrMagnitude;
            if (d < s.NearestSqr) { s.NearestSqr = d; s.Nearest = p; s.HasTarget = true; }
            if (d <= ultSqr) s.UltCount++;
            if (d <= closeSqr) s.CloseCount++;
            if (d <= surroundSqr) { s.SurroundCount++; surroundSum += p; }
            if (d <= bossSqr && (e.IsBoss || e.IsMiniBoss)) s.BossNear = true;
        }
        if (s.SurroundCount > 0) s.SurroundCenter = surroundSum / s.SurroundCount;
        autoScan = s;
    }

    // Chamado no começo de UpdateAimFromInput: com Auto Play, a IA mira (monstro mais perto; sem monstro,
    // olha pra onde anda) e o mouse/analógico de mira são ignorados.
    private bool TryAutoAim()
    {
        if (isUsingSecondaryAbility && ShiftSource == AbilitySource.Auto && ShiftUsesAim)
        {
            if (shiftAutoAim.sqrMagnitude > 0.0001f) ApplyAim(shiftAutoAim); // trava: nunca o mouse
            return true;
        }
        if (!AutoPlayOn) return false;
        Vector2 pos = transform.position;
        if (autoScan.HasTarget) ApplyAim(autoScan.Nearest - pos);
        else if (autoScan.HasTarget) ApplyAim(autoScan.Nearest - pos);
        else if (moveInput.sqrMagnitude > 0.0001f) ApplyAim(moveInput);
        return true;
    }

    // Ultimate e Shift automáticos — roda antes do primário no Update().
    private void RunAutoPlayAbilities()
    {
        autoAbilityPending = false;
        if (!AutoPlayOn || isTrapped) return;

        bool wantsUlt = UltimateEnergyReady && !IsUltimateActive
            && AutoPlayRules.ShouldUseUltimate(autoScan.UltCount, autoScan.BossNear);
        bool wantsShift = !wantsUlt && !isUsingSecondaryAbility && secondaryAbilityCooldown.IsReady && AutoPlayWantsShift();
        if (!wantsUlt && !wantsShift) return;

        if (isAttacking) { autoAbilityPending = true; return; } // espera o golpe atual acabar

        if (wantsUlt) { TryUseUltimate(AbilitySource.Auto, AutoPlayUltimateAim()); return; }

        TryUseSecondaryAbility(AbilitySource.Auto, AutoPlayShiftAim());
    }
}
