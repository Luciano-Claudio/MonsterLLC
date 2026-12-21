using System.Collections.Generic;
using UnityEngine;

// Divine God (Bestiário Andar 10, boss final): sem direção nas animações (idle/attack/cast/dmg/die são clipes únicos).
// O idle já é a animação de andar, por isso MoveInDirection usa o estado "Idle".
//
// 2026-12-21 (pedido do usuário) — 10 mil de dano em todo golpe (antes matava na hora) e ataques por fase de vida
// (DivineGodRules), sempre com aviso no chão e sem repetir o anterior:
// - Básico: perto = explosão em volta dele; longe = 5 raios em sequência. É o único que usa o pipeline de Attack da base.
// - Passo Divino: some, a luz marca onde o herói está, reaparece ali e explode.
// - Cruz do Julgamento: raios em 4 linhas saindo dele, alternando reta/diagonal.
// - Círculo do Julgamento: anel em volta do herói com 1 abertura e, depois, um raio grande no centro.
// - Guarda Celestial (1 vez, 50%): 2 Divine Guardians; invulnerável até os dois morrerem.
// - Juízo Final (abaixo de 25%): recarga pela metade e o Passo Divino emenda em Cruz/Círculo.
public class DivineGodController : EnemyController
{
    [Header("Faixas de ataque (dentro = explosão, fora = raios)")]
    [SerializeField] private float meleeRange = 4.5f; // 🔢 para em 80% disto: fora do contato
    [SerializeField] private float blastRadius = 5f;  // 🔢 explosão centrada nele

    [Header("Raios")]
    [SerializeField] private GameObject rayStrikePrefab;
    [SerializeField] private int raysPerCast = 5;
    [SerializeField] private float rayScatterRadius = 2.5f; // 🔢
    [SerializeField] private float centerRayScale = 1.8f;   // 🔢 raio final do Círculo

    [Header("Guarda Celestial")]
    [SerializeField] private GameObject guardianPrefab;
    [SerializeField] private float guardianDistance = 6f; // 🔢
    [SerializeField] private float guardMaxSeconds = 45f; // 🔢 segurança: guardião preso nunca trava a run

    [Header("Aviso no chão")]
    [SerializeField] private Sprite[] glowFrames;
    [SerializeField] private Sprite areaSprite;
    [SerializeField] private int groundSortingLayerId;

    [Header("Dano de contato")]
    [SerializeField] private float contactDamageCooldown = 1.5f; // 🔢
    [SerializeField] private Collider2D bodyCollider;
    [SerializeField] private GameObject shadow;

    private const float VanishSeconds = 0.875f, HiddenSeconds = 0.6f, ReturnSpeed = 1.6f, ReturnSeconds = 1f / ReturnSpeed;
    private const float BlastHitSeconds = 0.5f / BlastAnimatorSpeed; // AnimationHitEvent do melee_attack
    public const float BlastAnimatorSpeed = 0.7f; // velocidade do estado MeleeAttack no controller
    private const float SpecialRange = 20f, CrossStagger = 0.15f, CastWindup = 0.3f;
    private const float GuardianLeash = 25f;
    private const float ContactGrace = 1f; // 🔢 depois do Passo Divino: tempo de sair de cima dele
    private static readonly Color GuardTint = new(0.55f, 0.75f, 1f, 1f);

    private enum Act { None, Vanish, Hidden, Return, Blast, Cast, Guard }
    private Act act;
    private float actElapsed, castSeconds, contactBackIn;
    private EnemyContactDamage contact;

    private DivineAttack last, next;
    private bool basicRunning, crossDiagonal;
    private int raysFiredThisCast;

    private enum GuardState { Waiting, Pending, Active, Done }
    private GuardState guard;
    private float guardElapsed;
    private bool guardiansSpawned;
    private readonly List<EnemyController> guardians = new();
    private ExplosionWarningArea shield;

    private struct QueuedRay { public float delay; public Vector2 position; public float scale; }
    private readonly List<QueuedRay> queued = new();
    private readonly List<Vector2> offsets = new();

