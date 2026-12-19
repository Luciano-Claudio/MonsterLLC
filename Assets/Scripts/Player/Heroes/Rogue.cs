using System.Collections.Generic;
using UnityEngine;

// Rework das especializações (2026-12-14, docs/superpowers/specs/2026-12-14-rogue-rework-especializacoes-design.md).
// O pulso (área girando com dano por trigger) saiu de vez.
// - Dançarino de Lâminas (id rogue_bloodletter, isBombardier = false): bumerangue no primário (vai reto, volta
//   perseguindo quem lançou; attack_boomerang_start → voo livre → attack_boomerang_end quando o último volta) e
//   shurikens teleguiadas na Ultimate, feita pelo clone (acertam 3 e voltam a ele; ult_blade_start → espera →
//   ult_blade_end). Sem veneno.
// - Bombardeiro (rogue_bombardier): bomba em leque no primário, bomba gigante que se estilhaça em anel na Ultimate
//   (o próprio Rogue arremessa), e a Cambalhota solta pares de mini bombas dos lados da trajetória.
public class Rogue : HeroController, ICloneHero
{
    [Header("Alvos")]
    [SerializeField] private LayerMask enemyLayerMask; // layer dos monstros (mesmo padrão do Druid)

    // ---------- Dançarino de Lâminas ----------
    [Header("Dançarino de Lâminas")]
    [SerializeField] private GameObject boomerangPrefab; // precisa ter RogueBlade
    [SerializeField] private GameObject shurikenPrefab;  // precisa ter RogueBlade
    // Lâminas do herói no ar: o primário só fecha (AttackEnd) quando a última voltar.
    private bool bladesOut;
    // D9.1 — trava contra disparo duplo do fim do start (troca AttackStart <-> AttackStart_Walk no mesmo
    // normalizedTime pode reentrar no frame do evento).
    private bool attackStartEndFired;
    // D9.1 — mesma trava pro lançamento da bomba (Ultimate também troca Ultimate <-> Ultimate_Walk).
    private bool bombLaunchFired;
    // AttackEndTrigger é AnyState: se o bumerangue voltar durante a Cambalhota/Prisão, disparar na hora arrancaria o
    // Animator do meio do Roll/Trapped. Só marca a intenção; Update() dispara quando a ação atual terminar sozinha.
    private bool attackEndPending;

    // Lâminas no ar continuam "resolvendo" o primário durante a Prisão (UI vermelha, sem novo clique).
    protected override bool PrimaryKeepsRunningWhenTrapped => !isBombardier && (bladesOut || attackEndPending);

    // ---------- Especializações ----------
    [Header("Especializações")]
    [SerializeField] private bool isBombardier = false;
    [SerializeField] private Sprite bladeAttackIcon; // Heros_Skills/Rogue/Attack_BladeDance.png
    [SerializeField] private Sprite bladeUltIcon;    // Heros_Skills/Rogue/Ult_BladeDance.png
    [SerializeField] private Sprite bombAttackIcon;  // Heros_Skills/Rogue/Attack_Bombardier.png
    [SerializeField] private Sprite bombUltIcon;     // Heros_Skills/Rogue/Ult_Bombardier.png
    public bool IsBombardier => isBombardier;

    // Papel da bomba EM ANDAMENTO (decidido no clique — trocar de spec no meio não muda uma ação já começada).
    private bool bombIsPrimary;
    private readonly List<float> fanAngles = new List<float>();

    // Rede de segurança genérica — mesmo padrão do Barbarian/Ranger/Druid. A Cambalhota tem teto próprio.
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // ---------- Bombas ----------
    [Header("Bombas")]
    [SerializeField] private GameObject bombPrefab; // precisa ter RogueBomb
    [SerializeField] private float bombSpeed = 8f; // 🔢 ajustável
    [SerializeField] private float bombMaxDistance = 10f; // 🔢 ajustável
    [SerializeField] private float bombExplosionRadius = 2.5f; // 🔢 raio base da bomba gigante (antes do tamanho 4×)

