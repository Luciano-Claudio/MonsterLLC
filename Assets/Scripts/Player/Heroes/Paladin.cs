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

    // ===================== Divine Aegis — bolha periódica com vida própria =====================
    // Ativação (2026-12-11): a antiga passiva de todo Paladin virou a especialização Divine Aegis. Bolha = 1/4 da vida
    // ATUAL quando surge (PaladinRules.BubbleHealth), a cada 30 s. O Judgment não tem bolha.
    [Header("Divine Aegis — bolha periódica")]
    [SerializeField] private Animator shieldFrontAnimator; // DomeStart/DomeCycle/DomeEnd/None — na frente (ShieldDome)
    [SerializeField] private Animator shieldBackAnimator;   // DomeStart/DomeCycle/DomeEnd/None — atrás (ShieldBase), mesmos nomes de estado, Controller próprio
    private static float shieldRecoverInterval => PaladinRules.BubbleInterval;
    // Cor do FloatingCombatText quando o hit é absorvido pelo shield — azul bebê, pra
    // diferenciar visualmente de "machucou de verdade" (cor normal do dano).
    [SerializeField] private Color shieldBlockedTextColor = new Color(0.537f, 0.812f, 0.941f);
    private float shieldCurrentHealth;
    private float shieldCooldownRemaining;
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
    }

    // O Paladin NÃO nasce com a bolha — espera o 1º intervalo completo (30 s), igual a qualquer recarga depois que
    // ela quebra. Trocar de spec volta a esse estado (domain reload OFF: nada do run anterior fica preso).
    private void ResetBubble()
    {
        shieldActive = false;
        shieldCurrentHealth = 0f;
        shieldCooldownRemaining = shieldRecoverInterval;
        if (shieldFrontAnimator != null) shieldFrontAnimator.Play("None");
        if (shieldBackAnimator != null) shieldBackAnimator.Play("None");
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;
        base.Update();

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

        if (isUsingSecondaryAbility)
        {
            shieldBashElapsed += Time.deltaTime;
            if (shieldBashElapsed >= maxShieldBashDuration)
            {
                Debug.LogWarning("[Paladin] Animation Event de fim do shield bash nunca chegou — forçando fim (verifique o Animator Controller).");
                isUsingSecondaryAbility = false;
                isAttacking = false;
            }
        }

        if (isAegis && !shieldActive && shieldCooldownRemaining > 0f)
        {
            shieldCooldownRemaining -= Time.deltaTime;
            if (shieldCooldownRemaining <= 0f) ActivateShield();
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

        HeroDamage.BeginPrimaryAttack();
        Sfx.Play(SoundId.PaladinHammerThrow); // som provisório
        LaunchHammers(transform.position, RawAimDirection, HammerCount);
    }

    // Ativação (2026-12-11): quantidade = 1 + cartas "+1 Martelo" + loja "Martelos"; velocidade/área pelas cartas;
    // Judgment atordoa em todo acerto.
    private int HammerCount => PaladinRules.HammerCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.PaladinHammerLevel);
    private float HammerSpeed => hammerSpeed * Cards.GetOwn(CardAbility.Primary, CardStat.ProjectileSpeed);
    private float HammerRadius => hammerExplosionRadius * Cards.Get(CardAbility.Primary, CardStat.Area);
    private float AttackStun => isAegis ? 0f : PaladinRules.JudgmentStun(Cards.Sum(CardAbility.Primary, CardStat.StunDuration));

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
            hammer.Launch(dir, EffectsBaseDamage, enemyLayerMask, HammerSpeed, hammerMaxRange, HammerRadius, AttackStun);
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
                orbitSpeedDegreesPerSecond * Cards.GetOwn(CardAbility.Ultimate, CardStat.OrbitSpeed), AttackStun);
    }

    // Animation Event, no fim do clipe de pose da Ultimate.
    public void AnimationUltimateEndEvent() { }


    // ===================== Secundária (Shift) — shield bash =====================

    protected override void UseSecondaryAbility()
    {
        ReleasePendingBlades();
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
    protected override bool IsDamageImmune => isUsingSecondaryAbility;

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

    private void ActivateShield()
    {
        shieldActive = true;
        Sfx.Play(SoundId.PaladinBubbleUp); // som provisório
        shieldCurrentHealth = PaladinRules.BubbleHealth(stats.health, EffectiveMaxHealth, Cards.Level(CardAbility.Shift, CardStat.BubbleSize));
        if (shieldFrontAnimator != null) shieldFrontAnimator.Play("DomeStart");
        if (shieldBackAnimator != null) shieldBackAnimator.Play("DomeStart");
    }

    private void BreakShield()
    {
        HideBubble();
        Sfx.Play(SoundId.PaladinBubbleBreak); // som provisório
        shieldCooldownRemaining = shieldRecoverInterval;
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
    protected override float AutoPlayPrimaryRange => AutoPlayRules.CapRange(hammerMaxRange + HammerRadius); // explosão no fim do voo
    // Golpe automático (2026-12-11): conta quem o golpe ACERTARIA (as 4 áreas do escudo, alcance real ~4,5) em vez do
    // raio de 2 do "cercado" — assim ele espera o grupo entrar no alcance. Recontado só 10x/s (ScanInterval).
    protected override bool AutoPlayWantsShift()
    {
        bashReachTimer -= Time.deltaTime;
        if (bashReachTimer <= 0f) { bashReachTimer = AutoPlayRules.ScanInterval; bashReachCount = CountInBashReach(); }
        return AutoPlayRules.PaladinWantsBash(bashReachCount);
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
        Vector2 origin = clone.transform.position;
        for (int i = 0; i < CloneUltimateHammers; i++) LaunchHammer(origin, RotateDegrees(Vector2.up, i * 360f / CloneUltimateHammers));
    }
    private const int CloneUltimateHammers = 8; // 🔢

    public bool CloneShift(CloneSource s, PetController clone) => false; // golpe de escudo é do corpo do Paladin

    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(hammerMaxRange + HammerRadius);

    // Morte encerra a run: a bolha só some (antes reativava — regra da época em que a morte repetia o dia).
    protected override void OnHeroDeath()
    {
        if (shieldActive) HideBubble();
    }
}
