using System.Collections.Generic;
using UnityEngine;

public class Assassin : HeroController, ICloneHero
{
    // ===================== Primário — Deadly Dash (GDD Seção 17.9) =====================
    // Redesenho a pedido do usuário: NÃO é mais um dash de verdade (sem translação contínua
    // nem dano ao longo do trajeto). O Assassin fica no lugar o tempo todo — no fim do clipe
    // "Start" ele vira invisível e nasce um projétil (AssassinDashProjectile) que anda pra
    // frente, bate 1x em área (Effect) e volta pro ponto de origem (End); só então o Assassin
    // reaparece, exatamente onde sempre esteve, e toca o clipe de "volta". Deadly Dash normal
    // e Thousand Blades sombrio usam esta MESMA mecânica — só mudam prefab/dano/raio.
    [Header("Ataque primário — Deadly Dash (projétil de ida-e-volta; Assassin não se move de verdade)")]
    [SerializeField] private LayerMask enemyLayerMask;
    [SerializeField] private GameObject dashProjectilePrefab; // precisa ter AssassinDashProjectile
    [SerializeField] private float dashProjectileSpeed = 14f; // 🔢 ajustável — compartilhada com o Thousand Blades
    [SerializeField] private float dashHitRadius = 0.8f; // 🔢 ajustável — raio do trigger do projétil (Effect)
    [SerializeField] private float dashKnockbackForce = 5f; // 🔢 ajustável — compartilhado com o Thousand Blades
    // Upgrade futuro — mesmo critério do hammerCount do Paladin: a partir de 2, os projéteis
    // extras abrem em leque (±15°, ±30°...) ao redor da MESMA direção de mira, cada um fazendo
    // a viagem de ida-e-volta inteira e independente (Start/Effect/End próprios). É sempre o
    // mesmo Assassin único, invisível — vira só uma "saraivada" de golpes simultâneos em vários
    // ângulos, não vários Assassins de verdade (pedido explícito do usuário).
    [SerializeField] private int dashProjectileCount = 1; // 🔢 upgradable — 1 a 5 (ver OnValidate)
    // Separado em graus do martelo do Paladin/leque do Blood Mage (ambos fixos em 15°) —
    // pedido do usuário: o dash do Assassin é mais "delicado" (projétil fino, precisa de mais
    // distância entre os ângulos pra não ficar tudo empilhado em cima do mesmo alvo).
    // Ajustável aqui pra calibrar em teste, sem precisar mexer em nenhum outro herói.
    [SerializeField] private float dashFanAngleStep = 15f; // 🔢 ajustável
    private readonly List<float> dashAngles = new();
    private bool isThousandBladesVariant;
    private bool isDashInvisible; // true do fim do Start ao fim do ÚLTIMO projétil voltar — ver IsDamageImmune
    private Vector2 dashDirection;
    private SpriteRenderer bodySpriteRenderer;
    // Lista, não 1 referência só — com dashProjectileCount > 1, vários projéteis viajam ao
    // mesmo tempo; o Assassin só reaparece quando TODOS tiverem voltado (ver
    // OnDashProjectileReturned).
    private readonly List<AssassinDashProjectile> activeDashProjectiles = new();
    // Dedup COMPARTILHADO entre os projéteis da MESMA leva (dashProjectileCount > 1) — cada
    // projétil só dedupa dentro do próprio raio (ver AssassinDashProjectile), mas 2 raios
    // vizinhos podem se interceptar e bater no mesmo monstro 2x. TryClaimDashHit() garante que
    // só o PRIMEIRO projétil a alcançar um monstro na leva aplica dano nele.
    private readonly HashSet<EnemyController> dashVolleyHitTargets = new();

    // Guarda contra o disparo duplo do Blend Tree 2D — DashStart/DashEnd (humano) só têm 4
    // poses ORTOGONAIS (N/E/S/W), mas a mira pode ser qualquer uma das 8 direções; mirando
    // numa diagonal, a Blend Tree mistura 2 clipes vizinhos com peso > 0 cada, e os dois
    // disparam o Animation Event no mesmo frame (mesmo bug de sempre — ver Barbarian/
    // EnemyController/Gunslinger). Sem isso, saíam 2 projéteis por dash (bug relatado em
    // teste). ThousandBladesStart/End (sombrio) usam DiagonalAimX/Y com 4 amostras diagonais
    // — sem zona morta, não precisam do guard.
    private int lastDashStartFrame = -1;
    private int lastDashEndFrame = -1;

    // ===================== Thousand Blades — variante sombria do primário (durante a Ultimate) =====================
    [Header("Primário sombrio — Thousand Blades (mesmo mecanismo do Deadly Dash, ativo só na forma sombria)")]
    [SerializeField] private GameObject thousandBladesProjectilePrefab; // precisa ter AssassinDashProjectile
    [SerializeField] private float thousandBladesDamageMultiplier = 2f; // GDD: "2x o dano do Deadly_Dash normal"
    [SerializeField] private float thousandBladesHitRadius = 1f; // 🔢 ajustável — raio do trigger do projétil (Effect)

    // Rede de segurança única — cobre a sequência inteira do primário (Start + projétil + End)
    // e também o teleporte (Shift), mesmo critério compartilhado do Ranger (Attack/Ultimate).
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // Clone Ninja (2026-12-18, usuário): o primário sai de um clone preto no lugar do Assassin, que nunca para nem some
    // (antes, com ataque rápido, ficava 100% parado). Sem prefab = jeito antigo (o próprio Assassin ataca).
    [SerializeField] private GameObject ninjaClonePrefab;
    private AssassinNinjaClone currentNinja;
    private bool ninjaPending;

