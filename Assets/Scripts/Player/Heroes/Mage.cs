using System.Collections.Generic;
using UnityEngine;

public class Mage : HeroController, ICloneHero
{
    // Ataque primário (GDD Seção 17.3) — GameObject filho, sempre girando pra acompanhar a
    // mira em tempo real (gira aqui no Update(), não dentro do próprio filho), dispara sua
    // própria animação de fogo no Animation Event do cast do Mage.
    [Header("Ataque primário — trigger rotacionando (GDD Seção 17.3)")]
    [SerializeField] private Transform attackHitboxPivot;
    [SerializeField] private MageAttackHitbox attackHitbox;
    [SerializeField] private float attackDamageMultiplier = 1f; // 🔢 ajustável
    // Upgrade futuro — aumenta a ÁREA do fogo (escala o GameObject do próprio
    // MageAttackHitbox, Collider2D incluso) até 2x o tamanho original. 1 = tamanho normal.
    [SerializeField] private float attackHitboxSizeMultiplier = 1f; // 🔢 upgradable — até 2x (ver OnValidate)

    // Ataque com duração (ver PrimaryAttack e os eventos AnimationFire*Event).
    [SerializeField] private float primaryExtraDuration = 0f; // 🔢 segundos extras de fogo (perks antigos) — vira animações inteiras (arredonda pra cima)
    // Tempo de fogo aceso, somado só nos frames com o jogo ATIVO (Update sai cedo na pausa). Antes
    // era Time.time - início: a pausa é só uma flag (GameplayGate, timeScale continua 1), então o
    // tempo pausado contava como duração (revisão final do D9.1). -1 = ainda não acendeu.
    private float fireElapsed = -1f;
    // Ciclos da chama (regra do usuário, ver PrimaryDuration): animações que já passaram do quadro 10, e
    // se a próxima volta do attack_continuous abre um ciclo novo (a última checagem não encerrou).
    private int flameChecks;
    private bool flameAwaitingLoop;
    private System.Func<float> rollFireTickDamage; // cache do delegate (criado 1x, sem alocar por ataque)
    private System.Func<float> fireStatusDpsGetter; // etapa 4 — cache, mesmo critério

    // Etapa 4 — especializações (docs/superpowers/specs/2026-11-24-etapa-4-especializacoes-tags-design.md).
    // Immolation: sem Fênix; a chama do primário também aplica o status Fire (a Ultimate já aplica).
    // Phoenix Pact: com a Fênix; a chama do primário NÃO queima, só a Ultimate.
    public const string SpecImmolation = "mage_immolation";
    public const string SpecPhoenixPact = "mage_phoenix_pact";
    private bool immolation;
    private bool pact; // Rework do Mage (2026-12-14): Phoenix Pact (Fênix = dano)
    private MageEmbers embers; // Brasas da Immolation (filho "MageEmbers")
    private int basePetCount = 1; // PetCount do prefab (fora do Pacto volta a ele)
    private readonly List<PetController> hiddenPhoenixes = new(); // Renascer: Fênix escondidas durante o teleporte

    [Header("Ultimate — bola de fogo em ângulo livre (GDD Seção 17.3)")]
    [SerializeField] private GameObject fireballPrefab; // precisa ter MageFireball
    [SerializeField] private float ultimateDamageMultiplier = 4f; // 🔢 GDD: "4x o dano do Mage" de impacto
    [SerializeField] private float ultimateTrailDamageMultiplier = 0.5f; // 🔢 GDD: "0,5x o dano do Mage por segundo" no rastro
    [SerializeField] private float fireStatusDamageMultiplier = 0.5f; // 🔢 "metade do dano do Mage por segundo" no status Fire — passível de nerf
    // Controlador decide TUDO sobre a bola de fogo e repassa pro prefab em cada Launch() —
    // ver comentário no topo do MageFireball.cs.
    [SerializeField] private float fireballFlightSpeed = 8f; // 🔢 ajustável
    [SerializeField] private float fireballMaxTravelDistance = 4f; // 🔢 "distância curta" — ajustável
    [SerializeField] private float fireballExplosionRadius = 1.2f; // 🔢 ajustável
    [SerializeField] private float fireballGroundedDuration = 30f; // GDD: 30s
    [SerializeField] private float fireballGroundedTickInterval = 1f; // 🔢 ajustável
    [SerializeField] private float fireballGroundedRadius = 1.5f; // 🔢 raio da área depois da explosão, maior que o de impacto
    [SerializeField] private float fireballFireStatusDuration = 3f; // 🔢 passível de nerf/buff
    // Upgrade futuro — aumenta o tamanho da bola de fogo (escala o GameObject inteiro: sprite
    // + collider de voo) E a área real de impacto/rastro no chão (fireballExplosionRadius/
    // fireballGroundedRadius acima já escalam junto dentro do MageFireball, puxando pelo
    // transform.localScale — ver comentário lá). 1 = tamanho normal, até 3x.
    [SerializeField] private float ultimateSizeMultiplier = 1f; // 🔢 upgradable — até 3x (ver OnValidate)

    // Habilidade Secundária (Shift) — teleporte na direção da mira (GDD Seção 16/17.3).
    // Não cancelável (sem override de CancelSecondaryAbility). 2 estados no Animator
    // (teleport_start -> teleport_end), cada um Blend Tree 2D Freeform Directional de 8
    // pontos (AimX/AimY, mesma técnica do Attack dos monstros Ranged, não o Blend Tree de
    // 4 diagonais dos outros estados de herói). A transição teleport_start -> teleport_end
    // NÃO é automática (Exit Time) — só acontece quando o MageTeleportProjectile termina de
    // viajar (tempo variável, depende da distância), via TeleportArriveTrigger.
    [Header("Habilidade Secundária (Shift) — teleporte")]
    [SerializeField] private GameObject teleportProjectilePrefab; // precisa ter MageTeleportProjectile
    [SerializeField] private float secondaryAbilityMaxRange = 5f; // 🔢 ajustável
    [SerializeField] private float teleportProjectileSpeed = 12f; // 🔢 ajustável — velocidade do trajeto visual
    // Rework do Mage (2026-12-14): explosão da bola de fogo só visual (Vfx_MageExplosion) — Combustão e Renascer/Revoada.
    [SerializeField] private GameObject explosionVfxPrefab;
    // Ícones do Shift (Renascer) e da Ultimate (Revoada) no HUD quando o Mage é Phoenix Pact (null = padrão).
    [SerializeField] private Sprite phoenixShiftIcon;
    [SerializeField] private Sprite phoenixUltIcon;
    private int shownIconSpec = -1;
    // Nome diferente do "spriteRenderer" privado do HeroController de propósito — Unity não
    // aceita 2 campos com o mesmo nome numa cadeia de herança, mesmo sendo private em
    // classes diferentes ("The same field name is serialized multiple times").
    private SpriteRenderer mageSpriteRenderer;

    // Pet (Phoenix) — D9.1 (2026-11-19): quem decide "tem pet / quantos" é o PetSummoner do
    // prefab (hasPet false até o sistema de variantes existir — variante "Familiar"). O Mage só
    // toca a própria animação de invocar (com bloqueio de movimento via isAttacking, igual toda
    // ação real) quando o PetSummoner pedir, e decide os multiplicadores do pet.
    [Header("Pet — Phoenix")]
    [SerializeField] private PetSummoner petSummoner;
    // Upgrade futuro — tamanho e velocidade de ataque do pet, decididos aqui e repassados
    // em Initialize() (mesmo critério do resto do herói: controlador decide, prefab só recebe).
    [SerializeField] private float petSizeMultiplier = 1f; // 🔢 upgradable — sem teto definido ainda
    [SerializeField] private float petActionSpeedMultiplier = 1f; // 🔢 upgradable — sem teto definido ainda

    // Rede de segurança — mesmo padrão do Barbarian/Ranger: se o Animation Event de fim nunca
    // disparar, força o fim da ação em vez de travar isAttacking pra sempre. Também cobre a
    // animação de invocar o pet — se o clipe "SummonPet" real acabar sendo mais longo que
    // este valor, aumente-o (ou dê um tratamento próprio, tipo o isTeleporting do Shift).
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;
    private bool primaryFlameAction; // 2026-12-08: só a chama do primário pode ser "infinita" (MageActionRules)
    private bool ultimateFired;
    private int ultimateUseCount; // Cima #30 Trindade Flamejante — conta a cada UseUltimate(), nunca reseta (a cada 3 usos, "a cada 3", nunca "por dia")
    private bool trindadeFlamejanteEnabled;
    private const float TrindadeFlamejanteSpreadAngleDegrees = 12f; // "ângulos próximos" — 3 projéteis a +-12° do mouse

    // true entre AnimationTeleportDisappearEvent() e OnTeleportProjectileArrived() — exclui
    // o teleporte do timer genérico acima: a viagem do projétil tem duração VARIÁVEL
    // (depende da distância até o mouse), podendo passar do teto de 3s pensado pro golpe
    // único do Attack/Ultimate (mesmo motivo do "!isCamouflaged" do Ranger).
    private bool isTeleporting;

    // ===================== Perks (GDD do Mage) =====================
    // Mesmo critério de Barbarian/Ranger: CentralPerkId por-herói (WorldPerkEffects.Recompute
    // lê isto via HeroController.Instance), valores "de kit" capturados 1x em Awake() ANTES
    // de qualquer RecomputePerkEffects() rodar (senão cada compra multiplicaria em cima do
    // valor JÁ multiplicado da vez anterior, compondo errado), e RecomputePerkEffects()
    // chamado 1x no fim do Awake() (aplica ranks já salvos) e a cada PerkState.TryBuy().
    public override string CentralPerkId => MagePerkIds.Central;

    private float baseAttackDamageMultiplier;
    private float baseAttackHitboxSizeMultiplier;
    private float baseUltimateDamageMultiplier;
    private float baseUltimateTrailDamageMultiplier;
    private float baseFireStatusDamageMultiplier;
    private float baseFireballFlightSpeed;
    private float baseFireballMaxTravelDistance;
    private float baseFireballExplosionRadius;
    private float baseFireballGroundedDuration;
    private float baseFireballGroundedRadius;
    private float baseFireballFireStatusDuration;
    private float baseUltimateSizeMultiplier;
    private float baseSecondaryAbilityMaxRange;
    private float baseTeleportProjectileSpeed;
    private float basePetSizeMultiplier;
    private float basePetActionSpeedMultiplier;

    // ---- Esquerda (Ataque Primário) ----
    private float primaryGroundTrailDamagePercent; // #21 Rastro Flamejante
    private float contagiousFireChancePercent; // #23 Fogo Contagiante
    private float arcaneBreathEnergyPercent; // #26 Fôlego Arcano
    private float vengefulFlameDamagePercent; // #27 Chama Vingativa
    private bool vengefulFlameNextHitPending;
    private float lifestealPercent; // #11 Chama Vital (ex-Muralha de Chamas)
    private bool supernovaEnabled; // #30 Supernova
    private int supernovaCastCounter;
    private float supernovaAccumulatedDamage;
    private float contagiousFireTickTimer;
    private MageFireball activeGroundFirePrimaryPatch; // slot anti-empilhamento do #21

