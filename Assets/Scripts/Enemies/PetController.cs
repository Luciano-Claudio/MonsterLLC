using System.Collections.Generic;
using UnityEngine;

// IA genérica de pet de início de dia (GDD: "Pets de início de dia (Mage/Blood Mage)") —
// Phoenix e Elemental de Sangue usam esta MESMA classe, só trocando prefab/Animator (arte).
// Não é EnemyController nem HeroController: sem Vida própria, sem TakeDamage — o pet nunca é
// alvo válido porque EnemyController só procura GameObject.FindGameObjectWithTag("Player")
// (conferido no código atual); contanto que este prefab NÃO tenha a tag "Player", já é
// invisível pra detecção de monstro sem nenhuma flag extra.
//
// Phoenix usa só 3 estados de verdade (sem Idle/Walk separados): "Fly" cobre parado e se
// movendo ao mesmo tempo (Blend Tree 4 direções, sempre mostrando a última direção conhecida
// mesmo parado), "Attack" e "Die"/disappear (tocado quando o herói morre, não Destroy()
// instantâneo). O Elemental de Sangue (Sprint 30) já tem Idle e Move como Blend Trees
// separados — o único nome de estado que este script depende diretamente é "Summon" (ver
// MoveTowards), então qualquer Animator com Summon + o resto funciona aqui.
public class PetController : MonoBehaviour
{
    [SerializeField] private float leashDistance = 2.5f; // 🔢 distância que tenta manter do dono sem alvo
    [SerializeField] private float moveSpeed = 3.5f; // 🔢
    [SerializeField] private float contactRange = 0.6f; // 🔢 alcance de contato, igual Melee comum

    [Header("Ataque — 4 hitboxes fixas por direção, igual golpe do Barbarian/Melee comum")]
    [SerializeField] private Collider2D attackHitboxNE;
    [SerializeField] private Collider2D attackHitboxNW;
    [SerializeField] private Collider2D attackHitboxSE;
    [SerializeField] private Collider2D attackHitboxSW;
    [SerializeField] private float attackCooldownDuration = 1f; // 🔢
    [Tooltip("Mordida Ardente (carta): DoT que o golpe aplica. Fênix = Fire; Urso e Elemental de Sangue = Bleeding.")]
    [SerializeField] private StatusEffectType biteEffect = StatusEffectType.Fire;
    [Tooltip("Só reserva: o dano de verdade é o dano do herói × heroDamageShare (PetHitRules.HitDamage).")]
    [SerializeField] private float damage = 2f; // 🔢

    [Header("Companheiro (cartas 2026-12-10: Arma Desperta, Clone)")]
    [Tooltip("Fatia do dano do herói por golpe. Pets normais 1 (desde 2026-12-12); Arma Desperta 0,4; Clone 1.")]
    [SerializeField] private float heroDamageShare = PetHitRules.HeroDamageShare;
    [Tooltip("Desligado = cartas de pet (Mordida Ardente, Vínculo Vital, Fúria Compartilhada) não valem para este.")]
    [SerializeField] private bool petCardsApply = true;
    [Tooltip("0 = golpe de contato (hitboxes). >0 = para a essa distância e dispara RangedAttack (o herói dono atira).")]
    [SerializeField] private float attackRange = 0f;

    // Tempo de vida (Clone): 0 = para sempre. Ao acabar, Disappear() (clipe de sumir).
    public float Lifetime { get; set; }
    private float lifeElapsed;

    // Golpe de contato acertou: (este, alvos, dano por alvo) — o herói aplica os efeitos dele (ex.: Barbarian).
    public event System.Action<PetController, List<EnemyController>, float> HitLanded;
    // Ataque de longe chegou no quadro do acerto: (este, alvo) — o herói dono cria o projétil/vinha/chama.
    public event System.Action<PetController, EnemyController> RangedAttack;

    public HeroController OwnerHero => ownerHero;
    public Vector2 Facing => facing;
    // Clone (carta, 2026-12-10): não nulo = este pet é o clone do herói — golpe, ritmo, velocidade, alcance e tamanho
    // são os do herói agora (ICloneHero), nunca os números do prefab.
    public CloneSource Source { get; private set; }
    public string StatSourceId = StatSource.Pet; // resumo da run: Arma Desperta troca pela carta
    public Collider2D HitboxForFacing => GetHitboxForFacing();

    // Ultimate por clone (2026-12-11, docs/superpowers/specs/2026-12-11-ultimate-por-clone-design.md): clone parado que
    // nasce, faz a Ultimate do herói UMA vez e some. Sem IA, sem cartas do clone, e o acerto é do herói (sem
    // CloneSource.Enter): conta como Ultimate no resumo, energia e abates vão para o herói.
    public bool IsUltimateClone => ultimateOnly;
    private bool ultimateOnly, ultimateTriggered;
    private float ultimateElapsed;
    private int ultimateCastsLeft = 1; // Blood Mage (2026-12-12): repete a Ultimate N vezes, 1 anel por vez