    private bool Gone => act == Act.Vanish || act == Act.Hidden || act == Act.Return;
    public bool IsUntouchable => Gone || guard == GuardState.Pending || guard == GuardState.Active;
    private int Phase => DivineGodRules.Phase(stats.health / stats.maxHealth);

#if UNITY_EDITOR
    public string DebugState => $"{act} próximo={next} último={last} guarda={guard} fila={queued.Count}";
    public void DebugForce(DivineAttack attack) { next = attack; attackAnimationCooldown.ResetTimeRemaining(); }
#endif

    protected override void Awake()
    {
        base.Awake();
        contact = GetComponent<EnemyContactDamage>();
        if (contact != null) contact.Initialize(stats.attackDamage, contactDamageCooldown);
    }

    protected override void Update()
    {
        base.Update();
        if (!GameplayGate.IsActive || ResumeGrace.MonstersFrozen || IsDead) return;
        TickQueue(Time.deltaTime);
        TickGuard(Time.deltaTime);
        if (contactBackIn > 0f && (contactBackIn -= Time.deltaTime) <= 0f && contact != null) contact.Suspended = false;
    }

    // ===================== Escolha e movimento =====================

    protected override void Move(float deltaTime)
    {
        if (act != Act.None)
        {
            SetMoving(false);
            TickAct(deltaTime);
            return;
        }

        if (basicRunning) // o golpe da base acabou (Move não roda durante ele)
        {
            basicRunning = false;
            FinishAttack(DivineAttack.Basic);
        }

        if (guard == GuardState.Pending) { BeginGuard(); return; }

        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;
        if (animator != null) animator.SetBool("InMeleeRange", distance <= meleeRange);

        if (attackAnimationCooldown.IsReady)
        {
            if (next == DivineAttack.None) next = DivineGodRules.Next(last, Phase, Random.value);
            if (next != DivineAttack.Basic && distance <= SpecialRange) { BeginSpecial(next); return; }
        }

        if (distance > meleeRange * 0.8f)
        {
            SetMoving(true);
            MoveInDirection(toPlayer.normalized, walkStateName: "Idle");
        }
        else SetMoving(false);
    }

    protected override bool InAttackRange() => act == Act.None && next == DivineAttack.Basic
        && Vector2.Distance(transform.position, player.position) <= stats.attackRadius;

    protected override void OnAttackStarted()
    {
        basicRunning = true;
        raysFiredThisCast = 0;
        if (Vector2.Distance(transform.position, player.position) <= meleeRange) Warn(transform.position, blastRadius, BlastHitSeconds);
    }

    private void FinishAttack(DivineAttack done)
    {
        last = done;
        next = DivineAttack.None;
        attackAnimationCooldown.Start(); // a pausa conta do FIM do ataque
        if (Phase == 3) attackAnimationCooldown.ReduceTimeRemaining(attackAnimationCooldown.Duration * (1f - DivineGodRules.FinalCooldownFactor));
    }

    protected override bool InOwnAction => act != Act.None;
    protected override bool SpeedsUpAttackWhenHit => false; // apanhar não adianta a explosão

    // ===================== Ataques especiais =====================

    private void BeginSpecial(DivineAttack attack)
    {
        Sfx.Play(SoundId.BossCharge);
        SetMoving(false);
        switch (attack)
        {
            case DivineAttack.Step:
                SetAct(Act.Vanish);
                contactBackIn = 0f;
                HideBody();
                Play("Vanish");
                break;
            case DivineAttack.Cross:
                BeginCast(attack, 2.4f);
                DivineGodRules.CrossOffsets(crossDiagonal, offsets);
                crossDiagonal = !crossDiagonal;
                for (int i = 0; i < offsets.Count; i++) QueueRay(CastWindup + i / 4 * CrossStagger, (Vector2)transform.position + offsets[i], 1f);
                break;
            case DivineAttack.Circle:
                BeginCast(attack, 2.4f);
                DivineGodRules.RingOffsets(Random.Range(0, DivineGodRules.RingSlots), offsets);
                foreach (var o in offsets) QueueRay(CastWindup, (Vector2)player.position + o, 1f);
                QueueRay(CastWindup + 0.9f, player.position, centerRayScale);
                break;
        }
        next = attack;
    }

    private void BeginCast(DivineAttack attack, float seconds)
    {
        SetAct(Act.Cast);
        castSeconds = seconds;
        next = attack;
        Play("CastRay");
    }

