using System.Collections.Generic;
using UnityEngine;

public class Cleric : HeroController, ICloneHero
{
    // ---------- Ataque primário — Projétil Homing (GDD Seção 17.6) ----------
    [Header("Ataque primário — Projétil Homing")]
    [SerializeField] private GameObject projectilePrefab; // precisa ter ClericProjectile
    [SerializeField] private float attackRadius = 8f; // 🔢 GDD não dá número — conceito novo, nenhum outro herói tem
    [SerializeField] private LayerMask enemyLayerMask; // configurar no Inspector = layer dos monstros
    // Julgamento (rework 2026-12-14): o ataque é uma cobra de fogo que sai do cajado e serpenteia de monstro em
    // monstro, queimando e marcando (ClericFireSnake).
    [UnityEngine.Serialization.FormerlySerializedAs("fireJumpPrefab")]
    [SerializeField] private GameObject fireSnakePrefab;
    [SerializeField] private Sprite sanctuaryUltIcon; // Heros_Skills/Cleric/Sanctuary.png — ícone da Ultimate da Benediction
    private int shownIconSpec = -1;
    private static readonly Vector2 StaffOffset = new Vector2(0f, 1f); // 🔢 de onde a cobra sai (ponta do cajado)
    // Benediction (rework 2026-12-14): orbes girando em volta do Cleric que saem perseguindo no ataque (ClericOrbs).
    [SerializeField] private GameObject orbPrefab;
    // Benediction: a Ultimate é um Santuário gigante no pivô do clone (dano na tela toda + cura).
    [SerializeField] private GameObject sanctuaryPrefab;

    // Teste do usuário — quantos projéteis o Primário lança por ativação, cada um perseguindo
    // um monstro distinto (os N mais próximos dentro do raio). Começa em 1 (igual à GDD hoje);
    // upgrades futuros da loja podem subir esse número — é só pra validar se vale a pena antes
    // de desenhar a carta de verdade.
    [SerializeField] private int projectileCount = 1; // 🔢 teste
    // Controlador decide TUDO sobre o projétil e repassa pro prefab em cada Launch() — ver
    // comentário no topo do ClericProjectile.cs.
    [SerializeField] private float projectileSpeed = 7f; // 🔢 ajustável — GDD: "upgrades da loja aumentam a velocidade"
    [SerializeField] private float projectileMaxDistance = 12f; // 🔢 ajustável
    [SerializeField] private float projectileKnockbackForce = 2f; // 🔢 ajustável — Cleric não é um herói de empurrão forte
    private readonly List<EnemyController> pendingTargets = new List<EnemyController>();
    // D9.1 — trava contra disparo duplo do Animation Event de lançamento (troca Attack <->
    // Attack_Walk no mesmo normalizedTime pode reentrar no frame do evento). Sem ela, a 2ª
    // chamada via pendingTargets já vazio e encerrava o ataque no meio da animação.
    private bool projectileLaunchFired;
    private readonly List<EnemyController> prayerTargets = new List<EnemyController>();
    // Mesma trava, para a Oração andando (Prayer <-> Prayer_Walk no mesmo normalizedTime, 2026-12-11).
    private bool prayerCastFired;

    // Rede de segurança genérica — mesmo padrão do resto do elenco.
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // ---------- Ultimate — Oração (GDD Seção 17.6) ----------
    // Correção do usuário sobre o texto original da GDD: NÃO é global (Floor inteiro) — é no
    // raio de visão do Cleric, mesma categoria de área que todo outro herói usa.
    [Header("Ultimate — Oração")]
    [SerializeField] private float prayerRadius = 6f; // 🔢 ajustável — "raio de visão do Cleric"
    [SerializeField] private float prayerDuration = 4f; // 🔢 ajustável — duração do Efeito WordOfPain
    // Decisão do usuário: o tick da Oração é SEMPRE metade do dano normal do Cleric, não um
    // valor próprio — ex.: Cleric com 100 de dano aplica 50 por tick. Por isso parte direto de
    // stats.damage, não de um campo fixo tipo prayerTickDamage; e NÃO leva o multiplicador da
    // passiva 2× (removida em 2026-12-11, "mt roubada").
    [SerializeField] private float prayerTickDamageMultiplier = 0.5f; // 🔢 ajustável — fração do dano normal aplicada por tick