    public void InitUltimateClone(CloneSource source, Vector2 aim, EnemyController target, float animSpeed, int casts = 1)
    {
        ultimateCastsLeft = Mathf.Max(1, casts);
        Source = source;
        source.Body = this;
        source.IsAlive = () => this != null && !isDead;
        ultimateOnly = true;
        attackTarget = target;
        if (aim.sqrMagnitude > 0.0001f) facing = aim.normalized;
        if (animator != null)
        {
            animator.SetFloat("DirX", facing.x);
            animator.SetFloat("DirY", facing.y);
            if (hasActionSpeedMultiplierParam) animator.SetFloat("ActionSpeedMultiplier", animSpeed);
        }
    }

    // Espera a fumaça de aparecer (Summon) acabar, toca a Ultimate 1 vez; some no fim dela ou no Timeout.
    private void TickUltimateClone()
    {
        ultimateElapsed += Time.deltaTime;
        if (UltimateCloneRules.ActionTimedOut(ultimateElapsed, UltimateCloneRules.Timeout, waitingForReturn)) { Disappear(); return; }
        if (ultimateTriggered || animator == null || AnimatorStateCheck.IsInState(animator, "Summon")) return;
        ultimateTriggered = true;
        isAttacking = true;
        attackHitFired = false;
        animator.SetTrigger("UltimateTrigger");
    }

    public void InitClone(CloneSource source)
    {
        Source = source;
        source.ShiftSinceLast = float.MaxValue; // nasce com o Shift pronto
        source.Body = this;
        source.IsAlive = () => this != null && !isDead;
        gameObject.AddComponent<CloneCardEffects>().Init(source, ownerHero); // cartas em volta do clone
        FollowHero();
    }

    // Shift ofensivo do clone (Fúria/Rugido) no ritmo do Shift do herói; o herói decide se vale (monstros em volta).
    private void TryCloneShift()
    {
        if (isAttacking || Source.ShiftRemaining > 0f || ownerHero == null) return;
        if (!CompanionRules.CloneShiftReady(Source.ShiftSinceLast, ownerHero.CloneShiftCooldown)) return;
        if (ownerHero is not ICloneHero cloneHero) return;
        bool used;
        using (CloneSource.Enter(Source)) used = cloneHero.CloneShift(Source, this);
        if (!used) return;
        Source.ShiftSinceLast = 0f;
        HeroStateCardEffects.CloneShiftUsed(transform.position, Source); // Spirit Link em volta do clone
    }

    // A cada quadro: tamanho do herói sem o Avatar dele (o clone tem o próprio), ritmo do primário e velocidade de animação.
    private void FollowHero()
    {
        if (ownerHero == null) return;
        transform.localScale = Vector3.one * CompanionRules.CloneScale(Mathf.Abs(owner.localScale.x), CardRunState.AvatarScale, Source.AvatarScale);
        if (hasActionSpeedMultiplierParam) animator.SetFloat("ActionSpeedMultiplier", ownerHero.CloneActionSpeed);
        attackCooldown.DurationMultiplier = CompanionRules.CloneAttackInterval(ownerHero.PrimaryCooldownSeconds) / Mathf.Max(0.0001f, attackCooldownDuration);
    }
    public float HitDamageNow => ownerHero != null
        ? PetHitRules.HitDamage(ownerHero.EffectsBaseDamage, heroDamageShare, damageMultiplier, temporaryDamageBonusMultiplier)
        : damage * damageMultiplier * temporaryDamageBonusMultiplier;
    private EnemyController attackTarget;

    private Transform owner;
    private bool ownedByBloodMage; // som do ataque: Elemental de Sangue (Blood Mage) x Urso (Ranger)
    private Transform teleportPoint; // pra onde o pet salta quando o jogador muda de andar
    private Animator animator;
    private bool hasIsMovingParam;
    private bool hasActionSpeedMultiplierParam;
    private AttackCooldown attackCooldown;
    private EnemyController currentTarget;
    private HeroController ownerHero;
    // IA 2026-12-08 (PetTargetRules): candidatos reavaliados a cada RetargetInterval, buffers reaproveitados (zero GC).
    private float retargetTimer;
    private readonly List<EnemyController> candidates = new();
    private readonly List<PetTargetCandidate> candidateInfo = new();
    private static readonly Color SmokeColor = new(0.75f, 0.75f, 0.75f, 0.9f);
    private float damageMultiplier = 1f;

    // Fênix Vingativa (Mage, Survival #27, perk) — bônus TEMPORÁRIO de dano, decaindo sozinho
    // (ver Update()), empilhado em CIMA do damageMultiplier normal (não substitui ele).
    private float temporaryDamageBonusMultiplier = 1f;
    private float temporaryDamageBonusRemaining;
    // Direção NE/NW/SE/SW só (Blend Tree de 4 pontos, mesmo esquema do quadrante do
    // Barbarian) — nunca fica em (0,0): precisa de um valor inicial não-zero pro Blend Tree
    // já nascer numa pose válida antes do primeiro movimento/ataque.
    private Vector2 facing = new Vector2(0.7f, -0.7f);
    private bool isAttacking;
    private bool attackHitFired;
    private bool hasUltimateTriggerParam; // só os clones têm o estado Ultimate
    private float cloneAttackElapsed;
    // Rework do Rogue (2026-12-14): o golpe/Ultimate solta lâminas que voltam ao clone; a ação só termina quando a última
    // voltar (EndWaitForReturn dispara o *_end). Enquanto espera, as travas de tempo não contam.
    private bool waitingForReturn;