    // ---------- Habilidade Secundária (Shift) — Cambalhota ----------
    // Movimento livre (segue a mira de verdade, RawAimDirection); a pose do Animator trava numa das 4 diagonais.
    [Header("Habilidade Secundária (Shift) — Cambalhota")]
    [SerializeField] private float rollSpeed = 12f; // 🔢 ajustável — mais rápido que moveSpeed normal, é um dash
    [SerializeField] private float rollKnockbackForce = 5f; // 🔢 ajustável, mesma escala do elkKnockbackForce do Druid
    [SerializeField] private float rollHitRadius = 0.8f; // 🔢 ajustável — raio de detecção de monstros ao longo do trajeto
    [SerializeField] private float rollMaxSafetyDuration = 1f; // 🔢 só rede de segurança — a duração real é o clipe "Roll"
    private bool isRolling;
    private float rollSafetyElapsed;
    private Vector2 rollDirection;
    private int rollBombsDropped; // Bombardeiro: pares de mini bombas já soltos nesta Cambalhota
    private readonly HashSet<EnemyController> rolledEnemiesThisActivation = new HashSet<EnemyController>();

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;

        base.Update();

        if (isAttacking && !isRolling)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Rogue] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
            }
        }

        // Só dispara o AttackEndTrigger quando a ação atual (ex.: Cambalhota) já terminou sozinha.
        if (attackEndPending && !isAttacking && !isTrapped)
        {
            attackEndPending = false;
            BeginAttackEnd();
        }

        if (isRolling) UpdateRoll();
    }

    // ===================== PRIMÁRIO =====================

    protected override void PrimaryAttack()
    {
        if (isAttacking) return;

        isAttacking = true;
        actionElapsed = 0f;
        if (isBombardier) BeginBombThrow(asPrimary: true);
        else
        {
            attackStartEndFired = false;
            ApplyAbilityAnimSpeed(CardAbility.Primary);
            AnimatorTrigger("AttackTrigger"); // AttackStart = attack_boomerang_start
        }
    }

    // Dano base da Ultimate (cartas de dano do botão + multiplicadores centrais).
    private float UltimateBaseDamage => stats.damage * UltimateDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Damage);

    // Animation Event, no fim do attack_boomerang_start — o bumerangue sai e o Rogue fica livre (anda/para).
    public void AnimationAttackStartEndEvent()
    {
        if (attackStartEndFired) return;
        attackStartEndFired = true;
        isAttacking = false;

        Vector2 aim = RawAimDirection;
        if (PrimaryFromAuto && AutoAttackOn && autoScan.HasTarget)
        {
            Vector2 to = AutoTargetPosition - (Vector2)transform.position;
            if (to.sqrMagnitude > 0.0001f) aim = to.normalized;
        }
        bladesOut = LaunchBoomerangs(transform, transform.position, aim, OnHeroBoomerangsBack);
        if (!bladesOut) OnHeroBoomerangsBack(); // sem prefab: fecha na hora
    }

    // O último bumerangue do herói voltou (ou sumiu): toca o end — ou espera a Cambalhota/Prisão acabar.
    private void OnHeroBoomerangsBack()
    {
        bladesOut = false;
        if (this == null || HealthSystem.IsDead(stats.health)) return;
        if (isAttacking || isTrapped) attackEndPending = true;
        else BeginAttackEnd();
    }

    private void BeginAttackEnd()
    {
        isAttacking = true;
        actionElapsed = 0f;
        AnimatorTrigger("AttackEndTrigger"); // AttackEnd = attack_boomerang_end
    }

    // Animation Event, no fim do attack_boomerang_end — fecha o primário (o cooldown começa aqui).
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false;
    }

    // Números do bumerangue (herói e clone).
    private float BoomerangDamage => EffectsBaseDamage * RogueRules.BoomerangHitMultiplier;
    private static float BoomerangSize => Cards.Get(CardAbility.Primary, CardStat.Area);
    private static float BoomerangRangeNow => RogueRules.BoomerangRange * Cards.Get(CardAbility.Primary, CardStat.BoomerangRange);
    private static int BoomerangCountNow => RogueRules.BoomerangCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.RogueExplosivesLevel);

    // Bumerangues em leque (cartas de projétil), voltando para `owner` (herói ou clone). false = nenhum saiu.
    private bool LaunchBoomerangs(Transform owner, Vector2 origin, Vector2 aim, System.Action onAllBack)
    {
        if (boomerangPrefab == null) return false;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.down;
        Sfx.Play(SoundId.RogueBombThrow); // provisório
        RogueRules.FanAngles(BoomerangCountNow, aim.y, fanAngles);
        var group = new RogueBladeGroup(onAllBack);
        var volley = new Volley(); // boss leva 1 golpe cheio por lançamento (as outras lâminas 25%)
        float size = BoomerangSize, range = BoomerangRangeNow, damage = BoomerangDamage;
        foreach (float angle in fanAngles)
        {
            var obj = Instantiate(boomerangPrefab, origin, Quaternion.identity, HeroController.HerosContainer);
            obj.transform.localScale *= size;
            var blade = obj.GetComponent<RogueBlade>();
            if (blade == null) { Destroy(obj); continue; }
            blade.SourcePrefab = boomerangPrefab;
            blade.LaunchBoomerang(owner, Quaternion.Euler(0f, 0f, angle) * aim, damage, RogueRules.BoomerangSpeed, range,
                RogueRules.BoomerangLifetime, enemyLayerMask, CardAbility.Primary, volley, group);
        }
        return group.Alive > 0;
    }

    // ===================== ULTIMATE =====================

    // Ultimate por clone (2026-12-11): Dançarino = clone parado solta as shurikens; Bombardeiro = o próprio Rogue arremessa.
    protected override bool UltimateByClone => !isBombardier;
    protected override bool UltimateCloneIsArea => false;
    protected override bool CanUseUltimate() => !isAttacking;

    // Bombardeiro (ou Dançarino sem prefab de clone — caminho antigo): o próprio Rogue arremessa (clipe da bomba).
    protected override void UseUltimate()
    {
        isAttacking = true;
        actionElapsed = 0f;
        BeginBombThrow(asPrimary: false);
    }

    private void BeginBombThrow(bool asPrimary)
    {
        bombLaunchFired = false;
        bombIsPrimary = asPrimary;
        ApplyAbilityAnimSpeed(asPrimary ? CardAbility.Primary : CardAbility.Ultimate);
        AnimatorTrigger("UltimateTrigger");
    }

    // Animation Event, no frame exato do arremesso (clipe ult_*). Mira crua (RawAimDirection), refeita pelo Auto Play.
    public void AnimationBombLaunchEvent()
    {
        if (bombLaunchFired) return;
        bombLaunchFired = true;
        Vector2 aim = RawAimDirection;
        if (!bombIsPrimary && !isBombardier)
        {
            // Dançarino sem clone de Ultimate: as shurikens saem do próprio Rogue e voltam para ele.
            LaunchShurikens(transform, transform.position, null);
            return;
        }
        if (bombPrefab == null) return;
        float detonate = -1f;
        if (bombIsPrimary && PrimaryFromAuto && AutoAttackOn)
            TryAutoBombAim(bombSpeed * ProjectileCards.SpeedFactor, bombMaxDistance * ProjectileCards.SpeedFactor, ref aim, ref detonate);
        else if (!bombIsPrimary && UltimateFromAuto)
        {
            // Automática (2026-12-15): no meio do maior grupo da tela, mesmo além do alcance do arremesso manual.
            Vector2 to = GiantBombPoint() - (Vector2)transform.position;
            if (to.sqrMagnitude > 0.0001f) { aim = to.normalized; detonate = Mathf.Max(RogueRules.AutoBombMinDistance, to.magnitude); }
        }
        if (bombIsPrimary) LaunchPrimaryBombs(transform.position, aim, detonate);
        else LaunchGiantBomb(transform.position, aim, detonate);
    }

    // Auto Play: mira refeita no frame do lançamento, prevendo o monstro; a bomba detona no ponto previsto.
    private bool TryAutoBombAim(float speed, float maxDistance, ref Vector2 aim, ref float detonate)
    {
        if (!autoScan.HasTarget) return false;
        Vector2 pos = transform.position;
        Vector2 target = AutoTargetPosition;
        Vector2 point = AutoPlayRules.TryInterceptPoint(pos, target, AutoTargetVelocity, speed, out Vector2 p) ? p : target;
        Vector2 dir = point - pos;
        if (dir.sqrMagnitude < 0.0001f) return false;
        aim = dir.normalized;
        detonate = RogueRules.AutoBombDistance(dir.magnitude, maxDistance);
        return true;
    }

    // Animation Event, no fim do clipe de arremesso — o Rogue recupera o controle (a bomba/shuriken segue sozinha).
    public void AnimationBombEndEvent()
    {
        isAttacking = false;
        if (bombIsPrimary) isAttackResolving = false; // Bombardeiro: a bomba é o primário — o cooldown começa aqui
    }

    // ---------- Shurikens (Dançarino) ----------
    private static int ShurikenCountNow => RogueRules.ShurikenCount(Cards.Sum(CardAbility.Ultimate, CardStat.ProjectileCount));
    private static int ShurikenTargetsNow => RogueRules.ShurikenTargets(Cards.Sum(CardAbility.None, CardStat.ShurikenTargets));
    private float ShurikenDamage => UltimateBaseDamage * RogueRules.ShurikenDamageMultiplier;

    // Shurikens teleguiadas saindo de `origin`, voltando para `owner`. false = nenhuma saiu.
    private bool LaunchShurikens(Transform owner, Vector2 origin, System.Action onAllBack)
    {
        if (shurikenPrefab == null) return false;
        Sfx.Play(SoundId.RogueBombThrow); // provisório
        float shatter = UltimateCardRules.ShatterPercent(Cards.Level(CardAbility.Ultimate, CardStat.UltimateShatter)); // item Estilhaçada
        var group = new RogueBladeGroup(onAllBack);
        var spread = new Volley(); // só para espalhar os alvos (cada shuriken num monstro diferente)
        int count = ShurikenCountNow, targets = ShurikenTargetsNow;
        float damage = ShurikenDamage;
        for (int i = 0; i < count; i++)
        {
            var obj = Instantiate(shurikenPrefab, origin, Quaternion.identity, HeroController.HerosContainer);
            var blade = obj.GetComponent<RogueBlade>();
            if (blade == null) { Destroy(obj); continue; }
            blade.SourcePrefab = shurikenPrefab;
            blade.SetShatter(shatter);
            blade.LaunchShuriken(owner, damage, RogueRules.ShurikenSpeed, targets, RogueRules.ShurikenSeekRadius,
                RogueRules.ShurikenLifetime, enemyLayerMask, spread, group);
        }
        return group.Alive > 0;
    }

    // ---------- Bombas (Bombardeiro) ----------
    private int PrimaryBombCount => RogueRules.BombCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.RogueExplosivesLevel);
    private float PrimaryBombDamage => EffectsBaseDamage * RogueRules.BombPrimaryDamageMultiplier;
    private static float PrimaryBombAreaFactor => Cards.Get(CardAbility.Primary, CardStat.Area);
    private float GiantBombDamage => UltimateBaseDamage * RogueRules.GiantBombDamageMultiplier;
    private static float GiantBombAreaFactor => Cards.Get(CardAbility.Ultimate, CardStat.Area);
    // Núcleo Gravitacional também vale na bomba gigante (2026-12-15): bomba, explosão e bombinhas do anel crescem juntas.
    private static float GiantBombSizeNow => RogueRules.GiantBombSize * ProjectileCards.SizeFactor;
    private float GiantBombRadius => bombExplosionRadius * GiantBombAreaFactor * GiantBombSizeNow; // no mundo
    private static int GiantBombShardsNow => RogueRules.GiantBombShards(Cards.Sum(CardAbility.None, CardStat.GiantBombShards));

    // Primário do Bombardeiro: leque como os martelos do Paladin, sem teto (cartas de projétil + loja).
    private void LaunchPrimaryBombs(Vector2 origin, Vector2 aim, float detonateDistance = -1f)
    {
        if (bombPrefab == null) return;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.down;
        Sfx.Play(SoundId.RogueBombThrow); // 1x por arremesso (provisório)
        RogueRules.FanAngles(PrimaryBombCount, aim.y, fanAngles);
        float damage = PrimaryBombDamage;
        float radius = RogueRules.BombPrimaryRadius * PrimaryBombAreaFactor;
        var volley = new Volley(); // 1 leva por clique: boss/mini boss leva só 1 explosão cheia, as outras 25%
        foreach (float angle in fanAngles)
        {
            var bomb = SpawnBomb(origin, Quaternion.Euler(0f, 0f, angle) * aim, damage, radius, CardAbility.Primary, volley,
                RogueRules.BombSizeFactor(true), bombSpeed, bombMaxDistance);
            if (bomb != null && detonateDistance > 0f) bomb.SetDetonateDistance(detonateDistance);
        }
    }

    // Ultimate do Bombardeiro: 1 bomba gigante que, ao explodir, se estilhaça em anel.
    private void LaunchGiantBomb(Vector2 origin, Vector2 aim, float detonateDistance = -1f)
    {
        if (bombPrefab == null) return;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.down;
        Sfx.Play(SoundId.RogueBombThrow); // provisório
        var bomb = SpawnBomb(origin, aim, GiantBombDamage, GiantBombRadius / GiantBombSizeNow, CardAbility.Ultimate, null,
            GiantBombSizeNow, bombSpeed, bombMaxDistance);
        if (bomb == null) return;
        bomb.SetRing(GiantBombShardsNow, RogueRules.GiantShardDamageShare, 1f / RogueRules.GiantBombSize, RogueRules.GiantShardDistance);
        if (detonateDistance > 0f) bomb.FlyOverTo(detonateDistance);
    }

    private RogueBomb SpawnBomb(Vector2 origin, Vector2 direction, float damage, float radius, CardAbility ability, Volley volley,
        float size, float speed, float maxDistance)
    {
        var bombObj = Instantiate(bombPrefab, origin, Quaternion.identity, HeroController.HerosContainer);
        bombObj.transform.localScale *= size;
        radius *= size;
        var bomb = bombObj.GetComponent<RogueBomb>();
        if (bomb == null) return null;
        bomb.SourcePrefab = bombPrefab; // filhas (divisão/ricochete/estilhaço/anel) nascem do mesmo prefab
        bomb.Launch(direction, damage, enemyLayerMask, speed, maxDistance, radius, ability, volley);
        return bomb;
    }

    // Tooltip do HUD por spec. Slot 0 = primário, 2 = Ultimate.
    public override void DescribeSkill(int slot, List<SkillStatLine> lines)
    {
        if (slot == 0)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(isBombardier ? PrimaryBombDamage : BoomerangDamage)));
            lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(isBombardier ? PrimaryBombAreaFactor : BoomerangSize)));
            lines.Add(new SkillStatLine(UiStrings.SkillCount, (isBombardier ? PrimaryBombCount : BoomerangCountNow).ToString()));
        }
        else if (slot == 2)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(isBombardier ? GiantBombDamage : ShurikenDamage)));
            if (isBombardier) lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(GiantBombAreaFactor)));
            lines.Add(new SkillStatLine(UiStrings.SkillCount, (isBombardier ? GiantBombShardsNow : ShurikenCountNow).ToString()));
        }
        base.DescribeSkill(slot, lines);
    }

    // ===================== SECUNDÁRIA (SHIFT) — CAMBALHOTA =====================

    protected override void UseSecondaryAbility()
    {
        // Bloqueia primário/ultimate durante a Cambalhota inteira (isAttacking fica true a viagem inteira).
        isAttacking = true;
        isRolling = true;
        rollSafetyElapsed = 0f;
        rollBombsDropped = 0;
        rolledEnemiesThisActivation.Clear();
        rollDirection = RawAimDirection;
        if (rollDirection.sqrMagnitude < 0.0001f) rollDirection = Vector2.down;

        // Sem colisão física com monstro durante a Cambalhota (religado em EndRoll).
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), true);

        if (animator != null)
        {
            Vector2 pose = DirectionUtility.SnapTo4Diagonals(rollDirection);
            animator.SetFloat("RollAimX", pose.x);
            animator.SetFloat("RollAimY", pose.y);
        }

        Sfx.Play(SoundId.RogueRoll); // sistema de som (provisório)
        HeroActionFx.Cloud(transform.position); // polimento: poeira na saída da Cambalhota
        AnimatorTrigger("RollTrigger");
    }

    private void UpdateRoll()
    {
        // Só desloca quando o Animator já confirmou o estado "Roll".
        bool canRoll = AnimatorStateCheck.IsInState(animator, "Roll");
        if (canRoll)
        {
            // Carta "velocidade da Cambalhota" (AnimSpeed do Shift): rola mais rápido no mesmo clipe, ou seja, mais longe.
            float speed = rollSpeed * AbilityAnimSpeedFactor(CardAbility.Shift);
            if (rb != null) rb.linearVelocity = rollDirection * speed;
            else transform.Translate(rollDirection * speed * Time.deltaTime);

            // Empurra (sem dano) cada monstro no caminho 1x só por ativação. Bombardeiro: para os lados, rumo às bombas.
            var hits = Physics2D.OverlapCircleAll(transform.position, rollHitRadius, enemyLayerMask);
            foreach (var hit in hits)
            {
                var enemy = hit.GetComponent<EnemyController>();
                if (enemy == null || rolledEnemiesThisActivation.Contains(enemy)) continue;
                rolledEnemiesThisActivation.Add(enemy);
                Vector2 push = isBombardier
                    ? RogueRules.RollSidePush(rollDirection, (Vector2)(enemy.transform.position - transform.position))
                    : rollDirection;
                enemy.ApplyKnockback(push, rollKnockbackForce);
            }

            if (isBombardier) DropRollBombs();
        }

        // Rede de segurança — se AnimationRollEndEvent nunca chegar, força o fim depois desse tempo.
        rollSafetyElapsed += Time.deltaTime;
        if (rollSafetyElapsed >= rollMaxSafetyDuration)
        {
            Debug.LogWarning("[Rogue] AnimationRollEndEvent nunca chegou — forçando fim (verifique o Animator Controller).");
            EndRoll();
        }
    }

    // Bombardeiro: pares de mini bombas espalhados ao longo do clipe Roll, uma de cada lado da trajetória.
    private void DropRollBombs()
    {
        if (bombPrefab == null || animator == null) return;
        int pairs = RogueRules.RollBombPairs(Cards.Sum(CardAbility.None, CardStat.RollBombPairs));
        float t = Mathf.Clamp01(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        while (RogueRules.RollBombDue(t, 1f, pairs, rollBombsDropped))
        {
            rollBombsDropped++;
            Vector2 left = new Vector2(-rollDirection.y, rollDirection.x).normalized;
            float speed = RogueRules.RollBombSideOffset / RogueRules.RollBombFuse; // explode a 1,5 da linha em 0,5 s
            SpawnBomb(transform.position, left, EffectsBaseDamage, RogueRules.RollBombRadius, CardAbility.Shift, null,
                1f, speed, RogueRules.RollBombSideOffset);
            SpawnBomb(transform.position, -left, EffectsBaseDamage, RogueRules.RollBombRadius, CardAbility.Shift, null,
                1f, speed, RogueRules.RollBombSideOffset);
        }
    }

    // Animation Event, no último frame do clipe "Roll" — fonte de verdade do fim da Cambalhota.
    public void AnimationRollEndEvent()
    {
        EndRoll();
    }

    // attack = false só na morte (nada sai de um Rogue morto).
    private void EndRoll(bool attack = true)
    {
        if (!isRolling) return; // evita chamar 2x (evento real + timeout de segurança)
        isRolling = false;
        isAttacking = false;
        isUsingSecondaryAbility = false; // arma o cooldown no próximo Update() da base
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
        if (attack) RollLandingAttack();
    }

    // Cambalhota que ataca (2026-12-19, usuário): no fim da rolagem o Dançarino solta o leque de bumerangues do
    // primário (vão e voltam sozinhos, sem mexer no primário em andamento) e o Bombardeiro, 1 bomba maior onde cai.
    private void RollLandingAttack()
    {
        if (isBombardier)
        {
            if (bombPrefab == null) return;
            float size = RogueRules.RollLandingBombSize;
            SpawnBomb(transform.position, rollDirection, EffectsBaseDamage * RogueRules.RollLandingBombDamageMultiplier,
                RogueRules.RollLandingBombRadius / size, CardAbility.Shift, null, size,
                RogueRules.RollLandingBombDistance / RogueRules.RollLandingBombFuse, RogueRules.RollLandingBombDistance);
            return;
        }
        Vector2 aim = RawAimDirection;
        if (AutoAttackOn && autoScan.HasTarget)
        {
            Vector2 to = AutoTargetPosition - (Vector2)transform.position;
            if (to.sqrMagnitude > 0.0001f) aim = to.normalized;
        }
        LaunchBoomerangs(transform, transform.position, aim, null);
    }

    // A Cambalhota é imune a dano a viagem inteira.
    protected override bool IsDamageImmune => isRolling;

    // Morrer no meio da Cambalhota: EndRoll religa a colisão com monstros. Lâminas no ar somem.
    protected override void OnHeroDeath()
    {
        EndRoll(attack: false);
        ClearBlades();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ClearBlades();
    }

    // Lâminas no ar somem (cada uma avisa o grupo); nenhum AttackEnd póstumo.
    private void ClearBlades()
    {
        RogueBlade.ClearAll();
        bladesOut = false;
        attackEndPending = false;
    }

    // Passiva (GDD Seção 17.5) — energia de Ultimate por kill: 4× no Dançarino, 1× no Bombardeiro.
    protected override float UltimateEnergyMultiplier => RogueRules.EnergyMultiplier(isBombardier);

    // ---------- Auto Play e clone ----------
    // Bombardeiro: mira onde tem mais monstros juntos (raio da explosão), dentro do alcance da bomba.
    // Dançarino: o maior grupo dentro do alcance do bumerangue (ele atravessa a fila inteira).
    protected override int AutoPlayPickTargetIndex(IReadOnlyList<Vector2> positions)
    {
        if (isBombardier)
        {
            float radius = RogueRules.BombPrimaryRadius * Cards.Get(CardAbility.Primary, CardStat.Area) * ProjectileCards.SizeFactor
                * RogueRules.BombSizeFactor(true);
            return AutoPlayRules.BestClusterIndex(positions, transform.position, AutoPlayRules.CapRange(AutoPlayPrimaryRange), radius);
        }
        return AutoPlayRules.BestClusterIndex(positions, transform.position, AutoPlayRules.CapRange(AutoPlayPrimaryRange),
            RogueRules.BoomerangCatchRadius * 3f);
    }

    // Cambalhota (2026-12-19, usuário): cercado (3+ colados), rola para o lado com MENOS monstros — mesma conta
    // do teleporte do Mage. O ataque do fim (bumerangues/bomba) mira no alvo do Auto Play.
    protected override bool AutoPlayWantsShift() => AutoPlayRules.RogueWantsRoll(autoScan.SurroundCount);
    protected override Vector2 AutoPlayShiftAim()
    {
        Vector2 pos = transform.position;
        Vector2 fallback = MoveInput.sqrMagnitude > 0.0001f ? MoveInput.normalized : -RawAimDirection;
        Vector2 escape = AutoPlayRules.EscapeDirection(pos, autoScan.SurroundCenter, fallback);
        return AutoPlayRules.SafestDirection(pos, AutoScanPositions, RogueRules.RollAutoRange, escape) * RogueRules.RollAutoRange;
    }

    // Bomba gigante (2026-12-15, usuário: a mesma regra do Paladin): chefe ou mais de 10 monstros na tela.
    protected override bool AutoPlayWantsUltimate() =>
        isBombardier ? AutoPlayRules.WantsScreenUltimate(AutoScanCount, autoScan.BossOnScreen) : base.AutoPlayWantsUltimate();

    // A pose já mira no grupo; no lançamento o ponto é refeito com antecipação (quanto o alvo andou desde a pose).
    protected override Vector2 AutoPlayUltimateAim()
    {
        if (!isBombardier) return base.AutoPlayUltimateAim();
        giantTarget = PickGiantTarget();
        if (giantTarget == null) return base.AutoPlayUltimateAim();
        giantTargetPos = giantTarget.transform.position;
        giantTargetTime = Time.time;
        return giantTargetPos - (Vector2)transform.position;
    }

    private EnemyController giantTarget;
    private Vector2 giantTargetPos;
    private float giantTargetTime;
    private readonly List<EnemyController> giantEnemies = new();
    private readonly List<Vector2> giantPositions = new();

    // O monstro da tela com mais gente dentro do raio da explosão.
    private EnemyController PickGiantTarget()
    {
        giantEnemies.Clear(); giantPositions.Clear();
        foreach (var e in PetController.EnemiesOnScreen())
            if (e != null && !e.IsDead) { giantEnemies.Add(e); giantPositions.Add(e.transform.position); }
        int pick = AutoPlayRules.BestClusterIndex(giantPositions, transform.position, float.MaxValue, GiantBombRadius);
        return pick >= 0 ? giantEnemies[pick] : null;
    }

    private Vector2 GiantBombPoint()
    {
        Vector2 pos = transform.position;
        Vector2 velocity = Vector2.zero;
        float dt = Time.time - giantTargetTime;
        if (giantTarget != null && !giantTarget.IsDead)
        {
            if (dt > 0.01f) velocity = ((Vector2)giantTarget.transform.position - giantTargetPos) / dt;
        }
        else giantTarget = PickGiantTarget();
        if (giantTarget == null) return pos + RawAimDirection * bombMaxDistance;
        Vector2 target = giantTarget.transform.position;
        return AutoPlayRules.TryInterceptPoint(pos, target, velocity, bombSpeed, out Vector2 p) ? p : target;
    }

    // Pose do lançamento da bomba já mira com antecipação (a bomba recalcula no frame do lançamento).
    protected override Vector2 AutoPlayAimPoint()
    {
        if (!isBombardier) return base.AutoPlayAimPoint();
        Vector2 pos = transform.position;
        return AutoPlayRules.TryInterceptPoint(pos, AutoTargetPosition, AutoTargetVelocity, bombSpeed * ProjectileCards.SpeedFactor, out Vector2 p)
            ? p : AutoTargetPosition;
    }

    protected override float AutoPlayPrimaryRange => isBombardier
        ? bombMaxDistance * ProjectileCards.SpeedFactor
        : BoomerangRangeNow * ProjectileCards.SpeedFactor;

    // Clone: nasce com a especialização do herói (CloneSource.Feral = "nasceu Bombardeiro") e solta o golpe dela.
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        Vector2 aim = CloneAim(clone, target);
        if (s.Feral) { LaunchPrimaryBombs(clone.transform.position, aim); return; }
        // Dançarino: o bumerangue volta ao clone; ele toca o attack_boomerang_end quando o último chegar.
        clone.BeginWaitForReturn();
        if (!LaunchBoomerangs(clone.transform, clone.transform.position, aim, () => { if (clone != null) clone.EndWaitForReturn("AttackEndTrigger"); }))
            clone.EndWaitForReturn("AttackEndTrigger");
    }

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (s.Feral) { LaunchGiantBomb(clone.transform.position, CloneAim(clone, target)); return; }
        // Dançarino: as shurikens voltam ao clone; ele toca o ult_blade_end quando a última chegar (e some, se for o
        // clone da Ultimate).
        clone.BeginWaitForReturn();
        if (!LaunchShurikens(clone.transform, clone.transform.position, () => { if (clone != null) clone.EndWaitForReturn("UltimateEndTrigger"); }))
            clone.EndWaitForReturn("UltimateEndTrigger");
    }

    public bool CloneShift(CloneSource s, PetController clone) => false; // a Cambalhota não é ofensiva

    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(s.Feral
        ? bombMaxDistance * ProjectileCards.SpeedFactor
        : BoomerangRangeNow * ProjectileCards.SpeedFactor);

    private static Vector2 CloneAim(PetController clone, EnemyController target) => target != null
        ? ((Vector2)(target.transform.position - clone.transform.position)).normalized
        : clone.Facing;

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec != null) isBombardier = RogueRules.BombardierFor(spec.id) ?? isBombardier;
        ClearBlades();
        // Cada spec mostra o seu par de ícones (ataque no slot 0, Ultimate no slot 2).
        GameEvents.ActionIconOverrideChanged(0, isBombardier ? bombAttackIcon : bladeAttackIcon);
        GameEvents.ActionIconOverrideChanged(2, isBombardier ? bombUltIcon : bladeUltIcon);
    }
}