    // ===================== Ultimate — forma sombria =====================
    [Header("Ultimate — forma sombria (GDD Seção 17.9)")]
    [SerializeField] private RuntimeAnimatorController shadowAnimatorController; // substitui TODAS as animações durante a forma sombria
    [SerializeField] private float stealthDuration = 10f; // 🔢 GDD não dá número — placeholder ajustável
    // Ícones da forma sombria (Skills HUD) — mesmo mecanismo do urso do Druid: trocam quando a
    // forma sombria começa (o primário vira Thousand Blades) e voltam ao normal no fim/morte.
    [SerializeField] private Sprite stealthAttackIcon; // slot 0 (Primary_Attack) — Ult_Attack.png
    [SerializeField] private Sprite stealthShiftIcon;  // slot 1 (Shift) — Ult_Shitt.png
    private RuntimeAnimatorController humanController;
    private bool isStealthActive; // só true na fase "during" (depois de entrar, antes de sair)
    // Imune a dano só nas 2 transições (isTransformImmune). A forma sombria em si deixou de ser
    // imune em 2026-12-12 (usuário): só invisível, e boss/mini boss enxergam — ver IsDamageImmune.
    private bool isTransformImmune;
    private float stealthElapsed;
    private float stealthExtended; // mega da Ultimate do Executor: quanto já estendeu nesta Ultimate
    // Trava de segurança (pedido do usuário) — StealthTransformOutTrigger é AnyState no
    // controller sombrio: disparar ele com um Attack (Thousand Blades) ou Shift (teleporte)
    // em andamento arrancava o Animator do meio da ação (projétil ainda viajando, ou
    // teleporte ainda no "disappear"), deixando flags/visibilidade inconsistentes. Em vez de
    // disparar na hora, só marca a intenção aqui; Update() só chama EndStealthForm() de
    // verdade quando isAttacking voltar a false (ação atual já terminou sozinha).
    private bool stealthEndPending;

    // ===================== Secundária (Shift) — Teleporte =====================
    [Header("Habilidade Secundária (Shift) — Teleporte")]
    [SerializeField] private float teleportMaxRange = 5f; // 🔢 ajustável — teto, não "sempre pula o máximo"

    // Sombra (2026-12-12): sombra do Assassin parada no chão (isca de monstro comum / explosão do teleporte).
    [SerializeField] private GameObject shadowPrefab; // Assassin_Shadow (AssassinShadow)

    // Ativação (2026-12-12): Executor = estocada que atravessa, vítimas, execução, golpe pelas costas;
    // Sombra = círculo que deixa sombras-isca, teleporte com sombra explosiva.
    // Só ApplySpecialization muda isto (domain reload OFF: a spec de um run não vaza para o próximo).
    private bool isExecutor = true;
    public bool IsExecutor => isExecutor;

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec == null) return;
        isExecutor = AssassinRules.ExecutorFor(spec.id) ?? isExecutor;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        dashProjectileCount = Mathf.Clamp(dashProjectileCount, 1, 5);
    }