    [Header("Debug — só pra visualização em Editor, não afeta gameplay")]
    [SerializeField] private bool showAttackRadiusGizmo = false;
    [SerializeField] private float attackRadiusGizmoOffsetY = 0f;
    [SerializeField] private bool showPrayerGizmo = false;
    [SerializeField] private float prayerGizmoOffsetY = 0f;

    private Vector3 AttackRadiusCenter => transform.position + Vector3.up * attackRadiusGizmoOffsetY;
    private Vector3 PrayerCenter => transform.position + Vector3.up * prayerGizmoOffsetY;

    // ---------- Habilidade Secundária (Shift) — Reza / Cura Ativa (GDD Seção 16/17.6) ----------
    // Correção do usuário: a cura total vem em 4 ONDAS (2,5% da vida máxima cada = 10% no total,
    // ClericRules.HealWave — 2026-12-11), disparadas pelos 4
    // Animation Events do próprio clipe do ClericShiftEffect (filho dedicado, efeito visual
    // próprio) — não mais 1 evento único no corpo do Cleric. Cada onda também pisca o status
    // "Heal" (StatusEffectController.FlashStatus) por cima de qualquer Efeito Nocivo ativo.
    [Header("Habilidade Secundária (Shift) — Cura Ativa")]
    [SerializeField] private float healFlashDuration = 0.5f; // 🔢 quanto tempo o ícone "Heal" fica por cima do Efeito Nocivo ativo, por onda
    [SerializeField] private ClericShiftEffect shiftEffect; // filho dedicado — Animator próprio, clipe HealStatusCleric

