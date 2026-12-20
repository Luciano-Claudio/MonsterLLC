using System.Collections.Generic;
using UnityEngine;

public class Ranger : HeroController, ICloneHero
{
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private int arrowCount = 1; // 🔢 teto de 15, +1 por tier de arma — hook de Tier real chega na Sprint 33
    [SerializeField] private float attackDamageMultiplier = 2f; // 🔢 GDD Seção 17.2: dano total do golpe = stats.damage × isso

    // Formação em cunha (V) — todas as flechas viajam paralelas na mesma direção (a mira),
    // só nascem deslocadas: flechas de dentro nascem mais à frente, as de fora mais atrás e
    // mais afastadas lateralmente (mesma lógica de bando de pássaros voando).
    [SerializeField] private float arrowLateralStep = 0.5f; // 🔢 espaço entre flechas vizinhas — flecha tem 3px (~0.375u a 8 PPU), ajustável
    [SerializeField] private float arrowForwardStep = 0.3f; // 🔢 quanto cada rank nasce mais à frente, ajustável
    // Controlador decide TUDO sobre a flecha e repassa pro prefab em cada Launch() — ver
    // comentário no topo do RangerArrow.cs.
    [SerializeField] private float arrowSpeed = 10f; // 🔢 ajustável
    [SerializeField] private float arrowLifetime = 2f; // 🔢 alcance efetivo da flecha — placeholder de balanceamento
    [SerializeField] private float arrowKnockbackForce = 4f; // 🔢 ajustável — GDD Seção 17.2

    // Rede de segurança — mesmo padrão do Barbarian: se o Animation Event de fim nunca
    // disparar, força o fim da ação em vez de travar isAttacking pra sempre.
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // Attack é uma Blend Tree 2D Freeform Directional (8 pontos, N/NE/E/SE/S/SW/W/NW) —
    // igual o Attack do Barbarian, mesmo mecanismo. Isso mistura 2 clipes ao mesmo tempo pra
    // quase qualquer ângulo, e cada clipe carrega seu próprio Animation Event — por isso a
    // trava aqui é OBRIGATÓRIA (mesma correção aplicada em Barbarian.cs e
    // EnemyController.AnimationHitEvent()), não apenas defensiva.
    private bool shotFired;

    [Header("Ultimate — 8 facas nas 8 direções fixas (GDD Seção 17.2)")]
    [SerializeField] private GameObject knifePrefab; // precisa ter RangerKnife
    [SerializeField] private float ultimateDamageMultiplier = 2f; // 🔢 GDD: "2x o dano do Ranger" em voo, 1x no chão
    // Efeito Nocivo Bleeding (Sprint 19) — tanto o hit em voo quanto o tick no chão aplicam,
    // além do dano normal: metade do dano do Ranger por segundo, por 5s (ver RangerKnife).
    [SerializeField] private float bleedDamageMultiplier = 0.5f; // 🔢 "metade do dano do Ranger por segundo" — passível de nerf
    // Controlador decide TUDO sobre a faca e repassa pro prefab em cada Launch() — ver
    // comentário no topo do RangerKnife.cs.
    [SerializeField] private float knifeFlightSpeed = 12f; // 🔢 ajustável
    [SerializeField] private float knifeMaxDistance = 6f; // 🔢 alcance em voo
    [SerializeField] private float knifeFlightKnockbackForce = 4f; // 🔢 ajustável
    [SerializeField] private float knifeGroundedDuration = 30f; // GDD: 30s
    [SerializeField] private float knifeGroundedTickInterval = 0.5f; // 🔢 cadência do "dano contínuo" — GDD não especifica
    [SerializeField] private float knifeGroundedRadius = 0.6f; // 🔢 raio da área depois de pousar, maior que o collider de voo
    [SerializeField] private float knifeGroundedKnockbackForce = 2f; // 🔢 ajustável
    [SerializeField] private float knifeBleedDuration = 5f; // 🔢 passível de nerf/buff

    // A Ultimate também é Blend Tree 2D Freeform Directional (4 pontos diagonais, igual
    // Idle/Walk/Damage) — mesmo risco de evento duplicado do Attack, só que aqui cada uma
    // das 8 facas tem seu PRÓPRIO Animation Event/método (pedido explícito do usuário, não
    // um método único parametrizado), então a trava precisa ser por direção: um clique só
    // pode disparar o evento de uma direção 2x sem afetar as outras 7.
    private readonly bool[] knifeThrown = new bool[8];

    // Rework do Ranger (2026-12-14) — a Camuflagem saiu. Shift por spec: Crimson = Sangria (estoura o sangramento
    // de quem está na tela e cura por orbs de sangue); Beastmaster = Rugido (assobio, o urso provoca).
    [Header("Shift — Sangria (Crimson Arrow)")]
    [SerializeField] private GameObject bloodOrbPrefab; // o mesmo BloodOrb do Blood Mage
    [SerializeField] private float bloodOrbSpeed = 10f; // 🔢
    private bool isCrimson, isBeastmaster;
    private bool sangriaEndPending; // segura isUsingSecondaryAbility 1 quadro pra base armar a recarga
    private int sangriaFrame;
    private readonly List<EnemyController> sangriaTargets = new();

    // Rugido (Beastmaster): o assobio do Shift (mesmo clipe summonpet) faz o urso provocar os comuns num raio por
    // alguns segundos (isca HeroDecoys commonsOnly — boss e mini boss não caem). Sem urso, o assobio chama um.
    private bool whistleForShift;
    private PetController roarBear;
    private Transform roarDecoy;
    private SpriteRenderer roarBearRenderer;
    private Color roarBearColor = Color.white;
    private float roarRemaining;

    // Matilha (Ultimate do Beastmaster, pelo clone): lobos temporários em volta do clone.
    [SerializeField] private GameObject wolfPrefab;
    private static readonly Color PackGreen = new Color(0.45f, 1f, 0.45f, 1f);
    public bool IsBeastmaster => isBeastmaster;

    // Ícones do HUD do Beastmaster (Rugido / Matilha) — o usuário coloca à mão; vazio = ícone de sempre do Ranger.
    [Header("Ícones do HUD — Beastmaster")]
    [SerializeField] private Sprite beastmasterShiftIcon;
    [SerializeField] private Sprite beastmasterUltIcon;
    private int shownIconSpec = -1; // -1 = HUD ainda não recebeu; 0 = ícones de sempre; 1 = Beastmaster

    // #26 "Postura de Combate" + #30 "Imortal em Combate" — dano recebido -%, só enquanto o
    // Shift estiver ativo (os 2 somam, igual o padrão shiftDamageReductionPercent do
    // Barbarian). #30 exige #25 comprado (PerkDefinitionSO.prerequisitePerkId, checado em
    // PerkState.CanAfford() — não precisa ser checado de novo aqui).
    private float shiftDamageReductionPercent;

    // #27 "Fúria Curativa" — dano causado +%, só enquanto o Shift estiver ativo. Funciona nos
    // 2 modos, mas só é visível de verdade no modo Veterano — no modo clássico o Ranger não
    // ataca durante o disfarce, então nunca há dano causado pra bonificar.
    private float shiftDamageDealtBonusPercent;

    public override string CentralPerkId => RangerPerkIds.Central;

    // Valores de design (Inspector) capturados 1x em Awake() — RecomputeEsquerda/Cima()
    // escalam a PARTIR destes, nunca do valor já escalado (senão cada compra de perk
    // composria em cima da última, igual o bug que já corrigimos no Barbarian).
    private float baseArrowSpeed, baseArrowLifetime, baseArrowKnockbackForce;
    private int baseArrowCount;
    private float baseKnifeFlightSpeed, baseKnifeMaxDistance, baseKnifeFlightKnockbackForce;
    private float baseKnifeGroundedDuration, baseKnifeGroundedRadius;
    private float baseBleedDamageMultiplier, baseKnifeBleedDuration;

