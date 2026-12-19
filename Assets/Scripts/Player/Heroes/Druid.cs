using System.Collections.Generic;
using UnityEngine;

public class Druid : HeroController, ICloneHero
{
    // ---------- Ataque primário — vinhas (GDD Seção 17.4) ----------
    [Header("Ataque primário — vinhas")]
    [SerializeField] private GameObject vinePrefab;
    [SerializeField] private int vineCount = 1; // 🔢 teto 15, +1 por tier de arma — mesmo padrão placeholder do arrowCount do Ranger (Sprint 17/18), hook de Tier real ainda não existe
    [SerializeField] private float vineSearchRadius = 15f; // 🔢 ajustável
    [SerializeField] private LayerMask enemyLayerMask; // configurar no Inspector = layer dos monstros
    // Controlador decide TUDO sobre a vinha e repassa pro prefab em cada Launch() — ver
    // comentário no topo do Vine.cs.
    [SerializeField] private float vineLifetime = 1.5f; // 🔢 ajustável
    [SerializeField] private float vineHitRadius = 0.5f; // 🔢 ajustável — o "circle trigger pequeno" da GDD Seção 17.4
    private bool vineHitFired;

    // Rede de segurança genérica — mesmo padrão do Barbarian/Ranger. Só vale pras janelas
    // curtas (vinha, garra do Alce, start/end da Coruja); "during" do Alce/Coruja tem teto
    // próprio, mais longo, tratado à parte no Update().
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // ---------- Variante (D9.1, 2026-11-19, decisão do usuário) — 2 heróis em 1 ----------
    // Floresta (isFeral false): humano — vinhas / Coruja / Leaves_Spell (veneno na tela).
    // Feral (isFeral true): urso (Alce no código) PERMANENTE — garra / Rugido / Cabeçada + Ground Crack.
    // A escolha da variante (futuro, dentro do jogo, com o dia rolando) só seta o bool: a
    // mudança é notada sozinha (mesmo critério do PetSummoner) e o Druid se transforma assim que
    // ficar livre. Depois disso, a transformação toca de novo no início de todo dia.
    [Header("Variante (Floresta x Feral)")]
    [SerializeField] private bool isFeral = false; // false até o sistema de variantes existir
    public bool IsFeral
    {
        get => isFeral;
        set => isFeral = value;
    }

    // Etapa 4: a especialização escolhe a forma da run — Verdant Grace = Floresta, Primal Fury = Feral.
    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        DruidFungus.ClearAll(); // fungos não sobrevivem à troca de spec
        if (spec != null) isFeral = DruidRules.FeralFor(spec.id) ?? isFeral;
    }

    // ---------- Forma de urso (Alce no código/sprites) — Feral ----------
    [Header("Forma de urso (Alce) — Feral")]
    [SerializeField] private RuntimeAnimatorController elkAnimatorController; // substitui TODAS as animações durante a forma Alce
    [SerializeField] private float elkMaxHealthMultiplier = 2f; // 🔢 GDD marca como "TBD" — ajustável em teste
    [SerializeField] private float elkDamageMultiplier = 1.5f; // 🔢 GDD: "mais dano", sem número — ajustável
    [SerializeField] private float elkMoveSpeedMultiplier = 1.3f; // 🔢 GDD: "mais velocidade", sem número — ajustável
    [SerializeField] private float elkKnockbackForce = 4f; // 🔢 ajustável, mesmo padrão do Barbarian
    // Upgrade futuro — escala o transform.localScale INTEIRO durante a forma Alce (visual +
    // CapsuleCollider2D, que é definido em espaço LOCAL e já escala junto automaticamente, +
    // as 4 hitboxes de garra, que são filhas e também seguem a escala do pai). Só vale durante
    // o Alce: volta pra 1 (humano) em AnimationElkTransformOutEndEvent/AnimationDieEndEvent.
    [SerializeField] private float elkSizeMultiplier = 1f; // 🔢 upgradable — até 3x (ver OnValidate)
    [Tooltip("Escudo das cartas (cópia do escudo do Paladin) na forma Alce: o sprite do Alce é maior que o humano na mesma célula 32x32.")]
    [SerializeField] private float elkCardShieldScale = 1.5f; // 🔢 ajustável no teste
    protected override float CardShieldVisualScale => isElkForm ? elkCardShieldScale : 1f;
    [SerializeField] private Collider2D elkClawHitboxNE;
    [SerializeField] private Collider2D elkClawHitboxNW;
    [SerializeField] private Collider2D elkClawHitboxSE;
    [SerializeField] private Collider2D elkClawHitboxSW;

    // Corpo do Alce é maior que o humano — o CapsuleCollider2D físico (o mesmo que já existe
    // no Druid, não é um novo componente) muda de tamanho/posição junto com a transformação.
    // Campos próprios em vez de calcular a partir do humano: o corpo do Alce não é
    // necessariamente proporcional (arte própria, silhueta diferente), então cada forma tem
    // seu próprio valor ajustável no Inspector.
    [Header("Collider físico — muda com a forma Alce")]
    [SerializeField] private Vector2 humanColliderOffset;
    [SerializeField] private Vector2 humanColliderSize = new Vector2(1f, 1f); // 🔢 ajustável, tamanho do CapsuleCollider2D na forma humana
    [SerializeField] private Vector2 elkColliderOffset;
    [SerializeField] private Vector2 elkColliderSize = new Vector2(1f, 1f); // 🔢 ajustável, tamanho do CapsuleCollider2D na forma Alce
    // Nome diferente do "bodyCollider" privado do HeroController de propósito — Unity não
    // aceita 2 campos com o mesmo nome numa cadeia de herança, mesmo sendo private em classes
    // diferentes ("The same field name is serialized multiple times").
    private CapsuleCollider2D druidBodyCollider;

    // Os offsets acima (humanColliderOffset/elkColliderOffset) são tunados pra direção E —
    // o Druid tem 2 formas de collider (humana/Alce), então ele não usa o mecanismo genérico
    // da base (AutoFlipBodyCollider = false abaixo), tem o próprio, mas o SINAL que decide
    // E/W é o mesmo da base: DiagonalAimDirection.x (nunca SpriteRenderer.flipX — isso nunca
    // muda em herói nenhum, confirmado lendo os clipes, era a causa real dos projéteis
    // "parando perto, mas não no" Alce). currentBaseOffset guarda a forma ATIVA (humana ou
    // Alce) já sem o sinal do flip, pra reaplicar o espelhamento certo todo frame sem
    // precisar saber em qual forma o Druid está.
    private Vector2 currentBaseOffset;
    private Vector2 currentBaseSize;

    protected override bool AutoFlipBodyCollider => false;

    private RuntimeAnimatorController humanController;
    private bool isElkForm;
    private bool isTransformImmune; // só true durante os clipes de transformar-em/transformar-de-volta
    private float humanMaxHealth, humanDamage, humanMoveSpeed;
    public override float BaseMoveSpeed => humanMoveSpeed > 0f ? humanMoveSpeed : stats.moveSpeed; // alce muda stats.moveSpeed
    private bool elkClawHitFired;
    private readonly List<EnemyController> elkClawTargets = new();

    // ---------- Habilidade Secundária (Shift) — transformação em Coruja (GDD Seção 16/17.4) ----------
    [Header("Habilidade Secundária (Shift) — Coruja")]
    [SerializeField] private float owlDuration = 5f; // 🔢 mesmo teto da camuflagem do Ranger (5 s). Era 10 s: com a carta de duração passava de 20 s contra 4 s de recarga e o Druid ficava imune quase o tempo todo (análise 2026-12-13)
    private bool isOwlForm; // só true na fase "during"
    [SerializeField] private GameObject fungusPrefab; // rework 2026-12-14: fungos da Coruja (Verdant)
    [SerializeField] private float fungusHopSpeed = 4f; // 🔢 velocidade do pulo do fungo
    private float fungusTimer;
    private float owlElapsed;

    // ---------- ULTIMATE do Feral — Cabeçada (era o Shift do Alce até o D9.1) ----------
    // Pose trava numa das 4 diagonais (DiagonalAimX/Y, já travado pela base antes de chamar
    // este método), mas a trajetória real da carga segue a mira livre (RawAimDirection), mesmo
    // critério da Cambalhota do Rogue. No fim, deixa um Ground Crack no chão (ver Dr4).
    [Header("Ultimate (Feral) — Cabeçada: impulso forte + freada + dano em área")]
    [SerializeField] private CircleCollider2D elkHeadbuttHitbox; // trigger circular dedicado — ver AnimationElkHeadbuttHitEvent
    [SerializeField] private float elkHeadbuttLaunchSpeed = 32f; // 🔢 ajustável — rápido o bastante pra cobrir elkHeadbuttMaxRange inteiro antes do frame de freio da animação
    // Rework (2026-10-30, pedido do usuário) — não é mais distância fixa: vai até a posição do
    // mouse (RawAimDistance), com este teto — mesmo critério do teleporte do Assassin/Mage. Mouse
    // perto = o Alce para logo ali; mouse longe = vai até o teto na direção dele.
    [SerializeField] private float elkHeadbuttMaxRange = 12f; // 🔢 ajustável
    [SerializeField] private float elkHeadbuttDamageMultiplier = 2f; // 🔢 ajustável
    private bool isHeadbuttCharging; // true do Launch até chegar no destino (ou até o Stop, rede de segurança) — Update() reaplica a velocidade todo frame (base já zera por não estar em "Walk")
    private Vector2 headbuttDirection;
    private Vector3 headbuttTargetPosition;
    private bool elkHeadbuttHitFired;
    private readonly List<EnemyController> elkHeadbuttTargets = new();

    // ---------- Ícones alternativos (Primary_Attack/Shift) durante a forma Alce — Skills HUD ----------
    // ---------- SHIFT do Feral — Rugido (D9.1) ----------
    // Mesmo papel do Shift do Barbarian, só que defensivo: trava o movimento só durante a
    // animação (estado "Roar" não é andável) e depois o urso recebe menos dano por roarDuration.
    [Header("Shift (Feral) — Rugido: menos dano recebido por um tempo")]
    [SerializeField] private float roarDamageReductionPercent = 50f; // 🔢 ajustável
    [SerializeField] private float roarDuration = 5f; // 🔢 ajustável — conta desde o clique
    private float roarRemaining;

    // ---------- ULTIMATE do Feral — Ground Crack no fim da Cabeçada (D9.1) ----------
    // Mesmo GroundCrack do Barbarian (área de dano por segundo por um tempo), com a sprite
    // radial do Druid (prefab variante Druid_Ground_Crack — as 4 direções tocam o mesmo clipe).
    [Header("Ultimate (Feral) — Ground Crack no fim da Cabeçada")]
    [SerializeField] private GameObject groundCrackPrefab; // precisa ter GroundCrack
    [SerializeField] private float groundCrackDamagePercent = 50f; // 🔢 % do dano do urso, por segundo
    [SerializeField] private float groundCrackDuration = 3f; // 🔢 ajustável
    [SerializeField] private float groundCrackTickInterval = 0.5f; // 🔢 ajustável
    [SerializeField] private float groundCrackSizeMultiplier = 1f; // 🔢 ajustável

    // ---------- ULTIMATE da Floresta — Leaves_Spell (D9.1) ----------
    // Mesmo papel da Oração do Cleric, mas em TODO monstro visível na câmera: o corpo toca a
    // animação das vinhas (clipes próprios ult_leaves_*, sem o evento de vinha), as folhas
    // tocam 1x em cada monstro (FlashStatus LeavesSpell) e ele fica envenenado (Poison, que
    // assume o visual em loop quando o flash termina).
    [Header("Ultimate (Floresta) — Leaves_Spell: veneno em todo monstro na tela")]
    [SerializeField] private float leavesFlashDuration = 1.25f; // = clipe LeavesSpell (15 frames @12fps)
    private bool leavesSpellFired;
    // Cresce sozinho (dobra) quando enche — com a horda densa, 512 cabia só ~256 monstros (2
    // colliders cada) e o resto ficava sem veneno sem erro nenhum (revisão final do D9.1).
    private static Collider2D[] screenOverlapBuffer = new Collider2D[512];
    private readonly List<EnemyController> leavesTargets = new();

    [Header("Ícones alternativos (Skills HUD) — forma de urso (Feral)")]
    [SerializeField] private Sprite elkClawIcon;     // slot 0 (Primary_Attack)
    [SerializeField] private Sprite elkRoarIcon;     // slot 1 (Shift) — Rugido
    [SerializeField] private Sprite elkHeadbuttIcon; // slot 2 (Ultimate) — Cabeçada