    public void BeginWaitForReturn() => waitingForReturn = true;

    public void EndWaitForReturn(string endTrigger)
    {
        if (!waitingForReturn) return;
        waitingForReturn = false;
        cloneAttackElapsed = 0f;
        ultimateElapsed = 0f;
        if (this == null || isDead) return;
        if (animator != null && HasParameter(endTrigger)) animator.SetTrigger(endTrigger);
        else AnimationAttackEndEvent();
    }
    private const float CloneAttackTimeout = 3f; // 🔢 o clipe mais longo (ult do Ranger) tem ~1,6 s
    private bool isDead;
    private readonly List<EnemyController> hitTargets = new();

    // sizeMultiplier/actionSpeedMultiplier/damageMult/cooldownMult/chaseRadiusMult vêm do Mage
    // ou do Blood Mage (os 2 reaproveitam esta mesma classe) — upgrades do pet, decididos pelo
    // controlador do herói, não por este prefab (mesmo critério do resto do projeto — ver
    // comentário no PaladinHammer.cs/HeroProjectile.cs, por exemplo).
    // cooldownReductionMultiplier é um bônus EXTRA por cima do que actionSpeedMultiplier já
    // implica (Garras Ágeis/Fúria sem Pausa, perks) — os 2 se multiplicam no DurationMultiplier
    // final, mesmo critério de HeroController.SetActionSpeedMultiplier vs SetPrimaryCooldownMultiplier
    // (velocidade de ANIMAÇÃO e redução de COOLDOWN são 2 perks/upgrades diferentes).
    // chaseRadiusMultiplier não tem mais efeito: pets (2026-12-12) e clones (2026-12-15) caçam na tela inteira.
    public void Initialize(Transform petOwner, Transform spawnPoint, float sizeMultiplier, float actionSpeedMultiplier, float damageMult = 1f, float cooldownReductionMultiplier = 1f, float chaseRadiusMultiplier = 1f)
    {
        owner = petOwner;
        ownedByBloodMage = petOwner != null && petOwner.GetComponentInParent<BloodMage>() != null;
        ownerHero = petOwner != null ? petOwner.GetComponent<HeroController>() : null;
        teleportPoint = spawnPoint;
        damageMultiplier = damageMult;
        ApplyMultipliers(sizeMultiplier, actionSpeedMultiplier, cooldownReductionMultiplier);
    }

    // Etapa 4 — reaplicável a qualquer momento (cartas de pet pegas com o pet já em campo).
    public void ApplyMultipliers(float sizeMultiplier, float actionSpeedMultiplier, float cooldownReductionMultiplier, float damageMult = -1f)
    {
        if (damageMult >= 0f) damageMultiplier = damageMult; // catálogo de cartas — Primal Bond
        transform.localScale = Vector3.one * sizeMultiplier;
        if (hasActionSpeedMultiplierParam) animator.SetFloat("ActionSpeedMultiplier", actionSpeedMultiplier);
        // Animação mais rápida sem reduzir o cooldown de verdade deixaria o pet "animando
        // rápido mas atacando no mesmo ritmo de sempre" — igual ao Attack do herói, os 2
        // andam juntos por padrão, e a redução extra (perks/cartas) se soma em cima.
        attackCooldown ??= new AttackCooldown(attackCooldownDuration);
        attackCooldown.DurationMultiplier = cooldownReductionMultiplier / actionSpeedMultiplier;
    }

    // Fênix Vingativa (Mage, Survival #27, perk) — chamado pelo Mage quando o HERÓI leva dano.
    // Reaplicar enquanto já está ativo só reseta a duração (mesmo critério de
    // StatusEffectController.ApplyStatusEffect) — nunca empilha o bônus em cima dele mesmo.
    public void ApplyTemporaryDamageBonus(float bonusMultiplier, float duration)
    {
        // 2026-12-08: Fúria Compartilhada usa o mesmo bônus — o maior multiplicador e a maior duração ficam (PetHitRules).
        (temporaryDamageBonusMultiplier, temporaryDamageBonusRemaining) =
            PetHitRules.MergeBonus(temporaryDamageBonusMultiplier, temporaryDamageBonusRemaining, bonusMultiplier, duration);
    }

    // Fúria Compartilhada (atributo): usar a Ultimate dá +50% de dano aos pets por 5 s.
    public const float SharedFuryMultiplier = 1.5f, SharedFuryDuration = 5f;