    // #14/#22 — redução de dano CONDICIONAL por limiar de HP (somam com
    // shiftDamageReductionPercent em GetConditionalDamageReductionPercent).
    private float lowHpDamageReductionPercent; // #14, abaixo de 20% HP
    private float criticalHpDamageReductionPercent; // #22, abaixo de 10% HP, binário

    // #18 "Instinto de Sobrevivência" — cooldown -50%/rank SÓ abaixo de 30% HP, por cima do
    // -%/rank incondicional de #8-11 (baseCooldownReductionPercent) — precisa reavaliar a
    // cada frame (SetSecondaryCooldownMultiplier é um setter, não reativo, ao contrário de
    // GetConditionalDamageReductionPercent/GetConditionalMaxHealthBonusPercent, que são lidos
    // na hora certa pelo próprio HeroController).
    private float baseCooldownReductionPercent;
    private float lowHpCooldownReductionPercent;

    // #21 "Instinto Predador" — regen passivo fora do disfarce (inclui tanto parado quanto
    // em combate normal, desde que não esteja escondido) — acumulador pra não repetir o bug
    // de floating text por frame já corrigido no Barbarian/HeroController.
    private float outOfCombatRegenPercentPerSecond;
    private float predatorRegenAccumulator, predatorRegenElapsed;

    // Esquerda — "Dano" (Mira Afiada...Disparo Supremo) soma aqui, consumido direto em
    // AnimationShootEvent() (e também em OnTriggerEnter2D(), ver #23 mais abaixo).
    private float primaryDamagePercent;

    // #27 "Tiro à Distância" — dano +%/rank conforme a distância percorrida, até o alcance
    // máximo (repassado pra RangerArrow calcular na hora do hit, onde a distância real
    // percorrida já é conhecida).
    private float distanceDamageBonusPercent;

    // #28 "Flechas Sangrentas" — chance/rank de aplicar Bleeding por flecha (repassado pra
    // RangerArrow rolar no hit).
    private float arrowBleedChancePercent;

    // Etapa 4 — especializações (docs/superpowers/specs/2026-11-24-etapa-4-especializacoes-tags-design.md).
    // Crimson Arrow: toda flecha sangra (100%). Beastmaster: flechas não sangram, ganha o pet urso.
    // As facas da Ultimate sangram nas duas. O sangramento congela o buff do Shift no disparo.
    public const string SpecCrimsonArrow = "ranger_crimson_arrow";
    public const string SpecBeastmaster = "ranger_beastmaster";

    // Pet urso (Beastmaster) — mesma estrutura do pet do Mage (Phoenix): o PetSummoner do prefab
    // decide "tem pet / quantos"; o Ranger só toca a própria animação de invocar (SummonPet, com
    // bloqueio de movimento via isAttacking) quando ele pedir, e decide os multiplicadores do pet.
    [Header("Pet — Urso (Beastmaster)")]
    [SerializeField] private PetSummoner petSummoner;
    [SerializeField] private float petSizeMultiplier = 1f; // 🔢
    [SerializeField] private float petActionSpeedMultiplier = 1f; // 🔢
    [SerializeField] private float petDamageMultiplier = 1f; // 🔢
    [SerializeField] private float petCooldownReductionMultiplier = 1f; // 🔢
    [SerializeField] private float petChaseRadiusMultiplier = 1f; // 🔢

    // #29/#30 — gates da Esquerda, repassados pra RangerArrow decidir o comportamento no
    // hit/fim de vida (ver RangerArrow.Launch()).
    private bool boomerangArrowEnabled;
    private bool infinitePierceEnabled;

    // Cima — "Dano em voo" (Lâmina Certeira...Lâmina Suprema) alimenta
    // HeroController.UltimateDamageMultiplier (mesmo static usado pelo Barbarian - genérico,
    // não exclusivo de 1 herói). "Dano no chão" não tem multiplicador próprio — vira sempre
    // metade do dano em voo (pedido do usuário, mesmo padrão do Ground Crack do Barbarian:
    // nunca mais um número fixo desconectado do personagem).
    private float bleedDamagePercent; // "Dano de sangramento" soma aqui

    // #6-8 "Facas Fincadas"/"Lâminas Cravadas"/"Armadilha Mortal" — multiplicam o dano no
    // chão JÁ calculado (metade do dano em voo), nunca o substituem (igual Fenda Enfurecida/
    // Selvagem em cima do Ground Crack do Barbarian).
    private float groundDamageBonusMultiplier = 1f;

    // #29 "Segunda Rajada" — 2ª rodada automática de 8 facas, 1s depois da primeira.
    private bool segundaRajadaEnabled;
    private bool segundaRajadaPending;
    private float segundaRajadaElapsed;
    private const float SegundaRajadaDelay = 1f;

    // #30 "Chuva de Lâminas" — cada lançamento solta 2 facas (±11,25°) em vez de 1.
    private bool chuvaDeLaminasEnabled;
    private const float ChuvaDeLaminasAngleOffset = 11.25f;

    protected override void Awake()
    {
        base.Awake();
        baseArrowSpeed = arrowSpeed;
        baseArrowLifetime = arrowLifetime;
        baseArrowKnockbackForce = arrowKnockbackForce;
        baseArrowCount = arrowCount;
        baseKnifeFlightSpeed = knifeFlightSpeed;
        baseKnifeMaxDistance = knifeMaxDistance;
        baseKnifeFlightKnockbackForce = knifeFlightKnockbackForce;
        baseKnifeGroundedDuration = knifeGroundedDuration;
        baseKnifeGroundedRadius = knifeGroundedRadius;
        baseBleedDamageMultiplier = bleedDamageMultiplier;
        baseKnifeBleedDuration = knifeBleedDuration;

        // Aplica de cara qualquer rank já comprado/salvo (Continue Game, ou reabrir a Loja
        // depois de já ter comprado algo nesta run) — mesmo motivo/mesmo padrão de
        // Barbarian.Awake(). Faltava aqui: sem isso, os 90 perks bespoke do Ranger (dano, vida,
        // flechas etc.) não reaplicavam ao nascer de novo (respawn/load).
        RecomputePerkEffects();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameEvents.OnDayStart += RequestPetCheck;
        GameEvents.OnHeroSpawned += ResetHudIcons;
    }

    // O HUD volta pros ícones de fábrica quando o herói nasce — reenvia no próximo Update.
    private void ResetHudIcons(Transform hero) => shownIconSpec = -1;

