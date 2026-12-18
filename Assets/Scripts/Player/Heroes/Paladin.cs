using System.Collections.Generic;
using UnityEngine;

public class Paladin : HeroController, ICloneHero
{
    // ===================== Primário — martelo arremessado (GDD Seção 17.7) =====================
    [Header("Ataque primário — martelo (projétil reto, mira livre)")]
    [SerializeField] private GameObject hammerProjectilePrefab; // precisa ter PaladinHammer
    [SerializeField] private LayerMask enemyLayerMask; // repassado pro PaladinHammer — mesmo padrão do Rogue/RogueBomb
    // Controlador decide TUDO sobre o martelo e repassa pro prefab a cada Launch() — o
    // PaladinHammer não guarda nenhum valor de balanceamento próprio, só wiring (Animator/
    // Collider) e a duração do clipe de impacto (isso sim é dele, é timing de animação, não
    // upgrade). Assim, quando upgrades existirem, só se edita aqui — nunca o prefab do martelo.
    [SerializeField] private float hammerSpeed = 12f; // 🔢 ajustável
    [SerializeField] private float hammerMaxRange = 10f; // 🔢 ajustável
    [SerializeField] private float hammerExplosionRadius = 2f; // 🔢 ajustável
    // Quantidade de martelos = HammerCount (cartas + loja), cada um com dano cheio (sem dividir a reserva, mesmo
    // critério dos 8 projéteis da Ultimate do Barbarian). A partir de 2, os extras abrem em leque: pares completos
    // simétricos (±15°, ±30°...), e a contagem par resolve o último pra cima ou pra baixo conforme o quadrante da mira
    // (Y da mira >= 0 → pra cima, como NE; < 0 → pra baixo, como SE). Ver GetHammerAngles().
    private readonly List<float> hammerAngles = new();

    // Mesma rede de segurança do Barbarian — Animation Event de fim de ação nunca disparar
    // não pode travar o herói pra sempre em isAttacking.
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;
    private bool hammerThrowFired;

    // ===================== Ultimate — espadas orbitando (Orbiting Hitbox) =====================
    [Header("Ultimate — espadas orbitando")]
    [SerializeField] private PaladinOrbitingBlades orbitingBlades; // filho dedicado, já no prefab, começa "Empty"
    [SerializeField] private float ultimateDamageMultiplier = 2f; // 🔢 GDD: "2x o dano do Paladin"
    [SerializeField] private float ultimateDuration = 5f; // 🔢 "por alguns segundos"
    // Mesmo motivo do martelo — bladeCount/orbitSpeed são valores de upgrade, controlados
    // aqui e repassados pro PaladinOrbitingBlades em cada Activate(). O componente nas
    // espadas só guarda wiring (os 8 slots), nada de balanceamento.
    [SerializeField] private float orbitSpeedDegreesPerSecond = 360f; // 🔢 ajustável

    // ===================== Judgment — Martelo do Céu (rework 2026-12-14) =====================
    // Ultimate pelo clone (ao lado do herói): martelo gigante cai no chefe da tela (ou no maior grupo), puxa a tela e
    // atordoa no impacto. O Aegis continua com as espadas, sem clone.
    [SerializeField] private GameObject skyHammerPrefab;   // SkyHammer.prefab (PaladinArtBuilder)
    [SerializeField] private Sprite skyHammerUltIcon;      // Heros_Skills/Paladin/Ult_Hammer.png
    private const float SkyHammerSearchDistance = 30f;     // 🔢 "a tela inteira" para achar o maior grupo
    private int shownIconSpec = -1;

    // ===================== Judgment — Escudo do Vingador (Shift, 2026-12-18) =====================
    // Sai na mesma animação do ataque (que anda junto); o escudo quica e volta, e só então a recarga arma.
    [SerializeField] private GameObject avengerShieldPrefab; // AvengerShield.prefab
    [SerializeField] private Sprite avengerShiftIcon;        // AvengerShield_0
    private const float AvengerThrowFallback = 0.6f;         // 🔢 sem o evento da animação, o escudo sai mesmo assim
    private bool avengerPending;
    private float avengerPendingTimer;
    private static readonly List<Vector2> avengerPositions = new();