    // ---- Direita (Sobrevivência) ----
    private float residualFlameDamagePercent; // #25 Chama Residual (teleporte)
    private float explosiveLandingPercent; // #26 Pouso Explosivo
    private float vengefulPhoenixDamagePercent; // #27 Fênix Vingativa
    private bool vengefulPhoenixPending;
    private float petDamageMultiplier = 1f;
    private float petCooldownReductionMultiplier = 1f;
    private float petChaseRadiusMultiplier = 1f;
    private bool secondPhoenixEnabled; // #29 Segunda Fênix
    private bool instantTeleportEnabled; // #30 Teleporte Instantâneo
    private MageFireball activeGroundFireTeleportPatch; // slot anti-empilhamento do #25

    // ---- Cima (Ultimate) ----
    private float ultimateGroundTrailDamagePercent; // família #5-7 "Trail damage" (voo)
    private MageFireball activeUltimateFireball;
    private MageFireball activeGroundFireUltimateTrailPatch; // slot anti-empilhamento da família #5-7
    private float ultimateTrailSpawnTimer;
    private const float UltimateTrailSpawnInterval = 0.5f; // 🔢 a cada quanto tempo de voo tenta deixar 1 trilha

#if UNITY_EDITOR
    private void OnValidate()
    {
        attackHitboxSizeMultiplier = Mathf.Clamp(attackHitboxSizeMultiplier, 1f, 3f);
        ultimateSizeMultiplier = Mathf.Clamp(ultimateSizeMultiplier, 1f, 3f);
        petSizeMultiplier = Mathf.Max(1f, petSizeMultiplier);
        petActionSpeedMultiplier = Mathf.Max(1f, petActionSpeedMultiplier);
    }
#endif

    protected override void Awake()
    {
        base.Awake();
        mageSpriteRenderer = GetComponent<SpriteRenderer>();
        var embersGo = new GameObject("MageEmbers");
        embersGo.transform.SetParent(transform, false);
        embers = embersGo.AddComponent<MageEmbers>();
        embers.BurnDps = PrimaryFireStatusDps;
        embers.Cap = () => MageSpecRules.EmberCap(HeroController.Cards.Sum(CardAbility.None, CardStat.EmberCap));
        if (petSummoner != null) basePetCount = petSummoner.PetCount;

        baseAttackDamageMultiplier = attackDamageMultiplier;
        baseAttackHitboxSizeMultiplier = attackHitboxSizeMultiplier;
        baseUltimateDamageMultiplier = ultimateDamageMultiplier;
        baseUltimateTrailDamageMultiplier = ultimateTrailDamageMultiplier;
        baseFireStatusDamageMultiplier = fireStatusDamageMultiplier;
        baseFireballFlightSpeed = fireballFlightSpeed;
        baseFireballMaxTravelDistance = fireballMaxTravelDistance;
        baseFireballExplosionRadius = fireballExplosionRadius;
        baseFireballGroundedDuration = fireballGroundedDuration;
        baseFireballGroundedRadius = fireballGroundedRadius;
        baseFireballFireStatusDuration = fireballFireStatusDuration;
        baseUltimateSizeMultiplier = ultimateSizeMultiplier;
        baseSecondaryAbilityMaxRange = secondaryAbilityMaxRange;
        baseTeleportProjectileSpeed = teleportProjectileSpeed;
        basePetSizeMultiplier = petSizeMultiplier;
        basePetActionSpeedMultiplier = petActionSpeedMultiplier;

        if (attackHitbox != null) attackHitbox.transform.localScale = Vector3.one * attackHitboxSizeMultiplier;

        // Aplica de cara qualquer rank já comprado/salvo (Continue Game, ou reabrir a Loja
        // depois de já ter comprado algo nesta run) — mesmo motivo/mesmo padrão do Barbarian/
        // Ranger.
        RecomputePerkEffects();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameEvents.OnDayStart += RequestPetCheck;
        GameEvents.OnEnemyDiedWithDot += OnEnemyDiedWithDot;
        GameEvents.OnHeroSpawned += ResetHudIcons;
    }

    // O HUD volta aos ícones padrão a cada herói novo; o Mage reaplica os do Pacto no próximo Update.
    private void ResetHudIcons(Transform hero) => shownIconSpec = -1;

    private void UpdateHudIcons()
    {
        int want = pact ? 1 : 0;
        if (want == shownIconSpec) return;
        shownIconSpec = want;
        GameEvents.ActionIconOverrideChanged(1, pact ? phoenixShiftIcon : null);
        GameEvents.ActionIconOverrideChanged(2, pact ? phoenixUltIcon : null);
    }