    private void TickAct(float deltaTime)
    {
        actElapsed += deltaTime;
        switch (act)
        {
            case Act.Vanish:
                if (actElapsed < VanishSeconds) return;
                SetAct(Act.Hidden);
                if (shadow != null) shadow.SetActive(false);
                TeleportTo(player.position); // chão onde o herói está: sempre andável e carregado
                Warn(transform.position, blastRadius, HiddenSeconds + ReturnSeconds + BlastHitSeconds);
                break;
            case Act.Hidden:
                if (actElapsed < HiddenSeconds) return;
                SetAct(Act.Return);
                if (shadow != null) shadow.SetActive(true);
                if (animator != null) animator.speed = ReturnSpeed;
                Play("Appear");
                break;
            case Act.Return:
                if (actElapsed < ReturnSeconds) return;
                SetAct(Act.Blast);
                if (animator != null) animator.speed = 1f;
                if (bodyCollider != null) bodyCollider.enabled = true;
                Play("MeleeAttack");
                break;
            case Act.Blast:
                if (actElapsed < BlastHitSeconds + 0.3f) return;
                contactBackIn = ContactGrace;
                SetAct(Act.None);
                FinishAttack(DivineAttack.Step);
                if (Phase == 3 && guard != GuardState.Pending)
                    BeginSpecial(Random.value < 0.5f ? DivineAttack.Cross : DivineAttack.Circle); // Juízo Final: emenda
                break;
            case Act.Cast:
                if (actElapsed < castSeconds) return;
                EndCast();
                FinishAttack(next);
                break;
            case Act.Guard:
                if (!guardiansSpawned && actElapsed >= 1f) SpawnGuardians();
                if (actElapsed < 1.5f) return;
                EndCast();
                FinishAttack(DivineAttack.None);
                break;
        }
    }

    private void EndCast()
    {
        SetAct(Act.None);
        if (animator != null) animator.SetTrigger("CastEndTrigger");
    }

    private void SetAct(Act value) { act = value; actElapsed = 0f; }

    private void Play(string state)
    {
        if (animator == null) return;
        animator.ResetTrigger("CastEndTrigger");
        animator.ResetTrigger("DamageTrigger");
        animator.Play(state, 0, 0f);
    }

    private void HideBody()
    {
        if (bodyCollider != null) bodyCollider.enabled = false;
        if (contact != null) contact.Suspended = true;
    }

    // ===================== Golpes =====================

    public override void AnimationHitEvent()
    {
        if (act == Act.Blast) { PlayAttackSound(ranged: false); Blast(); }
        else base.AnimationHitEvent();
    }

    protected override void ExecuteAttackHit() => Blast();

    // Distância até o corpo do herói, sem colisor próprio: um trigger filho também contaria como contato.
    private void Blast()
    {
        var heroCollider = PlayerCollider;
        var hero = PlayerHero;
        if (heroCollider == null || hero == null || IsDead) return;
        if (Vector2.Distance(heroCollider.ClosestPoint(transform.position), transform.position) > blastRadius) return;
        using (StatSource.Push(StatSourceId)) hero.TakeDamage(stats.attackDamage);
    }

    // Animation Event, 1x por loop do cast. Nos especiais o clipe é só pose: quem solta os raios é a fila.
    public void AnimationCastRayEvent()
    {
        if (!basicRunning) return;
        raysFiredThisCast++;
        if (player != null) SpawnRay((Vector2)player.position + Random.insideUnitCircle * rayScatterRadius, 1f);
        if (raysFiredThisCast < raysPerCast) return;
        if (animator != null) animator.SetTrigger("CastEndTrigger");
        AnimationAttackEndEvent();
    }

    private void QueueRay(float delay, Vector2 position, float scale) =>
        queued.Add(new QueuedRay { delay = delay, position = position, scale = scale });

    private void TickQueue(float deltaTime)
    {
        for (int i = queued.Count - 1; i >= 0; i--)
        {
            var q = queued[i];
            q.delay -= deltaTime;
            if (q.delay > 0f) { queued[i] = q; continue; }
            queued.RemoveAt(i);
            SpawnRay(q.position, q.scale);
        }
    }