    private void UpdateHudIcons()
    {
        int want = isBeastmaster ? 1 : 0;
        if (want == shownIconSpec) return;
        shownIconSpec = want;
        GameEvents.ActionIconOverrideChanged(1, isBeastmaster ? beastmasterShiftIcon : null);
        GameEvents.ActionIconOverrideChanged(2, isBeastmaster ? beastmasterUltIcon : null);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameEvents.OnDayStart -= RequestPetCheck;
        GameEvents.OnHeroSpawned -= ResetHudIcons;
        EndRoar(); // estáticos (domain reload OFF): isca e marca não sobram pra próxima run
        RangerMark.Clear();
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;

        base.Update();
        UpdatePetSummon();
        UpdateHudIcons();

        if (isAttacking)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Ranger] Animation Event de fim de ataque nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
                EndWhistleShift();
            }
        }

        // #29 "Segunda Rajada" — dispara a 2ª rodada de 8 facas sozinha, sem novo input nem
        // nova animação (GDD: "automática, 1s depois da primeira").
        if (segundaRajadaPending)
        {
            segundaRajadaElapsed += Time.deltaTime;
            if (segundaRajadaElapsed >= SegundaRajadaDelay)
            {
                segundaRajadaPending = false;
                // knifeThrown trava 1 disparo por direção por rodada (evita duplicar via
                // Blend Tree) — tem que resetar pra essa 2ª rodada poder lançar de novo.
                for (int i = 0; i < knifeThrown.Length; i++) knifeThrown[i] = false;
                for (int i = 0; i < 8; i++) ThrowKnife(i);
            }
        }

        // #18 "Instinto de Sobrevivência" — reavaliado todo frame (SetSecondaryCooldownMultiplier
        // é um setter, não um hook reativo como GetConditionalDamageReductionPercent) porque
        // depende do HP ATUAL, que muda a qualquer momento fora de uma compra de perk.
        float hpFraction = stats.maxHealth > 0f ? stats.health / stats.maxHealth : 1f;
        float effectiveCooldownReduction = baseCooldownReductionPercent + (hpFraction < 0.3f ? lowHpCooldownReductionPercent : 0f);
        SetSecondaryCooldownMultiplier(1f - Mathf.Clamp01(effectiveCooldownReduction / 100f));

        // #21 "Instinto Predador" — regen passivo (acumulador pra não repetir o bug de floating text por frame,
        // mesmo critério já corrigido no Barbarian/HeroController.UpdateHpRegen()).
        if (outOfCombatRegenPercentPerSecond > 0f)
        {
            using var regenSource = StatSource.Push(StatSource.Regen); // resumo da run
            float healed = HealContinuous(stats.maxHealth * outOfCombatRegenPercentPerSecond / 100f * Time.deltaTime); // teto de 8%/s (balanceamento ×10)
            predatorRegenAccumulator += healed;
            predatorRegenElapsed += Time.deltaTime;
            if (predatorRegenElapsed >= 1f)
            {
                predatorRegenElapsed = 0f;
                if (predatorRegenAccumulator > 0f) GameEvents.HealReceived(GetFloatingTextSpawnPosition(), predatorRegenAccumulator);
                predatorRegenAccumulator = 0f;
            }
        }

        TickRoar(Time.deltaTime);

        // Sangria: solta o Shift 1 quadro depois (a base vê a transição e arma a recarga).
        if (sangriaEndPending && Time.frameCount > sangriaFrame)
        {
            sangriaEndPending = false;
            isUsingSecondaryAbility = false;
        }
    }

    protected override void PrimaryAttack()
    {
        ApplyAbilityAnimSpeed(CardAbility.Primary); // etapa 4 — volta pro valor base (a Ultimate pode ter acelerado)
        if (isAttacking) return;
        isAttacking = true;
        actionElapsed = 0f;
        shotFired = false;
        AnimatorTrigger("AttackTrigger");
    }

    // Animation Event, no frame exato em que o Ranger solta as flechas.
    public void AnimationShootEvent()
    {
        if (shotFired) return;
        shotFired = true;
        Sfx.Play(SoundId.RangerShot); // sistema de som
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário (disparo) — só no 1º evento

        // Direção crua do mouse (não travada nas 8 direções) — só a pose do personagem e a
        // sprite da flecha (RangerArrow.Launch escolhe o sub-sprite mais próximo) ficam
        // presas nas 8 poses possíveis; a trajetória de voo em si mira exato.
        // Auto Play: recalcula no frame do disparo, com antecipação (onde o monstro vai estar) + desvio humano.
        Vector2 forward = PrimaryFromAuto && AutoAttackOn && TryAutoLeadDirection(transform.position, arrowSpeed, out Vector2 lead)
            ? lead : RawAimDirection;

        // Balanceamento (pedido do usuário): dividir o dano do golpe entre as flechas estava
        // quebrando o Ranger (mais flechas = cada uma mais fraca, sem ganho real) — GDD Seção
        // 17.2 original foi revertido. Cada flecha agora carrega o dano CHEIO do golpe como
        // sua própria reserva de perfuração, não mais uma fração. Esquerda "Dano" (#1-5) +
        // Central entram todos aqui, mesma fórmula do Barbarian.
        FireArrowVolley(transform.position, forward, ArrowReserve());
    }

    // A rajada do primário (herói ou clone — CloneSource.Current diz quem): mesma quantidade de flechas, na formação.
    private void FireArrowVolley(Vector2 origin, Vector2 forward, float reservePerArrow)
    {
        Vector2 lateral = new Vector2(-forward.y, forward.x);
        float arrowBleedPerSecond = isCrimson ? reservePerArrow * RangerSpecRules.BleedPerSecondOfHit : ArrowBleedPerSecond();
        float arrowBleedDuration = isCrimson ? RangerSpecRules.BleedSeconds : knifeBleedDuration;
        int crimsonStacks = isCrimson ? CrimsonStacks : 0;
        float arrowScale = ArrowScale();

        int totalArrows = TotalArrows();
        Vector2[] offsets = ArrowFormation.GetOffsets(totalArrows, arrowLateralStep, arrowForwardStep);
        var volley = new Volley(); // 2026-12-10: boss só leva 1 flecha cheia por rajada; teleguiado espalha
        foreach (var offset in offsets)
        {
            Vector3 spawnPos = origin + forward * offset.x + lateral * offset.y;
            var arrowObj = HeroProjectilePool.Spawn(arrowPrefab, spawnPos, HeroController.HerosContainer); // fila de projéteis
            if (arrowScale != 1f) arrowObj.transform.localScale *= arrowScale;
            // #28 "Flechas Sangrentas" é "mesmo efeito da Ultimate" (GDD) — reaproveita a
            // magnitude/duração do bleed das facas (bleedDamageMultiplier/knifeBleedDuration),
            // só a CHANCE por flecha é própria desta família.
            var arrow = arrowObj.GetComponent<RangerArrow>();
            arrow.Launch(forward, reservePerArrow, arrowSpeed, arrowLifetime, arrowKnockbackForce,
                distanceDamageBonusPercent, arrowBleedChancePercent, arrowBleedPerSecond, arrowBleedDuration,
                boomerangArrowEnabled, infinitePierceEnabled);
            if (crimsonStacks > 0) arrow.SetCrimson(crimsonStacks);
            if (isBeastmaster) arrow.SetMark(MarkMultiplier);
            arrow.SetVolley(volley);
        }
    }

    // Dano/sangramento/tamanho de cada flecha do primário — o mesmo cálculo serve ao clone (CloneAttack).
    // Crimson Arrow: golpe × CrimsonHitShare (o dano vai pro sangramento).
    private float ArrowReserve() =>
        stats.damage * attackDamageMultiplier * (1f + primaryDamagePercent / 100f)
            * HeroController.CentralDamageMultiplier * GetShiftDamageDealtMultiplier()
            * HeroController.Cards.Get(CardAbility.Primary, CardStat.Damage)
            * (isCrimson ? RangerSpecRules.CrimsonHitShare : 1f);

    // Beastmaster: dano do urso/lobos no marcado (+50% + Presa Marcada).
    private static float MarkMultiplier => RangerSpecRules.MarkMultiplier(HeroController.Cards.Sum(CardAbility.None, CardStat.MarkDamage));

    // Crimson Arrow: pilhas do sangramento (5 + Hemorragia).
    private int CrimsonStacks => RangerSpecRules.BleedStacks(HeroController.Cards.Sum(CardAbility.None, CardStat.BleedStacks));

    // Flechas por rajada: base + cartas (etapa 4) + loja permanente (Multishot).
    private int TotalArrows() => arrowCount + Mathf.RoundToInt(HeroController.Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount))
        + PermanentBonuses.ExtraArrows;

    private float ArrowBleedPerSecond() => stats.damage * bleedDamageMultiplier * GetShiftDamageDealtMultiplier()
        * HeroController.Cards.Get(CardAbility.Primary, CardStat.Damage); // etapa 4: congela o Shift e as cartas de dano

    private float ArrowScale() => HeroController.Cards.Get(CardAbility.Primary, CardStat.Area) * HeroController.CardAttackSizeFactor
        * (1f + (CloneSource.Current == null ? CardRunState.NextPrimaryArea : 0f)); // etapa 4 + Colossus + Relentless Momentum (só do herói)

    // Clone (carta): a rajada inteira do primário saindo do clone.
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        Vector2 dir = target != null ? ((Vector2)(target.transform.position - clone.transform.position)).normalized : clone.Facing;
        if (dir == Vector2.zero) return;
        Sfx.Play(SoundId.RangerShot);
        FireArrowVolley(clone.transform.position, dir, ArrowReserve());
    }

    // A ultimate do clone: as 8 facas de uma vez, a partir dele.
    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (s.Feral) { SummonPack(clone.transform.position); return; } // Beastmaster: Matilha
        Sfx.Play(SoundId.RangerKnife);
        for (int i = 0; i < 8; i++) ThrowKnifeFrom(clone.transform.position, i);
    }
    public bool CloneShift(CloneSource s, PetController clone) => false; // Sangria/Rugido não saem do clone

    // Matilha: clarão verde, "puf" e Wolves(n) lobos (dano = WolfShare do urso, WolfSeconds de vida, teto = n vivos).
    private void SummonPack(Vector2 at)
    {
        LightFlashPool.Flash(at, PackGreen, 4f, 1f, 0.4f);
        HeroActionFx.Cloud(at);
        Sfx.Play(SoundId.PetVanish);
        if (petSummoner == null || wolfPrefab == null) return;
        int wolves = PetRules.MiniPets(RangerSpecRules.Wolves(HeroController.Cards.Sum(CardAbility.None, CardStat.WolfCount)));
        for (int i = 0; i < wolves; i++)
        {
            Vector2 pos = at + Random.insideUnitCircle * 1.2f;
            petSummoner.SpawnTemporary(wolfPrefab, transform, pos, PetSize, PetActionSpeed, PetDamage * RangerSpecRules.WolfShare,
                PetCooldown, petChaseRadiusMultiplier, RangerSpecRules.WolfSeconds, wolves);
        }
    }

    // Animation Event, no fim do clipe de ataque — só aqui o cooldown real começa a contar
    // (Seção 53 do GDD).
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false;
    }

    // isAttacking agora é checado por CanUseUltimate() (HeroController), antes de gastar
    // energia — não precisa mais desse "return" aqui dentro, virado tarde demais pra impedir
    // o gasto.
    protected override bool CanUseUltimate() => !isAttacking;
    // Ultimate por clone (2026-12-11): um clone parado faz a Ultimate; o herói não para.
    protected override bool UltimateByClone => true;

    protected override void UseUltimate()
    {
        ApplyAbilityAnimSpeed(CardAbility.Ultimate); // etapa 4 — carta "Quick Draw"
        Sfx.Play(SoundId.RangerUltimate); // sistema de som
        isAttacking = true;
        actionElapsed = 0f;
        for (int i = 0; i < knifeThrown.Length; i++) knifeThrown[i] = false;
        AnimatorTrigger("UltimateTrigger");

        // #29 "Segunda Rajada" — agenda a 2ª rodada automática (ver Update()).
        if (segundaRajadaEnabled)
        {
            segundaRajadaPending = true;
            segundaRajadaElapsed = 0f;
        }
    }

    // 8 Animation Events, um por direção fixa (E/NE/N/NW/W/SW/S/SE, mesma ordem de
    // DirectionUtility) — método próprio por direção em vez de 1 método parametrizado,
    // pra ligar cada um no frame exato do giro em que aquela direção "atira" de verdade.
    public void AnimationThrowKnife_E() => ThrowKnife(0);
    public void AnimationThrowKnife_NE() => ThrowKnife(1);
    public void AnimationThrowKnife_N() => ThrowKnife(2);
    public void AnimationThrowKnife_NW() => ThrowKnife(3);
    public void AnimationThrowKnife_W() => ThrowKnife(4);
    public void AnimationThrowKnife_SW() => ThrowKnife(5);
    public void AnimationThrowKnife_S() => ThrowKnife(6);
    public void AnimationThrowKnife_SE() => ThrowKnife(7);

    private void ThrowKnife(int directionIndex)
    {
        if (knifeThrown[directionIndex]) return;
        knifeThrown[directionIndex] = true;
        Sfx.Play(SoundId.RangerKnife); // sistema de som — 1 por faca (o Sharp-Slice do início continua)
        ThrowKnifeFrom(transform.position, directionIndex);
    }

    // Uma faca da ultimate saindo de `origin` (herói ou clone) na direção `directionIndex` (0..7).
    private void ThrowKnifeFrom(Vector2 origin, int directionIndex)
    {
        Vector2 dir = DirectionUtility.DirectionFromIndex(directionIndex);
        float shiftMultiplier = GetShiftDamageDealtMultiplier();
        float flightDamage = KnifeFlightDamage();
        // "Dano no chão" (pedido do usuário, 2026-11-11) nunca mais um número fixo
        // desconectado do personagem — sempre metade do dano em voo, piso 1 (mesma solução
        // do Ground Crack do Barbarian). #6-8 multiplicam ESSE valor por cima.
        float groundedDamage = Mathf.Max(1f, flightDamage * 0.5f) * groundDamageBonusMultiplier;
        float bleedDamagePerSecond = stats.damage * bleedDamageMultiplier * shiftMultiplier
            * HeroController.Cards.Get(CardAbility.Ultimate, CardStat.Damage); // etapa 4 — DOT segue o ataque inicial

        // Ultimate em Leque (carta, 2026-12-10): +1 faca por direção por nível, 10° entre elas.
        int fanExtra = Mathf.RoundToInt(HeroController.Cards.Sum(CardAbility.Ultimate, CardStat.ProjectileCount));
        if (fanExtra > 0)
        {
            foreach (float offset in UltimateCardRules.FanOffsets(KnivesPerDirection(), UltimateCardRules.RangerFanSpacing))
                LaunchKnife(origin, RotateDirection(dir, offset), flightDamage, groundedDamage, bleedDamagePerSecond);
            return;
        }

        if (chuvaDeLaminasEnabled)
        {
            // #30 "Chuva de Lâminas" — 2 facas por lançamento, pequeno desvio angular entre
            // elas (a animação continua sendo a do estado mais próximo, só a trajetória real
            // de voo diverge — mesmo critério de RawAimDirection na RangerArrow).
            LaunchKnife(origin, RotateDirection(dir, ChuvaDeLaminasAngleOffset), flightDamage, groundedDamage, bleedDamagePerSecond);
            LaunchKnife(origin, RotateDirection(dir, -ChuvaDeLaminasAngleOffset), flightDamage, groundedDamage, bleedDamagePerSecond);
        }
        else
        {
            LaunchKnife(origin, dir, flightDamage, groundedDamage, bleedDamagePerSecond);
        }
    }

    // Cima "Dano em voo" (#1-5) + Central entram aqui, mesma fórmula do Barbarian.
    private float KnifeFlightDamage() => stats.damage * ultimateDamageMultiplier * HeroController.UltimateDamageMultiplier
        * HeroController.CentralDamageMultiplier * GetShiftDamageDealtMultiplier() * HeroController.Cards.Get(CardAbility.Ultimate, CardStat.Damage);

    // Facas por direção: 1 (2 com Chuva de Lâminas) + Ultimate em Leque.
    private int KnivesPerDirection() => (chuvaDeLaminasEnabled ? 2 : 1) + Mathf.RoundToInt(HeroController.Cards.Sum(CardAbility.Ultimate, CardStat.ProjectileCount));

    public override void DescribeSkill(int slot, List<SkillStatLine> lines)
    {
        bool comma = Loc.UsesDecimalComma;
        if (slot == 0)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(ArrowReserve())));
            if (isCrimson) // sangramento por pilha (100% do golpe por segundo)
                lines.Add(new SkillStatLine(UiStrings.SkillDamagePerSecond, LargeNumberFormatter.Format(ArrowReserve() * RangerSpecRules.BleedPerSecondOfHit)));
            lines.Add(new SkillStatLine(UiStrings.SkillCount, TotalArrows().ToString()));
        }
        else if (slot == 1)
        {
            if (isCrimson) lines.Add(new SkillStatLine(UiStrings.SkillCount, RangerSpecRules.MaxOrbs.ToString())); // orbs no máximo
            else if (isBeastmaster)
            {
                lines.Add(new SkillStatLine(UiStrings.SkillArea, RangerSpecRules.RoarRadius.ToString("0")));
                lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(RangerSpecRules.RoarSeconds, comma)));
            }
        }
        else if (slot == 2 && isBeastmaster)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillCount, RangerSpecRules.Wolves(HeroController.Cards.Sum(CardAbility.None, CardStat.WolfCount)).ToString()));
            lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(RangerSpecRules.WolfSeconds, comma)));
        }
        else if (slot == 2)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(KnifeFlightDamage())));
            lines.Add(new SkillStatLine(UiStrings.SkillCount, (8 * KnivesPerDirection()).ToString()));
        }
        base.DescribeSkill(slot, lines);
    }

    private void LaunchKnife(Vector2 origin, Vector2 dir, float flightDamage, float groundedDamage, float bleedDamagePerSecond)
    {
        var knifeObj = HeroProjectilePool.Spawn(knifePrefab, origin, HeroController.HerosContainer); // fila de projéteis
        float knifeScale = HeroController.Cards.Get(CardAbility.Ultimate, CardStat.Area) * HeroController.CardAttackSizeFactor; // etapa 4 + Colossus
        if (knifeScale != 1f) knifeObj.transform.localScale *= knifeScale;
        var knife = knifeObj.GetComponent<RangerKnife>();
        knife.Launch(dir, flightDamage, groundedDamage, bleedDamagePerSecond,
            knifeFlightSpeed, knifeMaxDistance, knifeFlightKnockbackForce, knifeGroundedDuration, knifeGroundedTickInterval, knifeGroundedRadius, knifeGroundedKnockbackForce, knifeBleedDuration);
        knife.SetShatter(UltimateCardRules.ShatterPercent(HeroController.Cards.Level(CardAbility.Ultimate, CardStat.UltimateShatter))); // Ultimate Estilhaçada
        knife.SetBleedStacks(isCrimson ? CrimsonStacks : 0); // Crimson Arrow: as facas também acumulam
    }

    private static Vector2 RotateDirection(Vector2 dir, float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
        return new Vector2(dir.x * cos - dir.y * sin, dir.x * sin + dir.y * cos);
    }

    // Animation Event, no fim do clipe da Ultimate.
    public void AnimationUltimateEndEvent()
    {
        isAttacking = false;
    }

    // Auto Play — flecha vai até velocidade × duração (limitado à tela em AutoPlayRules.CapRange);
    // Sangria com muitos sangrando na tela (ou ferido e alguém sangrando).
    protected override float AutoPlayPrimaryRange => arrowSpeed * arrowLifetime;
    // Pose do arco já mira com antecipação (a flecha recalcula no disparo).
    protected override Vector2 AutoPlayAimPoint()
    {
        Vector2 pos = transform.position;
        Vector2 target = AutoTargetPosition;
        return AutoPlayRules.TryIntercept(pos, target, AutoTargetVelocity, arrowSpeed, out Vector2 dir)
            ? pos + dir * (target - pos).magnitude : target;
    }
    protected override bool ShiftUsesAim => false; // Sangria e Rugido não miram
    protected override bool AutoPlayWantsShift()
    {
        if (isCrimson) return AutoPlayRules.RangerWantsSangria(CollectBleedingOnScreen(sangriaTargets), HealthFraction);
        if (isBeastmaster) return AutoPlayRules.RangerWantsRoar(autoScan.CloseCount, LivingBear() != null);
        return false;
    }

    // Recarga base por spec: Sangria 8 s, Rugido 10 s.
    protected override float ShiftBaseFactor =>
        isCrimson ? RangerSpecRules.SangriaCooldown / SecondaryAbilityBaseSeconds
        : isBeastmaster ? RangerSpecRules.RoarCooldown / SecondaryAbilityBaseSeconds : 1f;

    // Rugido: o Shift dura o assobio (fecha no AnimationSummonPetEndEvent); Prisão ou evento perdido encerram pela base.
    protected override bool SecondaryEndsByAnimation => whistleForShift;
    protected override float SecondaryAbilityMaxTrip => maxActionDuration;
    protected override void InterruptSecondaryAbility(bool byTrap)
    {
        isAttacking = false;
        EndWhistleShift();
        if (animator != null) animator.ResetTrigger("SummonPetTrigger");
    }

    // Fantasmas no herói enquanto o urso provoca.
    public override bool ShiftFxActive => roarRemaining > 0f;

    // Sem alvo o Shift não é consumido. Sangria: alguém sangrando na tela. Rugido (2026-12-19, usuário): algum monstro na
    // tela — ou o urso morto, porque aí o Rugido serve para chamá-lo de volta.
    protected override bool HasShiftTarget()
    {
        if (isCrimson) return CollectBleedingOnScreen(sangriaTargets) > 0;
        if (isBeastmaster) return LivingBear() == null || AnyEnemyOnScreen();
        return true;
    }

    private bool AnyEnemyOnScreen()
    {
        WorldSpawnUtility.GetViewExtents(out Vector2 viewCenter, out float halfW, out float halfH);
        AutoPlayRules.SetView(halfW, halfH);
        foreach (var hit in Physics2D.OverlapCircleAll(viewCenter, AutoPlayRules.ScanRadius))
        {
            if (!hit.CompareTag("Enemy")) continue;
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy != null && !enemy.IsDead && AutoPlayRules.OnScreen((Vector2)enemy.transform.position - viewCenter)) return true;
        }
        return false;
    }

    protected override void UseSecondaryAbility()
    {
        if (isCrimson) { Sangria(); return; }
        if (isBeastmaster) { Whistle(); return; }
        isUsingSecondaryAbility = false;
    }

    // Rugido: o urso provoca na hora (semana da build, 2026-12-18, usuário: Shift não trava o primário) — sem o assobio
    // do corpo, o Ranger segue andando e atirando.
    private void Whistle()
    {
        Sfx.Play(SoundId.RangerSummon);
        StartRoar();
        EndInstantShift();
    }

    private void EndWhistleShift()
    {
        if (!whistleForShift) return;
        whistleForShift = false;
        isUsingSecondaryAbility = false; // arma a recarga no próximo Update() da base
    }

    private PetController LivingBear()
    {
        if (petSummoner == null) return null;
        foreach (var pet in petSummoner.Pets) if (pet != null) return pet;
        return null;
    }

    private void StartRoar()
    {
        var bear = LivingBear();
        if (bear == null && petSummoner != null)
            bear = petSummoner.SpawnOne(transform, PetSize, PetActionSpeed, PetDamage, PetCooldown, petChaseRadiusMultiplier);
        if (bear == null) return;
        if (roarBear != bear) EndRoar();
        roarBear = bear;
        roarDecoy = bear.transform;
        HeroDecoys.Register(roarDecoy, commonsOnly: true, radius: RangerSpecRules.RoarRadius);
        if (roarBearRenderer == null)
        {
            roarBearRenderer = bear.GetComponentInChildren<SpriteRenderer>();
            if (roarBearRenderer != null) roarBearColor = roarBearRenderer.color;
        }
        if (roarBearRenderer != null) roarBearRenderer.color = RangerMark.Amber;
        roarRemaining = RangerSpecRules.RoarSeconds;
        LightFlashPool.Flash(bear.transform.position, LightFlashPool.Fire, 2f, 0.6f, 0.3f);
        HeroActionFx.Cloud(bear.transform.position);
    }

    private void TickRoar(float dt)
    {
        if (roarRemaining <= 0f) return;
        roarRemaining -= dt;
        if (roarRemaining <= 0f || roarBear == null) EndRoar();
    }

    // Fim do Rugido (tempo, troca de spec, morte): o urso deixa de ser isca e volta à cor dele.
    private void EndRoar()
    {
        roarRemaining = 0f;
        if (!ReferenceEquals(roarDecoy, null)) HeroDecoys.Unregister(roarDecoy);
        if (roarBearRenderer != null) roarBearRenderer.color = roarBearColor;
        roarBear = null;
        roarDecoy = null;
        roarBearRenderer = null;
    }

    // Sangria (Crimson Arrow): sem animação. Estoura o sangramento de todo monstro na tela (o dano que ainda ia causar
    // sai de uma vez) e solta 1 orb de sangue por monstro (teto MaxOrbs); cada orb cura OrbHeal da vida máxima.
    // Ninguém sangrando: nada acontece e a recarga não arma.
    private void Sangria()
    {
        int count = CollectBleedingOnScreen(sangriaTargets);
        if (count == 0)
        {
            isUsingSecondaryAbility = false; // mesmo quadro: a base nunca vê o Shift ligado, a recarga não arma
            return;
        }

        Sfx.Play(SoundId.RangerShift); // sistema de som
        int orbs = RangerSpecRules.Orbs(count);
        float orbHeal = RangerSpecRules.OrbHeal(HeroController.Cards.Sum(CardAbility.None, CardStat.SangriaHeal)) * EffectiveMaxHealth;
        for (int i = 0; i < sangriaTargets.Count; i++)
        {
            var enemy = sangriaTargets[i];
            Vector2 at = enemy.transform.position;
            var status = enemy.GetComponent<StatusEffectController>();
            float damage = status != null ? status.Detonate(StatusEffectType.Bleeding) : 0f;
            LightFlashPool.Flash(at, CrimsonBleed.Crimson, 1.5f, 0.8f, 0.3f);
            if (damage > 0f)
                using (StatSource.Push(StatSource.Skill(1))) enemy.TakeDamage(damage, isDirectPlayerHit: false);
            if (i < orbs) LaunchBloodOrb(at, orbHeal);
        }

        sangriaEndPending = true; // solta no próximo quadro (Update) — a base arma a recarga
        sangriaFrame = Time.frameCount;
    }

    // Monstros vivos na tela com Bleeding, do mais perto pro mais longe (os orbs saem dos mais perto primeiro).
    private int CollectBleedingOnScreen(List<EnemyController> into)
    {
        into.Clear();
        WorldSpawnUtility.GetViewExtents(out Vector2 viewCenter, out float halfW, out float halfH);
        AutoPlayRules.SetView(halfW, halfH);
        foreach (var hit in Physics2D.OverlapCircleAll(viewCenter, AutoPlayRules.ScanRadius))
        {
            if (!hit.CompareTag("Enemy")) continue;
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy == null || enemy.IsDead || into.Contains(enemy)) continue;
            if (!AutoPlayRules.OnScreen((Vector2)enemy.transform.position - viewCenter)) continue;
            var status = enemy.GetComponent<StatusEffectController>();
            if (status == null || status.StackCount(StatusEffectType.Bleeding) == 0) continue;
            into.Add(enemy);
        }
        Vector2 me = transform.position;
        into.Sort((a, b) => ((Vector2)a.transform.position - me).sqrMagnitude.CompareTo(((Vector2)b.transform.position - me).sqrMagnitude));
        return into.Count;
    }

    private void LaunchBloodOrb(Vector2 from, float heal)
    {
        if (bloodOrbPrefab == null) { OnSangriaOrbArrived(heal); return; }
        var obj = Instantiate(bloodOrbPrefab, from, Quaternion.identity, HeroController.HerosContainer);
        var orb = obj.GetComponent<BloodOrb>();
        if (orb != null) orb.Launch(transform, bloodOrbSpeed, heal, OnSangriaOrbArrived);
    }

    // Orb chegou: cura e pisca "Heal". Ranger morto (ou já destruído): nada.
    private void OnSangriaOrbArrived(float heal)
    {
        if (this == null || HealthSystem.IsDead(stats.health)) return;
        using (StatSource.Push(StatSource.Skill(1))) Heal(heal);
        Sfx.Play(SoundId.BloodOrbArrive);
        var status = GetComponent<StatusEffectController>();
        if (status != null) status.FlashStatus(StatusEffectType.Heal, 0.3f);
    }

    // #26 "Postura de Combate" + #30 "Imortal em Combate" (Shift ativo) + #14/#22 (limiar de
    // HP baixo/crítico, incondicional do Shift) — todos somam.
    protected override float GetConditionalDamageReductionPercent()
    {
        float percent = isUsingSecondaryAbility ? shiftDamageReductionPercent : 0f;
        float hpFraction = stats.maxHealth > 0f ? stats.health / stats.maxHealth : 1f;
        if (hpFraction < 0.2f) percent += lowHpDamageReductionPercent; // #14
        if (hpFraction < 0.1f) percent += criticalHpDamageReductionPercent; // #22
        return percent;
    }

    // #27 "Fúria Curativa" — dano causado +%, só enquanto o Shift estiver ativo.
    private float GetShiftDamageDealtMultiplier() =>
        isUsingSecondaryAbility ? (1f + shiftDamageDealtBonusPercent / 100f) * HeroController.Cards.GetOwn(CardAbility.Shift, CardStat.Damage) : 1f;

    // Morte: Sangria pendente não fica presa; Rugido e marca acabam.
    protected override void OnHeroDeath()
    {
        base.OnHeroDeath();
        sangriaEndPending = false;
        whistleForShift = false;
        EndRoar();
        RangerMark.Clear();
    }

    // Tabela compartilhada pelos 2 capstones de dano (Disparo Supremo/Lâmina Suprema) — mesmo
    // formato/escala usados em Fúria Definitiva/Juízo Final do Barbarian (rank1 = valor
    // original do GDD, depois saltos crescentes até ~1,875×10^13% no rank 5), calibrados pra
    // chegar no mesmo ~1,2 trilhão de dano-alvo contra os monstros Tier9/10 (ver chat
    // 2026-11-11) com a família inteira (#1-5) maxada + Central.
    private static readonly float[] DamageCapstonePercent = { 0f, 40f, 400f, 20000f, 4000000f, 18750000000000f };

    protected override float UltimateChargeRequiredMultiplier => ultimateChargeRequiredPercent / 100f;
    private float ultimateChargeRequiredPercent = 100f;

    // Cima #27 "Instinto de Caça" (incondicional) + Direita #24 "Instinto Caçador" (só
    // enquanto o Shift estiver em cooldown) — campos SEPARADOS de propósito: RecomputeCima()/
    // RecomputeDireita() rodam em sequência dentro do mesmo RecomputePerkEffects(), e se os
    // 2 escrevessem no MESMO campo, o que roda depois sobrescreveria o outro (bug real que
    // cheguei a introduzir e corrigir ainda nesta sessão). Combinados só aqui, na leitura.
    protected override float UltimateEnergyMultiplier =>
        1f + (ultimateEnergyGainBonusPercent + (!IsSecondaryAbilityCooldownReady ? direitaEnergyGainBonusPercent : 0f)) / 100f;
    private float ultimateEnergyGainBonusPercent;
    private float direitaEnergyGainBonusPercent;

    // Chamado no fim de Awake() (HeroController) e por PerkState a cada compra/undo.
    public override void RecomputePerkEffects()
    {
        RecomputeEsquerda();
        RecomputeDireita();
        RecomputeCima();
        ReapplyRunSpecialization(); // etapa 4 — a especialização ganha dos perks
    }

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec == null) return;
        isCrimson = spec.id == SpecCrimsonArrow;
        isBeastmaster = spec.id == SpecBeastmaster;
        if (!isBeastmaster) { EndRoar(); RangerMark.Clear(); if (petSummoner != null) petSummoner.ClearTemporaries(); } // sem lobos sobrando
        SetSecondaryCooldownMultiplier(1f); // recarga do Shift da spec (ShiftBaseFactor)
        arrowBleedChancePercent = isCrimson ? 100f : 0f;
        if (petSummoner != null) petSummoner.HasPet = spec.id == SpecBeastmaster;
    }

    // ===================== Pet urso (copiado do Mage) =====================
    public void RequestPetCheck()
    {
        if (petSummoner != null) petSummoner.RequestCheck();
    }

    // Todo frame: se o PetSummoner pedir, toca 1 animação de invocar — só com o Ranger livre
    // (nunca corta ataque/habilidade). AnimationSummonPetEndEvent libera isAttacking.
    private void UpdatePetSummon()
    {
        if (petSummoner == null) return;
        bool busy = PetSummonRules.HeroBusy(isAttacking, isUsingSecondaryAbility, isTrapped, HealthSystem.IsDead(stats.health));
        if (!petSummoner.ShouldStartSummon(busy)) return;
        isAttacking = true;
        actionElapsed = 0f;
        Sfx.Play(SoundId.RangerSummon); // sistema de som — assobio chamando o urso
        AnimatorTrigger("SummonPetTrigger");
    }

    // Animation Event, no meio do clipe summonpet — 1 urso por invocação.
    public void AnimationSummonPetEvent()
    {
        if (whistleForShift) { StartRoar(); return; }
        if (petSummoner == null) return;
        petSummoner.SpawnOne(transform, PetSize, PetActionSpeed,
            PetDamage, PetCooldown, petChaseRadiusMultiplier);
    }

    // Etapa 4 — cartas do urso (Beastmaster), as mesmas do pet do Mage: +tamanho, +velocidade de
    // ataque, −cooldown (piso de 0,2). Reaplicadas no urso vivo quando uma carta entra.
    // Catálogo de cartas — Primal Bond: +dano (valor da carta), +metade disso em velocidade e tamanho.
    private static float PetBond => HeroController.Cards.Sum(CardAbility.None, CardStat.PetBond);
    private float PetDamage => petDamageMultiplier * (1f + PetBond);
    private float PetSize => petSizeMultiplier * (1f + HeroController.Cards.Sum(CardAbility.None, CardStat.PetSize)) * (1f + PetBond * 0.5f);
    private float PetActionSpeed => petActionSpeedMultiplier * (1f + HeroController.Cards.Sum(CardAbility.None, CardStat.PetAttackSpeed)) * (1f + PetBond * 0.5f);
    private float PetCooldown => petCooldownReductionMultiplier
        * HeroController.Cards.Remainder(CardAbility.None, CardStat.PetCooldown); // sobre o que sobra (balanceamento ×10)

    protected override void OnCardsChanged()
    {
        if (petSummoner == null) return;
        foreach (var pet in petSummoner.Pets) if (pet != null) pet.ApplyMultipliers(PetSize, PetActionSpeed, PetCooldown, PetDamage);
    }

    // Animation Event, no fim do clipe summonpet.
    public void AnimationSummonPetEndEvent()
    {
        isAttacking = false;
        EndWhistleShift();
    }

    private void RecomputeEsquerda()
    {
        // "Dano" (#1-5) — #5 "Disparo Supremo" é o capstone (tabela, não rank*X).
        float disparoSupremoRank = PerkState.GetRank(RangerPerkIds.EsquerdaDisparoSupremo);
        primaryDamagePercent = PerkState.GetRank(RangerPerkIds.EsquerdaMiraAfiada) * 8f
            + PerkState.GetRank(RangerPerkIds.EsquerdaPrecisaoMortal) * 15f
            + PerkState.GetRank(RangerPerkIds.EsquerdaTiroCerteiro) * 20f
            + PerkState.GetRank(RangerPerkIds.EsquerdaChuvaMortal) * 30f
            + DamageCapstonePercent[Mathf.Clamp((int)disparoSupremoRank, 0, 5)];

        float speedPercent = PerkState.GetRank(RangerPerkIds.EsquerdaFlechaVeloz) * 10f
            + PerkState.GetRank(RangerPerkIds.EsquerdaVentoCortante) * 15f
            + PerkState.GetRank(RangerPerkIds.EsquerdaVelocidadeSonica) * 20f;
        arrowSpeed = baseArrowSpeed * (1f + speedPercent / 100f);

        float rangePercent = PerkState.GetRank(RangerPerkIds.EsquerdaAlcanceEstendido) * 10f
            + PerkState.GetRank(RangerPerkIds.EsquerdaVistaDeAguia) * 15f
            + PerkState.GetRank(RangerPerkIds.EsquerdaHorizonteInfinito) * 20f;
        arrowLifetime = baseArrowLifetime * (1f + rangePercent / 100f);

        float knockbackPercent = PerkState.GetRank(RangerPerkIds.EsquerdaImpactoPerfurante) * 10f
            + PerkState.GetRank(RangerPerkIds.EsquerdaForcaDoDisparo) * 15f
            + PerkState.GetRank(RangerPerkIds.EsquerdaOndaDeChoque) * 20f;
        arrowKnockbackForce = baseArrowKnockbackForce * (1f + knockbackPercent / 100f);

        int extraArrows = PerkState.GetRank(RangerPerkIds.EsquerdaCarcazCheio)
            + PerkState.GetRank(RangerPerkIds.EsquerdaChuvaDeFlechas)
            + PerkState.GetRank(RangerPerkIds.EsquerdaTempestadeDeSetas);
        arrowCount = baseArrowCount + extraArrows;

        float cooldownPercent = PerkState.GetRank(RangerPerkIds.EsquerdaMaosRapidas) * 5f
            + PerkState.GetRank(RangerPerkIds.EsquerdaReflexoDeCacador) * 8f
            + PerkState.GetRank(RangerPerkIds.EsquerdaInstintoAgil) * 10f;
        SetPrimaryCooldownMultiplier(1f - Mathf.Clamp01(cooldownPercent / 100f));

        float animSpeedPercent = PerkState.GetRank(RangerPerkIds.EsquerdaDisparoRapido) * 10f
            + PerkState.GetRank(RangerPerkIds.EsquerdaFluidezDeCombate) * 15f
            + PerkState.GetRank(RangerPerkIds.EsquerdaPrecisaoVeloz) * 20f;
        SetActionSpeedMultiplier(1f + animSpeedPercent / 100f);

        float critPercent = PerkState.GetRank(RangerPerkIds.EsquerdaGolpeVital) * 5f
            + PerkState.GetRank(RangerPerkIds.EsquerdaOlhoDeFalcao) * 8f;
        HeroController.PrimaryCritChance = Mathf.Clamp01(critPercent / 100f);

        distanceDamageBonusPercent = PerkState.GetRank(RangerPerkIds.EsquerdaTiroADistancia) * 20f;
        // 🔢 PLACEHOLDER — GDD (#28) só diz "%/rank" sem valor exato, mesmo critério usado
        // nos placeholders do Barbarian/Direita do Ranger.
        arrowBleedChancePercent = PerkState.GetRank(RangerPerkIds.EsquerdaFlechasSangrentas) * 15f;
        boomerangArrowEnabled = PerkState.GetRank(RangerPerkIds.EsquerdaFlechaBumerangue) >= 1;
        infinitePierceEnabled = PerkState.GetRank(RangerPerkIds.EsquerdaEnxamePerfurante) >= 1;
    }

    private void RecomputeCima()
    {
        // "Dano em voo" (#1-5) — #5 "Lâmina Suprema" é o capstone, mesma tabela de Disparo
        // Supremo (famílias idênticas: 8/15/20/30/40%).
        float laminaSupremaRank = PerkState.GetRank(RangerPerkIds.CimaLaminaSuprema);
        float ultDanoPercent = PerkState.GetRank(RangerPerkIds.CimaLaminaCerteira) * 8f
            + PerkState.GetRank(RangerPerkIds.CimaCorteProfundo) * 15f
            + PerkState.GetRank(RangerPerkIds.CimaFuriaDasLaminas) * 20f
            + PerkState.GetRank(RangerPerkIds.CimaTempestadeDeAco) * 30f
            + DamageCapstonePercent[Mathf.Clamp((int)laminaSupremaRank, 0, 5)];
        HeroController.UltimateDamageMultiplier = 1f + ultDanoPercent / 100f;

        // "Dano no chão" (#6-8) — multiplica a metade-do-dano-em-voo já calculada em
        // ThrowKnife(), nunca a substitui (pedido do usuário, 2026-11-11).
        float groundPercent = PerkState.GetRank(RangerPerkIds.CimaFacasFincadas) * 8f
            + PerkState.GetRank(RangerPerkIds.CimaLaminasCravadas) * 15f
            + PerkState.GetRank(RangerPerkIds.CimaArmadilhaMortal) * 20f;
        groundDamageBonusMultiplier = 1f + groundPercent / 100f;

        float bleedPercent = PerkState.GetRank(RangerPerkIds.CimaSangramentoIntenso) * 10f
            + PerkState.GetRank(RangerPerkIds.CimaHemorragia) * 15f
            + PerkState.GetRank(RangerPerkIds.CimaFeridaFatal) * 20f;
        bleedDamageMultiplier = baseBleedDamageMultiplier * (1f + bleedPercent / 100f);

        float flightSpeedPercent = PerkState.GetRank(RangerPerkIds.CimaVooVeloz) * 10f
            + PerkState.GetRank(RangerPerkIds.CimaLaminaRelampago) * 15f
            + PerkState.GetRank(RangerPerkIds.CimaVelocidadeMortal) * 20f;
        knifeFlightSpeed = baseKnifeFlightSpeed * (1f + flightSpeedPercent / 100f);

        float flightRangePercent = PerkState.GetRank(RangerPerkIds.CimaAlcanceDaLamina) * 10f
            + PerkState.GetRank(RangerPerkIds.CimaLongoVoo) * 15f
            + PerkState.GetRank(RangerPerkIds.CimaHorizonteDeAco) * 20f;
        knifeMaxDistance = baseKnifeMaxDistance * (1f + flightRangePercent / 100f);

        float flightKnockbackPercent = PerkState.GetRank(RangerPerkIds.CimaImpactoDaLamina) * 10f
            + PerkState.GetRank(RangerPerkIds.CimaForcaCortante) * 15f;
        knifeFlightKnockbackForce = baseKnifeFlightKnockbackForce * (1f + flightKnockbackPercent / 100f);

        float groundedDurationPercent = PerkState.GetRank(RangerPerkIds.CimaArmadilhaDuradoura) * 10f
            + PerkState.GetRank(RangerPerkIds.CimaLaminaPersistente) * 15f
            + PerkState.GetRank(RangerPerkIds.CimaCampoMinado) * 20f;
        knifeGroundedDuration = baseKnifeGroundedDuration * (1f + groundedDurationPercent / 100f);

        float groundedRadiusPercent = PerkState.GetRank(RangerPerkIds.CimaAreaAmpliada) * 10f
            + PerkState.GetRank(RangerPerkIds.CimaZonaDePerigo) * 15f;
        knifeGroundedRadius = baseKnifeGroundedRadius * (1f + groundedRadiusPercent / 100f);

        float bleedDurationPercent = PerkState.GetRank(RangerPerkIds.CimaVenenoProlongado) * 15f;
        knifeBleedDuration = baseKnifeBleedDuration * (1f + bleedDurationPercent / 100f);

        float chargeReductionPercent = PerkState.GetRank(RangerPerkIds.CimaCanalizacaoRapida) * 5f;
        ultimateChargeRequiredPercent = 100f - Mathf.Clamp(chargeReductionPercent, 0f, 100f);

        ultimateEnergyGainBonusPercent = PerkState.GetRank(RangerPerkIds.CimaInstintoDeCaca) * 15f;

        float ultCritPercent = PerkState.GetRank(RangerPerkIds.CimaGolpeCriticoSombrio) * 5f;
        HeroController.UltimateCritChance = Mathf.Clamp01(ultCritPercent / 100f);

        segundaRajadaEnabled = PerkState.GetRank(RangerPerkIds.CimaSegundaRajada) >= 1;
        chuvaDeLaminasEnabled = PerkState.GetRank(RangerPerkIds.CimaChuvaDeLaminas) >= 1;
    }

    private void RecomputeDireita()
    {
        // "Cooldown" (#8-11) + #29 "Reflexos de Veterano" (achado faltando numa auditoria de
        // descrição, 2026-11-12 — nunca tinha entrado nesta soma) — incondicional; combinado
        // com #18 (condicional, HP baixo) todo frame em Update(), não aqui
        // (SetSecondaryCooldownMultiplier não é reativo).
        baseCooldownReductionPercent = PerkState.GetRank(RangerPerkIds.DireitaReflexoFurtivo) * 5f
            + PerkState.GetRank(RangerPerkIds.DireitaInstintoSilencioso) * 8f
            + PerkState.GetRank(RangerPerkIds.DireitaSombraVeloz) * 10f
            + PerkState.GetRank(RangerPerkIds.DireitaDissipacaoRapida) * 15f
            + PerkState.GetRank(RangerPerkIds.DireitaReflexosDeVeterano) * 20f;

        // #14 "Reflexos de Emergência" — redução condicional (abaixo de 20% HP).
        lowHpDamageReductionPercent = PerkState.GetRank(RangerPerkIds.DireitaReflexosDeEmergencia) * 10f;

        // #18 "Instinto de Sobrevivência" — cooldown -50%/rank condicional (abaixo de 30% HP).
        lowHpCooldownReductionPercent = PerkState.GetRank(RangerPerkIds.DireitaInstintoDeSobrevivencia) * 50f;

        // #21 "Instinto Predador" — regen passivo.
        // 🔢 PLACEHOLDER — GDD não dá o %/rank exato.
        outOfCombatRegenPercentPerSecond = PerkState.GetRank(RangerPerkIds.DireitaInstintoPredador) * 1f;

        // #22 "Última Linha de Defesa" — binário, -40% abaixo de 10% HP.
        criticalHpDamageReductionPercent = PerkState.GetRank(RangerPerkIds.DireitaUltimaLinhaDeDefesa) >= 1 ? 40f : 0f;

        // #24 "Instinto Caçador" — ganho de energia da Ultimate +%/rank, enquanto o
        // Shift estiver em cooldown (condição avaliada na leitura, em
        // UltimateEnergyMultiplier — ver comentário lá).
        direitaEnergyGainBonusPercent = PerkState.GetRank(RangerPerkIds.DireitaInstintoCacador) * 10f;

        // #26/#27/#28 — 🔢 PLACEHOLDER, GDD só diz "%/rank" sem valor exato (mesmo critério
        // de vários casos do Barbarian). #30 "Imortal em Combate" é 1 rank, "drasticamente" —
        // valor grande (60%) escolhido na mesma linha.
        shiftDamageReductionPercent = PerkState.GetRank(RangerPerkIds.DireitaPosturaDeCombate) * 10f
            + (PerkState.GetRank(RangerPerkIds.DireitaImortalEmCombate) >= 1 ? 60f : 0f);
        shiftDamageDealtBonusPercent = PerkState.GetRank(RangerPerkIds.DireitaFuriaCurativa) * 15f;
    }

    // Sem Card Framework ainda (Sprint 35) — incremento manual só pra provar o leque nesta sprint.
    [ContextMenu("Debug: +1 Flecha")]
    private void DebugIncreaseArrowCount()
    {
        arrowCount++;
        Debug.Log($"[Ranger] arrowCount = {arrowCount}");
    }

}