    // Brasas: monstro que morre queimando (Immolation) solta 1 chama orbitando.
    private void OnEnemyDiedWithDot(StatusEffectController status, Vector3 position, bool killedByDot)
    {
        if (!immolation || embers == null || status == null || !status.IsEffectActive(StatusEffectType.Fire)) return;
        embers.Add();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameEvents.OnDayStart -= RequestPetCheck;
        GameEvents.OnEnemyDiedWithDot -= OnEnemyDiedWithDot;
        GameEvents.OnHeroSpawned -= ResetHudIcons;
        RevealPhoenixes();
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;

        base.Update();
        UpdateHudIcons();

        // Gira o pivot todo frame acompanhando a mira em tempo real. D9.1: no primário a mira
        // continua livre (CanAimDuringPrimaryAttack), então o fogo gira com o mouse durante a
        // canalização; nas outras ações RawAimDirection congela (HeroController) e o pivot para junto.
        if (attackHitboxPivot != null)
        {
            float angle = Mathf.Atan2(RawAimDirection.y, RawAimDirection.x) * Mathf.Rad2Deg - 90f;
            attackHitboxPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        // + primaryExtraDuration: o ataque com duração pode passar de maxActionDuration de
        // propósito (mais voltas de fogo) — o timer de segurança só cobre o que sobra.
        if (isAttacking && !isTeleporting)
        {
            actionElapsed += Time.deltaTime;
            int extraCycles = FlameExtraCycles;
            if (MageActionRules.FailsafeExpired(primaryFlameAction, extraCycles, actionElapsed, maxActionDuration, FlameCycleSeconds))
            {
                Debug.LogWarning("[Mage] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
            }
        }

        UpdateUltimateFlyingTrail();
        if (fireElapsed >= 0f && attackHitbox != null && attackHitbox.IsFireActive) fireElapsed += Time.deltaTime;
        UpdatePetSummon();
        UpdateContagiousFire();
        StopFireIfActionCut();
    }

    // D9.1 (2026-11-19, decisão do usuário) — o primário do Mage é um ataque com DURAÇÃO:
    // 1 clique = 1 ataque completo, Attack_Start -> Attack_Continuous (dá voltas enquanto a
    // duração não acabou, bool AttackDurationOver) -> Attack_End, cada um com o gêmeo "_Walk"
    // (ver HeroController.walkableAttackStates). Segurar o botão só dispara o PRÓXIMO ataque
    // (igual aos outros heróis), nunca mexe na duração. O fogo (MageAttackHitbox) só existe
    // dentro do attack_continuous: acende no quadro 1 e vai pro fire_end no quadro 10 da última
    // animação (ver os 2 Animation Events abaixo e PrimaryDuration).
    // Mirar durante o ataque vira o corpo (AimX/AimY -> BlendTree troca a direção no mesmo
    // frame, todas as direções têm o mesmo nº de frames) e gira o fogo (pivot, ver Update()).
    protected override bool CanAimDuringPrimaryAttack => true;

    protected override void PrimaryAttack()
    {
        ApplyAbilityAnimSpeed(CardAbility.Primary); // etapa 4 — volta pro valor base (Shift/Ultimate podem ter acelerado)
        if (isAttacking) return;
        isAttacking = true;
        actionElapsed = 0f; primaryFlameAction = true;
        fireElapsed = -1f;
        if (animator != null) animator.SetBool("AttackDurationOver", false);
        AnimatorTrigger("AttackTrigger");
    }

    // Animation Event, quadro 1 do attack_continuous (parado ou walk). 1ª vez no ataque: acende o fogo
    // (fire_start) e abre o 1º ciclo. Nas voltas seguintes (depois de uma checagem que não encerrou):
    // fecha o ciclo anterior e abre o próximo. Repetições na troca parado <-> walk são ignoradas.
    public void AnimationFireStartEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        if (!isAttacking || attackHitbox == null) return;
        if (attackHitbox.IsFireActive)
        {
            if (!flameAwaitingLoop) return;
            flameAwaitingLoop = false;
            HeroDamage.FlameCycle(continues: true); // catálogo de cartas: cada animação = 1 ataque primário
            BeginFlameCycle(first: false);
            return;
        }
        if (fireElapsed >= 0f) return; // já acendeu (e apagou) neste ataque — não reacende
        fireElapsed = 0f;
        flameChecks = 0;
        flameAwaitingLoop = false;
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário
        rollFireTickDamage ??= RollFireTickDamage;
        fireStatusDpsGetter ??= PrimaryFireStatusDps;
        attackHitbox.transform.localScale = Vector3.one * PrimaryAreaFactor()
            * (1f + CardRunState.NextPrimaryArea); // catálogo de cartas: Relentless Momentum
        attackHitbox.TickHitWeight = 1f / PrimaryDuration.PiecesPerCycle;
        attackHitbox.StartFire(rollFireTickDamage, ActionSpeedMultiplier,
            immolation ? fireStatusDpsGetter : null, BurnSeconds);
        BeginFlameCycle(first: true);
        ApplyPrimaryCastPerks();
    }

    // Clone (carta): uma cópia da chama do primário na frente do clone, virada para o alvo, faz 1 ciclo
    // (1 animação) e some. Mesmo dano por tick do Mage; não conta como ataque primário para as cartas.
    // Tamanho = o do clone (segue Colossus/Titan do herói, mas o Avatar é o do clone).
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        Vector2 dir = target != null ? ((Vector2)(target.transform.position - clone.transform.position)).normalized : clone.Facing;
        CloneFlameBurst(clone.transform.position, dir, Mathf.Abs(clone.transform.lossyScale.x));
    }

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (s.Feral) { SummonFlock(clone.transform.position); return; } // Phoenix Pact: Revoada
        Vector2 aim = target != null ? ((Vector2)(target.transform.position - clone.transform.position)).normalized : clone.Facing;
        if (aim == Vector2.zero) return;
        Sfx.Play(SoundId.MageFireballCast);
        FireUltimateFrom(clone.transform.position, aim);
    }
    public bool CloneShift(CloneSource s, PetController clone) => false; // Tarefa 5 (teleporte não é ofensivo)

    public void CloneFlameBurst(Vector2 origin, Vector2 dir, float scale)
    {
        if (attackHitbox == null || dir == Vector2.zero) return;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        var copy = Instantiate(attackHitbox, origin + dir * attackHitbox.transform.localPosition.y * scale,
            Quaternion.Euler(0f, 0f, angle), HeroController.HerosContainer);
        // A cópia herda o FireLight do original e ganha outro no Awake — fica só o novo (último).
        var lights = copy.GetComponentsInChildren<FireLight>(true);
        for (int i = 0; i < lights.Length - 1; i++) Destroy(lights[i].gameObject);
        copy.transform.localScale = Vector3.one * scale * PrimaryAreaFactor();
        copy.TickHitWeight = 1f / PrimaryDuration.PiecesPerCycle;
        copy.StartFire(RollFireTickDamage, ActionSpeedMultiplier, immolation ? PrimaryFireStatusDps : null, BurnSeconds);
        float frame = FlameCycleSeconds / PrimaryDuration.CycleFrames;
        float damageEnd = (PrimaryDuration.DamageStartFrame(true) + PrimaryDuration.DamageFrames(true, true)) * frame;
        copy.BeginCycle(PrimaryDuration.DamageStartFrame(true) * frame, PrimaryDuration.DamageFrames(true, true) * frame);
        StartCoroutine(EndCloneFlame(copy, damageEnd, PrimaryDuration.FireEndFrames * frame));
    }

    private System.Collections.IEnumerator EndCloneFlame(MageAttackHitbox copy, float damageEnd, float fireEnd)
    {
        yield return new WaitForSeconds(damageEnd);
        if (copy == null) yield break;
        copy.EndFire(fireEnd);
        yield return new WaitForSeconds(fireEnd + 0.1f);
        if (copy != null) Destroy(copy.gameObject);
    }

    // Parte de dano desta animação (fire_continuous) dividida em 3 pedaços — ver PrimaryDuration.
    private void BeginFlameCycle(bool first)
    {
        float frame = FlameCycleSeconds / PrimaryDuration.CycleFrames;
        bool last = PrimaryDuration.IsLastCycle(flameChecks, FlameExtraCycles);
        attackHitbox.BeginCycle(PrimaryDuration.DamageStartFrame(first) * frame, PrimaryDuration.DamageFrames(first, last) * frame);
    }

    // Animation Event, início do quadro 10 do attack_continuous — se a duração acabou, o fogo vai pro
    // fire_end (quadros 10-12, sem dano) e o corpo termina esta animação e vai pro Attack_End. Senão,
    // mais uma animação inteira (o ciclo novo abre no quadro 1 da próxima volta).
    public void AnimationFireDurationCheckEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        if (fireElapsed < 0f || attackHitbox == null || !attackHitbox.IsFireActive) return;
        flameChecks++;
        bool ends = PrimaryDuration.ShouldEnd(flameChecks, FlameExtraCycles, IsAttackHeld);
        if (!ends) { flameAwaitingLoop = true; return; }
        HeroDamage.FlameCycle(continues: false); // catálogo de cartas: fecha o último ciclo
        // Garantia: o fogo nunca passa do corpo — some no máximo quando os 3 quadros do corpo acabam.
        attackHitbox.EndFire(PrimaryDuration.FireEndFrames * FlameCycleSeconds / PrimaryDuration.CycleFrames);
        if (animator != null) animator.SetBool("AttackDurationOver", true);
    }

    // Shift no meio da chama: o Shift religa isAttacking no mesmo quadro, então o StopFireIfActionCut abaixo
    // nunca via o corte e o fogo seguia aceso o teleporte inteiro (bug real, 2026-12-10). Apaga na hora e
    // fecha o ciclo aberto (cartas que contam ataques do primário).
    protected override void OnPrimaryCutByShift()
    {
        flameAwaitingLoop = false;
        if (attackHitbox != null && attackHitbox.IsFireActive)
        {
            HeroDamage.FlameCycle(continues: false);
            attackHitbox.EndFire();
        }
        if (animator != null) animator.SetBool("AttackDurationOver", true);
    }

    // Ação cortada por fora (Prisão, morte — o HeroController zera isAttacking) com o fogo
    // aceso: apaga, senão ele continuaria causando dano sem o Mage estar atacando.
    private void StopFireIfActionCut()
    {
        if (isAttacking || attackHitbox == null || !attackHitbox.IsFireActive) return;
        attackHitbox.EndFire();
    }

    // Dano de 1 tick do fogo — regra do usuário: cada animação (ciclo) dá o dano do Mage naquele momento,
    // dividido em 3 ticks (1 por pedaço). O crítico é sorteado no HeroDamage.Direct.
    private float RollFireTickDamage() => FlameCycleDamage() / PrimaryDuration.PiecesPerCycle;

    // Dano de 1 animação inteira da chama (também mostrado no tooltip do HUD).
    private float FlameCycleDamage() => stats.damage * attackDamageMultiplier * HeroController.CentralDamageMultiplier
        * MageSpecRules.HitShare(immolation, pact) // rework (2026-12-14): Immolation 40%, Pacto 50%
        * HeroController.Cards.Get(CardAbility.Primary, CardStat.Damage);

    // Tamanho da chama: perks + carta de área do primário (+ loja, dentro do Get).
    private float PrimaryAreaFactor() => attackHitboxSizeMultiplier * HeroController.Cards.Get(CardAbility.Primary, CardStat.Area);

    // Duração real de 1 ciclo da chama (clipe attack_continuous ÷ velocidade de ação). 1 s se não achar o clipe.
    private float flameClipSeconds = -1f;
    public float FlameCycleSeconds
    {
        get
        {
            if (flameClipSeconds < 0f)
            {
                flameClipSeconds = 1f;
                var anim = animator != null ? animator : GetComponent<Animator>();
                var ctrl = anim != null ? anim.runtimeAnimatorController : null;
                if (ctrl != null)
                    foreach (var clip in ctrl.animationClips)
                        if (clip != null && clip.name.StartsWith("attack_continuous")) { flameClipSeconds = clip.length; break; }
            }
            return flameClipSeconds / Mathf.Max(0.01f, ActionSpeedMultiplier);
        }
    }

    // Animações extras: Lasting Flames (+1 por nível; nível 10 = infinito) + perks antigos em segundos.
    private int FlameExtraCycles
    {
        get
        {
            int level = Mathf.RoundToInt(HeroController.Cards.Sum(CardAbility.Primary, CardStat.FlameDuration));
            int cycles = PrimaryDuration.ExtraCycles(level);
            if (cycles == PrimaryDuration.Infinite) return cycles;
            return cycles + Mathf.CeilToInt(primaryExtraDuration / Mathf.Max(0.01f, FlameCycleSeconds) - 0.001f);
        }
    }

    // Fire aplicado pela chama (Immolation): mesma fórmula do Fire da bola de fogo + a carta de dano
    // do primário. O Mage não tem buff de Shift, então o valor congelado é sempre o atual.
    private float PrimaryFireStatusDps()
        => stats.damage * BurnMultiplier * HeroController.CentralDamageMultiplier
            * HeroController.Cards.Get(CardAbility.Primary, CardStat.Damage);

    // Rework do Mage (2026-12-14): a Immolation queima 100% do dano/s por 4 s (passada de DoT); o resto segue o de antes.
    private float BurnMultiplier => immolation ? MageSpecRules.BurnPerSecond : fireStatusDamageMultiplier;
    private float BurnSeconds => immolation ? MageSpecRules.BurnSeconds : fireballFireStatusDuration;

    // Perks "por ataque" do primário (saem no D9.6 com o sistema de perks) — 1x quando o fogo
    // acende. Os perks "por hit" (Queimadura Residual, Eco, Impacto Explosivo, Rajada Dupla)
    // ficaram sem efeito: não combinam com dano por tick e o usuário não testa com perks.
    private void ApplyPrimaryCastPerks()
    {
        float critMultiplier = HeroController.RollCritMultiplier(HeroController.PrimaryCritChance);
        // Bug real reportado pelo usuário: perk Central comprado, vida máx. subiu (EffectiveMaxHealth
        // já é genérico em HeroController), mas o DANO ficou igual — Barbarian/Ranger multiplicam
        // HeroController.CentralDamageMultiplier em toda fórmula de dano própria, o Mage nunca tinha
        // isso em lugar nenhum (nem aqui, nem na Ultimate, nem nas trilhas de fogo).
        float damage = stats.damage * attackDamageMultiplier * HeroController.CentralDamageMultiplier * critMultiplier;

        // #27 "Chama Vingativa" — bônus consumido aqui (no disparo em si, não no hit), mesmo
        // critério do "Ataque Furtivo" do Ranger.
        if (vengefulFlameNextHitPending)
        {
            damage *= 1f + vengefulFlameDamagePercent / 100f;
            vengefulFlameNextHitPending = false;
        }

        // #11 "Chama Vital" — cura % do dano do golpe, aplicado no disparo (mesma granularidade
        // de Fôlego Arcano logo abaixo — não depende de quantos inimigos o hitbox realmente
        // acertou, é sobre a AÇÃO em si).
        if (lifestealPercent > 0f) using (StatSource.Push(StatSource.Perk)) Heal(damage * lifestealPercent / 100f);

        // #26 "Fôlego Arcano" — ganho de Energia por hit, independente de abate.
        GainEnergyPercentOfMax(arcaneBreathEnergyPercent);

        // #21 "Rastro Flamejante" — trilha no chão no ponto do hit, 1 instância por vez (ver
        // TrySpawnGroundFirePatch).
        if (primaryGroundTrailDamagePercent > 0f)
        {
            float trailDps = stats.damage * HeroController.CentralDamageMultiplier * primaryGroundTrailDamagePercent / 100f;
            TrySpawnGroundFirePatch(() => activeGroundFirePrimaryPatch, v => activeGroundFirePrimaryPatch = v, attackHitboxPivot != null ? attackHitboxPivot.position : transform.position, trailDps, 0.5f);
        }

        // #30 "Supernova" — acumula o dano de cada cast; a cada 10, explode o acumulado dos 9
        // anteriores numa área ao redor do Mage.
        if (supernovaEnabled)
        {
            supernovaCastCounter++;
            if (supernovaCastCounter >= 10)
            {
                supernovaCastCounter = 0;
                var results = Physics2D.OverlapCircleAll(transform.position, 3f);
                var targets = new System.Collections.Generic.List<EnemyController>();
                EnemyController.CollectDistinct(results, results.Length, targets);
                using (StatSource.Push(StatSource.Perk)) foreach (var enemy in targets) enemy.TakeDamage(supernovaAccumulatedDamage, isDirectPlayerHit: false);
                supernovaAccumulatedDamage = 0f;
            }
            else
            {
                supernovaAccumulatedDamage += damage;
            }
        }
    }

    // Animation Event, no fim do clipe de cast — só aqui o cooldown real começa a contar
    // (Seção 53 do GDD).
    public void AnimationAttackEndEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        isAttacking = false;
        isAttackResolving = false;
    }

    // isAttacking agora é checado por CanUseUltimate() (HeroController), antes de gastar
    // energia — não precisa mais desse "return" aqui dentro, virado tarde demais pra impedir
    // o gasto.
    protected override bool CanUseUltimate() => !isAttacking;
    // Ultimate por clone (2026-12-11): um clone parado faz a Ultimate; o herói não para. Bola de fogo = mirada.
    protected override bool UltimateByClone => true;
    protected override bool UltimateCloneIsArea => false;
    protected override void OnUltimateCloneCast() => ultimateUseCount++;

    protected override void UseUltimate()
    {
        ApplyAbilityAnimSpeed(CardAbility.Ultimate); // etapa 4 — carta "Quick Cast"
        isAttacking = true;
        actionElapsed = 0f; primaryFlameAction = false;
        ultimateFired = false;
        ultimateUseCount++;
        AnimatorTrigger("UltimateTrigger");
    }

    // Animation Event, no frame exato em que a bola de fogo sai. Nasce da posição do próprio
    // Mage — sem pontos fixos de lançamento, já que a mira é livre (mouse), não travada nas
    // 8 direções; trajetória = ângulo livre exato (RawAimDirection) — única exceção do MVP
    // entre os projéteis retos (GDD Seção 17.3).
    public void AnimationUltimateLaunchEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        if (ultimateFired) return;
        ultimateFired = true;
        Sfx.Play(SoundId.MageFireballCast); // sistema de som
        FireUltimateFrom(transform.position, RawAimDirection);
    }

    // A bola de fogo da ultimate saindo de `origin` rumo a `aim` (herói ou clone — CloneSource.Current diz quem). A
    // Trindade ("a cada 3 usos") e a trilha rastreada são só do herói.
    private void FireUltimateFrom(Vector2 origin, Vector2 aim)
    {
        bool self = CloneSource.Current == null;
        if (fireballPrefab == null) return;

        // Catálogo de cartas: o crítico é sorteado no HeroDamage.Direct, por inimigo da explosão.
        float impactDamage = FireballImpactDamage();
        float trailDamagePerTick = stats.damage * ultimateTrailDamageMultiplier * HeroController.CentralDamageMultiplier;
        float fireStatusDamagePerSecond = stats.damage * BurnMultiplier * HeroController.CentralDamageMultiplier
            * HeroController.Cards.Get(CardAbility.Ultimate, CardStat.Damage); // etapa 4 — DOT segue o ataque inicial
        // Explosão e área no chão escalam junto com o tamanho da bola de fogo — valor FINAL
        // (já multiplicado) calculado aqui, não dentro do MageFireball (ver comentário lá
        // sobre circleCollider.radius precisar compensar a escala do GameObject).
        float explosionRadius = fireballExplosionRadius * UltimateAreaFactor();
        float groundedRadius = fireballGroundedRadius * UltimateAreaFactor();

        bool trindade = self && trindadeFlamejanteEnabled && ultimateUseCount % 3 == 0;

        // Ultimate em Leque (carta, 2026-12-10): +1 bola por nível, 15° entre elas, todas com dano cheio. Na
        // vez da Trindade, as 2 extras dela entram no mesmo leque. Só a bola do meio deixa a trilha.
        int fanExtra = FireballCount() - 1;
        if (fanExtra > 0)
        {
            var offsets = UltimateCardRules.FanOffsets(1 + fanExtra + (trindade ? 2 : 0), UltimateCardRules.MageFanSpacing);
            for (int i = 0; i < offsets.Length; i++)
                SpawnUltimateFireball(origin, RotateDirection(aim, offsets[i]),
                    impactDamage, trailDamagePerTick, fireStatusDamagePerSecond, explosionRadius, groundedRadius, trackForTrail: self && i == offsets.Length / 2);
            return;
        }

        // Cima #30 "Trindade Flamejante" — a cada 3 usos da Ultimate (nunca reseta por dia),
        // sai 1 projétil extra pra cada lado (ângulos próximos), TODOS com dano cheio (nenhuma
        // divisão entre eles — "full damage" na descrição do perk).
        if (trindade)
        {
            SpawnUltimateFireball(origin, RotateDirection(aim, -TrindadeFlamejanteSpreadAngleDegrees),
                impactDamage, trailDamagePerTick, fireStatusDamagePerSecond, explosionRadius, groundedRadius, trackForTrail: false);
            SpawnUltimateFireball(origin, aim,
                impactDamage, trailDamagePerTick, fireStatusDamagePerSecond, explosionRadius, groundedRadius, trackForTrail: true);
            SpawnUltimateFireball(origin, RotateDirection(aim, TrindadeFlamejanteSpreadAngleDegrees),
                impactDamage, trailDamagePerTick, fireStatusDamagePerSecond, explosionRadius, groundedRadius, trackForTrail: false);
        }
        else
        {
            SpawnUltimateFireball(origin, aim,
                impactDamage, trailDamagePerTick, fireStatusDamagePerSecond, explosionRadius, groundedRadius, trackForTrail: self);
        }
    }

    // Contas da bola de fogo, compartilhadas com o tooltip do HUD.
    private float FireballImpactDamage() => stats.damage * ultimateDamageMultiplier * HeroController.CentralDamageMultiplier
        * HeroController.Cards.Get(CardAbility.Ultimate, CardStat.Damage);
    // Explosão e área no chão: tamanho da bola (perks) × carta de área da Ultimate × Colossus (etapa 4).
    private float UltimateAreaFactor() => ultimateSizeMultiplier * HeroController.Cards.Get(CardAbility.Ultimate, CardStat.Area) * HeroController.CardAttackSizeFactor;
    // 1 bola + Ultimate em Leque (a Trindade soma 2 só a cada 3 usos — fora da conta fixa).
    private int FireballCount() => 1 + Mathf.RoundToInt(HeroController.Cards.Sum(CardAbility.Ultimate, CardStat.ProjectileCount));

    public override void DescribeSkill(int slot, List<SkillStatLine> lines)
    {
        bool comma = Loc.UsesDecimalComma;
        if (slot == 0)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(FlameCycleDamage())));
            lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(PrimaryAreaFactor())));
            int extra = FlameExtraCycles; // chama = 1 animação + Lasting Flames (nível 10 = enquanto segurar)
            lines.Add(new SkillStatLine(UiStrings.SkillDuration, extra == PrimaryDuration.Infinite ? "∞"
                : SkillTooltipRules.Seconds((1 + extra) * FlameCycleSeconds, comma)));
            if (immolation) // queima nova (100% do dano/s)
                lines.Add(new SkillStatLine(UiStrings.SkillDamagePerSecond, LargeNumberFormatter.Format(PrimaryFireStatusDps())));
        }
        else if (slot == 1 && immolation) // Combustão: raio e multiplicador do que faltava da queima
        {
            lines.Add(new SkillStatLine(UiStrings.SkillArea, MageSpecRules.CombustionRadius.ToString("0")));
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, SkillTooltipRules.Percent(
                MageSpecRules.CombustionMultiplier(HeroController.Cards.Sum(CardAbility.None, CardStat.CombustionDamage)))));
        }
        else if (slot == 1 && pact) // Renascer: explosão por Fênix
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(PhoenixBlastDamage())));
            lines.Add(new SkillStatLine(UiStrings.SkillArea, MageSpecRules.RebirthRadius.ToString("0")));
        }
        else if (slot == 2 && pact) // Revoada
        {
            lines.Add(new SkillStatLine(UiStrings.SkillCount, MageSpecRules.Flock(HeroController.Cards.Sum(CardAbility.None, CardStat.FlockCount)).ToString()));
            lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(MageSpecRules.FlockSeconds, comma)));
        }
        else if (slot == 2)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(FireballImpactDamage())));
            lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(UltimateAreaFactor())));
            lines.Add(new SkillStatLine(UiStrings.SkillCount, FireballCount().ToString()));
        }
        base.DescribeSkill(slot, lines);
    }

    private void SpawnUltimateFireball(Vector2 origin, Vector2 direction, float impactDamage, float trailDamagePerTick, float fireStatusDamagePerSecond,
        float explosionRadius, float groundedRadius, bool trackForTrail)
    {
        var obj = HeroProjectilePool.Spawn(fireballPrefab, origin, HeroController.HerosContainer); // fila de projéteis
        obj.transform.localScale = Vector3.one * ultimateSizeMultiplier;
        var fireball = obj.GetComponent<MageFireball>();
        if (fireball == null) return;

        fireball.Launch(direction, impactDamage, trailDamagePerTick, fireStatusDamagePerSecond,
            fireballFlightSpeed, fireballMaxTravelDistance, explosionRadius, fireballGroundedDuration, fireballGroundedTickInterval, groundedRadius, BurnSeconds);
        fireball.SetShatter(UltimateCardRules.ShatterPercent(HeroController.Cards.Level(CardAbility.Ultimate, CardStat.UltimateShatter))); // Ultimate Estilhaçada

        if (trackForTrail)
        {
            // Cima #5-7 "Trail damage" — 1 trilha ativa por vez (mesmo critério de sempre);
            // com Trindade Flamejante, só a bola central (ângulo original) é rastreada.
            activeUltimateFireball = fireball;
            ultimateTrailSpawnTimer = 0f;
        }
    }

    private static Vector2 RotateDirection(Vector2 direction, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    // Enquanto a bola de fogo da Ultimate estiver voando, deixa mini trilhas de fogo pelo
    // caminho (Cima #5-7, família "Trail damage") — 1 trilha ativa por vez (mesmo critério de
    // TrySpawnGroundFirePatch), a próxima só nasce quando a anterior acabar.
    private void UpdateUltimateFlyingTrail()
    {
        if (activeUltimateFireball == null) return;
        if (!activeUltimateFireball.IsFlying)
        {
            activeUltimateFireball = null;
            return;
        }
        if (ultimateGroundTrailDamagePercent <= 0f) return;

        ultimateTrailSpawnTimer += Time.deltaTime;
        if (ultimateTrailSpawnTimer < UltimateTrailSpawnInterval) return;
        ultimateTrailSpawnTimer = 0f;

        float trailDps = stats.damage * HeroController.CentralDamageMultiplier * 0.5f * (1f + ultimateGroundTrailDamagePercent / 100f);
        TrySpawnGroundFirePatch(() => activeGroundFireUltimateTrailPatch, v => activeGroundFireUltimateTrailPatch = v, activeUltimateFireball.transform.position, trailDps, 0.5f * ultimateSizeMultiplier);
    }

    // Animation Event, no fim do clipe de ultimate.
    public void AnimationUltimateEndEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        isAttacking = false;
    }

    // Imune a dano a viagem INTEIRA do teleporte (teleport_start + voo do projétil +
    // teleport_end), não só enquanto isTeleporting — um Slime de contato ou um golpe que já
    // estava a caminho não pode contar enquanto o Mage está sumindo/viajando/reaparecendo.
    protected override bool IsDamageImmune => isUsingSecondaryAbility;

    // Bloqueia tudo (isAttacking, mesma regra do Ranger) — não cancelável, roda até o fim.
    // Auto Play — a chama alcança ~4,5 (hitbox 3,74 de altura a 0,7 do centro), cresce com o tamanho do ataque;
    // cercado, teleporta pro ponto do alcance com MENOS monstros em volta (AutoPlayRules.SafestDirection),
    // desempatando pela fuga do grupo.
    // 2026-12-10 (usuário): cresce junto com a chama (área do Primário + tamanho do corpo).
    protected override float AutoPlayPrimaryRange =>
        AutoPlayRules.MagePrimaryRange(attackHitboxSizeMultiplier, HeroController.Cards.Get(CardAbility.Primary, CardStat.Area), Mathf.Abs(transform.localScale.x));
    protected override float AutoPlayAimTurnSpeed => AutoPlayRules.MageTurnDegreesPerSecond; // chama gira, não pula
    protected override bool AutoPlayWantsShift() => immolation
        ? AutoPlayRules.MageWantsCombustion(BurningInReach(out _))
        : AutoPlayRules.MageWantsTeleport(autoScan.SurroundCount);
    protected override Vector2 AutoPlayShiftAim()
    {
        Vector2 pos = transform.position;
        // Immolation: teleporta para o MEIO dos monstros queimando (a Combustão detona em volta da chegada).
        if (immolation && BurningInReach(out var burningCenter) > 0)
            return Vector2.ClampMagnitude(burningCenter - pos, secondaryAbilityMaxRange);
        Vector2 fallback = MoveInput.sqrMagnitude > 0.0001f ? MoveInput.normalized : -RawAimDirection;
        Vector2 escape = AutoPlayRules.EscapeDirection(pos, autoScan.SurroundCenter, fallback);
        return AutoPlayRules.SafestDirection(pos, AutoScanPositions, secondaryAbilityMaxRange, escape) * secondaryAbilityMaxRange;
    }

    // Monstros queimando ao alcance do teleporte (Auto Play da Immolation) e o centro deles.
    private static readonly Collider2D[] reachBuffer = new Collider2D[256];
    private readonly List<EnemyController> reachEnemies = new();
    private int BurningInReach(out Vector2 center)
    {
        center = transform.position;
        int n = Physics2D.OverlapCircle(transform.position, secondaryAbilityMaxRange, ContactFilter2D.noFilter, reachBuffer);
        EnemyController.CollectDistinct(reachBuffer, n, reachEnemies);
        int count = 0; Vector2 sum = Vector2.zero;
        foreach (var e in reachEnemies)
        {
            if (e == null || e.IsDead) continue;
            var status = e.GetComponent<StatusEffectController>();
            if (status == null || !status.IsEffectActive(StatusEffectType.Fire)) continue;
            count++; sum += (Vector2)e.transform.position;
        }
        if (count > 0) center = sum / count;
        return count;
    }

    protected override void UseSecondaryAbility()
    {
        ApplyAbilityAnimSpeed(CardAbility.Shift); // etapa 4 — carta "Swift Blink"
        isAttacking = true;
        actionElapsed = 0f; primaryFlameAction = false;
        // Congela a pose em TeleportAimX/Y — parâmetros PRÓPRIOS do teleporte, separados do
        // AimX/AimY genérico. teleport_start e teleport_end são 2 estados/Blend Trees
        // diferentes; se os dois lessem AimX/AimY direto, nada garante que valem o mesmo nos
        // dois (é só o AimX/AimY "atual" no instante em que o Animator avalia cada um) — com
        // isso aqui, os dois SEMPRE leem o valor travado no instante exato do cast, nunca mudam
        // durante a habilidade inteira (start -> voo -> end).
        if (animator != null)
        {
            animator.SetFloat("TeleportAimX", AimDirection.x);
            animator.SetFloat("TeleportAimY", AimDirection.y);
            // Chegada que sobrou de um teleporte anterior faria o teleport_start pular direto pro
            // teleport_end, antes do evento que solta o projétil — o Mage não sairia do lugar.
            animator.ResetTrigger("TeleportArriveTrigger");
        }
        AnimatorTrigger("SecondaryAbilityTrigger");
    }

    // Animation Event, no ÚLTIMO frame do clipe "teleport_start" (GDD: "no final dessa
    // animação o player irá desaparecer, vai surgir um projétil na direção que ele mirou").
    // O Mage some (sprite desligada) e o projétil nasce na posição atual, na direção e
    // distância já travadas (RawAimDirection/RawAimDistance congelados desde o início do
    // Shift) — o Mage só reaparece quando OnTeleportProjectileArrived() for chamado.
    public void AnimationTeleportDisappearEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        isTeleporting = true;
        Sfx.Play(SoundId.MageTeleport); // sistema de som
        if (pact) HidePhoenixes();
        HeroActionFx.Cloud(transform.position); // poeira na saída (etapa 4 do polimento)
        if (mageSpriteRenderer != null) mageSpriteRenderer.enabled = false;

        // Direita #25 "Chama Residual" — deixa 1 trilha de fogo no ponto de ORIGEM do
        // teleporte, mesmo critério anti-empilhamento de TrySpawnGroundFirePatch.
        if (residualFlameDamagePercent > 0f)
        {
            float trailDps = stats.damage * HeroController.CentralDamageMultiplier * 0.5f * (1f + residualFlameDamagePercent / 100f);
            TrySpawnGroundFirePatch(() => activeGroundFireTeleportPatch, v => activeGroundFireTeleportPatch = v, transform.position, trailDps, 0.5f);
        }

        // Direita #30 "Teleporte Instantâneo" — pula a viagem do projétil inteira, vai direto
        // pro ponto de chegada (mesma regra do teleporte normal: TeleportUtility.ResolveDistance).
        if (instantTeleportEnabled)
        {
            float instantDistance = TeleportUtility.ResolveDistance(transform.position, RawAimDirection, RawAimDistance, secondaryAbilityMaxRange, transform);
            OnTeleportProjectileArrived(transform.position + (Vector3)(RawAimDirection.normalized * instantDistance));
            return;
        }

        // Sem prefab configurado, "chega" na hora, na posição atual — sem isso, o Mage
        // ficaria invisível pra sempre (isTeleporting exclui o timer de segurança genérico
        // de propósito, então não existe outro jeito de sair disso sozinho).
        if (teleportProjectilePrefab == null)
        {
            OnTeleportProjectileArrived(transform.position);
            return;
        }

        // Atravessa obstáculos, mas nunca pousa dentro de um (regra do usuário, 2026-11-27 — TeleportUtility).
        // O projétil não checa colisão durante o voo (ver MageTeleportProjectile), só reporta onde parou.
        float distance = TeleportUtility.ResolveDistance(transform.position, RawAimDirection, RawAimDistance, secondaryAbilityMaxRange, transform);
        var obj = HeroProjectilePool.Spawn(teleportProjectilePrefab, transform.position, HeroController.HerosContainer); // fila de projéteis
        var projectile = obj.GetComponent<MageTeleportProjectile>();
        if (projectile != null) projectile.Launch(RawAimDirection, distance, OnTeleportProjectileArrived, teleportProjectileSpeed);
        else OnTeleportProjectileArrived(transform.position); // prefab sem o script — mesma rede de segurança
    }

    // Callback do MageTeleportProjectile — chamado no instante exato em que ele termina de
    // viajar a distância combinada (GDD: "no final dessa trajetória, o mage irá surgir
    // novamente com a animação teleport_end"). Reaparece na posição real de chegada, não um
    // valor calculado à parte — o projétil É a fonte de verdade de onde o Mage pousa.
    private void OnTeleportProjectileArrived(Vector3 landingPosition)
    {
        isTeleporting = false;
        transform.position = landingPosition;
        HeroActionFx.Cloud(landingPosition); // poeira na chegada (etapa 4 do polimento)
        if (mageSpriteRenderer != null) mageSpriteRenderer.enabled = true;

        // Direita #26 "Pouso Explosivo" — dano de área no ponto de chegada.
        if (explosiveLandingPercent > 0f)
        {
            float landingDamage = stats.damage * attackDamageMultiplier * HeroController.CentralDamageMultiplier * explosiveLandingPercent / 100f;
            var results = Physics2D.OverlapCircleAll(landingPosition, 1.5f);
            var targets = new System.Collections.Generic.List<EnemyController>();
            EnemyController.CollectDistinct(results, results.Length, targets);
            using (StatSource.Push(StatSource.Perk)) foreach (var enemy in targets) enemy.TakeDamage(landingDamage, isDirectPlayerHit: false);
        }

        if (immolation && !isTrapped) Combustion(landingPosition);
        if (pact) { if (isTrapped) RevealPhoenixes(); else RebirthPhoenixes(landingPosition); }

        // Preso (teia/gelo) durante o voo: o Animator está no Trapped e o teleport_end não toca —
        // sem o evento de fim, o Shift (imunidade) nunca acabaria. Encerra aqui, já reaparecido.
        if (isTrapped)
        {
            isAttacking = false;
            isUsingSecondaryAbility = false;
            return;
        }
        AnimatorTrigger("TeleportArriveTrigger");
    }

    // Rework do Mage (2026-12-14) — Combustão (Shift da Immolation): na chegada, todo monstro queimando no raio leva na
    // hora o que faltava da queima ×multiplicador (a queima acaba) e mostra a explosão pequena. Monstro morto pela
    // Combustão conta como "morreu queimando" (a queima já saiu, o evento genérico não veria): brasa. Depois o fogo se
    // espalha para quem está sem queima perto de cada detonado — aplicado só no fim, sem reação em cadeia.
    private readonly List<EnemyController> combustionTargets = new();
    private readonly List<EnemyController> combustionSpread = new();
    private readonly List<EnemyController> spreadScratch = new();
    private void Combustion(Vector2 at)
    {
        var hits = Physics2D.OverlapCircleAll(at, MageSpecRules.CombustionRadius);
        combustionTargets.Clear();
        EnemyController.CollectDistinct(hits, hits.Length, combustionTargets);
        float mult = MageSpecRules.CombustionMultiplier(HeroController.Cards.Sum(CardAbility.None, CardStat.CombustionDamage));
        combustionSpread.Clear();
        int detonated = 0;
        for (int i = 0; i < combustionTargets.Count; i++)
        {
            var enemy = combustionTargets[i];
            if (enemy == null || enemy.IsDead) { combustionTargets[i] = null; continue; }
            var status = enemy.GetComponent<StatusEffectController>();
            if (status == null || !status.IsEffectActive(StatusEffectType.Fire)) { combustionTargets[i] = null; continue; }
            Vector2 p = enemy.transform.position;
            float damage = MageSpecRules.CombustionDamage(status.Detonate(StatusEffectType.Fire), mult);
            Blast(p, 0f, 0f, MageSpecRules.SmallBlastScale);
            if (damage > 0f) using (StatSource.Push(StatSource.Skill(1))) enemy.TakeDamage(damage, isDirectPlayerHit: false);
            if (enemy.IsDead && embers != null) embers.Add();
            detonated++;
            var near = Physics2D.OverlapCircleAll(p, MageSpecRules.SpreadRadius);
            spreadScratch.Clear();
            EnemyController.CollectDistinct(near, near.Length, spreadScratch);
            foreach (var n in spreadScratch) if (n != null && !combustionSpread.Contains(n)) combustionSpread.Add(n);
        }
        if (detonated == 0) return;
        float dps = PrimaryFireStatusDps();
        foreach (var n in combustionSpread)
        {
            if (n == null || n.IsDead || combustionTargets.Contains(n)) continue; // detonado não reacende
            var status = n.GetComponent<StatusEffectController>();
            if (status == null || status.IsEffectActive(StatusEffectType.Fire)) continue;
            status.ApplyStatusEffect(StatusEffectType.Fire, MageSpecRules.BurnSeconds, dps);
        }
    }

    // Rework do Mage (2026-12-14) — Renascer (Shift do Pacto): as Fênix fixas somem num puf quando o Mage some e, na
    // chegada, reaparecem em círculo em volta dele tocando o "Summon"; no meio do Summon cada uma explode (bola de fogo
    // média, RebirthShare × dano da Fênix, sem queima). Sem Fênix viva: chama uma na hora, com a mesma explosão.
    // Interrupção (preso, morte, troca de spec, OnDisable): RevealPhoenixes — voltam onde estão, sem explosão.
    private void HidePhoenixes()
    {
        hiddenPhoenixes.Clear();
        if (petSummoner == null) return;
        foreach (var pet in petSummoner.Pets)
        {
            if (pet == null || pet.IsGone || pet.IsHidden) continue;
            HeroActionFx.Cloud(pet.transform.position);
            pet.Hide();
            hiddenPhoenixes.Add(pet);
        }
    }

    private void RevealPhoenixes()
    {
        foreach (var pet in hiddenPhoenixes) if (pet != null && pet.IsHidden) pet.Reappear(pet.transform.position);
        hiddenPhoenixes.Clear();
    }

    private void RebirthPhoenixes(Vector2 landing)
    {
        hiddenPhoenixes.RemoveAll(p => p == null || p.IsGone);
        if (hiddenPhoenixes.Count == 0)
        {
            if (petSummoner == null) return;
            var fresh = petSummoner.SpawnOne(transform, PetSize, PetActionSpeed, PetDamage, PetCooldown, petChaseRadiusMultiplier);
            if (fresh == null) return;
            Sfx.Play(SoundId.PetPhoenixSummon);
            StartCoroutine(RebirthBlast(fresh));
            return;
        }
        int n = hiddenPhoenixes.Count;
        for (int i = 0; i < n; i++)
        {
            var pet = hiddenPhoenixes[i];
            pet.Reappear(MageSpecRules.RingPoint(landing, i, n, MageSpecRules.RebirthRing));
            StartCoroutine(RebirthBlast(pet));
        }
        hiddenPhoenixes.Clear();
    }

    // Rework do Mage (2026-12-14) — Revoada (Ultimate do Pacto, pelo clone): clarão Fire grande e Flock(n) Fênix
    // temporárias em círculo em volta do clone, cada uma com a explosão no meio do Summon. Duram FlockSeconds.
    public bool IsPhoenixPact => pact;
    private void SummonFlock(Vector2 at)
    {
        LightFlashPool.Flash(at, LightFlashPool.Fire, 4f, 1f, 0.4f);
        Sfx.Play(SoundId.PetPhoenixSummon);
        if (petSummoner == null || petSummoner.PetPrefab == null) return;
        int n = MageSpecRules.Flock(HeroController.Cards.Sum(CardAbility.None, CardStat.FlockCount));
        for (int i = 0; i < n; i++)
        {
            var pet = petSummoner.SpawnTemporary(petSummoner.PetPrefab, transform, MageSpecRules.RingPoint(at, i, n, MageSpecRules.RebirthRing),
                PetSize, PetActionSpeed, PetDamage, PetCooldown, petChaseRadiusMultiplier, MageSpecRules.FlockSeconds, n);
            if (pet != null) StartCoroutine(RebirthBlast(pet));
        }
    }

    private float PhoenixBlastDamage() => stats.damage * HeroController.CentralDamageMultiplier * PetDamage * MageSpecRules.RebirthShare;

    // Explosão no meio do clipe Summon da Fênix (lido 1 quadro depois do Play; sem Summon, 0,25 s).
    private System.Collections.IEnumerator RebirthBlast(PetController pet)
    {
        yield return null;
        float wait = 0.25f;
        var a = pet != null ? pet.GetComponent<Animator>() : null;
        if (a != null)
        {
            var state = a.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("Summon")) wait = Mathf.Max(0f, state.length * 0.5f - Time.deltaTime);
        }
        yield return new WaitForSeconds(wait);
        if (pet == null || pet.IsGone) yield break;
        Blast(pet.transform.position, MageSpecRules.RebirthRadius, PhoenixBlastDamage(), MageSpecRules.MediumBlastScale);
    }

    // Teleporte só termina pelo AnimationTeleportEndEvent (ver HeroController.SecondaryEndsByAnimation).
    private const float TeleportClipsMargin = 4f; // 🔢 folga pros clipes de sumir + reaparecer
    protected override bool SecondaryEndsByAnimation => true;
    protected override float SecondaryAbilityMaxTrip =>
        TeleportClipsMargin + secondaryAbilityMaxRange / Mathf.Max(1f, teleportProjectileSpeed);

    // Prisão no meio do teleporte, ou a animação de fim que nunca chegou. Preso com o projétil ainda
    // voando: deixa ele pousar (OnTeleportProjectileArrived encerra o Shift, ver lá). Fora isso,
    // reaparece onde está e encerra na hora.
    protected override void InterruptSecondaryAbility(bool byTrap)
    {
        if (byTrap && isTeleporting) return;
        RevealPhoenixes();
        if (isTeleporting)
        {
            isTeleporting = false;
            if (mageSpriteRenderer != null) mageSpriteRenderer.enabled = true;
        }
        isAttacking = false;
        isUsingSecondaryAbility = false;
        if (animator != null) animator.ResetTrigger("TeleportArriveTrigger");
    }

    // Rework do Mage (2026-12-14): explosão no ponto `at` — VFX da bola de fogo (escala `scale`), clarão Fire, som e
    // `damage` em quem está no raio (damage <= 0: só visual). burnDps > 0 aplica a queima nova da Immolation.
    private readonly List<EnemyController> blastTargets = new();
    private void Blast(Vector2 at, float radius, float damage, float scale, float burnDps = 0f, float burnSeconds = 0f)
    {
        var vfx = CardVfx.Play(explosionVfxPrefab, at);
        if (vfx != null) vfx.transform.localScale = Vector3.one * scale;
        LightFlashPool.Flash(at, LightFlashPool.Fire, 1.5f * scale + 0.5f, 0.8f, 0.3f);
        Sfx.Play(SoundId.MageFireballExplode);
        if (damage <= 0f && burnDps <= 0f) return;
        var hits = Physics2D.OverlapCircleAll(at, radius);
        blastTargets.Clear();
        EnemyController.CollectDistinct(hits, hits.Length, blastTargets);
        using (StatSource.Push(StatSource.Skill(1)))
            foreach (var enemy in blastTargets)
            {
                if (enemy == null || enemy.IsDead) continue;
                if (damage > 0f) enemy.TakeDamage(damage, isDirectPlayerHit: false);
                if (burnDps > 0f && !enemy.IsDead)
                {
                    var status = enemy.GetComponent<StatusEffectController>();
                    if (status != null) status.ApplyStatusEffect(StatusEffectType.Fire, burnSeconds, burnDps);
                }
            }
    }

    // Animation Event, no fim do clipe "teleport_end".
    public void AnimationTeleportEndEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        isAttacking = false;
        isUsingSecondaryAbility = false;
    }

    // Pede a conferência de pets (início de cada dia, via GameEvents.OnDayStart — e, no futuro,
    // a escolha da variante "Familiar": setar petSummoner.HasPet = true e chamar isto). Pet que
    // já está em jogo continua; só invoca o que falta.
    public void RequestPetCheck()
    {
        if (petSummoner != null) petSummoner.RequestCheck();
    }

    // Todo frame (Update): se o PetSummoner pedir, toca 1 animação de invocar — só com o Mage
    // livre (nunca corta ataque/habilidade). A próxima (se faltar mais de 1 pet) sai quando esta
    // terminar (AnimationSummonPetEndEvent libera isAttacking).
    private void UpdatePetSummon()
    {
        if (petSummoner == null) return;
        bool busy = PetSummonRules.HeroBusy(isAttacking, isUsingSecondaryAbility || isTeleporting, isTrapped, HealthSystem.IsDead(stats.health));
        if (!petSummoner.ShouldStartSummon(busy)) return;
        isAttacking = true;
        actionElapsed = 0f; primaryFlameAction = false;
        AnimatorTrigger("SummonPetTrigger");
    }

    // Animation Event, no meio do clipe de invocação do Mage — a animação do HERÓI conjurando,
    // não a "summon" do próprio pet (essa é dele, tocada sozinha quando ele nasce). 1 pet por
    // invocação. Direita #29 "Segunda Fênix" (perk, sai no D9.6) = ExtraPets: o pet além da
    // quantidade base nasce com metade do dano (GDD: "metade dos stats" = metade do DANO).
    public void AnimationSummonPetEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        if (petSummoner == null) return;
        petSummoner.SpawnOne(transform, PetSize, PetActionSpeed,
            PetDamage, PetCooldown, petChaseRadiusMultiplier); // 2026-12-12: todo pet fixo = dano cheio
        Sfx.Play(SoundId.PetPhoenixSummon);
    }

    // Etapa 4 — cartas do pet (Phoenix Pact): +tamanho, +velocidade de ataque, −cooldown (piso de 0,2).
    // Catálogo de cartas — Primal Bond: +dano (valor da carta), +metade disso em velocidade e tamanho.
    private static float PetBond => HeroController.Cards.Sum(CardAbility.None, CardStat.PetBond);
    private float PetDamage => petDamageMultiplier * (1f + PetBond) * (pact ? MageSpecRules.PhoenixShare : 1f); // Pacto: Fênix = 250%
    private float PetSize => petSizeMultiplier * (1f + HeroController.Cards.Sum(CardAbility.None, CardStat.PetSize)) * (1f + PetBond * 0.5f);
    private float PetActionSpeed => petActionSpeedMultiplier * (1f + HeroController.Cards.Sum(CardAbility.None, CardStat.PetAttackSpeed)) * (1f + PetBond * 0.5f);
    private float PetCooldown => petCooldownReductionMultiplier
        * HeroController.Cards.Remainder(CardAbility.None, CardStat.PetCooldown); // sobre o que sobra (balanceamento ×10)

    protected override void OnCardsChanged()
    {
        if (petSummoner == null) return;
        // Ninho de Fênix (Pacto): +1 Fênix fixa por nível; fora do Pacto, o valor do prefab.
        petSummoner.PetCount = pact ? MageSpecRules.Phoenixes(HeroController.Cards.Sum(CardAbility.None, CardStat.PhoenixCount)) : basePetCount;
        var pets = petSummoner.Pets;
        for (int i = 0; i < pets.Count; i++)
            if (pets[i] != null) pets[i].ApplyMultipliers(PetSize, PetActionSpeed, PetCooldown, PetDamage);
    }

    // Animation Event, no fim do clipe de invocação.
    public void AnimationSummonPetEndEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree
        isAttacking = false;
    }

    // #27 "Chama Vingativa" / Direita #27 "Fênix Vingativa" — consumidos aqui: levar dano
    // arma o bônus do PRÓXIMO hit do primário e dá um boost temporário ao(s) pet(s) vivo(s).
    // base.TakeDamage() primeiro (mesmo critério de qualquer override — ver Ranger), só reage
    // de verdade se o herói continuar vivo depois (sem bônus "póstumo").
    public override void TakeDamage(float amount, bool isDirectPlayerHit = true)
    {
        base.TakeDamage(amount, isDirectPlayerHit);
        if (HealthSystem.IsDead(stats.health)) return;

        if (vengefulFlameDamagePercent > 0f) vengefulFlameNextHitPending = true;

        if (vengefulPhoenixDamagePercent > 0f)
        {
            float duration = 5f; // 🔢 ajustável — "por um tempo curto" (GDD)
            if (petSummoner != null)
                foreach (var pet in petSummoner.Pets) pet.ApplyTemporaryDamageBonus(1f + vengefulPhoenixDamagePercent / 100f, duration);
        }
    }

    // Não chama pet.Disappear() aqui de propósito — não precisa. GDD Deadline 8.1, Seção 3: o
    // herói morto é destruído e reinstanciado por GameplayBootstrap.RespawnHeroFresh(), que já
    // chama PetController.DestroyAll() antes de summonar o pet do herói novo. currentPet desta
    // instância (prestes a ser destruída junto) não precisa de nenhuma limpeza própria.
    protected override void OnHeroDeath()
    {
        // Fogo aceso não pode continuar causando dano com o Mage morto (o Update() do Mage, que
        // apagaria via StopFireIfActionCut, para quando o GameplayGate fecha no reset do mundo).
        if (attackHitbox != null) attackHitbox.EndFire();
        if (embers != null) embers.Clear();
        RevealPhoenixes();

        // Morrer no meio do teleporte (entre a sprite sumir e o projétil chegar) não pode
        // deixar o Mage invisível pra sempre no respawn — o próprio HeroController.OnDeath()
        // já toca o DieTrigger, então a sprite precisa estar de volta pra morte aparecer.
        if (isTeleporting)
        {
            isTeleporting = false;
            if (mageSpriteRenderer != null) mageSpriteRenderer.enabled = true;
        }
    }

    // ===================== Fogo Contagiante (Esquerda #23, perk) =====================
    // Periódico (não por hit) — a cada 1s, pega 1 inimigo em chamas aleatório e tenta
    // espalhar o status pros vizinhos próximos, por chance. Custo de performance aceitável:
    // só roda enquanto o perk estiver comprado (contagiousFireChancePercent > 0) e 1x/segundo,
    // nunca por frame.
    private const float ContagiousFireTickInterval = 1f;
    private const float ContagiousFireSpreadRadius = 2.5f;

    private void UpdateContagiousFire()
    {
        if (contagiousFireChancePercent <= 0f) return;

        contagiousFireTickTimer += Time.deltaTime;
        if (contagiousFireTickTimer < ContagiousFireTickInterval) return;
        contagiousFireTickTimer = 0f;

        var allEnemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        foreach (var source in allEnemies)
        {
            if (source == null) continue;
            var sourceStatus = source.GetComponent<StatusEffectController>();
            if (sourceStatus == null || !sourceStatus.IsEffectActive(StatusEffectType.Fire)) continue;
            if (Random.Range(0f, 100f) >= contagiousFireChancePercent) continue;

            var nearby = Physics2D.OverlapCircleAll(source.transform.position, ContagiousFireSpreadRadius);
            var targets = new System.Collections.Generic.List<EnemyController>();
            EnemyController.CollectDistinct(nearby, nearby.Length, targets);
            foreach (var target in targets)
            {
                if (target == source) continue;
                var targetStatus = target.GetComponent<StatusEffectController>();
                if (targetStatus == null || targetStatus.IsEffectActive(StatusEffectType.Fire)) continue;
                targetStatus.ApplyStatusEffect(StatusEffectType.Fire, fireballFireStatusDuration, stats.damage * fireStatusDamageMultiplier * HeroController.CentralDamageMultiplier);
                break; // 1 alvo novo por fonte por tick, pra não virar reação em cadeia instantânea
            }
        }
    }

    // ===================== Trilhas de fogo — helper compartilhado =====================
    // Usado por Esquerda #21 (Rastro Flamejante), Direita #25 (Chama Residual) e Cima #5-7
    // (Trail damage, no caminho da bola de fogo da Ultimate) — mesmo prefab da Ultimate
    // (fireballPrefab), só que "nasce" já na fase Grounded (MageFireball.LaunchGroundedOnly),
    // em 0.5x de escala (pedido do usuário: "vai ser sumonado várias vezes, então o size tem
    // que ser menor"). Nunca mais de 1 trilha ativa por FONTE ao mesmo tempo (slot guardado
    // em `activeSlot`) — a próxima só nasce quando a atual tiver desaparecido de vez
    // (MageFireball.OnDisappeared), exatamente o cuidado anti-spawn-infinito pedido.
    // getSlot/setSlot em vez de "ref MageFireball" — parâmetro ref não pode ser capturado
    // dentro da lambda de OnDisappeared (CS1628), então o slot é acessado por um par de
    // delegates (cada chamador passa o campo certo via lambda, ver as 3 chamadas acima).
    private void TrySpawnGroundFirePatch(System.Func<MageFireball> getSlot, System.Action<MageFireball> setSlot, Vector3 position, float damagePerSecond, float scale)
    {
        if (getSlot() != null) return;
        if (fireballPrefab == null) return;

        var obj = HeroProjectilePool.Spawn(fireballPrefab, position, HeroController.HerosContainer); // fila de projéteis
        obj.transform.localScale = Vector3.one * scale;
        var patch = obj.GetComponent<MageFireball>();
        if (patch == null) { HeroProjectilePool.Release(obj); return; }

        patch.LaunchGroundedOnly(damagePerSecond, damagePerSecond, fireballGroundedDuration, fireballGroundedTickInterval, fireballGroundedRadius * scale, fireballFireStatusDuration);

        setSlot(patch);
        // Variável local capturada pela lambda — precisa ser a MESMA referência que
        // guardamos no slot, não o campo (que pode já ter mudado quando o callback chegar se
        // ele for reatribuído por outra chamada no meio do caminho). Como só entra aqui com o
        // slot vazio, não há ambiguidade: limpa o slot sempre que ESTA patch específica sumir.
        var spawnedPatch = patch;
        patch.OnDisappeared += () =>
        {
            if (getSlot() == spawnedPatch) setSlot(null);
        };
    }

    // ===================== Recompute (perks) =====================
    public override void RecomputePerkEffects()
    {
        RecomputeEsquerda();
        RecomputeDireita();
        RecomputeCima();
        ReapplyRunSpecialization(); // etapa 4 — a especialização ganha dos perks
    }

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        immolation = spec != null && spec.id == SpecImmolation;
        pact = spec != null && spec.id == SpecPhoenixPact;
        if (!immolation && embers != null) embers.Clear();
        if (!pact && petSummoner != null) petSummoner.ClearTemporaries();
        RevealPhoenixes();
        if (petSummoner != null) petSummoner.HasPet = spec != null && spec.id == SpecPhoenixPact;
        OnCardsChanged(); // dano 250% e Ninho de Fênix valem já nas Fênix vivas
    }

    private void RecomputeEsquerda()
    {
        float damagePercent = PerkState.GetRank(MagePerkIds.EsquerdaChamaArdente) * 8f
            + PerkState.GetRank(MagePerkIds.EsquerdaFogoCrescente) * 15f
            + PerkState.GetRank(MagePerkIds.EsquerdaInfernoPessoal) * 20f
            + PerkState.GetRank(MagePerkIds.EsquerdaCombustaoTotal) * 30f
            + PerkState.GetRank(MagePerkIds.EsquerdaFuriaDasChamas) * 40f
            + PerkState.GetRank(MagePerkIds.EsquerdaChamaAbsoluta) * 25f;
        attackDamageMultiplier = baseAttackDamageMultiplier * (1f + damagePercent / 100f);

        // Pedido do usuário (2026-11-13): não existe "crescer só largura" separado de "crescer
        // só alcance" — só existe UM crescimento, igual o tamanho do pet e da Ultimate (escala
        // as 3 dimensões juntas, nunca x e y separados). As 2 famílias que antes controlavam
        // eixos diferentes (Alcance Ardente/Chama Longa/Fogo Expansivo e Leque de Fogo/Arco
        // Flamejante) agora alimentam o MESMO multiplicador uniforme — mesmo critério de "Dano
        // do Primário" logo acima, que também soma mais de 3 perks num único stat.
        //
        // Rebalanceamento (2026-11-13, pedido do usuário): com as 2 famílias juntas, o máximo
        // batia +310% (4.1x) — mas o teto real do campo é 3x (ver Clamp abaixo), sobrando perk
        // comprado à toa. Muralha de Chamas (o 6º perk, que controlava largura) saiu da soma e
        // virou "Chama Vital" (vida roubada, ver lifestealPercent) — os 5 que restaram foram
        // rebalanceados pra somar EXATAMENTE 200% no rank máximo: 2×(8%×5 ranks) + 2×(12%×3
        // ranks) + 1×(16%×3 ranks, o único capstone que sobrou) = 80+72+48 = 200%.
        float sizePercent = PerkState.GetRank(MagePerkIds.EsquerdaAlcanceArdente) * 8f
            + PerkState.GetRank(MagePerkIds.EsquerdaChamaLonga) * 12f
            + PerkState.GetRank(MagePerkIds.EsquerdaFogoExpansivo) * 16f
            + PerkState.GetRank(MagePerkIds.EsquerdaLequeDeFogo) * 8f
            + PerkState.GetRank(MagePerkIds.EsquerdaArcoFlamejante) * 12f;
        attackHitboxSizeMultiplier = Mathf.Clamp(baseAttackHitboxSizeMultiplier * (1f + sizePercent / 100f), 1f, 3f);
        if (attackHitbox != null) attackHitbox.transform.localScale = Vector3.one * attackHitboxSizeMultiplier;

        // #11 "Chama Vital" (ex-Muralha de Chamas) — vida roubada no ataque primário, 5%/rank.
        lifestealPercent = PerkState.GetRank(MagePerkIds.EsquerdaChamaVital) * 5f;

        float cooldownPercent = PerkState.GetRank(MagePerkIds.EsquerdaConjuracaoRapida) * 5f
            + PerkState.GetRank(MagePerkIds.EsquerdaFluxoArcano) * 8f
            + PerkState.GetRank(MagePerkIds.EsquerdaDominioDoFogo) * 10f;
        SetPrimaryCooldownMultiplier(1f - Mathf.Clamp01(cooldownPercent / 100f));

        float animSpeedPercent = PerkState.GetRank(MagePerkIds.EsquerdaGestoRapido) * 10f
            + PerkState.GetRank(MagePerkIds.EsquerdaFluidezArcana) * 15f
            + PerkState.GetRank(MagePerkIds.EsquerdaPrecisaoFlamejante) * 20f;
        SetActionSpeedMultiplier(1f + animSpeedPercent / 100f);

        float critPercent = PerkState.GetRank(MagePerkIds.EsquerdaFaiscaCritica) * 5f
            + PerkState.GetRank(MagePerkIds.EsquerdaChamaPerfeita) * 8f;
        HeroController.PrimaryCritChance = Mathf.Clamp01(critPercent / 100f);

        primaryGroundTrailDamagePercent = PerkState.GetRank(MagePerkIds.EsquerdaRastroFlamejante) * 10f;
        contagiousFireChancePercent = PerkState.GetRank(MagePerkIds.EsquerdaFogoContagiante) * 10f;
        arcaneBreathEnergyPercent = PerkState.GetRank(MagePerkIds.EsquerdaFolegoArcano) * 5f;
        vengefulFlameDamagePercent = PerkState.GetRank(MagePerkIds.EsquerdaChamaVingativa) * 25f;
        // #29 Chama Eterna virou o primário padrão (D9.1) — perk sem efeito até o D9.6 remover os perks.
        supernovaEnabled = PerkState.GetRank(MagePerkIds.EsquerdaSupernova) > 0;
    }

    private void RecomputeDireita()
    {
        float teleportRangePercent = PerkState.GetRank(MagePerkIds.DireitaSaltoArcano) * 10f
            + PerkState.GetRank(MagePerkIds.DireitaPortalExpandido) * 15f
            + PerkState.GetRank(MagePerkIds.DireitaDistanciaArcana) * 20f
            + PerkState.GetRank(MagePerkIds.DireitaHorizonteMistico) * 30f;
        secondaryAbilityMaxRange = baseSecondaryAbilityMaxRange * (1f + teleportRangePercent / 100f);

        float teleportSpeedPercent = PerkState.GetRank(MagePerkIds.DireitaViagemRapida) * 10f
            + PerkState.GetRank(MagePerkIds.DireitaFluxoInstantaneo) * 15f
            + PerkState.GetRank(MagePerkIds.DireitaVelocidadeArcana) * 20f;
        teleportProjectileSpeed = baseTeleportProjectileSpeed * (1f + teleportSpeedPercent / 100f);

        float shiftCooldownPercent = PerkState.GetRank(MagePerkIds.DireitaRecargaMistica) * 5f
            + PerkState.GetRank(MagePerkIds.DireitaCanalAberto) * 8f
            + PerkState.GetRank(MagePerkIds.DireitaDominioArcano) * 10f;
        SetSecondaryCooldownMultiplier(1f - Mathf.Clamp01(shiftCooldownPercent / 100f));

        float petDamagePercent = PerkState.GetRank(MagePerkIds.DireitaBicoFlamejante) * 10f
            + PerkState.GetRank(MagePerkIds.DireitaGarrasArdentes) * 15f
            + PerkState.GetRank(MagePerkIds.DireitaFuriaDaFenix) * 20f
            + PerkState.GetRank(MagePerkIds.DireitaChamaImortal) * 30f
            + PerkState.GetRank(MagePerkIds.DireitaAvatarDaFenix) * 40f;
        petDamageMultiplier = 1f + petDamagePercent / 100f;

        float petSpeedPercent = PerkState.GetRank(MagePerkIds.DireitaReflexosDaFenix) * 10f
            + PerkState.GetRank(MagePerkIds.DireitaInstintoRapido) * 15f
            + PerkState.GetRank(MagePerkIds.DireitaFuriaInstantanea) * 20f;
        petActionSpeedMultiplier = basePetActionSpeedMultiplier * (1f + petSpeedPercent / 100f);

        float petSizePercent = PerkState.GetRank(MagePerkIds.DireitaFenixMaior) * 5f
            + PerkState.GetRank(MagePerkIds.DireitaFenixGigante) * 10f
            + PerkState.GetRank(MagePerkIds.DireitaFenixColossal) * 15f;
        petSizeMultiplier = basePetSizeMultiplier * (1f + petSizePercent / 100f);

        float petCooldownPercent = PerkState.GetRank(MagePerkIds.DireitaGarrasAgeis) * 10f
            + PerkState.GetRank(MagePerkIds.DireitaFuriaSemPausa) * 15f;
        petCooldownReductionMultiplier = 1f - Mathf.Clamp01(petCooldownPercent / 100f);

        float chaseRadiusPercent = PerkState.GetRank(MagePerkIds.DireitaVinculoEstendido) * 15f;
        petChaseRadiusMultiplier = 1f + chaseRadiusPercent / 100f;

        residualFlameDamagePercent = PerkState.GetRank(MagePerkIds.DireitaChamaResidual) * 10f;
        explosiveLandingPercent = PerkState.GetRank(MagePerkIds.DireitaPousoExplosivo) * 20f;
        vengefulPhoenixDamagePercent = PerkState.GetRank(MagePerkIds.DireitaFenixVingativa) * 25f;
        secondPhoenixEnabled = PerkState.GetRank(MagePerkIds.DireitaSegundaFenix) > 0;
        if (petSummoner != null) petSummoner.HalfDamageExtras = secondPhoenixEnabled ? 1 : 0;
        instantTeleportEnabled = PerkState.GetRank(MagePerkIds.DireitaTeleporteInstantaneo) > 0;

        // Direita #28 "Renascimento" — redesenhado 2026-11-13 (pedido do usuário: a versão
        // antiga, "cura %/rank no respawn em cima de nascer com metade da vida", confundia com
        // o Segunda Chance de Mundo e foi odiada no teste). Virou 1 rank único: ignora 1 morte
        // por dia, igual ao Segunda Chance de Mundo, só que exclusivo do Mage — ver
        // HeroController.HasExclusiveSecondChance (flag própria, empilha com o de Mundo).
        magePhoenixSecondChanceEnabled = PerkState.GetRank(MagePerkIds.DireitaRenascimento) > 0;
    }

    private bool magePhoenixSecondChanceEnabled;
    protected override bool HasExclusiveSecondChance => magePhoenixSecondChanceEnabled;

    private void RecomputeCima()
    {
        float impactDamagePercent = PerkState.GetRank(MagePerkIds.CimaExplosaoArdente) * 8f
            + PerkState.GetRank(MagePerkIds.CimaBolaDeFogoMaior) * 15f
            + PerkState.GetRank(MagePerkIds.CimaInfernoAbsoluto) * 20f
            + PerkState.GetRank(MagePerkIds.CimaCataclismoArcano) * 30f;
        ultimateDamageMultiplier = baseUltimateDamageMultiplier * (1f + impactDamagePercent / 100f);

        float trailDamagePercent = PerkState.GetRank(MagePerkIds.CimaRastroArdente) * 10f
            + PerkState.GetRank(MagePerkIds.CimaChamasPersistentes) * 15f
            + PerkState.GetRank(MagePerkIds.CimaFogoEterno) * 20f;
        ultimateGroundTrailDamagePercent = trailDamagePercent;

        float trailDurationPercent = PerkState.GetRank(MagePerkIds.CimaQueimaduraArcana) * 10f
            + PerkState.GetRank(MagePerkIds.CimaCombustaoInterna) * 15f
            + PerkState.GetRank(MagePerkIds.CimaFogoConsumidor) * 20f;
        fireballGroundedDuration = baseFireballGroundedDuration * (1f + trailDurationPercent / 100f);

        float trailAreaPercent = PerkState.GetRank(MagePerkIds.CimaQueimaduraProlongada) * 15f
            + PerkState.GetRank(MagePerkIds.CimaChamaDuradoura) * 20f;
        fireballGroundedRadius = baseFireballGroundedRadius * (1f + trailAreaPercent / 100f);

        float flightSpeedPercent = PerkState.GetRank(MagePerkIds.CimaVooFlamejante) * 10f
            + PerkState.GetRank(MagePerkIds.CimaProjetilArcano) * 15f
            + PerkState.GetRank(MagePerkIds.CimaVelocidadeInfernal) * 20f;
        fireballFlightSpeed = baseFireballFlightSpeed * (1f + flightSpeedPercent / 100f);

        float maxRangePercent = PerkState.GetRank(MagePerkIds.CimaAlcanceFlamejante) * 10f
            + PerkState.GetRank(MagePerkIds.CimaTrajetoriaLonga) * 15f
            + PerkState.GetRank(MagePerkIds.CimaHorizonteEmChamas) * 20f;
        fireballMaxTravelDistance = baseFireballMaxTravelDistance * (1f + maxRangePercent / 100f);

        float explosionRadiusPercent = PerkState.GetRank(MagePerkIds.CimaBolaMaior) * 5f
            + PerkState.GetRank(MagePerkIds.CimaEsferaFlamejante) * 10f
            + PerkState.GetRank(MagePerkIds.CimaSolPessoal) * 15f;
        fireballExplosionRadius = baseFireballExplosionRadius * (1f + explosionRadiusPercent / 100f);

        float groundFireDamagePercent = PerkState.GetRank(MagePerkIds.CimaChaoEmChamas) * 10f
            + PerkState.GetRank(MagePerkIds.CimaFogoQueNaoApaga) * 15f
            + PerkState.GetRank(MagePerkIds.CimaTerraArrasada) * 20f;
        fireStatusDamageMultiplier = baseFireStatusDamageMultiplier * (1f + groundFireDamagePercent / 100f);

        float chargeRequiredPercent = PerkState.GetRank(MagePerkIds.CimaConjuracaoSuprema) * 5f
            + PerkState.GetRank(MagePerkIds.CimaFluxoExplosivo) * 8f;
        cimaChargeRequiredMultiplier = 1f - Mathf.Clamp01(chargeRequiredPercent / 100f);

        float energyGainPercent = PerkState.GetRank(MagePerkIds.CimaInstintoArcano) * 10f
            + PerkState.GetRank(MagePerkIds.CimaFomeArcana) * 15f;
        cimaEnergyGainBonusPercent = energyGainPercent;

        float ultimateCritPercent = PerkState.GetRank(MagePerkIds.CimaFaiscaDevastadora) * 5f;
        HeroController.UltimateCritChance = Mathf.Clamp01(ultimateCritPercent / 100f);

        // Cima #30 "Trindade Flamejante" — a cada 3 usos da Ultimate, os 3 projéteis saem juntos
        // (ultimateUseCount incrementado em UseUltimate(), checado em AnimationUltimateLaunchEvent).
        trindadeFlamejanteEnabled = PerkState.GetRank(MagePerkIds.CimaTrindadeFlamejante) > 0;
    }

    // UltimateChargeRequiredMultiplier/UltimateEnergyMultiplier já são hooks genéricos do
    // HeroController (mesmo padrão usado pelo Ranger pros perks #15-17/#24-27 equivalentes) —
    // campos próprios aqui só pra não brigar com o resto da classe caso algum dia o Mage
    // ganhe uma 2ª fonte de cada um (nenhuma hoje).
    private float cimaChargeRequiredMultiplier = 1f;
    private float cimaEnergyGainBonusPercent;
    protected override float UltimateChargeRequiredMultiplier => cimaChargeRequiredMultiplier;
    protected override float UltimateEnergyMultiplier => 1f + cimaEnergyGainBonusPercent / 100f;
}