    // 2026-12-09 (usuário): com 2+ pets eles faziam tudo igual e ficavam um dentro do outro. Todos os pets vivos,
    // pra espalhar os alvos (claimed) e se afastarem (PetTargetRules.Separation).
    private static readonly List<PetController> Active = new();
    private readonly List<Vector2> otherPets = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetActive() { Active.Clear(); viewFrame = -1; screenFrame = -1; screenEnemies.Clear(); } // domain reload OFF

    // Caça na tela (2026-12-12): a tela e os monstros nela são calculados 1x por frame para todos os pets juntos.
    private static int viewFrame = -1, screenFrame = -1;
    private static Vector2 viewCenter;
    private static readonly Collider2D[] screenBuffer = new Collider2D[512];
    private static readonly List<EnemyController> screenEnemies = new();
    private static void RefreshView()
    {
        if (viewFrame == Time.frameCount) return;
        viewFrame = Time.frameCount;
        WorldSpawnUtility.GetViewExtents(out viewCenter, out float halfW, out float halfH);
        AutoPlayRules.SetView(halfW, halfH);
    }
    // Lista compartilhada (recalculada 1x por frame) — quem usa de fora copia antes de mexer (Cleric, Julgamento).
    public static List<EnemyController> EnemiesOnScreen()
    {
        RefreshView();
        if (screenFrame == Time.frameCount) return screenEnemies;
        screenFrame = Time.frameCount;
        int n = Physics2D.OverlapCircle(viewCenter, AutoPlayRules.ScanRadius, ContactFilter2D.noFilter, screenBuffer);
        EnemyController.CollectDistinct(screenBuffer, n, screenEnemies);
        screenEnemies.RemoveAll(e => e == null || e.IsDead || !AutoPlayRules.OnScreen((Vector2)e.transform.position - viewCenter));
        return screenEnemies;
    }

    private void OnEnable()
    {
        GameEvents.OnUltimateUsed += HandleUltimateUsed;
        if (!Active.Contains(this)) Active.Add(this);
    }

    private void OnDisable()
    {
        GameEvents.OnUltimateUsed -= HandleUltimateUsed;
        Active.Remove(this);
    }

    // Outro pet já vai nele E está mais perto (empate: id menor) — o mais longe procura outro monstro livre.
    private bool ClaimedByOtherPet(EnemyController e)
    {
        Vector2 target = e.transform.position;
        float mine = ((Vector2)transform.position - target).sqrMagnitude;
        int myId = GetInstanceID();
        for (int i = 0; i < Active.Count; i++)
        {
            var other = Active[i];
            if (other == this || other == null || other.isDead || other.currentTarget != e) continue;
            if (PetTargetRules.YieldsTo(mine, ((Vector2)other.transform.position - target).sqrMagnitude, myId, other.GetInstanceID())) return true;
        }
        return false;
    }

    // Afasta dos outros pets perto demais (inclusive parado), sem atravessar o "Summon".
    // Devolve se empurrou: quem está parado (alvo no alcance / sem alvo) mas deslizando pela separação mostra o
    // andar na direção do empurrão — antes deslizava no Idle (clone do Druid humano, 2026-12-14).
    private bool SeparateFromOtherPets()
    {
        otherPets.Clear();
        int index = 0;
        for (int i = 0; i < Active.Count; i++)
        {
            var p = Active[i];
            if (p == this) { index = i; continue; }
            if (p != null && !p.isDead) otherPets.Add(p.transform.position);
        }
        if (otherPets.Count == 0) return false;
        Vector2 push = PetTargetRules.Separation(transform.position, otherPets, index);
        if (push == Vector2.zero || AnimatorStateCheck.IsInState(animator, "Summon")) return false;
        transform.position += (Vector3)(push * PetTargetRules.SeparationSpeed * Time.deltaTime);
        separationDir = push.normalized;
        return true;
    }
    private Vector2 separationDir;

    // Parado de propósito: anda no lugar só se a separação estiver empurrando.
    private void HoldOrSlide(bool pushed)
    {
        if (pushed && animator != null)
        {
            animator.SetFloat("DirX", separationDir.x);
            animator.SetFloat("DirY", separationDir.y);
        }
        SetMoving(pushed);
    }

    private void HandleUltimateUsed()
    {
        if (isDead || !petCardsApply || HeroController.Cards.Sum(CardAbility.None, CardStat.SharedFury) <= 0f) return;
        ApplyTemporaryDamageBonus(SharedFuryMultiplier, SharedFuryDuration);
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        // Achado real (console do usuário): Animator.SetBool/SetFloat num parâmetro que não
        // existe no Controller NÃO é silencioso — a Unity loga "Parameter 'X' does not exist"
        // toda vez. Cacheado 1x aqui (em vez de escanear animator.parameters todo frame em
        // SetMoving) pros 2 parâmetros que só o Elemental de Sangue tem de verdade (Phoenix
        // não) — ver comentário de SetMoving abaixo.
        hasIsMovingParam = HasParameter("IsMoving");
        hasActionSpeedMultiplierParam = HasParameter("ActionSpeedMultiplier");
        hasUltimateTriggerParam = HasParameter("UltimateTrigger");
        attackCooldown = new AttackCooldown(attackCooldownDuration);
    }