#if UNITY_EDITOR
    private void OnValidate()
    {
        elkSizeMultiplier = Mathf.Clamp(elkSizeMultiplier, 1f, 3f);
    }
#endif

    protected override void Awake()
    {
        base.Awake();
        humanController = animator != null ? animator.runtimeAnimatorController : null;
        druidBodyCollider = GetComponent<CapsuleCollider2D>();
        ApplyColliderShape(humanColliderOffset, humanColliderSize);
    }

    // offset/size aqui são sempre os valores "E" (DiagonalAimDirection.x >= 0) já
    // configurados no Inspector — o sinal de X correto pra direção atual é resolvido na
    // hora, não guardado.
    private void ApplyColliderShape(Vector2 offset, Vector2 size)
    {
        currentBaseOffset = offset;
        currentBaseSize = size;
        ApplyCurrentColliderShape();
    }

    private void ApplyCurrentColliderShape()
    {
        if (druidBodyCollider == null) return;
        bool facingWest = DiagonalAimDirection.x < 0f;
        druidBodyCollider.offset = new Vector2(facingWest ? -currentBaseOffset.x : currentBaseOffset.x, currentBaseOffset.y);
        druidBodyCollider.size = currentBaseSize;
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;

        // Vinhas da Coruja: solta o "resolvendo" 1 quadro depois, pra base ver a transição e armar a recarga.
        if (owlVinePending) { owlVinePending = false; isAttackResolving = false; }
        base.Update();
        ApplyCurrentColliderShape(); // mira pode mudar a qualquer frame — reaplica o espelhamento sempre

        UpdateFeralVariant();

        // Rede de segurança genérica — suprimida só durante a Coruja (fase "during" longa, com
        // teto próprio abaixo), mesmo padrão do "if (isAttacking && !isCamouflaged)" do Ranger.
        // A forma de urso agora é permanente (Feral), então as ações dela (garra, Rugido,
        // Cabeçada, transformação) são todas curtas e passam pela rede normal.
        if (isAttacking && !isOwlForm)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Druid] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
                isTransformImmune = false; // não deixa imune pra sempre se o evento de transformação falhar
            }
        }

        if (isOwlForm)
        {
            owlElapsed += Time.deltaTime;
            if (owlElapsed >= OwlDuration()) EndOwlForm(); // carta de duração do Shift
            UpdateOwlMoveParams();
            UpdateOwlFungi();
        }

        if (isHeadbuttCharging) UpdateHeadbuttCharge();
        UpdateRoar();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameEvents.OnDayStart += HandleDayStart;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        DruidFungus.ClearAll(); // fim da run / troca de cena
        GameEvents.OnDayStart -= HandleDayStart;
    }

    // ===================== VARIANTE (Floresta x Feral) =====================

    // A forma acompanha o bool isFeral (escolha da variante dentro do jogo, ou Inspector em Play
    // Mode) comparando, todo frame, a forma desejada com a atual (DruidVariantRules): troca
    // assim que o Druid ficar livre, nunca corta ação, nunca no meio de uma transformação.
    private void UpdateFeralVariant()
    {
        bool busy = isAttacking || isUsingSecondaryAbility || isTrapped || HealthSystem.IsDead(stats.health)
            || !HeroCards.RunOpeningDone; // espera tutor + cartas do começo (som da transformação não sai na pausa)
        switch (DruidVariantRules.Next(isFeral, isElkForm, isTransformImmune, busy))
        {
            case DruidFormAction.TransformIn: StartFeralTransform(); break;
            case DruidFormAction.TransformOut: EndElkForm(); break;
        }
    }

    // Início de todo dia (decisão do usuário): o Feral toca a transformação de novo. Volta a
    // humano na hora (sem animação) e reentra — assim os stats de humano são relidos (upgrades
    // entre dias) antes de aplicar os multiplicadores do urso.
    private void HandleDayStart()
    {
        // Volta a humano na hora; UpdateFeralVariant vê "quer urso, está humano" e transforma.
        if (isFeral && isElkForm) RestoreHumanForm(keepHealthRatio: false);
    }

    // Era o UseUltimate antigo (transformação com duração) — agora só a entrada na forma
    // permanente do Feral. O clipe de transformar-em é o estado padrão do controller do urso,
    // então trocar o controller já toca a animação (AnimationElkTransformInEndEvent no fim).
    private void StartFeralTransform()
    {
        Sfx.Play(SoundId.DruidTransform); // som provisório (ativação do Druid)
        HeroActionFx.Cloud(transform.position); // polimento: nuvem na transformação
        isAttacking = true;
        actionElapsed = 0f;
        isTransformImmune = true;

        humanMaxHealth = stats.maxHealth;
        humanDamage = stats.damage;
        humanMoveSpeed = stats.moveSpeed;

        if (animator != null) animator.runtimeAnimatorController = elkAnimatorController;
        RefreshActionSpeedMultiplier(); // trocar de controller reseta os parâmetros pro default dele
    }

    // ===================== PRIMÁRIO =====================

    protected override void PrimaryAttack()
    {
        if (InOwlTrip) { OwlVines(); return; }
        if (isAttacking) return;

        if (isElkForm) { StartElkClawAttack(); return; }

        isAttacking = true;
        actionElapsed = 0f;
        vineHitFired = false;
        AnimatorTrigger("AttackTrigger");
    }

    // Animation Event, no frame exato em que as vinhas saem do chão. GDD Seção 17.4/13
    // (Summoned Target Hit): esse evento só SUMONA as vinhas nos alvos escolhidos — o dano de
    // verdade acontece depois, no Animation Event DA PRÓPRIA VINHA (Vine.AnimationVineHitEvent),
    // quando a animação dela chega no frame em que "aperta" o alvo. Duas fases, dois eventos,
    // em dois objetos diferentes — não é um hit instantâneo daqui.
    // Semana da build (2026-12-18): a Coruja não pausa o primário — as vinhas brotam nos monstros perto, sem a
    // animação humana (a arte é da coruja), no mesmo ritmo (recarga) do ataque.
    private bool owlVinePending;
    private bool InOwlTrip => isUsingSecondaryAbility && !isElkForm;
    private void OwlVines()
    {
        HeroDamage.BeginPrimaryAttack();
        SpawnVinesOn(EnemiesNear(transform.position), VineCountFor(false));
        owlVinePending = true;
    }
    protected override float HeroMoveSpeedFactor => isOwlForm || InOwlTrip ? DruidRules.OwlSpeedFactor : 1f;
    protected override bool MovesDuringCurrentAction => InOwlTrip; // anda também no transformar-em e no voltar
    protected override bool HitOnlyFlashes => InOwlTrip;           // sem animação de dano humana em cima da coruja
    protected override float HeroRegenPercentPerSecond => isOwlForm ? DruidRules.OwlRegenPerSecond : 0f;

    public void AnimationVineSummonEvent()
    {
        if (vineHitFired) return;
        vineHitFired = true;
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário (as vinhas desta ativação)

        var enemies = EnemiesNear(transform.position);

        // Ativação do Druid: + cartas de projétil + loja (Natureza, só na Floresta) — DruidRules.VineCount.
        SpawnVinesOn(enemies, VineCountFor(isFeral));
    }

    // Clone (carta): o clone da forma Floresta solta as vinhas do primário nos monstros perto DELE.
    // O clone Feral dá a garra do herói no hitbox dele.
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        if (s.Feral)
        {
            var hitbox = clone.HitboxForFacing;
            if (hitbox != null) { Sfx.Play(SoundId.DruidClaw); ApplyClawHits(hitbox, clone.Facing); }
            return;
        }
        SpawnVinesOn(EnemiesNear(clone.transform.position), VineCountFor(false));
    }

    // Floresta: as folhas na tela inteira. Feral: a Cabeçada na frente do clone (raio do hitbox do herói) + Rachadura no pé dele.
    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (!s.Feral)
        {
            Sfx.Play(SoundId.DruidLeaves);
            CastLeaves();
            return;
        }
        Sfx.Play(SoundId.DruidHeadbutt);
        Vector2 origin = clone.transform.position;
        if (elkHeadbuttHitbox != null)
        {
            // Raio do círculo do herói no tamanho do clone (o collider pode estar desligado se o herói está na Floresta).
            float radius = elkHeadbuttHitbox.radius * Mathf.Abs(elkHeadbuttHitbox.transform.localScale.x) * Mathf.Abs(clone.transform.lossyScale.x);
            var results = new Collider2D[128];
            int count = Physics2D.OverlapCircle(origin + clone.Facing * radius, radius, ContactFilter2D.noFilter, results);
            EnemyController.CollectDistinct(results, count, elkHeadbuttTargets);
            ApplyHeadbuttHits(origin);
        }
        SpawnUltimateGroundCrackAt(origin);
    }
    // Rugido do clone Feral (puxa e atordoa em volta dele), mesma regra do Auto Play. A Coruja da Floresta não é ofensiva.
    public bool CloneShift(CloneSource s, PetController clone)
    {
        if (!CompanionRules.UsesShift(barbarian: false, feral: s.Feral)) return false;
        var (close, boss) = CountAround(clone.transform.position);
        if (!AutoPlayRules.DruidWantsRoar(close, boss)) return false;
        s.ShiftRemaining = RoarDuration();
        Sfx.Play(SoundId.DruidRoar);
        RoarPullAndStun(clone.transform.position);
        return true;
    }

    public override float ClonePrimaryRange(CloneSource s, float cloneScale) =>
        AutoPlayRules.DruidPrimaryRange(s.Feral, cloneScale, ClawAreaFactor, vineSearchRadius);

    // Monstros vivos a até vineSearchRadius de `center`, do mais perto ao mais longe.
    private List<EnemyController> EnemiesNear(Vector2 center)
    {
        var hits = Physics2D.OverlapCircleAll(center, vineSearchRadius, enemyLayerMask);

        // Não existe registro/enumerador de monstros no projeto (confirmado em EnemyController) —
        // busca própria. Cada EnemyController só entra 1x na lista, então "nunca repete um
        // alvo nesta ativação" (GDD) já sai de graça, sem marcador nenhum.
        var enemies = new List<EnemyController>();
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy == null || enemies.Contains(enemy)) continue;

            // Trava de segurança — um monstro morto continua existindo (collider incluso, às
            // vezes mais de um por monstro) até o próprio clipe "die" dele terminar de tocar
            // (mesmo critério do Bestiário, Seção 22), então o OverlapCircleAll acima ainda
            // pode pegar um cadáver. Sem isso, a vinha nasce e "aperta" um monstro que já
            // morreu — desperdiça a vinha e fica estranho visualmente.
            if (HealthSystem.IsDead(enemy.stats.health)) continue;

            enemies.Add(enemy);
        }

        enemies.Sort((a, b) =>
            Vector2.Distance(center, a.transform.position)
                .CompareTo(Vector2.Distance(center, b.transform.position)));
        return enemies;
    }

    // Vinhas nos `count` primeiros alvos (já ordenados por distância). Usado pelo primário e pelo Bosque Sagrado.
    private void SpawnVinesOn(List<EnemyController> enemies, int count)
    {
        // Compartilhado entre TODAS as vinhas nascidas nesta ativação — cada vinha continua
        // podendo acertar mais de um monstro sozinha (GDD, se estiverem muito próximos), mas
        // nenhum monstro pode ser atingido por 2 vinhas DIFERENTES: sem isso, monstros
        // agrupados tomavam dano dobrado/triplicado (o raio de uma vinha alcançando o alvo da
        // vizinha). Referência única passada por Launch(), não um cooldown por tempo — evita
        // depender de timing (2 vinhas podem disparar no mesmo frame).
        var hitThisActivation = new HashSet<EnemyController>();

        count = Mathf.Min(count, enemies.Count);
        // Rework 2026-12-14: golpe fraco (40%), veneno forte (dano do Druid por segundo).
        float vineDamage = PrimaryHitDamage * DruidRules.VineHitShare;
        float vinePoisonDps = DruidRules.PoisonDps(EffectsBaseDamage);
        if (count > 0) Sfx.Play(SoundId.DruidVine);
        for (int i = 0; i < count; i++)
        {
            if (vinePrefab == null) continue;

            var vineObj = Instantiate(vinePrefab, enemies[i].transform.position, Quaternion.identity, HeroController.HerosContainer);
            var vine = vineObj.GetComponent<Vine>();
            // SUPOSIÇÃO (Seção 0, item 4) — dano direto = stats.damage, um hit cheio por vinha.
            if (vine != null) vine.Launch(vineDamage, enemyLayerMask, hitThisActivation, vineLifetime, vineHitRadius * PrimaryAreaFactor, vinePoisonDps);
            vineObj.transform.localScale *= PrimaryAreaFactor; // carta de tamanho da vinha
        }
    }

    // Animation Event, no fim do clipe de vinhas — só aqui o cooldown real começa a contar
    // (Seção 53 do GDD).
    public void AnimationVineEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false;
    }

    // ===================== ULTIMATE =====================

    // Checado ANTES de gastar energia (HeroController) — sem isso, apertar Ultimate durante a
    // Coruja/transformação era recusado por dentro, mas a energia já tinha sido zerada.
    // isUsingSecondaryAbility só bloqueia na Coruja (Floresta) — o buff do Rugido (Feral) dura
    // 5s com isUsingSecondaryAbility ligado e não pode travar a Cabeçada.
    protected override bool CanUseUltimate() => !isAttacking && !isTransformImmune && !(isUsingSecondaryAbility && !isElkForm);
    // Ultimate por clone (2026-12-11): um clone parado faz a Ultimate; o herói não para. Coruja e troca de forma continuam travando.
    // 2026-12-14 (usuário): a Cabeçada do urso é o próprio urso indo até lá (como Assassin/Paladin), não um clone.
    protected override bool UltimateByClone => !isFeral;

    // Passada de DoT (2026-12-14): Floresta (Verdant) começa com 3 pilhas de veneno.
    public override int SpecDotStacks => isFeral ? 1 : DotStackRules.DotSpecBaseStacks;
    protected override bool CanCastUltimateClone() => !isTransformImmune && !(isUsingSecondaryAbility && !isElkForm);

    // D9.1 — Feral (urso): Cabeçada + Ground Crack. Floresta (humano): Leaves_Spell (Dr5).
    // A transformação em urso NÃO é mais a Ultimate (virou a variante Feral, permanente).
    protected override void UseUltimate()
    {
        if (isElkForm) { StartHeadbutt(); return; }
        StartLeavesSpell();
    }

    // ---------- Ativação do Druid (2026-12-09): dano base dos golpes, igual ao Ranger/Mage ----------
    // Primário (vinha/garra): o mesmo dos efeitos de item, com a carta de dano do primário, × bônus do Shift.
    private float PrimaryHitDamage => EffectsBaseDamage * ShiftDamageDealtMultiplier;
    // Ultimate (Cabeçada, Ground Crack, veneno das Folhas): carta de dano da Ultimate + Central, × bônus do Shift.
    private float UltimateBaseDamage => stats.damage * UltimateDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Damage) * ShiftDamageDealtMultiplier;
    // Carta de dano do Shift (como o Ranger): vale enquanto a Coruja (Floresta) ou o Rugido (Feral) estão ativos.
    private float ShiftDamageDealtMultiplier => (CloneSource.Current != null ? CloneSource.Current.ShiftRemaining > 0f : isUsingSecondaryAbility || roarRemaining > 0f)
        ? Cards.GetOwn(CardAbility.Shift, CardStat.Damage) : 1f; // clone: o Rugido dele

    // Pedido do usuário: o Rugido tem a nuvem + fantasmas do Shift do Barbarian (HeroActionFx).
    public bool RoarActive => roarRemaining > 0f;
    public override bool ShiftFxActive => RoarActive;

    // Luz verde fraca (polimento etapa 2) na Rachadura e nas vinhas — fraca de propósito (Additive forte apaga os sprites).
    public static readonly Color NatureLight = new(0.45f, 1f, 0.5f);

    // ---------- Auto Play (2026-12-09): regras por forma (AutoPlayRules) ----------
    protected override float AutoPlayPrimaryRange => AutoPlayRules.DruidPrimaryRange(isFeral, Mathf.Abs(transform.localScale.x), ClawAreaFactor, vineSearchRadius);
    protected override bool AutoPlayWantsShift() => isFeral
        ? AutoPlayRules.DruidWantsRoar(autoScan.CloseCount, autoScan.BossNear)
        : AutoPlayRules.DruidWantsOwl(HealthFraction, autoScan.CloseCount);
    protected override bool AutoPlayWantsUltimate() => isFeral
        ? HeadbuttGoalNow(out _) != HeadbuttGoal.None
        : AutoPlayRules.DruidWantsLeaves(AutoScanCount, autoScan.BossNear);
    protected override Vector2 AutoPlayUltimateAim()
    {
        if (!isFeral) return base.AutoPlayUltimateAim();
        HeadbuttGoalNow(out Vector2 aim);
        return aim;
    }

    // Cabeçada automática (2026-12-14, usuário): se salvar > boss > multidão > mini boss (AutoPlayRules.DruidHeadbuttGoal).
    // Se salvar = avança para o lado com menos monstros, no alcance da Cabeçada.
    private HeadbuttGoal HeadbuttGoalNow(out Vector2 aim)
    {
        Vector2 pos = transform.position;
        var positions = AutoScanPositions;
        var enemies = AutoScanEnemies;
        int boss = -1, mini = -1;
        float bossSqr = float.MaxValue, miniSqr = float.MaxValue;
        float rangeSqr = elkHeadbuttMaxRange * elkHeadbuttMaxRange;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null || e.IsDead) continue;
            float d = (positions[i] - pos).sqrMagnitude;
            if (d > rangeSqr) continue;
            if (e.IsBoss && d < bossSqr) { bossSqr = d; boss = i; }
            else if (e.IsMiniBoss && d < miniSqr) { miniSqr = d; mini = i; }
        }
        int crowd = AutoPlayRules.BestClusterIndex(positions, pos, elkHeadbuttMaxRange, AutoPlayRules.UltCrowdRadius);
        int crowdCount = crowd >= 0 ? AutoPlayRules.CountWithin(positions, positions[crowd], AutoPlayRules.UltCrowdRadius) : 0;
        var goal = AutoPlayRules.DruidHeadbuttGoal(HealthFraction, autoScan.CloseCount, boss >= 0, crowdCount, mini >= 0);
        switch (goal)
        {
            case HeadbuttGoal.Escape:
                Vector2 fallback = MoveInput.sqrMagnitude > 0.0001f ? MoveInput.normalized : -RawAimDirection;
                Vector2 escape = AutoPlayRules.EscapeDirection(pos, autoScan.SurroundCount > 0 ? autoScan.SurroundCenter : autoScan.Nearest, fallback);
                aim = AutoPlayRules.SafestDirection(pos, positions, elkHeadbuttMaxRange, escape) * elkHeadbuttMaxRange;
                break;
            case HeadbuttGoal.Boss: aim = positions[boss] - pos; break;
            case HeadbuttGoal.Crowd: aim = positions[crowd] - pos; break;
            case HeadbuttGoal.MiniBoss: aim = positions[mini] - pos; break;
            default: aim = base.AutoPlayUltimateAim(); break;
        }
        return goal;
    }
    protected override bool ShiftUsesAim => false; // Coruja (anda pelo movimento) e Rugido (buff) não usam mira

    // Corpo: humano 1; urso = Alce + loja Natureza (só Feral). O HeroController multiplica as cartas de tamanho.
    public override float BaseScale => DruidRules.BodyScale(isElkForm, elkSizeMultiplier, PermanentBonuses.DruidNatureLevel, isFeral);

    // Cartas de área do Primário (vinha / garra), como a flecha do Ranger.
    private static float PrimaryAreaFactor => Cards.Get(CardAbility.Primary, CardStat.Area) * CardAttackSizeFactor;
    // Garra: a hitbox já cresce com o urso; aqui só a carta de área do Primário.
    private static float ClawAreaFactor => Cards.Get(CardAbility.Primary, CardStat.Area);

    // Contas compartilhadas entre as skills e o tooltip do HUD (feedback alpha 0.3).
    // Ativação do Druid: + cartas de projétil + loja (Natureza, só na Floresta) — DruidRules.VineCount.
    private int VineCountFor(bool feral) => DruidRules.VineCount(vineCount, Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount),
        PermanentBonuses.DruidNatureLevel, feral);
    private float OwlDuration() => owlDuration * Cards.Get(CardAbility.Shift, CardStat.AnimSpeed); // carta de duração do Shift
    private float RoarDuration() => roarDuration * Cards.Get(CardAbility.Shift, CardStat.AnimSpeed); // carta de duração do Shift
    // Rework 2026-12-14: veneno forte — 100% do dano (da Ultimate) por segundo, DruidRules.PoisonSeconds.
    private float LeavesPoisonDps => DruidRules.PoisonDps(UltimateBaseDamage);
    private static float leavesPoisonDuration => DruidRules.PoisonSeconds;
    // Rework 2026-12-14: o urso não envenena mais — garra e Cabeçada +50% de dano direto (DruidRules.FeralHitBonus).
    private float HeadbuttDamage => UltimateBaseDamage * elkHeadbuttDamageMultiplier * DruidRules.FeralHitBonus;

    public override void DescribeSkill(int slot, List<SkillStatLine> lines)
    {
        bool comma = Loc.UsesDecimalComma;
        // Rework 2026-12-14: garra +50% sem veneno; vinha 40% + veneno forte; Coruja com fungos; Cabeçada puxa e atordoa.
        if (slot == 0)
        {
            if (isFeral)
            {
                lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(PrimaryHitDamage * DruidRules.FeralHitBonus)));
                lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(ClawAreaFactor)));
            }
            else
            {
                lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(PrimaryHitDamage * DruidRules.VineHitShare)));
                lines.Add(new SkillStatLine(UiStrings.SkillDamagePerSecond, LargeNumberFormatter.Format(DruidRules.PoisonDps(EffectsBaseDamage))));
                lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(DruidRules.PoisonSeconds, comma)));
                lines.Add(new SkillStatLine(UiStrings.SkillCount, VineCountFor(false).ToString()));
            }
        }
        else if (slot == 1)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(isFeral ? RoarDuration() : OwlDuration(), comma)));
            if (!isFeral) lines.Add(new SkillStatLine(UiStrings.SkillCount, DruidRules.FungusTargets(Cards.Sum(CardAbility.None, CardStat.FungusTargets)).ToString())); // inimigos por fungo
        }
        else if (slot == 2)
        {
            if (isFeral)
            {
                lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(HeadbuttDamage)));
                lines.Add(new SkillStatLine(UiStrings.SkillArea, DruidRules.HeadbuttPullRadius.ToString("0")));
                lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(DruidRules.HeadbuttStun, comma))); // atordoamento
            }
            else
            {
                lines.Add(new SkillStatLine(UiStrings.SkillDamagePerSecond, LargeNumberFormatter.Format(LeavesPoisonDps)));
                lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(leavesPoisonDuration, comma)));
            }
        }
        base.DescribeSkill(slot, lines);
    }

    private readonly Dictionary<Collider2D, Vector3> clawHitboxBaseScale = new();
    private void ScaleClawHitbox(Collider2D hitbox)
    {
        if (!clawHitboxBaseScale.TryGetValue(hitbox, out var baseScale))
            clawHitboxBaseScale[hitbox] = baseScale = hitbox.transform.localScale;
        // A hitbox é filha do urso: já cresce com o tamanho dele. Aqui só entra carta de área do Primário (se houver).
        Vector3 wanted = baseScale * ClawAreaFactor;
        if (hitbox.transform.localScale == wanted) return;
        hitbox.transform.localScale = wanted;
        Physics2D.SyncTransforms(); // o Overlap logo abaixo precisa do collider já no tamanho novo
    }

    // ---------- Floresta: Leaves_Spell ----------

    private void StartLeavesSpell()
    {
        isAttacking = true;
        actionElapsed = 0f;
        leavesSpellFired = false;
        AnimatorTrigger("UltimateTrigger"); // AnyState -> LeavesSpellCast (clipes ult_leaves_*)
    }

    // Animation Event, no frame em que as vinhas sairiam do chão (frame 3 do ult_leaves_*).
    public void AnimationLeavesSpellEvent()
    {
        if (leavesSpellFired) return;
        leavesSpellFired = true;
        Sfx.Play(SoundId.DruidLeaves);
        CastLeaves();
    }

    // As folhas envenenam a tela inteira (herói ou clone Floresta — o veneno escala com a carta de dano da Ultimate).
    private void CastLeaves()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector2 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector2 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(enemyLayerMask);
        int count = Physics2D.OverlapArea(min, max, filter, screenOverlapBuffer);
        while (count == screenOverlapBuffer.Length)
        {
            screenOverlapBuffer = new Collider2D[screenOverlapBuffer.Length * 2];
            count = Physics2D.OverlapArea(min, max, filter, screenOverlapBuffer);
        }
        // Dedup obrigatório — todo monstro tem 2 Collider2D (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(screenOverlapBuffer, count, leavesTargets);

        float poisonDps = LeavesPoisonDps; // ativação: escala com a carta de dano da Ultimate
        foreach (var enemy in leavesTargets)
        {
            if (enemy == null || enemy.IsDead) continue;
            var statusEffects = enemy.GetComponent<StatusEffectController>();
            if (statusEffects == null) continue;
            // Ordem importa: o Poison primeiro (ApplyStatusEffect já troca o visual pro Poison),
            // o flash das folhas por cima — quando o flash acaba, o Tick volta pro Poison em loop.
            statusEffects.ApplyStatusEffect(StatusEffectType.Poison, leavesPoisonDuration, poisonDps);
            statusEffects.FlashStatus(StatusEffectType.LeavesSpell, leavesFlashDuration);
        }
    }

    // Animation Event, no último frame do ult_leaves_*.
    public void AnimationLeavesSpellEndEvent()
    {
        isAttacking = false;
    }

    // ---------- Feral: Ground Crack no fim da Cabeçada ----------

    private void SpawnUltimateGroundCrack() => SpawnUltimateGroundCrackAt(transform.position);

    private void SpawnUltimateGroundCrackAt(Vector2 origin)
    {
        using var statSource = StatSource.Push(StatSource.Current ?? StatSource.Skill(2)); // resumo da run
        if (groundCrackPrefab == null) return;
        var crackObj = Instantiate(groundCrackPrefab, origin, Quaternion.identity, HeroController.HerosContainer);
        var crack = crackObj.GetComponent<GroundCrack>();
        HeroActionFx.Cloud(origin); // polimento: nuvem na Rachadura
        FireLight.Attach(crackObj.transform, 2f, 0.15f, NatureLight).On = true;
        // Direção irrelevante: o override do Druid toca o mesmo clipe radial nas 4.
        if (crack != null) crack.Initialize(GroundCrack.Direction.SE, groundCrackSizeMultiplier, UltimateBaseDamage * groundCrackDamagePercent / 100f, groundCrackTickInterval,
            BaseScale * CardSizeFactor * Cards.Get(CardAbility.Ultimate, CardStat.Area)); // cresce com o tamanho do urso (pedido do usuário)
        Destroy(crackObj, DruidRules.GroundCrackSeconds(groundCrackDuration, Cards.Get(CardAbility.Ultimate, CardStat.GroundCrackDuration))); // carta de duração
    }

    // ---------- Feral: Rugido (Shift) ----------

    private void StartRoar()
    {
        Sfx.Play(SoundId.DruidRoar);
        isAttacking = true; // trava ataque/movimento só durante a animação (AnimationRoarEndEvent)
        actionElapsed = 0f;
        roarRemaining = RoarDuration(); // carta de duração do Shift
        AnimatorTrigger("SecondaryAbilityTrigger"); // AnyState -> Roar (controller do urso)
        int stunned = RoarPullAndStun();
        // 2026-12-11 (usuário): cura por inimigo atordoado (só o herói; o Rugido do clone não cura).
        if (stunned > 0) using (StatSource.Push(StatSource.Skill(1))) Heal(DruidRules.RoarHeal(EffectiveMaxHealth, stunned));
    }

    // 2026-12-10 (usuário): o Feral estava fraco — o Rugido sempre puxa os monstros num raio de 6 até perto do urso
    // (boss/mini boss não) e atordoa 1 s (boss/mini boss 0,5 s). Combina com a garra, que só acerta de perto.
    private static readonly List<EnemyController> roarTargets = new(64);

    private int RoarPullAndStun() => RoarPullAndStun(transform.position);

    // Endless Roar: o mesmo +10% por nível que alonga o Rugido aumenta o raio do puxão.
    private int RoarPullAndStun(Vector2 center) =>
        PullAndStun(center, AbyssRules.RoarRadiusFor(Cards.Get(CardAbility.Shift, CardStat.AnimSpeed)), AbyssRules.PullSeconds, AbyssRules.RoarStun);

    // Rugido e Cabeçada (rework 2026-12-14): puxa os comuns do raio até o centro e atordoa (boss/mini boss: sem puxão,
    // atordoamento pela metade). Devolve quantos inimigos atordoou (boss/mini boss contam 1).
    private static int PullAndStun(Vector2 center, float radius, float pullSeconds, float stun)
    {
        int stunned = 0;
        CardEffectsUtil.Nearby(center, radius, null, roarTargets);
        HeroStateCardEffects.PullAround(center, roarTargets, pullSeconds);
        foreach (var enemy in roarTargets)
        {
            if (enemy == null || enemy.IsDead) continue;
            var status = enemy.GetComponent<StatusEffectController>();
            if (status == null) continue;
            bool big = enemy.IsBoss || enemy.IsMiniBoss;
            status.ApplyStatusEffect(StatusEffectType.Stun, big ? AbyssRules.BossStun(stun) : stun, 0f);
            stunned++;
        }
        return stunned;
    }

    // Animation Event, último frame do roar_* — libera o urso; a redução de dano segue até
    // roarRemaining acabar (UpdateRoar), e só aí o cooldown do Shift começa a contar.
    public void AnimationRoarEndEvent()
    {
        isAttacking = false;
    }

    private void UpdateRoar()
    {
        if (roarRemaining <= 0f) return;
        roarRemaining -= Time.deltaTime;
        if (roarRemaining <= 0f) isUsingSecondaryAbility = false;
    }

    // Rugido + Couro Grosso (só no urso), somados com teto — DruidRules.DamageReductionPercent.
    protected override float GetConditionalDamageReductionPercent() =>
        DruidRules.DamageReductionPercent(isFeral, roarRemaining > 0f, roarDamageReductionPercent, Cards.Sum(CardAbility.None, CardStat.ThickHide));

    // Animation Event, no fim do clipe de transformar-em-Alce.
    public void AnimationElkTransformInEndEvent()
    {
        isTransformImmune = false;
        isElkForm = true;
        isAttacking = false; // libera o ataque — agora vira a garra do Alce, não mais vinha

        // healthBefore ANTES de tocar em maxHealth — o Floating Combat Text de cura precisa do
        // quanto a vida subiu de verdade (ex.: 12/32 -> 76/76 mostra "+64"), não um valor
        // calculado a partir do novo teto. Não usa o Heal() genérico da base porque aqui
        // maxHealth muda no mesmo instante (vira o teto do Alce), não um alvo fixo.
        float healthBefore = stats.health;
        stats.maxHealth = humanMaxHealth * elkMaxHealthMultiplier;
        stats.health = stats.maxHealth; // GDD: cura pra 100% do HP máximo do Alce
        stats.damage = humanDamage * elkDamageMultiplier;
        stats.moveSpeed = humanMoveSpeed * elkMoveSpeedMultiplier;
        GameEvents.HealthChanged(stats.health, stats.maxHealth);

        float healedAmount = stats.health - healthBefore;
        if (healedAmount > 0f) GameEvents.HealReceived(GetFloatingTextSpawnPosition(), healedAmount);

        ApplyColliderShape(elkColliderOffset, elkColliderSize);
        transform.localScale = Vector3.one * BaseScale * CardSizeFactor; // urso: Alce + loja (BaseScale) x cartas de tamanho

        ApplyElkActionIcons();
    }

    private void StartElkClawAttack()
    {
        isAttacking = true;
        actionElapsed = 0f;
        elkClawHitFired = false;
        AnimatorTrigger("AttackTrigger"); // trigger próprio do controller do Alce, mesmo nome, asset diferente
    }

    // Animation Event, no frame exato em que a garra acerta.
    public void AnimationElkClawHitEvent()
    {
        if (elkClawHitFired) return;
        elkClawHitFired = true;
        Sfx.Play(SoundId.DruidClaw);
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário (garra)

        Collider2D hitbox = GetElkClawHitboxForFacing();
        if (hitbox == null) return;
        ApplyClawHits(hitbox, AimDirection);
    }

    // Aplicação da garra (herói ou clone Feral — CloneSource.Current diz quem): mesmo dano, Direct, veneno e
    // knockback.
    private void ApplyClawHits(Collider2D hitbox, Vector2 aim)
    {
        // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
        // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
        var results = new Collider2D[128];
        ScaleClawHitbox(hitbox); // área do Primário (o tamanho do urso já vem do corpo)
        int count = hitbox.Overlap(ContactFilter2D.noFilter, results);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(results, count, elkClawTargets);
        float clawDamage = PrimaryHitDamage * DruidRules.FeralHitBonus; // stats.damage já é o do Alce; sem veneno desde o rework
        foreach (var enemy in elkClawTargets)
        {
            HeroDamage.Direct(enemy, clawDamage, CardAbility.Primary);
            enemy.ApplyKnockback(aim, elkKnockbackForce);
        }
    }

    // Animation Event, no fim do clipe de garra — é o Primário em forma Alce (mesmo gate/
    // cooldown da vinha, só muda a animação), então o cooldown real também só começa a
    // contar aqui (Seção 53 do GDD).
    public void AnimationElkClawEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false;
    }

    // Mesmo critério de quadrante do Barbarian.GetHitboxForFacing — duplicado de propósito
    // (é local a cada herói lá também, não é utilitário compartilhado no projeto).
    private Collider2D GetElkClawHitboxForFacing()
    {
        bool east = AimDirection.x >= 0f;
        bool north = AimDirection.y >= 0f;
        if (north) return east ? elkClawHitboxNE : elkClawHitboxNW;
        return east ? elkClawHitboxSE : elkClawHitboxSW;
    }

    // Só quando a variante deixa de ser Feral (isFeral false com o urso ativo) — toca o clipe de
    // transformar-de-volta.
    private void EndElkForm()
    {
        Sfx.Play(SoundId.DruidTransform);
        HeroActionFx.Cloud(transform.position);
        isElkForm = false;
        isAttacking = true; // bloqueia de novo durante o clipe de transformar-de-volta
        isTransformImmune = true;
        AnimatorTrigger("ElkTransformOutTrigger");
    }

    // Animation Event, no fim do clipe de transformar-de-volta.
    public void AnimationElkTransformOutEndEvent()
    {
        RestoreHumanForm(keepHealthRatio: true);
        isTransformImmune = false;
        isAttacking = false;
    }

    // Volta stats/controller/collider/tamanho/ícones pro humano. keepHealthRatio (GDD):
    // HumanCurrentHealth = HumanMaxHealth × (CurrentElkHealth/ElkMaxHealth) — nunca cura cheia.
    // false = início do dia: a transformação logo em seguida cura pra 100% do urso de qualquer jeito.

    private void RestoreHumanForm(bool keepHealthRatio)
    {
        float ratio = stats.maxHealth > 0f ? stats.health / stats.maxHealth : 0f;

        stats.maxHealth = humanMaxHealth;
        stats.damage = humanDamage;
        stats.moveSpeed = humanMoveSpeed;
        stats.health = keepHealthRatio ? stats.maxHealth * ratio : Mathf.Min(stats.health, stats.maxHealth);
        GameEvents.HealthChanged(stats.health, stats.maxHealth);

        isElkForm = false;
        if (animator != null && animator.runtimeAnimatorController != humanController)
        {
            animator.runtimeAnimatorController = humanController;
            RefreshActionSpeedMultiplier(); // trocar de controller reseta os parâmetros pro default dele
        }
        ApplyColliderShape(humanColliderOffset, humanColliderSize);
        transform.localScale = Vector3.one * BaseScale * CardSizeFactor; // volta ao tamanho humano — size do urso só vale nele
        ClearElkActionIcons();
    }

    // isTransformImmune cobre só as 2 animações de transição do Alce (durante o "during" em
    // si o Alce toma dano normal) — isUsingSecondaryAbility cobre a Coruja inteira (start +
    // during + end), pedido explícito do usuário: um Slime de contato ou um golpe que já
    // estava a caminho não pode contar enquanto o Druid está escondido/em transição.
    // D9.1: a imunidade do Shift vale só pra Coruja (Floresta). O Shift do urso (Rugido) usa
    // isUsingSecondaryAbility pro buff inteiro e dá REDUÇÃO de dano, não imunidade.
    protected override bool IsDamageImmune => isTransformImmune; // Coruja não é mais imune (2026-12-18)

    // GDD: morrer DURANTE a transformação é a única exceção — pula a conversão proporcional e
    // segue o fluxo universal de morte (stats.maxHealth já volta a ser o humano aqui, embora a
    // instância seja destruída logo depois — não reaproveitada). Só mexe em stats/flag aqui — a
    // troca do Animator Controller fica pra AnimationDieEndEvent() (ver comentário lá), pra dar
    // tempo do "Die" do Alce (elk_die, reaproveitando por enquanto os frames do die humano)
    // tocar de verdade em vez de sumir sem animação nenhuma.
    protected override void OnHeroDeath()
    {
        roarRemaining = 0f;
        DruidFungus.ClearAll();
        if (InOwlTrip) ForceEndOwl(); // 2026-12-18: a Coruja não é mais imune — dá pra morrer voando
        if (!isElkForm) return;

        // Mesmo critério do EndRoll do Rogue — morrer no meio da cabeçada não pode deixar o
        // Druid pra sempre sem colisão com monstro depois do respawn.
        if (isHeadbuttCharging)
        {
            isHeadbuttCharging = false;
            Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
        }
        ClearElkActionIcons();

        stats.maxHealth = humanMaxHealth;
        stats.damage = humanDamage;
        stats.moveSpeed = humanMoveSpeed;
        isElkForm = false;
    }

    // AnimationDieEndEvent virou virtual na base só pra isso: se a morte aconteceu em forma de
    // Alce, o Animator ainda está no controller do Alce até agora (de propósito — é o que deixa
    // o "Die" dele tocar) — troca pro humano exatamente no instante em que a morte termina de
    // contar (evento real ou timeout de segurança, tanto faz, os dois passam por aqui), antes
    // de base.AnimationDieEndEvent() destruir o objeto.
    public override void AnimationDieEndEvent()
    {
        if (animator != null && animator.runtimeAnimatorController != humanController)
        {
            animator.runtimeAnimatorController = humanController;
            RefreshActionSpeedMultiplier(); // trocar de controller reseta os parâmetros pro default dele
        }
        ApplyColliderShape(humanColliderOffset, humanColliderSize);
        transform.localScale = Vector3.one * CardSizeFactor; // humano (BaseScale 1) — mesmo critério: se morreu em forma Alce, volta ao tamanho humano aqui
        base.AnimationDieEndEvent();
    }

    // ===================== SECUNDÁRIA (SHIFT) — CORUJA =====================

    protected override void UseSecondaryAbility()
    {
        if (isElkForm) { StartRoar(); return; } // Feral (urso): Rugido — a Coruja é só da Floresta

        // Ao contrário do Alce, aqui isAttacking fica true a viagem INTEIRA (start+during+end)
        // — a Coruja bloqueia SÓ ataque (GDD), então isAttacking nunca vira false até o fim;
        // o movimento continua livre porque o gate de movimento do HeroController.Update() é
        // por nome de estado do Animator, não por isAttacking (ver Seção 0, item 8 / Seção 5).
        // 2026-12-18: isAttacking fica false — o primário continua (vinhas) durante a viagem inteira.

        // Coruja é reposicionamento — sem tirar a colisão com monstro, o Druid continuaria
        // empurrando/travando neles (sem levar dano, mas preso do mesmo jeito), o que anula a
        // função da habilidade. Desliga só a colisão Player×Enemy (não o collider inteiro —
        // isso preservaria escada/parede, que ficam em outra layer), a viagem INTEIRA
        // (start+during+end, mesma janela do IsDamageImmune), religado só no fim de verdade.
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), true);

        AnimatorTrigger("OwlTransformStartTrigger");
        Sfx.Play(SoundId.DruidOwl);
    }

    // Animation Event no fim do clipe "start" — o Animator já transiciona sozinho pro
    // "during" (Exit Time, sem condição), mesmo padrão do Ranger.
    public void AnimationOwlHiddenEvent()
    {
        isOwlForm = true;
        owlElapsed = 0f;
        fungusTimer = 0f;
    }

    // Rework 2026-12-14: a Coruja (Verdant) solta 1 fungo a cada FungusInterval onde está; acima do teto o mais velho some.
    private void UpdateOwlFungi()
    {
        if (isFeral || fungusPrefab == null) return;
        fungusTimer -= Time.deltaTime;
        if (fungusTimer > 0f) return;
        fungusTimer = DruidRules.FungusInterval;
        while (DruidFungus.Alive.Count >= DruidRules.FungusMaxAlive && DruidFungus.Alive[0] != null)
            DruidFungus.Alive[0].Despawn();
        var obj = Instantiate(fungusPrefab, transform.position, Quaternion.identity, HeroController.HerosContainer);
        var fungus = obj.GetComponent<DruidFungus>();
        if (fungus != null)
            fungus.Launch(DruidRules.PoisonDps(EffectsBaseDamage), DruidRules.FungusTargets(Cards.Sum(CardAbility.None, CardStat.FungusTargets)), fungusHopSpeed);
    }

    private void UpdateOwlMoveParams()
    {
        if (animator == null) return;
        // A arte da Coruja (owl_fly_idle_ne/nw/se/sw) é diagonal, não cardeal — GDD previa
        // cardeal, mas adaptamos o código pra arte real em vez do contrário (decisão do
        // usuário). Reaproveita o mesmo snap de 4 diagonais que Idle/Walk/Dmg já usam em
        // todo herói (DirectionUtility), em vez de duplicar a lógica aqui.
        Vector2 dir = MoveInput.sqrMagnitude < 0.0001f ? Vector2.zero : DirectionUtility.SnapTo4Diagonals(MoveInput);
        animator.SetFloat("OwlMoveX", dir.x);
        animator.SetFloat("OwlMoveY", dir.y);
    }

    // Shift de novo durante a Coruja — só faz efeito depois que "during" já começou (mesmo
    // critério do Ranger: cancelar no meio do "start" ainda não é caso de uso).
    protected override void CancelSecondaryAbility()
    {
        if (!isOwlForm) return;
        EndOwlForm();
    }

    // Compartilhado entre cancelamento manual e o teto de owlDuration.
    private void EndOwlForm()
    {
        isOwlForm = false;
        AnimatorTrigger("OwlTransformEndTrigger");
        Sfx.Play(SoundId.DruidOwl);
    }

    // Sem imunidade (2026-12-18), Prisão/Stun e morte podem cortar a viagem: o Animator pula pro Trapped/Die e o
    // evento de fim nunca chega. Encerra na hora (colisão com monstro de volta, recarga arma), como o teleporte do Mage.
    protected override bool SecondaryEndsByAnimation => !isElkForm;
    protected override float SecondaryAbilityMaxTrip => OwlDuration() + 3f; // 🔢 start + voo + end, com folga
    protected override void InterruptSecondaryAbility(bool byTrap)
    {
        if (isElkForm) { base.InterruptSecondaryAbility(byTrap); return; }
        ForceEndOwl();
    }
    private void ForceEndOwl()
    {
        isOwlForm = false;
        isUsingSecondaryAbility = false;
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
    }

    // Animation Event no fim do clipe "end" (coruja virando herói de novo).
    public void AnimationOwlEndEvent()
    {
        isUsingSecondaryAbility = false;
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
    }

    // ===================== SECUNDÁRIA (SHIFT) EM FORMA ALCE — CABEÇADA =====================

    private void StartHeadbutt()
    {
        isAttacking = true; // trava primário/ultimate a sequência inteira, mesmo critério da Coruja
        actionElapsed = 0f;
        elkHeadbuttHitFired = false;

        // Trajetória real livre (mira exata) — só a pose (DiagonalAimX/Y) trava numa das 4
        // diagonais, e essa já está travada pela base (TryUseSecondaryAbility força a
        // releitura da mira antes de chamar este método) — mesmo critério da Cambalhota do
        // Rogue, sem precisar setar nenhum parâmetro de Animator manual aqui (igual o próprio
        // StartElkClawAttack já faz).
        headbuttDirection = RawAimDirection;

        // Vai até onde o mouse estiver, com teto em elkHeadbuttMaxRange — mesmo critério do
        // teleporte do Assassin/Mage (Mathf.Min(RawAimDistance, teto)).
        float distance = Mathf.Min(RawAimDistance, elkHeadbuttMaxRange);
        headbuttTargetPosition = transform.position + (Vector3)(headbuttDirection * distance);

        AnimatorTrigger("UltimateTrigger"); // D9.1: Cabeçada virou a Ultimate do Feral (era o Shift do Alce)
    }

    // Animation Event — só LIGA a carga; o movimento de verdade (e a parada exatamente no
    // destino) é todo feito em UpdateHeadbuttCharge(), chamado todo frame enquanto
    // isHeadbuttCharging. Ignora colisão com monstro durante a carga inteira (atravessa, mesmo
    // critério da Coruja/Cambalhota) — parede continua bloqueando normal.
    public void AnimationElkHeadbuttLaunchEvent()
    {
        isHeadbuttCharging = true;
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), true);
    }

    // Rede de segurança — NÃO é mais quem decide a parada normal (isso já aconteceu em
    // UpdateHeadbuttCharge no instante exato em que o Alce chegou no destino, podendo ser bem
    // antes deste frame se o mouse estava próximo). Só age se, por algum motivo, a carga ainda
    // não tiver chegado (ex.: parede no meio do caminho) — aí força a parada aqui mesmo, no
    // meio do clipe (não é o último frame).
    public void AnimationElkHeadbuttStopEvent()
    {
        if (!isHeadbuttCharging) return;
        isHeadbuttCharging = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
    }

    // Animation Event, no MESMO frame do Stop (evento separado de propósito — mesmo critério
    // do rework do Gunslinger) — dano e knockback em área pelo CircleCollider2D dedicado.
    public void AnimationElkHeadbuttHitEvent()
    {
        if (elkHeadbuttHitFired) return;
        elkHeadbuttHitFired = true;
        Sfx.Play(SoundId.DruidHeadbutt);

        if (elkHeadbuttHitbox == null) return;

        // 128 (não 16) — mesmo bug real já corrigido no golpe do Barbarian/garra do Alce
        // (monstro aglomerado tem 2 Collider2D cada, 16 satura rápido).
        var results = new Collider2D[128];
        int count = elkHeadbuttHitbox.Overlap(ContactFilter2D.noFilter, results);
        EnemyController.CollectDistinct(results, count, elkHeadbuttTargets);
        ApplyHeadbuttHits(transform.position);
    }

    // Cabeçada (herói ou clone Feral): dano nos elkHeadbuttTargets e, no centro do impacto, puxa os comuns de um raio
    // grande e atordoa (rework 2026-12-14 — sem veneno; o puxão substitui o empurrão, que jogava os monstros para longe).
    private void ApplyHeadbuttHits(Vector2 from)
    {
        float headbuttDamage = HeadbuttDamage; // stats.damage já é o do Alce
        foreach (var enemy in elkHeadbuttTargets)
            HeroDamage.Direct(enemy, headbuttDamage, CardAbility.Ultimate);
        PullAndStun(from, DruidRules.HeadbuttPullRadius, DruidRules.HeadbuttPullSeconds, DruidRules.HeadbuttStun);
    }

    // Animation Event, no último frame do clipe de verdade — fecha a ação e deixa o Ground
    // Crack no chão (ver SpawnUltimateGroundCrack, Dr4).
    public void AnimationElkHeadbuttEndEvent()
    {
        isAttacking = false;
        SpawnUltimateGroundCrack();
    }

    // Move em direção a headbuttTargetPosition todo frame (base.Update() já zera
    // rb.linearVelocity neste mesmo frame por não estar em "Walk", mesmo critério do
    // UpdateRoll do Rogue) e para EXATAMENTE nele assim que chegar — pode ser bem antes do
    // AnimationElkHeadbuttStopEvent se o mouse estava próximo (ele "fica ali" esperando o
    // frame de dano), ou ser interrompido mais tarde pela rede de segurança se algo bloquear
    // o caminho (ex.: parede).
    private void UpdateHeadbuttCharge()
    {
        if (rb == null) { isHeadbuttCharging = false; return; }

        Vector2 toTarget = (Vector2)headbuttTargetPosition - rb.position;
        float step = elkHeadbuttLaunchSpeed * Time.deltaTime;

        if (toTarget.magnitude <= step)
        {
            rb.position = headbuttTargetPosition;
            rb.linearVelocity = Vector2.zero;
            isHeadbuttCharging = false;
            Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
            return;
        }

        rb.linearVelocity = headbuttDirection * elkHeadbuttLaunchSpeed;
    }

    // ===================== Ícones alternativos (Skills HUD) durante a forma Alce =====================

    private void ApplyElkActionIcons()
    {
        GameEvents.ActionIconOverrideChanged(0, elkClawIcon);
        GameEvents.ActionIconOverrideChanged(1, elkRoarIcon);
        GameEvents.ActionIconOverrideChanged(2, elkHeadbuttIcon);
    }

    private void ClearElkActionIcons()
    {
        GameEvents.ActionIconOverrideChanged(0, null);
        GameEvents.ActionIconOverrideChanged(1, null);
        GameEvents.ActionIconOverrideChanged(2, null);
    }
}