    private void SpawnRay(Vector2 position, float scale)
    {
        if (rayStrikePrefab == null) return;
        var ray = Instantiate(rayStrikePrefab, position, Quaternion.identity, ContainerFor(IsBoss)).GetComponent<DivineRayStrike>();
        ray.transform.localScale = new Vector3(scale, scale, 1f);
        ray.AttackerSource = StatSourceId;
        ray.Initialize(stats.attackDamage, player);
    }

    private void Warn(Vector3 position, float radius, float hitAt) =>
        DivineGroundLight.Create(position, ContainerFor(IsBoss), glowFrames, areaSprite, groundSortingLayerId, radius, hitAt);

    // ===================== Guarda Celestial =====================

    public override void TakeDamage(float amount, bool isDirectPlayerHit = true)
    {
        if (IsDead || IsUntouchable) return;
        if (guard != GuardState.Waiting) { base.TakeDamage(amount, isDirectPlayerHit); return; }

        base.TakeDamage(DivineGodRules.CapBeforeGuard(amount, stats.health, stats.maxHealth), isDirectPlayerHit);
        if (IsDead || stats.health > stats.maxHealth * DivineGodRules.GuardAt + 0.5f) return;
        guard = GuardState.Pending; // começa quando o ataque atual acabar; já não toma dano
        ShowShield(true);
    }

    private void BeginGuard()
    {
        guard = GuardState.Active;
        guardElapsed = 0f;
        SetMoving(false);
        SetAct(Act.Guard);
        Play("CastRay");
        Sfx.Play(SoundId.BossCharge);
        for (int side = -1; side <= 1; side += 2) Warn(GuardianPosition(side), 2f, 1f);
    }

    private Vector3 GuardianPosition(int side)
    {
        Vector3 wanted = transform.position + Vector3.right * (side * guardianDistance);
        var graph = ChunkTerrainGenerator.OpenWorldGraph;
        return graph != null && graph.Linecast(transform.position, wanted) ? transform.position : wanted; // parede no meio: nasce no boss
    }

    private void SpawnGuardians()
    {
        guardiansSpawned = true;
        if (guardianPrefab == null) return;
        for (int side = -1; side <= 1; side += 2)
        {
            var obj = Instantiate(guardianPrefab, GuardianPosition(side), Quaternion.identity, ContainerFor(IsBoss));
            WorldSpawnUtility.RestrictToOpenWorldGraph(obj);
            var guardian = obj.GetComponent<EnemyController>();
            guardian.SetSpawnInfo(10, false);
            guardian.GrantsXp = false;
            guardian.dropsLoot = false;
            guardian.ForceImmediateAggro();
            SpriteOutline.Apply(obj.GetComponent<SpriteRenderer>(), OutlineKind.MiniBoss); // dourado: "mate estes"
            guardians.Add(guardian);
        }
    }

    private void TickGuard(float deltaTime)
    {
        if (guard != GuardState.Active || !guardiansSpawned) return;
        guardElapsed += deltaTime;
        bool anyAlive = false;
        foreach (var g in guardians)
        {
            if (g == null || g.IsDead) continue;
            anyAlive = true;
            if (player != null && Vector2.Distance(g.transform.position, player.position) > GuardianLeash) g.TeleportTo(transform.position);
        }
        if (anyAlive && guardElapsed < guardMaxSeconds) return;
        KillGuardians();
        guard = GuardState.Done;
        ShowShield(false);
    }

    private void KillGuardians()
    {
        foreach (var g in guardians)
            if (g != null && !g.IsDead) g.TakeDamage(float.MaxValue, isDirectPlayerHit: false);
        guardians.Clear();
    }

    private void ShowShield(bool on)
    {
        ExternalTint = on ? GuardTint : (Color?)null;
        if (on && shield == null)
        {
            shield = ExplosionWarningArea.Create(transform, areaSprite, groundSortingLayerId, 2, new Color(0.5f, 0.75f, 1f, 0.4f), Color.clear);
            shield.Show(meleeRange);
        }
        else if (!on && shield != null) { Destroy(shield.gameObject); shield = null; }
    }

    protected override void Die()
    {
        queued.Clear();
        ShowShield(false);
        if (animator != null) animator.speed = 1f;
        KillGuardians();
        HideBody(); // sem contato durante a animação de morte
        base.Die();
    }
}