    private bool HasParameter(string paramName)
    {
        if (animator == null) return false;
        foreach (var p in animator.parameters)
        {
            if (p.name == paramName) return true;
        }
        return false;
    }

    // GameEvents.OnHeroRespawned (teleportava o pet junto quando o herói respawnava no mesmo
    // lugar) removido — GDD Deadline 8.1, Seção 3: o herói nunca mais é "respawnado", é
    // destruído e reinstanciado (GameplayBootstrap.RespawnHeroFresh()), que já chama
    // PetController.DestroyAll() antes de summonar o pet novo. Este pet nunca sobrevive pra
    // precisar teleportar.

    private void Update()
    {
        if (!GameplayGate.IsActive || owner == null || isDead || hidden) return;

        if (temporaryDamageBonusRemaining > 0f)
        {
            temporaryDamageBonusRemaining -= Time.deltaTime;
            if (temporaryDamageBonusRemaining <= 0f) temporaryDamageBonusMultiplier = 1f;
        }

        if (ultimateOnly) { TickUltimateClone(); return; }

        lifeElapsed += Time.deltaTime;
        if (CompanionRules.Expired(Lifetime, lifeElapsed)) { Disappear(); return; }
        if (Lifetime > 0f) FadeNearEnd();

        if (Source != null)
        {
            FollowHero();
            if (Source.LockoutRemaining > 0f) Source.LockoutRemaining -= Time.deltaTime;
            if (Source.ShiftRemaining > 0f) Source.ShiftRemaining -= Time.deltaTime;
            Source.ShiftSinceLast += Time.deltaTime;
            TryCloneShift();
        }
        attackCooldown.Tick(Time.deltaTime);
        // Trava de segurança do clone: golpe/ult que nunca recebeu o evento de fim (estado interrompido) não deixa o
        // clone parado para sempre.
        if (isAttacking && Source != null)
        {
            cloneAttackElapsed += Time.deltaTime;
            if (UltimateCloneRules.ActionTimedOut(cloneAttackElapsed, CloneAttackTimeout, waitingForReturn)) { isAttacking = false; attackCooldown.Start(); }
        }
        // Golpe em andamento: não se move nem re-escolhe alvo. Exceção (2026-12-15): lâmina/orbe no ar e o clipe do golpe já
        // acabou — o clone continua andando atrás do alvo (antes ficava plantado no Idle até o projétil voltar).
        bool waitingWalk = isAttacking && waitingForReturn && !InActionState();
        if (isAttacking && !waitingWalk) return;
        if (!isAttacking) cloneAttackElapsed = 0f;

        // Coleira: fora da tela larga o alvo e volta (1,5×); longe demais reaparece ao lado do herói.
        float distToOwner = Vector2.Distance(transform.position, owner.position);
        RefreshView();
        PetLeash leash = PetTargetRules.ScreenLeash((Vector2)transform.position - viewCenter, distToOwner);
        float speed = PetTargetRules.Speed(Source != null && ownerHero != null ? ownerHero.CurrentMoveSpeed : moveSpeed, ownerHero != null ? ownerHero.CurrentMoveSpeed : 0f, leash);
        if (leash == PetLeash.Teleport) { TeleportToOwner(); return; }
        if (leash == PetLeash.Return) { currentTarget = null; MoveTowards(owner.position, speed); return; }

        retargetTimer -= Time.deltaTime;
        if (retargetTimer <= 0f || currentTarget == null || currentTarget.IsDead)
        {
            retargetTimer = PetTargetRules.RetargetInterval;
            Retarget();
        }

        bool pushed = SeparateFromOtherPets();

        // Bate em QUALQUER monstro vivo no alcance (não só no alvo) — "anda mais do que ataca".
        float reach = Reach;
        var inReach = NearestInReach(reach);
        if (Source != null && inReach != null)
        {
            // Clone: entre um golpe e outro continua indo para o meio da horda (alcance longo não o deixa plantado).
            float toTarget = currentTarget != null ? Vector2.Distance(transform.position, currentTarget.transform.position) : 0f;
            bool targetInReach = currentTarget != null && toTarget <= reach;
            if (!waitingWalk && TryAttack((targetInReach ? currentTarget : inReach).transform)) return;
            if (toTarget > PetTargetRules.EngageDistance(reach)) MoveTowards(currentTarget.transform.position, speed);
            else HoldOrSlide(pushed);
        }
        else if (inReach != null)
        {
            HoldOrSlide(pushed);
            TryAttack(inReach.transform);
        }
        else if (currentTarget != null) MoveTowards(currentTarget.transform.position, speed);
        else if (distToOwner > leashDistance) MoveTowards(owner.position, speed);
        // Dentro do leash e sem alvo: fica parado, mantendo a última pose conhecida (Phoenix
        // cobre parado+movendo num "Fly" só — o Elemental de Sangue usa IsMoving pra
        // transicionar entre Idle e Move de verdade, ver SetMoving).
        else HoldOrSlide(pushed);
    }