    // ---------- Especializações (2026-12-11) ----------
    // Penance (Julgamento): o raio acende o fogo que pula e marca; Reza e Oração explodem as marcas.
    // Benediction: regeneração passiva (HeroRegenPercentPerSecond).
    private bool isPenance;
    public bool IsPenance => isPenance;

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec != null) isPenance = ClericRules.PenanceFor(spec.id) ?? isPenance;
        ClearJudgment();
        // Benediction: os orbes aparecem; Julgamento: somem.
        if (isPenance) { if (orbs != null) orbs.SetActive(false); }
        else { Orbs.SetActive(true); Orbs.SetCount(OrbCount); }
    }

    private ClericOrbs orbs;
    private ClericOrbs Orbs
    {
        get
        {
            if (orbs == null)
            {
                orbs = gameObject.AddComponent<ClericOrbs>();
                orbs.Init(orbPrefab, enemyLayerMask,
                    () => EffectsBaseDamage * Cards.Get(CardAbility.Primary, CardStat.OrbDamage),
                    () => ClericRules.OrbitRadius * Cards.Get(CardAbility.None, CardStat.OrbitRadius));
            }
            return orbs;
        }
    }

    // Orbes e itens de projétil: Windpiercer = alcance maior para escolher alvo; Predator's Eye = + o raio de busca dele.
    private float OrbTargetRadius => AttackRadius * ProjectileCards.SpeedFactor + ProjectileCards.HomingRadius;
    private int OrbCount => ClericRules.OrbCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.ClericFaithLevel);
    private float PrimarySpeedMultiplier => Cards.GetOwn(CardAbility.Primary, CardStat.ProjectileSpeed);
    private bool orbAttackPending; // orbes do ataque ainda fora: o cooldown só começa quando o último volta
    private bool UsesOrbs => !isPenance && orbs != null && orbs.IsActive;

    // Fogos que pulam e marcas da Penitência não sobrevivem a troca de spec, morte ou fim de run.
    private static void ClearJudgment()
    {
        ClericFireSnake.ClearAll();
        EnemyMarkDisplay.ClearAllPenance();
    }

    protected override void OnHeroDeath()
    {
        base.OnHeroDeath();
        judgmentExplodeTimer = -1f;
        ClearJudgment();
        ClericSanctuary.ClearAll();
        if (orbs != null) orbs.ClearAll();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameEvents.OnHeroSpawned += ResetHudIcons;
    }

    // O HUD volta aos ícones padrão a cada herói novo; o Cleric reaplica o da Benediction no próximo Update.
    private void ResetHudIcons(Transform hero) => shownIconSpec = -1;

    private void UpdateHudIcons()
    {
        int want = isPenance || AppliedSpecialization == null ? 0 : 1;
        if (want == shownIconSpec) return;
        shownIconSpec = want;
        GameEvents.ActionIconOverrideChanged(2, want == 1 ? sanctuaryUltIcon : null);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameEvents.OnHeroSpawned -= ResetHudIcons;
        ClearJudgment();
        if (orbs != null) orbs.ClearAll(); // reaparecem sozinhos no próximo passo se o Cleric voltar
    }

    protected override float HeroRegenPercentPerSecond =>
        ClericRules.RegenPercent(!isPenance, Cards.Level(CardAbility.Shift, CardStat.Regen));

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;
        base.Update();
        UpdateHudIcons();
        if (UsesOrbs) orbs.SetCount(OrbCount); // cartas de +projétil: refaz quando nenhum orbe está fora
        TickJudgmentShift();

        // Mesma rede de segurança genérica do resto do elenco — se o Animation Event de fim
        // nunca chegar (clipe sem o evento configurado), a ação não trava o Cleric pra sempre.
        if (isAttacking)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Cleric] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
            }
        }
    }

    // ===================== PRIMÁRIO — PROJÉTIL HOMING =====================

    // GDD: única exceção do MVP a "todo herói sempre pode tentar atacar" — sem monstro no
    // raio, o clique simplesmente não faz nada, nem toca animação. O cooldown universal já
    // foi consumido pela base antes de chegar aqui (HeroController.Update()) mesmo nesse
    // caso — aceito de propósito (decisão da sprint, zero risco pros outros 9 heróis; mudar
    // isso exigiria mexer no gate compartilhado por todo herói).
    // Hook da base (HeroController) — chamado ANTES do cooldown ser consumido. Já popula
    // pendingTargets aqui mesmo (reaproveitado por PrimaryAttack() logo em seguida, no mesmo
    // frame): sem monstro no raio, devolve false e a base nem chama TryConsume(), então o
    // clique no vazio não gasta o cooldown do Cleric.
    protected override bool ShouldConsumeCooldownOnAttack()
    {
        FindNearestEnemiesInRadius(AttackRadiusCenter, UsesOrbs ? OrbCount : ProjectileCount, pendingTargets, UsesOrbs ? OrbTargetRadius : AttackRadius);
        return pendingTargets.Count > 0;
    }

    protected override void PrimaryAttack()
    {
        if (isAttacking) return;
        if (pendingTargets.Count == 0) return; // exceção do MVP — sem alvo, não acontece nada (já checado por ShouldConsumeCooldownOnAttack)

        isAttacking = true;
        actionElapsed = 0f;
        projectileLaunchFired = false;
        ApplyAbilityAnimSpeed(CardAbility.Primary); // volta pro valor base (a Oração/Reza podem ter acelerado)
        AnimatorTrigger(UsesOrbs ? "AttackBenedictionTrigger" : "AttackTrigger");
    }

    // Os N monstros vivos mais próximos e distintos dentro do raio (N = projectileCount) —
    // mesmo critério de seleção das vinhas do Druid, adaptado pra 1 projétil por alvo em vez
    // de vários por alvo.
    private void FindNearestEnemiesInRadius(Vector2 center, int count, List<EnemyController> results, float radius = -1f)
    {
        results.Clear();

        var hits = Physics2D.OverlapCircleAll(center, radius > 0f ? radius : AttackRadius, enemyLayerMask);
        var candidates = new List<EnemyController>(hits.Length);
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyController>();
            // Mesma trava do Druid (AnimationVineSummonEvent) — um monstro pode ter mais de um
            // collider na layer Enemy, e sem o Contains() ele entraria 2x na lista, roubando a
            // vaga do segundo monstro mais próximo (2 projéteis no mesmo alvo em vez de 1 cada).
            if (enemy == null || candidates.Contains(enemy)) continue;
            if (HealthSystem.IsDead(enemy.stats.health)) continue;

            candidates.Add(enemy);
        }

        candidates.Sort((a, b) => DistanceSqr(center, a).CompareTo(DistanceSqr(center, b)));
        for (int i = 0; i < candidates.Count && i < count; i++) results.Add(candidates[i]);
    }

    // Cartas (2026-12-11): +1 projétil (cartas + item Fé da loja), alcance de mira = Área do primário.
    private int ProjectileCount => ClericRules.ProjectileCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.ClericFaithLevel)
        + (projectileCount - 1);
    private float AttackRadius => attackRadius * Cards.Get(CardAbility.Primary, CardStat.Area);
    private float FireSeconds => ClericRules.FireSeconds + Cards.Sum(CardAbility.Primary, CardStat.FireDuration);
    private float PrayerRadius => prayerRadius * Cards.Get(CardAbility.Ultimate, CardStat.Area);
    private float PrayerDuration => prayerDuration * Cards.GetOwn(CardAbility.Ultimate, CardStat.PrayerDuration);

    private static float DistanceSqr(Vector2 center, EnemyController enemy) =>
        ((Vector2)enemy.transform.position - center).sqrMagnitude;

    // Animation Event, no frame exato em que os projéteis são lançados — 1 por alvo em
    // pendingTargets (ver projectileCount).
    public void AnimationProjectileLaunchEvent()
    {
        if (projectileLaunchFired) return;
        projectileLaunchFired = true;

        if ((projectilePrefab == null && !isPenance && !UsesOrbs) || pendingTargets.Count == 0) { isAttacking = false; isAttackResolving = false; return; }

        Sfx.Play(SoundId.ClericBoltCast);
        if (UsesOrbs)
        {
            orbAttackPending = orbs.Launch(pendingTargets, EffectsBaseDamage, PrimarySpeedMultiplier, OnOrbsBack);
            pendingTargets.Clear();
            return;
        }
        LaunchProjectiles(transform.position, pendingTargets);
        pendingTargets.Clear();
    }

    // Último orbe do ataque voltou: o ataque fecha (o cooldown começa a contar).
    private void OnOrbsBack()
    {
        orbAttackPending = false;
        if (!isAttacking) isAttackResolving = false;
    }

    // 1 projétil por alvo, saindo de `origin` (herói ou clone — CloneSource.Current diz de quem é o acerto).
    private void LaunchProjectiles(Vector2 origin, List<EnemyController> targets)
    {
        if (isPenance)
        {
            // Julgamento: 1 cobra de fogo por alvo, saindo do cajado (herói ou clone).
            int jumps = ClericRules.FireJumps(Cards.Sum(CardAbility.None, CardStat.FireJumps));
            foreach (var target in targets)
                if (target != null) ClericFireSnake.Launch(fireSnakePrefab, origin + StaffOffset, target, EffectsBaseDamage, FireSeconds, jumps, enemyLayerMask, speedMultiplier: PrimarySpeedMultiplier);
            return;
        }
        if (projectilePrefab == null) return;
        foreach (var target in targets)
        {
            if (target == null) continue; // pode ter morrido entre o clique e o Animation Event

            var projObj = Instantiate(projectilePrefab, origin, Quaternion.identity, HeroController.HerosContainer);
            var proj = projObj.GetComponent<ClericProjectile>();
            if (proj == null) continue;
            proj.Launch(target, EffectsBaseDamage, projectileSpeed * Cards.GetOwn(CardAbility.Primary, CardStat.ProjectileSpeed),
                projectileMaxDistance, projectileKnockbackForce, isPenance, FireSeconds);
        }
    }

    // Animation Event, no fim do clipe de lançamento — os projéteis já estão voando sozinhos
    // (GameObjects independentes), o Cleric recupera o controle na hora (mesmo padrão da
    // bomba do Rogue).
    public void AnimationProjectileEndEvent()
    {
        isAttacking = false;
        // só aqui o cooldown real começa a contar (Seção 53 do GDD) — Benediction: quando o último orbe voltar
        if (!orbAttackPending) isAttackResolving = false;
    }

    // ===================== ULTIMATE — ORAÇÃO =====================

    protected override bool CanUseUltimate() => !isAttacking;
    // Ultimate por clone (2026-12-11): um clone parado faz a Ultimate; o herói não para. Oração em área no lugar do clone.
    protected override bool UltimateByClone => true;
    protected override float UltimateCloneAreaRadius => isPenance ? PrayerRadius : AutoPlayRules.UltCrowdRadius;

    protected override void UseUltimate()
    {
        isAttacking = true;
        actionElapsed = 0f;
        prayerCastFired = false;
        ApplyAbilityAnimSpeed(CardAbility.Ultimate);
        AnimatorTrigger("PrayerTrigger");
    }

    // Animation Event, no frame exato em que a Oração "dispara" — área no raio de visão do
    // Cleric (correção do usuário: a GDD original dizia "todos os monstros em campo", mas o
    // efeito real é por raio, mesma categoria de toda outra área do projeto). A Oração É o
    // Efeito Nocivo WordOfPain (StatusEffectController) — paraliza (EnemyController consulta
    // IsEffectActive direto) e aplica DoT, os dois ao mesmo tempo, sem GameObject bespoke por
    // alvo.
    public void AnimationPrayerCastEvent()
    {
        if (prayerCastFired) return;
        prayerCastFired = true;
        CastPrayerAt(PrayerCenter);
    }

    // A Oração em volta de `center` (herói ou clone).
    // Julgamento: marca todos os vivos na tela e explode as marcas (Word of Pain na duração da Oração).
    private void CastPrayerAt(Vector2 center)
    {
        Sfx.Play(SoundId.ClericPrayer);
        if (!isPenance && sanctuaryPrefab != null && AppliedSpecialization != null)
        {
            SpawnSanctuary(center);
            return;
        }
        if (isPenance)
        {
            foreach (var enemy in PetController.EnemiesOnScreen()) EnemyMarkDisplay.Set(enemy, EnemyMark.Penance, 0f);
            ExplodeMarks(PrayerDuration, true);
            return;
        }
        var hits = Physics2D.OverlapCircleAll(center, PrayerRadius, enemyLayerMask);
        float tick = stats.damage * prayerTickDamageMultiplier * UltimateDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Damage);
        float duration = PrayerDuration;
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        // Sem isso, um monstro com 2 Collider2D reaplicava WordOfPain 2x no mesmo cast (não
        // dobra dano por tick, mas reinicia a duração à toa e desperdiça trabalho).
        EnemyController.CollectDistinct(hits, hits.Length, prayerTargets);
        foreach (var enemy in prayerTargets)
        {
            if (HealthSystem.IsDead(enemy.stats.health)) continue;

            var statusEffects = enemy.GetComponent<StatusEffectController>();
            if (statusEffects != null) statusEffects.ApplyStatusEffect(StatusEffectType.WordOfPain, duration, tick);
        }
    }

    // Benediction: um Santuário no pivô (clone ou herói). No quadro do acerto: 300% em todos os vivos na tela
    // (sem paralisia) e cura 10% (+5% por nível da carta) da vida máxima.
    private void SpawnSanctuary(Vector2 center)
    {
        var obj = Instantiate(sanctuaryPrefab, center, Quaternion.identity, HeroController.HerosContainer);
        var sanctuary = obj.GetComponent<ClericSanctuary>();
        if (sanctuary == null) { Destroy(obj); return; }
        var source = CloneSource.Current;
        sanctuary.Begin(() => { if (this != null) using (CloneSource.Enter(source)) SanctuaryHit(); });
    }

    private readonly List<EnemyController> sanctuaryTargets = new List<EnemyController>();

    private void SanctuaryHit()
    {
        float damage = stats.damage * UltimateDamageMultiplier * CentralDamageMultiplier
            * Cards.Get(CardAbility.Ultimate, CardStat.Damage) * ClericRules.SanctuaryDamageMultiplier;
        sanctuaryTargets.Clear();
        sanctuaryTargets.AddRange(PetController.EnemiesOnScreen());
        using (StatSource.Push(StatSource.Skill(2)))
        {
            foreach (var enemy in sanctuaryTargets)
                if (enemy != null && !enemy.IsDead) HeroDamage.Direct(enemy, damage, CardAbility.Ultimate);
            Heal(EffectiveMaxHealth * ClericRules.SanctuaryHealPercent(Cards.Level(CardAbility.None, CardStat.SanctuaryHeal)) / 100f);
        }
        sanctuaryTargets.Clear();
        LightFlashPool.Flash(transform.position, LightFlashPool.HotWhite, 2f, 0.6f, 0.4f);
    }

    // Julgamento: cada monstro marcado (vivo e na tela) perde a marca e, no mesmo frame, entra no Word of Pain —
    // a marca some ANTES da animação do Word of Pain tocar. Cura 0,5% da vida por estouro, teto por uso
    // (10% + 5% por nível da carta). Shift: tick sem as cartas de Ultimate. Devolve quantas explodiram.
    private readonly List<EnemyController> markedTargets = new List<EnemyController>();

    private int ExplodeMarks(float seconds, bool fromUltimate)
    {
        EnemyMarkDisplay.CollectMarked(EnemyMark.Penance, markedTargets);
        float tick = stats.damage * prayerTickDamageMultiplier * CentralDamageMultiplier;
        if (fromUltimate) tick *= UltimateDamageMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Damage);
        int n = 0;
        foreach (var enemy in markedTargets)
        {
            if (enemy == null || enemy.IsDead || !enemy.IsOnScreen) continue;
            EnemyMarkDisplay.Clear(enemy, EnemyMark.Penance);
            var statusEffects = enemy.GetComponent<StatusEffectController>();
            if (statusEffects != null) statusEffects.ApplyStatusEffect(StatusEffectType.WordOfPain, seconds, tick);
            n++;
        }
        markedTargets.Clear();
        float percent = ClericRules.MarkHealPercent(n, ClericRules.MarkHealCap(Cards.Level(CardAbility.None, CardStat.MarkHeal)));
        if (percent > 0f)
            using (StatSource.Push(StatSource.Skill(fromUltimate ? 2 : 1))) Heal(EffectiveMaxHealth * percent / 100f);
        return n;
    }

    // Animation Event, no fim do clipe da Oração — o Efeito WordOfPain já está rodando
    // sozinho em cada monstro atingido (StatusEffectController.Tick(), chamado pelo Update()
    // de cada um deles), o Cleric recupera o controle na hora, independente de quanto tempo o
    // Efeito ainda tem pra durar.
    public void AnimationPrayerEndEvent()
    {
        isAttacking = false;
    }

    // ===================== SECUNDÁRIA (SHIFT) — REZA / CURA ATIVA =====================

    // Bug real (usuário, 2026-12-14): Auto Attack + Shift no mesmo quadro na Benediction. A base só cancela o
    // "AttackTrigger"; o "AttackBenedictionTrigger" sobrava, o ataque entrava por cima da reza pelo Any State, a reza
    // nunca chegava no evento de fim e o Shift/ataque ficavam presos. Cancela o gatilho do ataque com orbes também.
    protected override void OnPrimaryCutByShift()
    {
        if (animator != null) animator.ResetTrigger("AttackBenedictionTrigger");
    }

    protected override void UseSecondaryAbility()
    {
        isAttacking = true; // bloqueia primário/ultimate durante a reza inteira
        actionElapsed = 0f;

        // Correção: a GDD original dizia "4 direções (N/E/S/W)" cardeal, mas a arte real da
        // Reza é diagonal (NE/NW/SE/SW) — mesmo caso da Cambalhota do Rogue (Sprint 22).
        // RawAimDirection já está fresco aqui: TryUseSecondaryAbility() (base) força a
        // releitura da mira antes de chamar este método.
        Vector2 prayDirection = DirectionUtility.SnapTo4Diagonals(RawAimDirection);
        if (animator != null)
        {
            animator.SetFloat("PrayDirX", prayDirection.x);
            animator.SetFloat("PrayDirY", prayDirection.y);
        }

        ApplyAbilityAnimSpeed(CardAbility.Shift); // carta "+Velocidade da Reza"
        AnimatorTrigger("HealTrigger");

        // Julgamento: sem o efeito de cura da Reza — o Cleric reza e, no meio da reza, as marcas explodem.
        if (isPenance)
        {
            judgmentExplodeTimer = JudgmentShiftDelay / Mathf.Max(0.1f, AbilityAnimSpeedFactor(CardAbility.Shift));
            return;
        }

        // Toca o efeito visual dedicado (filho ClericShiftEffect) — ele mesmo chama
        // ApplyHealWave() 4x via Animation Event no próprio clipe (ver Seção "Habilidade
        // Secundária" acima). Timeline independente do corpo do Cleric (shift_ne/nw/se/sw).
        if (shiftEffect != null) shiftEffect.Play(AbilityAnimSpeedFactor(CardAbility.Shift));
    }

    // Chamado pelo ClericShiftEffect (Animation Event no clipe dele, 4x por ativação) — cada
    // onda cura 2,5% da vida máxima (ClericRules.HealWave) e pisca o status
    // "Heal" por cima de qualquer Efeito Nocivo ativo, que volta sozinho ao normal depois.
    // Julgamento: a Reza não toca o efeito de cura; as marcas explodem JudgmentShiftDelay s depois do começo.
    private const float JudgmentShiftDelay = 0.5f; // 🔢 meio da reza (clipe de 1,3 s)
    private float judgmentExplodeTimer = -1f;

    private void TickJudgmentShift()
    {
        if (judgmentExplodeTimer < 0f) return;
        judgmentExplodeTimer -= Time.deltaTime;
        if (judgmentExplodeTimer > 0f) return;
        judgmentExplodeTimer = -1f;
        if (!isPenance) return;
        if (ExplodeMarks(ClericRules.ShiftExplodeSeconds, false) > 0) Sfx.Play(SoundId.ClericPrayer);
        LightFlashPool.Flash(transform.position, LightFlashPool.HotWhite, 2f, 0.6f, 0.4f);
    }

    public void ApplyHealWave()
    {
        using (StatSource.Push(StatSource.Skill(1))) Heal(ClericRules.HealWave(EffectiveMaxHealth));
        Sfx.Play(SoundId.ClericHealWave);
        LightFlashPool.Flash(transform.position, LightFlashPool.HotWhite, 2f, 0.6f, 0.4f); // polimento: clarão suave na cura

        var statusEffects = GetComponent<StatusEffectController>();
        if (statusEffects != null) statusEffects.FlashStatus(StatusEffectType.Heal, healFlashDuration);
    }

    // Animation Event, no fim do clipe de reza do CORPO do Cleric (shift_ne/nw/se/sw) — não
    // tem relação com o clipe do ClericShiftEffect, que roda numa timeline própria e pode
    // terminar antes ou depois disso. GDD: "Não cancelável" — CancelSecondaryAbility()
    // default (no-op, herdado sem override) já cobre isso.
    public void AnimationHealEndEvent()
    {
        isAttacking = false;
        isUsingSecondaryAbility = false; // arma o cooldown no próximo Update() da base
    }

    // ---------- Auto Play (2026-12-11) ----------
    protected override float AutoPlayPrimaryRange => AutoPlayRules.CapRange(AttackRadius); // 13 × área (era cortado em 10)
    protected override bool AutoPlayWantsShift() => isPenance
        ? AutoPlayRules.JudgmentWantsShift(MarkedOnScreen(), HealthFraction)
        : AutoPlayRules.ClericWantsHeal(HealthFraction);

    private int MarkedOnScreen()
    {
        EnemyMarkDisplay.CollectMarked(EnemyMark.Penance, markedTargets);
        int n = 0;
        foreach (var enemy in markedTargets) if (enemy != null && !enemy.IsDead && enemy.IsOnScreen) n++;
        markedTargets.Clear();
        return n;
    }

    // ---------- Clone (carta): o clone atira os projéteis e faz a Oração em volta DELE; a Reza não é ofensiva ----------
    private readonly List<EnemyController> cloneTargets = new List<EnemyController>();

    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        Vector2 origin = clone.transform.position;
        if (!isPenance)
        {
            // Benediction: orbes soltos saem do clone, acertam e voltam para ele (o clone espera a volta).
            FindNearestEnemiesInRadius(origin, OrbCount, cloneTargets, OrbTargetRadius);
            clone.BeginWaitForReturn();
            if (cloneTargets.Count > 0) Sfx.Play(SoundId.ClericBoltCast);
            if (ClericOrbs.LaunchLoose(orbPrefab, clone.transform, cloneTargets, EffectsBaseDamage, PrimarySpeedMultiplier,
                    () => { if (clone != null) clone.EndWaitForReturn("AttackEndTrigger"); }) == 0)
                clone.EndWaitForReturn("AttackEndTrigger");
            cloneTargets.Clear();
            return;
        }
        FindNearestEnemiesInRadius(origin, ProjectileCount, cloneTargets);
        if (cloneTargets.Count > 0) Sfx.Play(SoundId.ClericBoltCast);
        LaunchProjectiles(origin, cloneTargets);
        cloneTargets.Clear();
    }

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target) => CastPrayerAt(clone.transform.position);

    public bool CloneShift(CloneSource s, PetController clone) => false;

    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(AttackRadius);

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected(); // gizmo do Pickup Radius (HeroController), se ligado no Inspector

        if (showAttackRadiusGizmo)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(AttackRadiusCenter, attackRadius);
        }

        if (showPrayerGizmo)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(PrayerCenter, prayerRadius);
        }
    }
}