    // ===================== Secundária (Shift) — shield bash =====================
    [Header("Habilidade Secundária (Shift) — shield bash (4 triggers cardeais simultâneos)")]
    [SerializeField] private Collider2D shieldBashHitboxN;
    [SerializeField] private Collider2D shieldBashHitboxS;
    [SerializeField] private Collider2D shieldBashHitboxE;
    [SerializeField] private Collider2D shieldBashHitboxW;
    [SerializeField] private float shieldBashDamageMultiplier = 1f; // 🔢 ajustável
    [SerializeField] private float shieldBashKnockbackForce = 4f; // 🔢 ajustável
    [SerializeField] private float shieldBashStunDuration = 2f; // 🔢 ajustável — D9.1: Stun em quem leva o shield bash
    [SerializeField] private float maxShieldBashDuration = 2f; // 🔢 rede de segurança
    private float shieldBashElapsed;
    private bool shieldBashHitFired;

    // ===================== Divine Aegis — bolha por cargas =====================
    // Rework 2026-12-14 (usuário): sem bolha por tempo. O Shift dá +1 carga e a Ultimate +2; cada carga soma 1/4 da vida
    // ATUAL (PaladinRules.AddCharges) na mesma bolha, até a vida máxima. O Judgment não tem bolha.
    [Header("Divine Aegis — bolha por cargas")]
    [SerializeField] private Animator shieldFrontAnimator; // DomeStart/DomeCycle/DomeEnd/None — na frente (ShieldDome)
    [SerializeField] private Animator shieldBackAnimator;   // DomeStart/DomeCycle/DomeEnd/None — atrás (ShieldBase), mesmos nomes de estado, Controller próprio
    // Cor do FloatingCombatText quando o hit é absorvido pelo shield — azul bebê, pra
    // diferenciar visualmente de "machucou de verdade" (cor normal do dano).
    [SerializeField] private Color shieldBlockedTextColor = new Color(0.537f, 0.812f, 0.941f);
    private float shieldCurrentHealth;
    private bool shieldActive;

    private readonly List<EnemyController> hitTargets = new();
    // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
    // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
    private static readonly Collider2D[] OverlapBuffer = new Collider2D[128];


    protected override void Awake()
    {
        base.Awake();
        ResetBubble();
    }