    // No clipe do golpe/Ultimate (início ou fim): não anda.
    private bool InActionState() => animator != null
        && (AnimatorStateCheck.IsInState(animator, "Attack") || AnimatorStateCheck.IsInState(animator, "AttackEnd")
            || AnimatorStateCheck.IsInState(animator, "Ultimate") || AnimatorStateCheck.IsInState(animator, "UltimateEnd"));

    // Monta os candidatos (monstros vivos na tela) e escolhe o alvo pela PetTargetRules.
    private void Retarget()
    {
        candidates.Clear();
        candidates.AddRange(EnemiesOnScreen());
        candidateInfo.Clear();
        int current = -1;
        for (int i = 0; i < candidates.Count; i++)
        {
            var e = candidates[i];
            if (e == currentTarget) current = i;
            candidateInfo.Add(new PetTargetCandidate
            {
                position = e.transform.position,
                health = e.stats.health,
                isBossOrMini = e.IsBoss || e.IsMiniBoss,
                alive = !e.IsDead,
                claimed = ClaimedByOtherPet(e),
                marked = RangerMark.IsMarked(e), // Beastmaster (2026-12-14): a flecha marcou
            });
        }
        int pick = Source != null
            ? PetTargetRules.PickCrowd(candidateInfo, transform.position, current)
            : PetTargetRules.Pick(candidateInfo, transform.position, owner.position, PetTargetRules.ScreenChase, current);
        currentTarget = pick >= 0 ? candidates[pick] : null;
    }

    private float Reach => Source != null && ownerHero != null ? ownerHero.ClonePrimaryRange(Source, transform.localScale.x)
        : attackRange > 0f ? attackRange : contactRange;