#endif

    protected override void Awake()
    {
        base.Awake();
        humanController = animator != null ? animator.runtimeAnimatorController : null;
        AssassinShadow.ClearAll(); // herói novo (início de run): nenhuma sombra da run anterior
        AssassinNinjaClone.ClearAll();
        bodySpriteRenderer = GetComponent<SpriteRenderer>();
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;
        base.Update();

        if (ninjaPending && currentNinja == null) FinishNinjaAttack(); // clone sumiu sem avisar: nunca prende o primário

        if (isAttacking)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Assassin] Animation Event de fim de ação (dash ou teleporte) nunca chegou — forçando fim (verifique o Animator Controller).");
                ForceEndAction();
            }
        }

        // Golpe pelas costas matou: a base acabou de armar a recarga do Shift neste quadro (base.Update) → zera.
        if (backstabResetPending && !isUsingSecondaryAbility)
        {
            backstabResetPending = false;
            ReduceShiftCooldown(float.MaxValue);
        }
        UpdateBonusCharge();

        if (isStealthActive)
        {
            stealthElapsed += Time.deltaTime;
            if (stealthElapsed >= stealthDuration + Cards.Sum(CardAbility.Ultimate, CardStat.UltimateDuration)) stealthEndPending = true;
        }

        // Só sai da forma sombria de verdade quando a ação atual (Attack/Thousand Blades ou
        // Shift/teleporte) já tiver terminado sozinha — nunca no meio dela.
        if (stealthEndPending && !isAttacking)
        {
            stealthEndPending = false;
            EndStealthForm();
        }
    }

    // Limpeza genérica de segurança — cobre tanto o dash/Thousand Blades (destrói o projétil
    // ativo, se houver, e reaparece o Assassin) quanto o teleporte travado (vira no-op nessa
    // parte, já que não há projétil nem invisibilidade nele).
    private void ForceEndAction()
    {
        foreach (var projectile in activeDashProjectiles)
        {
            if (projectile != null) Destroy(projectile.gameObject);
        }
        activeDashProjectiles.Clear();
        // Destroy() só acontece no fim do frame — limpa as iscas JÁ, senão os monstros seguiriam
        // perseguindo os projéteis por mais 1 frame (rede de segurança e morte do Assassin).
        HeroDecoys.Clear();
        if (bodySpriteRenderer != null) bodySpriteRenderer.enabled = true;
        isDashInvisible = false;
        isThousandBladesVariant = false;
        isTransformImmune = false;
        isAttacking = false;
        isAttackResolving = false;
        isUsingSecondaryAbility = false;
        currentNinja = null;
        ninjaPending = false;
    }

    // ===================== Primário =====================

    protected override void PrimaryAttack()
    {
        if (isAttacking) return;

        if (ninjaClonePrefab != null) { StartNinjaAttack(); return; }

        isAttacking = true;
        actionElapsed = 0f;
        isThousandBladesVariant = isStealthActive;
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário
        // Ângulo livre exato do mouse, não mais travado nas 8 direções — o projétil já
        // rotaciona o próprio sprite pra acompanhar qualquer ângulo (mesmo critério do
        // MageFireball/RangerArrow/PaladinHammer/Blood Mage). A pose do CORPO continua
        // travada nas 8 direções via Blend Tree (AimX/AimY) — só a trajetória real segue o mouse.
        dashDirection = RawAimDirection;
        AnimatorTrigger("AttackTrigger"); // Animator decide Deadly_Dash x Thousand_Blades via IsStealthActive
    }

    // Animation Event, no último frame do clipe "Start" (Deadly_Dash_Start ou
    // ITS_Thousand_Blades_Start) — o Assassin vira invisível aqui e nascem o(s) projétil(eis)
    // que fazem a viagem de ida-e-volta de verdade, 1 por ângulo do leque (dashProjectileCount).
    // A posição do Assassin NUNCA muda — só os projéteis andam.
    public void AnimationDashStartEndEvent()
    {
        if (Time.frameCount == lastDashStartFrame) return;
        lastDashStartFrame = Time.frameCount;

        isDashInvisible = true;
        if (bodySpriteRenderer != null) bodySpriteRenderer.enabled = false;
        LaunchBlades(transform.position);
    }

    // ===================== Clone Ninja (2026-12-18) =====================
    // O primário não usa isAttacking (o Assassin anda e mira livre); isAttackResolving segura o próximo ataque até o
    // clone terminar o attack_end — mesmo ritmo de antes, inclusive na forma sombria (sem cooldown).
    private void StartNinjaAttack()
    {
        isThousandBladesVariant = isStealthActive;
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário
        dashDirection = RawAimDirection;
        float speed = animator != null ? animator.GetFloat("ActionSpeedMultiplier") : 1f;
        float strike = AssassinRules.NinjaStrike(stats.damage * CentralDamageMultiplier * Cards.Get(CardAbility.Primary, CardStat.Damage));
        currentNinja = AssassinNinjaClone.Spawn(ninjaClonePrefab, this, transform.position, dashDirection, isThousandBladesVariant,
            Mathf.Abs(transform.localScale.x), speed, strike, enemyLayerMask);
        ninjaPending = true;
        if (currentNinja == null) FinishNinjaAttack();
    }

    // AssassinNinjaClone.AnimationDashStartEndEvent: as lâminas saem do clone, com as regras de cada especialização.
    public void LaunchNinjaBlades(AssassinNinjaClone ninja, Vector2 origin, Vector2 aim, bool thousand)
    {
        if (ninja != currentNinja) { ninja.BladesReturned(); return; }
        dashDirection = aim;
        isThousandBladesVariant = thousand;
        LaunchBlades(origin);
        if (activeDashProjectiles.Count == 0) ninja.BladesReturned();
    }

    public void OnNinjaAttackDone(AssassinNinjaClone ninja)
    {
        if (ninja == currentNinja) FinishNinjaAttack();
    }

    private void FinishNinjaAttack()
    {
        currentNinja = null;
        ninjaPending = false;
        isAttackResolving = false; // só aqui o cooldown real começa a contar (Seção 53 do GDD)
        isThousandBladesVariant = false;
    }

    protected override bool CanAimDuringPrimaryAttack => ninjaClonePrefab != null;

    private void LaunchBlades(Vector2 origin)
    {
        GameObject prefab = isThousandBladesVariant ? thousandBladesProjectilePrefab : dashProjectilePrefab;
        if (prefab == null) return;

        // 2026-12-12: dano pelas cartas; a Thousand Blades é o dano da Ultimate (cartas de dano da Ultimate valem nela).
        CardAbility ability = isThousandBladesVariant ? CardAbility.Ultimate : CardAbility.Primary;
        float damage = stats.damage * CentralDamageMultiplier * Cards.Get(ability, CardStat.Damage)
            * (isThousandBladesVariant ? thousandBladesDamageMultiplier : 1f);
        float radius = isThousandBladesVariant ? thousandBladesHitRadius : dashHitRadius;

        activeDashProjectiles.Clear();
        dashVolleyHitTargets.Clear(); // nova leva — dedup compartilhado zera aqui
        int blades = BladeCount;
        float speed = BladeSpeed;
        // Anéis de 5 (Sombra): o anel de fora anda mais rápido no mesmo clipe "Start" = vai mais longe.
        AssassinRules.ShadowBladeLayout(blades, dashFanAngleStep, BladeReach, radius, dashAngles, dashReaches);
        // Executor: a 1ª lâmina vai na mira; cada extra caça o monstro mais ferido no alcance (sem repetir).
        // Sem vítima sobrando, a extra sai no ângulo do leque de hoje.
        var victims = isExecutor && blades > 1 ? FindVictims(origin, speed * DashStartClipSeconds) : null;
        int victimIndex = 0;
        if (isExecutor) Sfx.Play(SoundId.AssassinThrust);
        for (int i = 0; i < dashAngles.Count; i++)
        {
            EnemyController victim = null;
            Vector2 dir;
            if (isExecutor)
            {
                if (i > 0 && victims != null && victimIndex < victims.Count) victim = victims[victimIndex++];
                dir = i == 0 ? dashDirection
                    : victim != null ? ((Vector2)victim.transform.position - origin).normalized
                    : RotateDegrees(dashDirection, dashAngles[i]);
            }
            else dir = RotateDegrees(dashDirection, dashAngles[i]);

            var obj = Instantiate(prefab, origin, Quaternion.identity, HeroController.HerosContainer);
            var projectile = obj.GetComponent<AssassinDashProjectile>();
            // Dano CHEIO por projétil, sem dividir entre eles — mesmo critério do martelo do
            // Paladin/leque do Blood Mage.
            if (projectile != null)
            {
                float ringSpeed = isExecutor ? speed : speed * dashReaches[i] / Mathf.Max(0.01f, BladeReach);
                // Executor: extras a 50% no primário e na Thousand Blades da Ultimate (usuário, 2026-12-12).
                float bladeDamage = damage * AssassinRules.BladeDamageFactor(isExecutor, i);
                projectile.Launch(this, dir, bladeDamage, ringSpeed, dashKnockbackForce, radius, enemyLayerMask, ability,
                    alwaysCrit: isExecutor && isThousandBladesVariant); // Executor: Ultimate sempre crítica
                if (isExecutor)
                    projectile.ConfigureThrust(ExecutorPierce, victim, ExecuteThresholdNow, EliteMultiplier);
                activeDashProjectiles.Add(projectile);
            }
        }
    }

    // ===================== Lâminas e Executor (2026-12-12) =====================
    private const float DashStartClipSeconds = 0.25f; // duração do clipe "Start" da lâmina (Dash e ThousandBlades)
    private readonly List<float> dashReaches = new();
    private int BladeCount => AssassinRules.Blades(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), ShopBladeLevel);
    private static int ShopBladeLevel => PermanentBonuses.AssassinBladeLevel; // loja "Lâminas"
    // Alcance = velocidade × duração fixa do "Start" → carta de Alcance entra aqui, junto da velocidade
    private float BladeSpeed => dashProjectileSpeed * Cards.GetOwn(CardAbility.Primary, CardStat.ProjectileSpeed)
        * Cards.GetOwn(CardAbility.Primary, CardStat.Range)
        * (isExecutor ? AssassinRules.ExecutorRangeFactor : AssassinRules.ShadowRangeFactor);
    private float BladeReach => BladeSpeed * DashStartClipSeconds;
    private int ExecutorPierce => AssassinRules.ExecutorBasePierce + Mathf.RoundToInt(Cards.Sum(CardAbility.Primary, CardStat.Pierce));
    private float ExecuteThresholdNow => AssassinRules.Threshold(isStealthActive, Cards.Sum(CardAbility.Primary, CardStat.ExecuteThreshold));
    private float EliteMultiplier => AssassinRules.EliteDamageMultiplier * Cards.GetOwn(CardAbility.Primary, CardStat.EliteDamage);

    private static readonly Collider2D[] ScanHits = new Collider2D[128];
    private readonly List<EnemyController> scanEnemies = new();
    private readonly List<Vector2> scanPositions = new();
    private readonly List<float> scanHealth = new();

    // Monstros vivos a até `range` de `origin` (sem repetir collider) — preenche scanEnemies/Positions/Health.
    private void ScanEnemies(Vector2 origin, float range)
    {
        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = enemyLayerMask };
        int n = Physics2D.OverlapCircle(origin, range, filter, ScanHits);
        EnemyController.CollectDistinct(ScanHits, n, scanEnemies);
        scanEnemies.RemoveAll(e => e == null || e.IsDead);
        scanPositions.Clear(); scanHealth.Clear();
        foreach (var e in scanEnemies)
        {
            scanPositions.Add(e.transform.position);
            scanHealth.Add(e.stats.maxHealth > 0f ? e.stats.health / e.stats.maxHealth : 1f);
        }
    }

    private List<EnemyController> FindVictims(Vector2 origin, float range)
    {
        ScanEnemies(origin, range);
        var result = new List<EnemyController>();
        foreach (int i in AssassinRules.VictimOrder(origin, scanPositions, scanHealth, range)) result.Add(scanEnemies[i]);
        return result;
    }

    // Execução (Executor): monstro comum abaixo do limite morre. Mega do Badlands: mini boss abaixo de 10% também.
    // Mega da Ultimate: cada execução na forma sombria soma +1 s a ela.
    public void TryExecute(EnemyController enemy, CardAbility ability, float threshold)
    {
        if (!isExecutor) return; // só o Executor executa (o clone da Sombra também usa estocada)
        if (enemy == null || enemy.IsDead || enemy.stats.maxHealth <= 0f) return;
        float fraction = enemy.stats.health / enemy.stats.maxHealth;
        bool execute = AssassinRules.ShouldExecute(fraction, enemy.IsBoss || enemy.IsMiniBoss, threshold)
            || (enemy.IsMiniBoss && !enemy.IsBoss && fraction > 0f && fraction < Cards.Sum(CardAbility.Primary, CardStat.MiniBossExecute));
        if (!execute) return;
        Vector2 at = enemy.transform.position;
        HeroDamage.Direct(enemy, enemy.stats.health, ability, canCrit: false, juice: false, raw: true);
        LightFlashPool.Flash(at, LightFlashPool.HotWhite, 1.5f, 0.5f); // execução: clarão curto, sem luz forte
        CardVfx.Play(RunSettings.Current.vfxEchoSlash, at); // corte da execução (mesmo efeito do Echo Fang, pedido do usuário)
        Sfx.Play(SoundId.AssassinExecute);
        if (isStealthActive && enemy.IsDead)
        {
            float extra = AssassinRules.UltExtension(stealthExtended, Cards.Sum(CardAbility.Ultimate, CardStat.UltExecuteExtend));
            stealthExtended += extra; stealthElapsed -= extra;
        }
    }

    // Sombra: uma sombra-isca onde cada lâmina parou (+ extras da carta), por 2 s (+ carta).
    private const float ExtraShadowSpread = 0.6f; // 🔢
    private const float ExplosiveShadowSpread = 1.5f; // 🔢 mega do Shift da Sombra
    private float BladeDamage(CardAbility ability) => stats.damage * CentralDamageMultiplier * Cards.Get(ability, CardStat.Damage);
    private float ExplosionDamage => AssassinRules.ExplosionMultiplier * BladeDamage(CardAbility.Shift);
    private float ExplosionRadiusNow => AssassinRules.ExplosionRadius * Cards.GetOwn(CardAbility.Shift, CardStat.Area);
    public void OnBladeStopped(Vector2 at)
    {
        if (isExecutor) return;
        float seconds = AssassinRules.ShadowSeconds + Cards.Sum(CardAbility.Primary, CardStat.ShadowDuration);
        bool freezes = Cards.Sum(CardAbility.Primary, CardStat.Slow) > 0f;
        float bladeOnVanish = Cards.Sum(CardAbility.Primary, CardStat.ShadowBlade) > 0f ? BladeDamage(CardAbility.Primary) : 0f;
        float pop = AssassinRules.ShadowPopDamage(BladeDamage(CardAbility.Primary));
        float popRadius = AssassinRules.ShadowPopRadius * Cards.GetOwn(CardAbility.Primary, CardStat.Area);
        AssassinShadow.Spawn(shadowPrefab, at, seconds, 0f, 0f, CardAbility.Primary, enemyLayerMask, freezes, bladeOnVanish, pop, popRadius);
        int extra = Mathf.RoundToInt(Cards.Sum(CardAbility.Primary, CardStat.ShadowCount));
        for (int i = 0; i < extra; i++)
            AssassinShadow.Spawn(shadowPrefab, at + Random.insideUnitCircle.normalized * ExtraShadowSpread, seconds, 0f, 0f,
                CardAbility.Primary, enemyLayerMask, freezes, bladeOnVanish, pop, popRadius);
    }

    // Leque SIMÉTRICO centrado no mouse — DIFERENTE de propósito do GetHammerAngles do
    // Paladin/GetFanAngles do Blood Mage (que sempre mantêm 1 projétil exatamente na direção
    // do mouse, com a contagem par sobrando "pro lado"). Aqui o mouse controla o MEIO do leque
    // inteiro, não a posição de 1 projétil fixo (pedido explícito do usuário): com N ÍMPAR, o
    // projétil central cai exatamente em 0° (igual ao Paladin nesse caso específico); com N
    // PAR, não existe "projétil do meio" sozinho — os 2 centrais ficam a ±angleStep/2 um do
    // outro, e é o PONTO MÉDIO entre eles (0°) que aponta pro mouse, sempre simétrico.
    private static void GetFanAngles(int count, float angleStep, List<float> results)
    {
        results.Clear();
        float centerOffset = (count - 1) / 2f;
        for (int i = 0; i < count; i++)
        {
            results.Add((i - centerOffset) * angleStep);
        }
    }

    private static Vector2 RotateDegrees(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    // Chamado por CADA projétil (AssassinDashProjectile.AnimationProjectileEffectHitEvent)
    // antes de aplicar dano num monstro — HashSet.Add() já faz a checagem+reserva atômica:
    // retorna true (e marca) só na PRIMEIRA vez que esse monstro é reivindicado nesta leva;
    // qualquer projétil seguinte cujo raio também alcance o mesmo monstro recebe false e pula
    // o dano. Sem isso, raios vizinhos que se interceptam batiam 2x (ou mais) no mesmo alvo.
    public bool TryClaimDashHit(EnemyController enemy) => dashVolleyHitTargets.Add(enemy);

    // Chamado por CADA projétil (AssassinDashProjectile.AnimationProjectileReturnedEvent)
    // quando termina a própria viagem de volta — só reaparece o Assassin de verdade quando o
    // ÚLTIMO da leva voltar (dashProjectileCount > 1 pode ter vários viajando juntos).
    public void OnDashProjectileReturned(AssassinDashProjectile projectile)
    {
        // Só as lâminas da leva atual (as do clone da carta também chamam aqui e não reaparecem ninguém).
        if (!activeDashProjectiles.Remove(projectile) || activeDashProjectiles.Count > 0) return;
        if (currentNinja != null) { currentNinja.BladesReturned(); return; }

        isDashInvisible = false;
        if (bodySpriteRenderer != null) bodySpriteRenderer.enabled = true;
        AnimatorTrigger("AttackReturnTrigger");
    }

    // Animation Event, no último frame do clipe de "volta" (Deadly_Dash_End ou
    // ITS_Thousand_Blades_End) — mesmo método, os dois terminam a ação do mesmo jeito.
    public void AnimationDashEndEvent()
    {
        if (Time.frameCount == lastDashEndFrame) return;
        lastDashEndFrame = Time.frameCount;

        isAttacking = false;
        isAttackResolving = false; // só aqui o cooldown real começa a contar (Seção 53 do GDD) — sem efeito durante a Ultimate, que já ignora o cooldown (IsAttackCooldownBypassed)
        isThousandBladesVariant = false;
    }

    // Dash/Thousand Blades sem cooldown durante a Ultimate — patch em HeroController.cs.
    protected override bool IsAttackCooldownBypassed() => isStealthActive;

    // ===================== Ultimate — forma sombria =====================

    protected override bool CanUseUltimate() => !isAttacking;
    // Fim da forma sombria pendente: não emenda ataque novo. Sem isso, com ataque automático um Thousand
    // Blades começava em base.Update antes da checagem de fim e a forma nunca acabava (bug antigo, 2026-12-12).
    protected override bool ShouldConsumeCooldownOnAttack() => !stealthEndPending;

    protected override void UseUltimate()
    {
        isAttacking = true;
        isTransformImmune = true;
        actionElapsed = 0f;

        // Troca o controller inteiro — a animação de entrar na forma sombria já é o estado
        // padrão do controller sombrio (mesmo critério do Alce do Druid).
        if (animator != null) animator.runtimeAnimatorController = shadowAnimatorController;
        RefreshActionSpeedMultiplier(); // trocar de controller reseta os parâmetros pro default dele
    }

    protected override bool IsUltimateActive => isStealthActive;

    protected override void CancelUltimate()
    {
        if (!isStealthActive) return;

        // Mesma trava de segurança do timeout — cancelar manualmente no meio de um Attack/
        // Shift em andamento não pode arrancar o Animator da ação atual (ver stealthEndPending).
        if (isAttacking) { stealthEndPending = true; return; }

        EndStealthForm();
    }

    // Animation Event, no fim do clipe de entrar na forma sombria.
    public void AnimationStealthTransformInEndEvent()
    {
        isTransformImmune = false;
        isStealthActive = true;
        isAttacking = false;
        stealthElapsed = 0f;
        stealthExtended = 0f;
        // Mesmo campo estático já usado pela Coruja do Druid / camuflagem do Ranger.
        IsPlayerUntargetable = true;
        MiniBossSeesUntargetable = true; // 2026-12-12 (usuário): boss e mini boss enxergam o Assassin invisível
        if (!isExecutor)
        {
            AssassinShadow.UltStrikes = true; // Sombra: as sombras golpeiam quem encosta durante a forma sombria
            AssassinShadow.UltStrikeDamage = AssassinRules.UltStrikeFraction * stats.damage * CentralDamageMultiplier
                * Cards.Get(CardAbility.Ultimate, CardStat.Damage);
        }
        GameEvents.ActionIconOverrideChanged(0, stealthAttackIcon);
        GameEvents.ActionIconOverrideChanged(1, stealthShiftIcon);
    }

    // null = volta pro ícone normal do herói (SkillsHUDUI).
    private void ClearStealthIcons()
    {
        GameEvents.ActionIconOverrideChanged(0, null);
        GameEvents.ActionIconOverrideChanged(1, null);
    }

    // Compartilhado entre cancelamento manual e o teto de stealthDuration.
    private void EndStealthForm()
    {
        isStealthActive = false;
        IsPlayerUntargetable = false;
        MiniBossSeesUntargetable = false;
        AssassinShadow.UltStrikes = false;
        if (!isExecutor && Cards.Sum(CardAbility.Ultimate, CardStat.UltShadowBurst) > 0f)
            AssassinShadow.ExplodeAll(ExplosionDamage, ExplosionRadiusNow, CardAbility.Ultimate); // mega do Badlands
        ClearStealthIcons();
        isAttacking = true; // bloqueia de novo durante o clipe de voltar ao normal
        isTransformImmune = true;

        // Mesmo custo do cancelamento manual do Alce — zera a Energia da Ultimate.
        stats.energy = 0f;
        GameEvents.EnergyChanged(stats.energy, stats.maxEnergy);

        AnimatorTrigger("StealthTransformOutTrigger");
    }

    // Animation Event, no fim do clipe de voltar ao normal.
    public void AnimationStealthTransformOutEndEvent()
    {
        if (animator != null) animator.runtimeAnimatorController = humanController;
        RefreshActionSpeedMultiplier();
        isTransformImmune = false;
        isAttacking = false;
    }

    // Imune a dano nas 2 transições (isTransformImmune), durante a duração inteira do teleporte
    // (isUsingSecondaryAbility) e enquanto invisível no dash/Thousand Blades (isDashInvisible,
    // decisão do usuário — narrativamente ele "não está ali" até o projétil voltar).
    // 2026-12-12 (usuário): a forma sombria NÃO é mais imune — só invisível (boss e mini boss enxergam e batem).
    protected override bool IsDamageImmune => isTransformImmune || isUsingSecondaryAbility || isDashInvisible;

    // Mesma exceção do Alce do Druid — morrer durante o stealth não pode deixar
    // IsPlayerUntargetable travado em true pra sempre (cegaria os monstros pro respawn inteiro).
    protected override void OnHeroDeath()
    {
        if (isStealthActive)
        {
            isStealthActive = false;
            IsPlayerUntargetable = false;
            MiniBossSeesUntargetable = false;
            ClearStealthIcons();
        }
        AssassinShadow.ClearAll();
        AssassinNinjaClone.ClearAll();
        stealthEndPending = false; // sem isso, o respawn (isAttacking volta a false) dispararia um EndStealthForm() póstumo
        ForceEndAction();
    }

    // Mesmo motivo do Druid — se a morte aconteceu na forma sombria, o Animator ainda está no
    // controller sombrio (de propósito, pra tocar o "Die" dele); troca pro humano antes de
    // base.AnimationDieEndEvent() destruir o objeto (inofensivo deixar assim, mas evita o
    // controller errado ficar visível por 1 frame se algo else ainda ler o Animator nesse meio-tempo).
    public override void AnimationDieEndEvent()
    {
        if (animator != null && animator.runtimeAnimatorController != humanController)
        {
            animator.runtimeAnimatorController = humanController;
            RefreshActionSpeedMultiplier();
        }
        base.AnimationDieEndEvent();
    }

    // ===================== Secundária (Shift) — Teleporte =====================

    protected override void UseSecondaryAbility()
    {
        isAttacking = true;
        actionElapsed = 0f;

        // Pose travada numa das 4 diagonais (NE/NW/SE/SW, não as 8 completas — GDD) — mesmo
        // critério do RollAimX/Y da Cambalhota / TeleportAimX/Y do Mage. Não influencia a
        // direção real do teleporte (RawAimDirection), só a pose.
        if (animator != null)
        {
            Vector2 pose = DirectionUtility.SnapTo4Diagonals(RawAimDirection);
            animator.SetFloat("TeleportAimX", pose.x);
            animator.SetFloat("TeleportAimY", pose.y);
        }

        AnimatorTrigger("SecondaryAbilityTrigger");
    }

    // Animation Event, no fim do clipe "disappear" — sem fase de voo (diferente do Mage): o
    // teleporte acontece direto aqui, sem objeto intermediário. Distância real respeita um
    // teto (teleportMaxRange), não sempre o máximo — decisão do usuário.
    public void AnimationTeleportDisappearEvent()
    {
        float maxRange = teleportMaxRange * Cards.GetOwn(CardAbility.Shift, CardStat.Range);
        if (isExecutor && TryBackstab(maxRange)) return;
        if (!isExecutor) // Sombra: fica uma sombra no ponto de saída que explode (mega do Badlands: +2 em volta)
        {
            int count = 1 + Mathf.RoundToInt(Cards.Sum(CardAbility.Shift, CardStat.ShiftShadows));
            for (int i = 0; i < count; i++)
                AssassinShadow.Spawn(shadowPrefab, (Vector2)transform.position + (i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * ExplosiveShadowSpread),
                    AssassinRules.ExplosionDelay, ExplosionDamage, ExplosionRadiusNow, CardAbility.Shift, enemyLayerMask);
        }
        // Atravessa obstáculos, mas nunca pousa dentro de um (regra do usuário, 2026-11-27 — TeleportUtility).
        float distance = TeleportUtility.ResolveDistance(transform.position, RawAimDirection, RawAimDistance, maxRange, transform);
        transform.position += (Vector3)(RawAimDirection * distance);
    }

    // Mega do Shift do Executor: 1 carga extra do teleporte. Gastou a carga → a recarga zera na hora; a carga
    // volta quando uma recarga normal termina.
    private bool bonusChargeReady = true, waitingNaturalCooldown, wasTeleporting;
    private void UpdateBonusCharge()
    {
        bool hasMega = isExecutor && Cards.Sum(CardAbility.Shift, CardStat.ShiftCharges) > 0f;
        bool teleportEnded = wasTeleporting && !isUsingSecondaryAbility;
        wasTeleporting = isUsingSecondaryAbility;
        if (!hasMega) return;
        if (teleportEnded)
        {
            if (bonusChargeReady && !IsSecondaryAbilityCooldownReady) { bonusChargeReady = false; ReduceShiftCooldown(float.MaxValue); }
            else if (!IsSecondaryAbilityCooldownReady) waitingNaturalCooldown = true;
        }
        if (waitingNaturalCooldown && IsSecondaryAbilityCooldownReady) { waitingNaturalCooldown = false; bonusChargeReady = true; }
    }

    // Executor (2026-12-12): monstro perto do ponto mirado → surge atrás dele e golpeia (com execução).
    // Matou → a recarga do teleporte zera (no quadro em que a base arma a recarga, ver Update).
    private bool backstabResetPending;
    private bool TryBackstab(float maxRange)
    {
        Vector2 origin = transform.position;
        Vector2 aimPoint = origin + RawAimDirection * Mathf.Min(RawAimDistance, maxRange);
        ScanEnemies(aimPoint, AssassinRules.BackstabRadius);
        EnemyController target = null; float best = float.MaxValue;
        for (int i = 0; i < scanEnemies.Count; i++)
        {
            float d = (scanPositions[i] - aimPoint).sqrMagnitude;
            if (d < best) { best = d; target = scanEnemies[i]; }
        }
        if (target == null) return false;
        Vector2 dest = AssassinRules.BackstabPoint(origin, target.transform.position, AssassinRules.BackstabBehind);
        Vector2 to = dest - origin;
        float need = to.magnitude;
        if (need <= 0.01f) return false;
        Vector2 dir = to / need;
        float allowed = TeleportUtility.ResolveDistance(origin, dir, need, need, transform);
        if (allowed < need - 0.05f) return false; // não coube (obstáculo) → teleporte normal
        AssassinShadow.Smoke(origin, 10); // some numa fumaça roxa...
        transform.position = dest;
        AssassinShadow.Smoke(dest, 10);   // ...e surge atrás do monstro
        CardVfx.Play(RunSettings.Current.vfxEchoSlash, target.transform.position); // o corte nas costas
        LightFlashPool.Flash(target.transform.position, LightFlashPool.HotWhite, 1f, 0.4f);

        bool elite = target.IsBoss || target.IsMiniBoss;
        float dmg = stats.damage * CentralDamageMultiplier * Cards.Get(CardAbility.Shift, CardStat.Damage) * (elite ? EliteMultiplier : 1f);
        HeroDamage.Direct(target, dmg, CardAbility.Shift);
        Sfx.Play(SoundId.AssassinBackstab);
        TryExecute(target, CardAbility.Shift, ExecuteThresholdNow);
        if (target.IsDead) backstabResetPending = true;
        return true;
    }

    // Animation Event, no fim do clipe "appear".
    public void AnimationTeleportAppearEndEvent()
    {
        isAttacking = false;
        isUsingSecondaryAbility = false;
    }

    // Sem override de CancelSecondaryAbility — não cancelável (GDD).

    // ===================== Auto Play + clone (2026-12-12) =====================
    // A Ultimate é a forma sombria do próprio herói — sem Ultimate por clone (exceção, como o Paladin).
    protected override bool UltimateByClone => false;
    // Até onde a lâmina acerta de verdade (voo + raio 3; Sombra: anel de fora) — cresce com lâminas, alcance e velocidade.
    private float AttackReach => AssassinRules.AttackReach(isExecutor, BladeCount, BladeReach, dashHitRadius);
    protected override float AutoPlayPrimaryRange => AutoPlayRules.CapRange(AttackReach);
    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(AttackReach);

    // Executor: boss/mini boss no alcance primeiro; senão o mais ferido (empate → o mais perto). Sombra: o mais perto.
    private readonly List<float> autoHealth = new();
    protected override int AutoPlayPickTargetIndex(IReadOnlyList<Vector2> positions)
    {
        if (!isExecutor) return -1;
        var enemies = AutoScanEnemies;
        Vector2 origin = transform.position;
        float range = BladeReach, rangeSqr = range * range, bestElite = float.MaxValue;
        int elite = -1;
        autoHealth.Clear();
        for (int i = 0; i < positions.Count && i < enemies.Count; i++)
        {
            var e = enemies[i];
            autoHealth.Add(e != null && e.stats.maxHealth > 0f ? e.stats.health / e.stats.maxHealth : 1f);
            if (e == null || !(e.IsBoss || e.IsMiniBoss)) continue;
            float d = (positions[i] - origin).sqrMagnitude;
            if (d <= rangeSqr && d < bestElite) { bestElite = d; elite = i; }
        }
        if (elite >= 0) return elite;
        var order = AssassinRules.VictimOrder(origin, positions, autoHealth, range);
        return order.Count > 0 ? order[0] : -1;
    }

    // Executor: teleporta quando o alvo dá pra executar (ou é mini boss) e está no alcance do teleporte.
    // Sombra: cercado → teleporta para longe e deixa a sombra explosiva.
    protected override bool AutoPlayWantsShift()
    {
        if (!isExecutor) return AutoPlayRules.AssassinShadowWantsShift(autoScan.SurroundCount);
        var t = autoScan.Target;
        if (t == null || t.IsDead || t.stats.maxHealth <= 0f) return false;
        float maxRange = teleportMaxRange * Cards.GetOwn(CardAbility.Shift, CardStat.Range);
        if (((Vector2)t.transform.position - (Vector2)transform.position).sqrMagnitude > maxRange * maxRange) return false;
        return t.IsMiniBoss || AssassinRules.ShouldExecute(t.stats.health / t.stats.maxHealth, t.IsBoss, ExecuteThresholdNow);
    }

    protected override Vector2 AutoPlayShiftAim()
    {
        Vector2 pos = transform.position;
        if (isExecutor) return autoScan.Target != null ? (Vector2)autoScan.Target.transform.position - pos : base.AutoPlayShiftAim();
        Vector2 away = pos - autoScan.SurroundCenter;
        return away.sqrMagnitude > 0.0001f ? away.normalized * teleportMaxRange : base.AutoPlayShiftAim();
    }

    // Clone: uma leva de lâminas só de ida, da posição do clone (sem invisibilidade, sem isca, sem sombra).
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        if (target == null || dashProjectilePrefab == null) return;
        HeroDamage.BeginPrimaryAttack();
        Vector2 origin = clone.transform.position;
        Vector2 aim = ((Vector2)target.transform.position - origin).normalized;
        float damage = stats.damage * CentralDamageMultiplier * Cards.Get(CardAbility.Primary, CardStat.Damage);
        AssassinRules.ShadowBladeLayout(BladeCount, dashFanAngleStep, BladeReach, dashHitRadius, cloneAngles, cloneReaches);
        for (int i = 0; i < cloneAngles.Count; i++)
        {
            float angle = cloneAngles[i];
            float cloneSpeed = BladeSpeed * cloneReaches[i] / Mathf.Max(0.01f, BladeReach);
            var obj = Instantiate(dashProjectilePrefab, origin, Quaternion.identity, HeroController.HerosContainer);
            var p = obj.GetComponent<AssassinDashProjectile>();
            if (p == null) { Destroy(obj); continue; }
            p.Launch(this, RotateDegrees(aim, angle), damage * AssassinRules.BladeDamageFactor(isExecutor, i), cloneSpeed, dashKnockbackForce, dashHitRadius, enemyLayerMask);
            p.ConfigureThrust(isExecutor ? ExecutorPierce : 0, null, ExecuteThresholdNow, isExecutor ? EliteMultiplier : 1f, child: true);
            p.SetCloneSource(s);
        }
    }
    private readonly List<float> cloneAngles = new(), cloneReaches = new();

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target) { } // a Ultimate é do herói
    public bool CloneShift(CloneSource s, PetController clone) => false;
}