    private bool isAegis = true;
    public bool IsAegis => isAegis;

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec == null) return;
        isAegis = PaladinRules.AegisFor(spec.id) ?? isAegis;
        ResetBubble();
        PaladinSkyHammer.ClearAll();
        PaladinAvengerShield.ClearAll();
        avengerPending = false;
    }

    // O Paladin nasce sem bolha; só o Shift e a Ultimate dão cargas. Trocar de spec volta a esse estado (domain reload
    // OFF: nada do run anterior fica preso).
    private void ResetBubble()
    {
        shieldActive = false;
        shieldCurrentHealth = 0f;
        if (shieldFrontAnimator != null) shieldFrontAnimator.Play("None");
        if (shieldBackAnimator != null) shieldBackAnimator.Play("None");
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameEvents.OnHeroSpawned += ResetHudIcons;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameEvents.OnHeroSpawned -= ResetHudIcons;
        PaladinSkyHammer.ClearAll();
    }

    // O HUD volta aos ícones padrão a cada herói novo; o Paladin reaplica o do Judgment no próximo Update.
    private void ResetHudIcons(Transform hero) => shownIconSpec = -1;

    private void UpdateHudIcons()
    {
        int want = isAegis || AppliedSpecialization == null ? 0 : 1;
        if (want == shownIconSpec) return;
        shownIconSpec = want;
        GameEvents.ActionIconOverrideChanged(2, want == 1 ? skyHammerUltIcon : null);
        GameEvents.ActionIconOverrideChanged(1, want == 1 ? avengerShiftIcon : null);
    }

    // Judgment: Ultimate pelo clone, que nasce ao lado do herói (não no meio dos monstros).
    protected override bool UltimateByClone => !isAegis;
    protected override bool UltimateCloneIsArea => false;

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;
        base.Update();
        UpdateHudIcons();

        if (isAttacking)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Paladin] Animation Event de fim do martelo nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
            }
        }

        if (avengerPending)
        {
            avengerPendingTimer += Time.deltaTime;
            if (avengerPendingTimer >= AvengerThrowFallback) ThrowAvenger();
        }

        if (isUsingSecondaryAbility && isAegis) // Judgment: o Shift dura o voo do escudo (rede própria no escudo)
        {
            shieldBashElapsed += Time.deltaTime;
            if (shieldBashElapsed >= maxShieldBashDuration)
            {
                Debug.LogWarning("[Paladin] Animation Event de fim do shield bash nunca chegou — forçando fim (verifique o Animator Controller).");
                isUsingSecondaryAbility = false;
                isAttacking = false;
            }
        }
    }

    // ===================== Primário =====================

    protected override void PrimaryAttack()
    {
        ReleasePendingBlades();
        isAttacking = true;
        actionElapsed = 0f;
        hammerThrowFired = false;
        AnimatorTrigger("AttackTrigger");
    }

    // Animation Event, no frame exato em que o martelo é solto da mão.
    public void AnimationHammerThrowEvent()
    {
        if (hammerThrowFired) return;
        hammerThrowFired = true;
        if (avengerPending) { ThrowAvenger(); return; }

        HeroDamage.BeginPrimaryAttack();
        Sfx.Play(SoundId.PaladinHammerThrow); // som provisório
        LaunchHammers(transform.position, RawAimDirection, HammerCount);
    }

    // Ativação (2026-12-11): quantidade = 1 + cartas "+1 Martelo" + loja "Martelos"; velocidade/área pelas cartas;
    // Judgment empurra em todo acerto e atordoa pouco (até 2x por monstro, ver PaladinHammer.Hit).
    private int HammerCount => PaladinRules.HammerCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.PaladinHammerLevel);
    private float HammerSpeed => hammerSpeed * Cards.GetOwn(CardAbility.Primary, CardStat.ProjectileSpeed);
    private float HammerRadius => hammerExplosionRadius * Cards.Get(CardAbility.Primary, CardStat.Area);
    private float HammerRangeNow => PaladinRules.HammerRange(isAegis, hammerMaxRange); // Égide: alcance curto
    private float HammerKnockback => PaladinRules.PrimaryKnockback(Cards.GetOwn(CardAbility.Primary, CardStat.Knockback));

    private void LaunchHammers(Vector2 origin, Vector2 aim, int count)
    {
        if (hammerProjectilePrefab == null) return;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.down;
        GetHammerAngles(count, aim, hammerAngles);
        foreach (float angle in hammerAngles) LaunchHammer(origin, RotateDegrees(aim, angle));
    }

    private void LaunchHammer(Vector2 origin, Vector2 dir)
    {
        var obj = Instantiate(hammerProjectilePrefab, origin, Quaternion.identity, HeroController.HerosContainer);
        // Dano cheio por martelo, sem dividir reserva — mesmo critério dos 8 projéteis da
        // Ultimate do Barbarian (mais martelos = mais dano total, não o mesmo dano mais fraco).
        if (obj.TryGetComponent<PaladinHammer>(out var hammer))
            hammer.Launch(dir, EffectsBaseDamage, enemyLayerMask, HammerSpeed, HammerRangeNow, HammerRadius, !isAegis, HammerKnockback);
    }

    // Leque de ângulos a partir da direção da mira. 1 = só 0° (reto). A partir de 2, abre em
    // pares simétricos (±15°, ±30°...); contagem par (2, 4) sobra 1 martelo "solteiro" nesse
    // par, resolvido pra cima ou pra baixo conforme o quadrante da mira atual (y>=0 → cima,
    // como NE; y<0 → baixo, como SE) — pedido explícito do usuário.
    private static void GetHammerAngles(int count, Vector2 aim, List<float> results)
    {
        results.Clear();
        results.Add(0f);

        int fullPairs = (count - 1) / 2;
        for (int tier = 1; tier <= fullPairs; tier++)
        {
            float tierAngle = tier * 15f;
            results.Add(tierAngle);
            results.Add(-tierAngle);
        }

        if (count % 2 == 0)
        {
            float extraAngle = (fullPairs + 1) * 15f;
            results.Add(aim.y >= 0f ? extraAngle : -extraAngle);
        }
    }

    private static Vector2 RotateDegrees(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    // Animation Event, no fim do clipe de ataque — só aqui o cooldown real começa a contar
    // (Seção 53 do GDD; o martelo pode continuar voando depois disso, sem efeito aqui).
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false;
    }

    // ===================== Ultimate =====================

    protected override void UseUltimate()
    {
        // Pose do corpo (ex.: erguer o martelo invocando as espadas) — só a flourish inicial,
        // bem mais curta que ultimateDuration. Não seta isAttacking de propósito (Seção 0,
        // item 5: Ultimate não bloqueia nada) — o Paladin continua livre pra andar/atacar
        // enquanto as espadas (PaladinOrbitingBlades, independente deste trigger) orbitam.
        // As espadas só surgem no Animation Event (ver AnimationUltimateBladesStartEvent),
        // não no clique do botão.
        ultimateBladesPending = true;
        AddShieldCharges(PaladinRules.UltimateCharges);
        AnimatorTrigger("UltimateTrigger");
    }

    // Ativação (2026-12-11): o ataque (Any State) pode cortar a pose antes do Animation Event das espadas — aí elas
    // saem na hora, em vez de se perderem. Chamado antes de qualquer ação que troca a animação.
    private bool ultimateBladesPending;
    private void ReleasePendingBlades()
    {
        if (ultimateBladesPending) AnimationUltimateBladesStartEvent();
    }

    // A Ultimate não entra no meio do martelo nem do golpe de escudo (cortaria a animação e o fim dela nunca
    // chegaria). Continua sem clone (exceção da "Ultimate por clone").
    protected override bool CanUseUltimate() => !isAttacking;

    // Animation Event, no meio do clipe de pose da Ultimate — é aqui que as espadas começam a surgir.
    public void AnimationUltimateBladesStartEvent()
    {
        if (!ultimateBladesPending) return; // já saíram (pose cortada por outra ação, ver ReleasePendingBlades)
        ultimateBladesPending = false;
        Sfx.Play(SoundId.PaladinBlades); // som provisório
        if (orbitingBlades != null)
            orbitingBlades.Activate(ultimateDuration * Cards.GetOwn(CardAbility.Ultimate, CardStat.UltimateDuration),
                stats.damage * ultimateDamageMultiplier * UltimateDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Damage),
                PaladinRules.BladeCount(Cards.Level(CardAbility.Ultimate, CardStat.ProjectileCount)), // 2 → 4 → 8, nunca ímpar
                orbitSpeedDegreesPerSecond * Cards.GetOwn(CardAbility.Ultimate, CardStat.OrbitSpeed)); // espadas são só do Aegis
    }

    // Animation Event, no fim do clipe de pose da Ultimate.
    public void AnimationUltimateEndEvent() { }


    // ===================== Secundária (Shift) — shield bash =====================

    protected override void UseSecondaryAbility()
    {
        ReleasePendingBlades();
        if (!isAegis) { StartAvengerThrow(); return; }
        AddShieldCharges(PaladinRules.ShiftCharges);
        // Como Mage/Rogue/Cleric: bloqueia o primário (e a Ultimate) durante o golpe — sem isso o ataque automático
        // entrava pelo Any State, cortava o golpe e o fim dele nunca chegava (rede de segurança).
        isAttacking = true;
        actionElapsed = 0f;
        shieldBashElapsed = 0f;
        shieldBashHitFired = false;
        AnimatorTrigger("SecondaryAbilityTrigger");
    }

    // Imune a dano durante a animação inteira (GDD) — reaproveita a flag que o próprio
    // HeroController já liga/desliga ao redor da Habilidade Secundária.
    protected override bool IsDamageImmune => isUsingSecondaryAbility && isAegis; // o Escudo do Vingador não deixa imune

    // Julgamento: a mesma animação do ataque (com o "andando" do walk_attack, não para o herói). O escudo sai no
    // AnimationHammerThrowEvent (ou na rede de AvengerThrowFallback) e o primário fica livre assim que a animação acaba.
    private void StartAvengerThrow()
    {
        isAttacking = true;
        actionElapsed = 0f;
        hammerThrowFired = false;
        avengerPending = true;
        avengerPendingTimer = 0f;
        AnimatorTrigger("AttackTrigger");
    }

    private void ThrowAvenger()
    {
        avengerPending = false;
        Vector2 hero = transform.position;
        int count = Physics2D.OverlapCircle(hero, PaladinRules.AvengerRange, ContactFilter2D.noFilter, OverlapBuffer);
        EnemyController.CollectDistinct(OverlapBuffer, count, hitTargets);
        for (int i = hitTargets.Count - 1; i >= 0; i--) if (hitTargets[i].IsDead) hitTargets.RemoveAt(i);
        avengerPositions.Clear();
        foreach (var e in hitTargets) avengerPositions.Add(e.transform.position);
        Vector2 aim = RawAimDirection;
        int first = PaladinRules.AvengerFirstTarget(avengerPositions, hero, aim, PaladinRules.AvengerRange);
        Vector2 fallback = hero + (aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down) * PaladinRules.AvengerRange * 0.6f;

        if (avengerShieldPrefab == null) { isUsingSecondaryAbility = false; return; }
        Sfx.Play(SoundId.PaladinHammerThrow); // som provisório
        var obj = Instantiate(avengerShieldPrefab, hero, Quaternion.identity, HeroController.HerosContainer);
        var shield = obj.GetComponent<PaladinAvengerShield>();
        float damage = stats.damage * shieldBashDamageMultiplier * ShiftDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Shift, CardStat.Damage);
        int hits = PaladinRules.AvengerHits(Cards.Sum(CardAbility.Shift, CardStat.ProjectileCount));
        float stun = PaladinRules.AvengerStun + Cards.Sum(CardAbility.Shift, CardStat.StunDuration);
        if (shield == null) { Destroy(obj); isUsingSecondaryAbility = false; return; }
        shield.Launch(transform, first >= 0 ? hitTargets[first] : null, fallback, hits, damage, stun, PaladinRules.AvengerSpeed,
            enemyLayerMask, () => isUsingSecondaryAbility = false);
    }

    // Animation Event único — os 4 triggers disparam juntos (GDD: "simultaneamente"), não
    // escolhido pela mira como o golpe do Barbarian.
    public void AnimationShieldBashHitEvent()
    {
        if (shieldBashHitFired) return;
        shieldBashHitFired = true;
        Sfx.Play(SoundId.PaladinShieldBash); // som provisório
        HeroActionFx.Cloud(transform.position); // poeira do golpe (polimento)

        float damage = stats.damage * shieldBashDamageMultiplier * ShiftDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Shift, CardStat.Damage);
        ApplyShieldBashHit(shieldBashHitboxN, damage);
        ApplyShieldBashHit(shieldBashHitboxS, damage);
        ApplyShieldBashHit(shieldBashHitboxE, damage);
        ApplyShieldBashHit(shieldBashHitboxW, damage);

        // Égide (2026-12-18, usuário): no dano do golpe, também sai um primário (os martelos, com as cartas).
        HeroDamage.BeginPrimaryAttack();
        Sfx.Play(SoundId.PaladinHammerThrow); // som provisório
        LaunchHammers(transform.position, RawAimDirection, HammerCount);
    }

    private void ApplyShieldBashHit(Collider2D hitbox, float damage)
    {
        if (hitbox == null) return;

        int count = hitbox.Overlap(ContactFilter2D.noFilter, OverlapBuffer);
        // Dedup por trigger isolado — Seção 0, item 6.
        EnemyController.CollectDistinct(OverlapBuffer, count, hitTargets);
        foreach (var enemy in hitTargets)
        {
            HeroDamage.Direct(enemy, damage, CardAbility.Shift); // ativação: cartas, crítico, resumo
            Vector2 direction = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
            enemy.ApplyKnockback(direction, shieldBashKnockbackForce * Cards.GetOwn(CardAbility.Shift, CardStat.Knockback));
            // D9.1: quem leva o shield bash fica stunado — mesma paralisia da Oração do Cleric
            // (EnemyController consulta StatusEffectController.IsIncapacitated).
            var statusEffects = enemy.GetComponent<StatusEffectController>();
            if (statusEffects != null) statusEffects.ApplyStatusEffect(StatusEffectType.Stun, shieldBashStunDuration + Cards.Sum(CardAbility.Shift, CardStat.StunDuration), 0f);
        }
    }

    // Animation Event, no fim do clipe de shield bash.
    public void AnimationShieldBashEndEvent()
    {
        isUsingSecondaryAbility = false;
        isAttacking = false;
    }

    // ===================== Passiva — shield periódico =====================

    public override void TakeDamage(float amount, bool isDirectPlayerHit = true)
    {
        // Absorção total enquanto o shield tiver QUALQUER vida restante — mesmo um hit que
        // sozinho exceda a vida restante do shield não vaza pro Paladin (GDD: "o shield
        // absorve o hit inteiro que o estoura, e só então quebra"). Só o PRÓXIMO hit, já sem
        // shield, volta a afetar a vida real do Paladin.
        // Balanceamento ×10 (spec 7): golpe do Divine God ignora o shield.
        if (!DivineStrike.Active && shieldActive && shieldCurrentHealth > 0f)
        {
            shieldCurrentHealth -= amount;
            // Mesmo bloqueado, o jogador precisa ver que o hit aconteceu — só numa cor
            // diferente (azul bebê), sem afetar a vida real nem passar pelo HealthSystem.
            GameEvents.DamageBlocked(GetFloatingTextSpawnPosition(), amount, shieldBlockedTextColor);
            if (shieldCurrentHealth <= 0f) BreakShield();
            return;
        }

        base.TakeDamage(amount, isDirectPlayerHit); // DoT continua indireto (atravessa a piscada, spec 8.1)
    }

    // Shift (+1) e Ultimate (+2) no Divine Aegis. Escudo saindo do zero toca DomeStart; já ativo, só engrossa.
    internal void AddShieldCharges(int charges)
    {
        if (!isAegis || charges <= 0) return;
        bool wasEmpty = !shieldActive;
        shieldCurrentHealth = PaladinRules.AddCharges(shieldCurrentHealth, charges, stats.health, EffectiveMaxHealth,
            Cards.Level(CardAbility.Shift, CardStat.BubbleSize));
        shieldActive = true;
        if (!wasEmpty) return;
        Sfx.Play(SoundId.PaladinBubbleUp); // som provisório
        if (shieldFrontAnimator != null) shieldFrontAnimator.Play("DomeStart");
        if (shieldBackAnimator != null) shieldBackAnimator.Play("DomeStart");
    }

    public float ShieldHealth => shieldActive ? shieldCurrentHealth : 0f;

    private void BreakShield()
    {
        HideBubble();
        Sfx.Play(SoundId.PaladinBubbleBreak); // som provisório
        // Shield Battery (atributo, tag Shield): bolha quebrou → +20% da energia máxima da Ultimate.
        if (Cards.Sum(CardAbility.None, CardStat.ShieldBattery) > 0f)
            using (StatSource.Push(CardSources.For(CardStat.ShieldBattery))) AddUltimateEnergyPercent(PaladinRules.BatteryEnergyPercent);
    }

    private void HideBubble()
    {
        shieldActive = false;
        shieldCurrentHealth = 0f;
        if (shieldFrontAnimator != null) shieldFrontAnimator.Play("DomeEnd");
        if (shieldBackAnimator != null) shieldBackAnimator.Play("DomeEnd");
    }

    // ===================== Auto Play + clone (ativação 2026-12-11) =====================
    protected override float AutoPlayPrimaryRange => AutoPlayRules.CapRange(HammerRangeNow + HammerRadius); // explosão no fim do voo
    // Judgment (2026-12-15, usuário): o martelo pega a tela toda, então vale chefe OU mais de 10 monstros na tela. A regra
    // geral (6 colados no herói) quase nunca batia, porque o próprio Paladin segura a horda longe.
    protected override bool AutoPlayWantsUltimate() =>
        isAegis ? base.AutoPlayWantsUltimate() : AutoPlayRules.WantsScreenUltimate(AutoScanCount, autoScan.BossOnScreen);
    // Golpe automático (2026-12-11): conta quem o golpe ACERTARIA (as 4 áreas do escudo, alcance real ~4,5) em vez do
    // raio de 2 do "cercado" — assim ele espera o grupo entrar no alcance. Recontado só 10x/s (ScanInterval).
    protected override bool AutoPlayWantsShift()
    {
        bashReachTimer -= Time.deltaTime;
        if (bashReachTimer <= 0f) { bashReachTimer = AutoPlayRules.ScanInterval; bashReachCount = isAegis ? CountInBashReach() : CountInAvengerRange(); }
        return isAegis ? AutoPlayRules.PaladinWantsBash(bashReachCount) : AutoPlayRules.PaladinWantsAvenger(bashReachCount);
    }

    private int CountInAvengerRange()
    {
        int count = Physics2D.OverlapCircle(transform.position, PaladinRules.AvengerRange, ContactFilter2D.noFilter, OverlapBuffer);
        EnemyController.CollectDistinct(OverlapBuffer, count, hitTargets);
        int alive = 0;
        foreach (var e in hitTargets) if (!e.IsDead) alive++;
        return alive;
    }

    private float bashReachTimer;
    private int bashReachCount;
    private readonly HashSet<EnemyController> bashReach = new();

    private int CountInBashReach()
    {
        bashReach.Clear();
        AddBashReach(shieldBashHitboxN);
        AddBashReach(shieldBashHitboxS);
        AddBashReach(shieldBashHitboxE);
        AddBashReach(shieldBashHitboxW);
        return bashReach.Count;
    }

    private void AddBashReach(Collider2D hitbox)
    {
        if (hitbox == null) return;
        int count = hitbox.Overlap(ContactFilter2D.noFilter, OverlapBuffer);
        EnemyController.CollectDistinct(OverlapBuffer, count, hitTargets);
        foreach (var e in hitTargets) if (!e.IsDead) bashReach.Add(e);
    }

    // Clone (carta): joga os martelos da posição dele mirando o alvo; na "ult", 8 martelos em círculo (as espadas são
    // filhas do herói e não dá para copiá-las). A fonte do clone (CloneSource.Current) vai junto em cada martelo.
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        HeroDamage.BeginPrimaryAttack();
        Vector2 origin = clone.transform.position;
        Vector2 aim = target != null ? (Vector2)target.transform.position - origin : Vector2.down;
        LaunchHammers(origin, aim, HammerCount);
    }

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (!isAegis && clone.IsUltimateClone) { DropSkyHammer(clone, s != null ? s.AimPoint : null); return; }
        Vector2 origin = clone.transform.position;
        for (int i = 0; i < CloneUltimateHammers; i++) LaunchHammer(origin, RotateDegrees(Vector2.up, i * 360f / CloneUltimateHammers));
    }
    private const int CloneUltimateHammers = 8; // 🔢

    private readonly List<Vector2> skyBosses = new();
    private readonly List<Vector2> skyCrowd = new();

    // Alvo: onde o jogador clicou (Ultimate manual) > chefe vivo na tela mais perto do herói > ponto com mais monstros na
    // tela > frente do clone.
    private void DropSkyHammer(PetController clone, Vector2? playerPoint)
    {
        Vector2 hero = transform.position;
        skyBosses.Clear();
        skyCrowd.Clear();
        foreach (var e in PetController.EnemiesOnScreen())
        {
            if (e == null || e.IsDead) continue;
            if (e.IsBoss) skyBosses.Add(e.transform.position);
            skyCrowd.Add(e.transform.position);
        }
        float radius = PaladinRules.SkyHammerRadius * Cards.Get(CardAbility.Ultimate, CardStat.Area);
        int boss = PaladinRules.PickBoss(skyBosses, hero);
        int crowd = AutoPlayRules.BestClusterIndex(skyCrowd, hero, SkyHammerSearchDistance, radius);
        Vector2 at = PaladinRules.SkyHammerTarget(playerPoint,
            boss >= 0 ? skyBosses[boss] : (Vector2?)null,
            crowd >= 0 ? skyCrowd[crowd] : (Vector2?)null,
            (Vector2)clone.transform.position + RawAimDirection.normalized * 3f);
        float damage = stats.damage * PaladinRules.SkyHammerDamageMultiplier * UltimateDamageMultiplier * CentralDamageMultiplier
            * Cards.Get(CardAbility.Ultimate, CardStat.Damage);
        PaladinSkyHammer.Drop(skyHammerPrefab, at, damage, radius, PaladinRules.SkyHammerStun, enemyLayerMask);
        skyBosses.Clear();
        skyCrowd.Clear();
    }

    public bool CloneShift(CloneSource s, PetController clone) => false; // golpe de escudo é do corpo do Paladin

    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(HammerRangeNow + HammerRadius);

    // Morte encerra a run: a bolha só some (antes reativava — regra da época em que a morte repetia o dia).
    protected override void OnHeroDeath()
    {
        if (shieldActive) HideBubble();
        PaladinSkyHammer.ClearAll();
        PaladinAvengerShield.ClearAll();
        avengerPending = false;
    }
}
