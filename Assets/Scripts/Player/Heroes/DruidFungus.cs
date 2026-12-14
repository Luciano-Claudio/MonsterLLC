using System.Collections.Generic;
using UnityEngine;

// Rework do Druid (2026-12-14 — docs/superpowers/specs/2026-12-14-druid-rework-especializacoes-design.md): fungo que a
// Coruja (Verdant Grace) solta enquanto voa. Script leve, fora do sistema de pets (sem etiqueta Pet, sem cartas de pet,
// sem collider: monstro não ataca fungo). Procura o monstro mais perto (preferindo quem não está envenenado), vai até
// ele pulando (jump_e/jump_w), envenena na hora com attack_e/attack_w e, depois de N monstros ou do tempo de vida, toca
// o die e some. Estados do Animator tocados por nome (controller do DruidFungusBuilder, sem transições).
public class DruidFungus : MonoBehaviour
{
    private const float SearchInterval = 0.2f; // 🔢
    private const float AttackReach = 0.6f;    // 🔢 distância de ataque

    private static readonly List<DruidFungus> alive = new();
    public static IReadOnlyList<DruidFungus> Alive => alive;

    // Troca de spec, morte do Druid, fim da run: some com todos na hora.
    public static void ClearAll()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
            if (alive[i] != null) Destroy(alive[i].gameObject);
        alive.Clear();
    }

    // Teto de vivos: o mais velho some na hora (sai da lista já, para o laço de quem chama andar).
    public void Despawn()
    {
        alive.Remove(this);
        Destroy(gameObject);
    }

    private enum State { Seek, Hop, Attack, Dying }

    private Animator animator;
    private float poisonDps;
    private int targetsLeft;
    private float hopSpeed;
    private float age;
    private float stateTimer;
    private float searchTimer;
    private bool facingEast = true;
    private State state;
    private EnemyController target;
    private readonly HashSet<EnemyController> attacked = new();
    private readonly List<EnemyController> found = new();
    private readonly List<EnemyController> nearby = new();
    private readonly List<float> distances = new();
    private readonly List<bool> poisoned = new();
    private string playing;

    private void Awake() => animator = GetComponentInChildren<Animator>();

    public void Launch(float poisonDps, int targets, float hopSpeed)
    {
        this.poisonDps = poisonDps;
        targetsLeft = Mathf.Max(1, targets);
        this.hopSpeed = hopSpeed;
        age = 0f;
        state = State.Seek;
        searchTimer = 0f;
        attacked.Clear();
        if (!alive.Contains(this)) alive.Add(this);
        Play(Side("idle"));
    }

    private void OnDestroy() => alive.Remove(this);

    private void Update()
    {
        if (state == State.Dying)
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f) Destroy(gameObject);
            return;
        }
        age += Time.deltaTime;
        if (age >= DruidRules.FungusLifetime) { Die(); return; }

        switch (state)
        {
            case State.Seek: UpdateSeek(); break;
            case State.Hop: UpdateHop(); break;
            case State.Attack: UpdateAttack(); break;
        }
    }

    private void UpdateSeek()
    {
        searchTimer -= Time.deltaTime;
        if (searchTimer > 0f) return;
        searchTimer = SearchInterval;
        target = FindTarget();
        if (target == null) { Play(Side("idle")); return; }
        state = State.Hop;
    }

    private void UpdateHop()
    {
        if (!Valid(target)) { state = State.Seek; searchTimer = 0f; return; }
        Vector2 pos = transform.position;
        Vector2 to = (Vector2)target.transform.position - pos;
        if (Mathf.Abs(to.x) > 0.01f) facingEast = to.x > 0f;
        if (to.magnitude <= AttackReach) { StartAttack(); return; }
        Play(Side("jump"));
        transform.position = Vector2.MoveTowards(pos, target.transform.position, hopSpeed * Time.deltaTime);
    }

    private void StartAttack()
    {
        facingEast = target.transform.position.x >= transform.position.x;
        Play(Side("attack"), restart: true);
        var status = target.GetComponent<StatusEffectController>();
        if (status != null) status.ApplyStatusEffect(StatusEffectType.Poison, DruidRules.PoisonSeconds, poisonDps);
        attacked.Add(target);
        targetsLeft--;
        state = State.Attack;
        stateTimer = ClipLength(Side("attack"), 0.75f);
    }

    private void UpdateAttack()
    {
        stateTimer -= Time.deltaTime;
        if (stateTimer > 0f) return;
        if (targetsLeft <= 0) { Die(); return; }
        state = State.Seek;
        searchTimer = 0f;
    }

    private void Die()
    {
        alive.Remove(this); // não conta mais no teto enquanto o die toca
        state = State.Dying;
        Play("die", restart: true);
        stateTimer = ClipLength("die", 0.9f);
    }

    private EnemyController FindTarget()
    {
        nearby.Clear(); distances.Clear(); poisoned.Clear();
        found.Clear();
        CardEffectsUtil.Nearby(transform.position, DruidRules.FungusSeekRadius, null, found);
        foreach (var e in found)
        {
            if (!Valid(e) || attacked.Contains(e)) continue;
            var status = e.GetComponent<StatusEffectController>();
            nearby.Add(e);
            distances.Add(Vector2.Distance(transform.position, e.transform.position));
            poisoned.Add(status != null && status.IsEffectActive(StatusEffectType.Poison));
        }
        int i = DruidRules.PickFungusTarget(distances, poisoned, DruidRules.FungusSeekRadius);
        return i >= 0 ? nearby[i] : null;
    }

    private static bool Valid(EnemyController e) => e != null && !e.IsDead;

    private string Side(string prefix) => prefix + (facingEast ? "_e" : "_w");

    private void Play(string state, bool restart = false)
    {
        if (animator == null || (!restart && playing == state)) return;
        playing = state;
        animator.Play(state, 0, 0f);
    }

    private float ClipLength(string clipName, float fallback)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return fallback;
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip != null && clip.name == clipName) return clip.length;
        return fallback;
    }
}