    private EnemyController NearestInReach(float bestDist)
    {
        EnemyController best = null;
        for (int i = 0; i < candidates.Count; i++)
        {
            var e = candidates[i];
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d <= bestDist) { bestDist = d; best = e; }
        }
        return best;
    }

    private void TeleportToOwner()
    {
        Sfx.Play(SoundId.PetVanish); // sistema de som (lista B) — "puf" de fumaça
        PixelBurstPool.Burst(transform.position, 8, Vector2.up, 360f, 2f, 0f, 0.35f, SmokeColor, front: true);
        transform.position = teleportPoint != null ? teleportPoint.position : owner.position;
        PixelBurstPool.Burst(transform.position, 8, Vector2.up, 360f, 2f, 0f, 0.35f, SmokeColor, front: true);
        currentTarget = null;
        retargetTimer = 0f;
    }

    // Phoenix não tem esse parâmetro no Animator. Suposição antiga errada (achado real, console
    // do usuário): SetBool() num parâmetro inexistente NÃO é silencioso, a Unity loga
    // "Parameter 'IsMoving' does not exist" toda chamada — por isso o hasIsMovingParam
    // (cacheado 1x em Awake). Só o Elemental de Sangue (Sprint 30) realmente usa IsMoving pra
    // transicionar entre Idle e Move (mesmo critério do IsMoving do EnemyController/HeroController).
    private float secondsStill;
    private void SetMoving(bool moving)
    {
        secondsStill = moving ? 0f : secondsStill + Time.deltaTime;
        if (hasIsMovingParam) animator.SetBool("IsMoving", PetTargetRules.ShowsMoving(secondsStill));
    }

    private void MoveTowards(Vector2 destination, float speed)
    {
        Vector2 dir = (destination - (Vector2)transform.position).normalized;
        facing = dir;
        SetMoving(true);
        if (animator != null)
        {
            animator.SetFloat("DirX", dir.x);
            animator.SetFloat("DirY", dir.y);
        }

        // Movimento real nunca durante "Summon" — mesmo critério do HeroController pro "Walk".
        // Sem isso, o pet deslizava durante o clipe de Summon (antes do Animator sair dele de
        // verdade), feio demais visualmente. Checagem negativa (em vez de "só durante Fly")
        // de propósito: Phoenix cobre parado+movendo num "Fly" só, mas o Elemental de Sangue
        // (Sprint 30) tem Idle e Move separados — os 2 formatos precisam funcionar aqui.
        if (AnimatorStateCheck.IsInState(animator, "Summon")) return;
        transform.position += (Vector3)(dir * speed * Time.deltaTime);
    }

    private bool TryAttack(Transform target)
    {
        if (!attackCooldown.TryConsume()) return false;

        isAttacking = true;
        attackHitFired = false;
        attackTarget = target != null ? target.GetComponent<EnemyController>() : null;
        if (target != null) facing = ((Vector2)(target.position - transform.position)).normalized;
        // Clone com a barra própria cheia: a ultimate do herói no lugar do golpe.
        bool ult = Source != null && hasUltimateTriggerParam && CompanionRules.CloneReadyToUlt(Source.Energy, Source.EnergyMax, attackTarget != null);
        if (animator != null)
        {
            animator.SetFloat("DirX", facing.x);
            animator.SetFloat("DirY", facing.y);
            animator.SetTrigger(ult ? "UltimateTrigger" : "AttackTrigger");
        }
        return true;
    }

    // Animation Event -- mesmo instante exato do golpe do Barbarian/Melee comum.
    public void AnimationAttackHitEvent()
    {
        if (attackHitFired) return;
        attackHitFired = true;

        if (Source != null)
        {
            if (ownerHero is ICloneHero cloneHero)
                using (CloneSource.Enter(Source)) cloneHero.CloneAttack(Source, this, attackTarget != null && !attackTarget.IsDead ? attackTarget : null);
            return;
        }

        using var statSource = StatSource.Push(StatSourceId); // resumo da run: tudo deste golpe é do pet
        if (attackRange > 0f)
        {
            if (attackTarget != null && !attackTarget.IsDead) RangedAttack?.Invoke(this, attackTarget);
            return;
        }

        Collider2D hitbox = GetHitboxForFacing();
        if (hitbox == null) return;
        Sfx.Play(biteEffect == StatusEffectType.Fire ? SoundId.PetPhoenixAttack : ownedByBloodMage ? SoundId.PetBloodAttack : SoundId.PetBearAttack); // Fênix = fogo; Elemental de Sangue; Urso

        // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
        // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
        var results = new Collider2D[128];
        int count = hitbox.Overlap(ContactFilter2D.noFilter, results);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(results, count, hitTargets);
        // Dano do herói × heroDamageShare (PetHitRules.HitDamage — pets 100% desde 2026-12-12); sem herói (não acontece em jogo), cai no valor do prefab.
        float finalDamage = HitDamageNow;
        // Cartas de pet (2026-12-08): Mordida Ardente aplica o DoT do pet; Vínculo Vital ativa a regeneração do herói por 3 s.
        float searing = petCardsApply ? HeroController.Cards.Sum(CardAbility.None, CardStat.SearingBite) : 0f;
        int vitalLevel = petCardsApply ? HeroController.Cards.Level(CardAbility.None, CardStat.VitalBond) : 0;
        int hits = 0;
        foreach (var enemy in hitTargets)
        {
            if (enemy == null || enemy.IsDead) continue;
            // Beastmaster (2026-12-14): golpe mais forte no monstro marcado pela flecha (Presa Marcada).
            enemy.TakeDamage(RangerMark.IsMarked(enemy) ? finalDamage * RangerMark.DamageMultiplier : finalDamage, isDirectPlayerHit: false); // dano de Pet, sem Game Feel (decisão do usuário: só o hit direto do jogador aciona)
            hits++;
            if (searing > 0f && enemy != null && !enemy.IsDead)
            {
                var status = enemy.GetComponent<StatusEffectController>();
                float biteDps = PetHitRules.BiteDps(finalDamage, searing);
                if (status != null && PetHitRules.ShouldApplyBite(status.StrongestDps(biteEffect), status.EffectiveDps(biteDps)))
                    status.ApplyStatusEffect(biteEffect, PetHitRules.BiteDuration, biteDps);
            }
        }
        // Contador único da run: todos os pets enchem os mesmos 10 golpes (pedido do usuário).
        if (PetHitRules.TriggersVitalBond(vitalLevel, hits)) CardRunState.VitalWindow = HealRules.TriggerWindow; // regenera por 3 s (HeroController.UpdateHpRegen)
        if (hits > 0) HitLanded?.Invoke(this, hitTargets, finalDamage);
    }

    // Animation Event do clone, no instante do impacto da ultimate do herói. A barra volta a 0 e, como no herói, os
    // abates logo depois não enchem (lockout).
    public void AnimationCloneUltimateEvent()
    {
        if (attackHitFired || Source == null) return;
        attackHitFired = true;
        if (ultimateOnly)
        {
            // Ultimate do herói saindo do clone: fonte nula = acerto do herói (resumo "skill:2", energia, abates).
            ultimateCastsLeft--;
            if (ownerHero is ICloneHero ultHero) ultHero.CloneUltimate(Source, this, attackTarget != null && !attackTarget.IsDead ? attackTarget : null);
            return;
        }
        Source.Energy = 0f;
        if (ownerHero != null) Source.LockoutRemaining = ownerHero.UltimateEnergyLockoutSeconds;
        if (ownerHero is ICloneHero cloneHero)
            using (CloneSource.Enter(Source)) cloneHero.CloneUltimate(Source, this, attackTarget != null && !attackTarget.IsDead ? attackTarget : null);
    }

    // Animation Event, fim do clipe de ataque.
    public void AnimationAttackEndEvent()
    {
        if (waitingForReturn) return; // lâminas no ar: o fim é o *_end, depois de EndWaitForReturn

        if (ultimateOnly)
        {
            // Ultimate por clone: acabou a Ultimate, some — a não ser que ainda tenha repetições (o Tick toca de novo).
            // As repetições contam no evento do anel (trava attackHitFired); o fim pode chegar 2x ao reiniciar o clipe.
            if (!ultimateTriggered || !attackHitFired) return;
            if (ultimateCastsLeft > 0) { ultimateTriggered = false; ultimateElapsed = 0f; isAttacking = false; return; }
            Disappear(); return;
        }
        isAttacking = false;
        // Clone: como no herói, a recarga do primário só começa a contar quando o golpe termina (senão a animação
        // "comia" a recarga e o clone atacava bem mais rápido que o herói).
        if (Source != null) attackCooldown.Start();
    }

    // Mesmo critério de 4 quadrantes do Barbarian.GetHitboxForFacing().
    private Collider2D GetHitboxForFacing()
    {
        bool east = facing.x >= 0f;
        bool north = facing.y >= 0f;
        if (north) return east ? attackHitboxNE : attackHitboxNW;
        return east ? attackHitboxSE : attackHitboxSW;
    }

    // Chamado pelo Mage/Blood Mage quando o herói morre (GDD: "o pet também vai para a
    // animação de desaparecer") — toca o clipe de die/disappear e só destrói o objeto quando
    // ele termina (AnimationDieEndEvent), não Destroy() instantâneo.
    // Blood Mage (2026-12-12): Elemental temporário some (fim da vida ou limite) — mega SummonBurst explode aqui.
    public event System.Action<PetController> Vanishing;
    public bool IsGone => isDead;

    public void Disappear()
    {
        if (isDead) return;
        Vanishing?.Invoke(this);
        isDead = true;
        isAttacking = false;
        if (animator != null) animator.SetTrigger("DieTrigger");
    }

    // Rework do Mage (2026-12-14) — Renascer: a Fênix some quando o Mage teleporta (sem animação de morte) e volta
    // na chegada tocando o "Summon" do zero. Escondida: sem sprite/luz/collider e sem IA (Update sai cedo).
    private bool hidden;
    public bool IsHidden => hidden;
    private Renderer[] hideRenderers;
    private Behaviour[] hideLights;
    private Collider2D[] hideColliders;
    private bool[] hideWasOn;
    private static readonly int SummonState = Animator.StringToHash("Summon");

    public void Hide()
    {
        if (hidden || isDead) return;
        hidden = true;
        isAttacking = false;
        hideRenderers = GetComponentsInChildren<Renderer>(true);
        var lights = new List<Behaviour>();
        foreach (var b in GetComponentsInChildren<Behaviour>(true))
            if (b != null && b.GetType().Name == "Light2D") lights.Add(b);
        hideLights = lights.ToArray();
        hideColliders = GetComponentsInChildren<Collider2D>(true);
        hideWasOn = new bool[hideRenderers.Length + hideLights.Length + hideColliders.Length];
        int k = 0;
        foreach (var r in hideRenderers) { hideWasOn[k++] = r.enabled; r.enabled = false; }
        foreach (var l in hideLights) { hideWasOn[k++] = l.enabled; l.enabled = false; }
        foreach (var c in hideColliders) { hideWasOn[k++] = c.enabled; c.enabled = false; }
    }

    public void Reappear(Vector2 at)
    {
        if (!hidden) return;
        hidden = false;
        transform.position = at;
        int k = 0;
        foreach (var r in hideRenderers) { bool on = hideWasOn[k++]; if (r != null) r.enabled = on; }
        foreach (var l in hideLights) { bool on = hideWasOn[k++]; if (l != null) l.enabled = on; }
        foreach (var c in hideColliders) { bool on = hideWasOn[k++]; if (c != null) c.enabled = on; }
        if (animator != null && animator.HasState(0, SummonState)) animator.Play(SummonState, 0, 0f);
    }

    // Companheiro com vida curta (Elemental temporário): fica meio transparente no último segundo.
    private SpriteRenderer[] fadeRenderers;
    private void FadeNearEnd()
    {
        float left = Lifetime - lifeElapsed;
        if (left > 1f) return;
        fadeRenderers ??= GetComponentsInChildren<SpriteRenderer>();
        float a = Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(left));
        foreach (var r in fadeRenderers) if (r != null) { var c = r.color; c.a = a; r.color = c; }
    }

    // Animation Event, no fim do clipe de die/disappear.
    public void AnimationDieEndEvent()
    {
        Destroy(gameObject);
    }

    // GDD Deadline 8.1, Seção 3 — achado real: GameplayBootstrap.RespawnHeroFresh() agora
    // destrói e reinstancia o herói do zero a cada dia (retry ou avanço), em vez de só
    // reposicionar a mesma instância. O pet antigo (owner agora destruído) ficaria congelado
    // pra sempre na cena — Update() já tem guard de `owner == null`, mas nunca se autodestrói
    // sozinho. O herói novo já resumona seu próprio pet via AnimationSummonPetEvent, como
    // sempre fez; este método só limpa o que sobrou do herói anterior.
    public static void DestroyAll()
    {
        var pets = Object.FindObjectsByType<PetController>(FindObjectsSortMode.None);
        foreach (var pet in pets)
        {
            if (pet != null) Destroy(pet.gameObject);
        }
    }
}
