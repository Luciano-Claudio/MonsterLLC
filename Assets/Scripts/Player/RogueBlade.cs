using System.Collections.Generic;
using UnityEngine;

// Rework do Rogue (2026-12-14, docs/superpowers/specs/2026-12-14-rogue-rework-especializacoes-design.md):
// lâminas do Dançarino de Lâminas. 3 modos:
// - Bumerangue (primário): vai reto até o alcance e volta perseguindo o DONO onde ele estiver (herói ou clone);
//   atravessa todo mundo, 1 golpe por monstro na ida e 1 na volta (RogueRules.BladeCanHit).
// - Shuriken (Ultimate): teleguiada, acerta N monstros diferentes (RogueRules.PickShurikenTarget, espalhando pela
//   Volley) e volta ao dono.
// - Estilhaço: reto, some no 1º acerto (filhas das cartas Divisão/Ricochete e da Estilhaçada; filhas não geram filhas).
// O giro é o clipe do próprio prefab (Animator) — a lâmina não rotaciona pela direção.
// Acerto por OverlapCircle a cada quadro (não OnTriggerEnter): o monstro que já está dentro quando o bumerangue vira
// para voltar precisa levar o golpe da volta, e o Enter não dispara de novo.
public class RogueBlade : MonoBehaviour
{
    public static readonly List<RogueBlade> Active = new List<RogueBlade>();

    // Rogue morre, troca de spec, a run acaba: nenhuma lâmina fica no ar. Cada uma avisa o grupo no OnDestroy.
    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
            if (Active[i] != null) Destroy(Active[i].gameObject);
        Active.Clear();
    }

    private enum Mode { Boomerang, Shuriken, Shard }

    [System.NonSerialized] public GameObject SourcePrefab; // de onde nascem os estilhaços (o Rogue preenche)

    private Mode mode;
    private Transform owner;
    private Vector2 direction;
    private float damage, speed, range, lifetime, elapsed, traveled, hitRadius;
    private LayerMask enemies;
    private CardAbility ability;
    private Volley volley;
    private RogueBladeGroup group;
    private bool groupNotified;
    private RogueRules.BladeLeg leg = RogueRules.BladeLeg.Out;
    private readonly HashSet<EnemyController> hitOut = new HashSet<EnemyController>();
    private readonly HashSet<EnemyController> hitBack = new HashSet<EnemyController>();
    private bool projectileCards;
    private EnemyController steerTarget;
    private CloneSource cloneSource;
    private string statSource;

    // Shuriken
    private int targetsLeft;
    private float seekRadius;
    private EnemyController target;
    private float shatterPercent;

    // Estilhaço
    private EnemyController ignore;

    private static readonly Collider2D[] overlap = new Collider2D[128];
    private readonly List<EnemyController> found = new List<EnemyController>(64);
    private readonly List<float> distances = new List<float>(64);
    private readonly List<int> ranks = new List<int>(64);
    private readonly List<bool> hitByThis = new List<bool>(64);
    private readonly List<int> claims = new List<int>(64);

    private readonly PixelTrail trail = new PixelTrail(new Color(0.75f, 0.8f, 0.9f, 0.7f), 0.03f, 0.15f, 0f);

    private void Awake()
    {
        PhysicsUtility.EnsureKinematicRigidbody2D(gameObject);
        var circle = GetComponent<CircleCollider2D>();
        hitRadius = circle != null ? circle.radius : 0.3f;
        Active.Add(this);
    }

    private void OnDestroy()
    {
        Active.Remove(this);
        ReleaseTarget();
        if (!groupNotified) { groupNotified = true; group?.Done(); }
    }

    public void LaunchBoomerang(Transform owner, Vector2 dir, float damage, float speed, float range, float lifetime,
        LayerMask enemies, CardAbility ability, Volley volley, RogueBladeGroup group)
    {
        Begin(Mode.Boomerang, owner, dir, damage, speed, range, lifetime, enemies, ability, volley, group);
        projectileCards = ability == CardAbility.Primary;
        if (projectileCards)
        {
            LodestoneMagnets.Add(transform); // Magnetita
            this.speed *= ProjectileCards.SpeedFactor;  // Windpiercer: mais rápido e mais longe
            this.range *= ProjectileCards.SpeedFactor;
            transform.localScale *= ProjectileCards.SizeFactor; // Gravity Core
        }
    }

    public void LaunchShuriken(Transform owner, float damage, float speed, int targets, float seekRadius, float lifetime,
        LayerMask enemies, Volley claims, RogueBladeGroup group)
    {
        Begin(Mode.Shuriken, owner, Vector2.up, damage, speed, 0f, lifetime, enemies, CardAbility.Ultimate, claims, group);
        targetsLeft = Mathf.Max(1, targets);
        this.seekRadius = seekRadius;
        PickNextTarget();
    }

    public void LaunchShard(Vector2 dir, float damage, float speed, float distance, LayerMask enemies, CardAbility ability,
        EnemyController ignore)
    {
        Begin(Mode.Shard, null, dir, damage, speed, distance, distance / Mathf.Max(0.01f, speed) + 0.5f, enemies, ability, null, null);
        this.ignore = ignore;
    }

    // Item Estilhaçada na Ultimate: cada acerto da shuriken solta estilhaços (fração do dano do acerto).
    public void SetShatter(float percent) => shatterPercent = percent;

    private void Begin(Mode m, Transform o, Vector2 dir, float dmg, float spd, float rng, float life, LayerMask mask,
        CardAbility ab, Volley v, RogueBladeGroup g)
    {
        mode = m;
        owner = o;
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
        damage = dmg;
        speed = spd;
        range = rng;
        lifetime = life;
        enemies = mask;
        ability = ab;
        volley = v;
        group = g;
        group?.Add();
        cloneSource = CloneSource.Current;
        statSource = StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.Skill(ab == CardAbility.Ultimate ? 2 : 0));
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;

        elapsed += Time.deltaTime;
        if (elapsed >= lifetime) { Destroy(gameObject); return; }

        switch (mode)
        {
            case Mode.Boomerang: TickBoomerang(); break;
            case Mode.Shuriken: TickShuriken(); break;
            default: TickShard(); break;
        }
        trail.Tick(transform.position, Time.deltaTime);
    }

    // ---------- Bumerangue ----------
    private void TickBoomerang()
    {
        if (leg == RogueRules.BladeLeg.Out)
        {
            if (projectileCards)
            {
                var steered = ProjectileCards.Steer(transform.position, direction, ref steerTarget, Time.deltaTime, volley); // Predator's Eye (só na ida)
                direction = steered;
            }
            Move(direction);
            if (traveled >= range) leg = RogueRules.BladeLeg.Back;
        }
        else if (!ReturnHome()) return;
        HitAlongTheWay();
    }

    private void HitAlongTheWay()
    {
        int n = Physics2D.OverlapCircle(transform.position, WorldHitRadius, ContactFilter(), overlap);
        EnemyController.CollectDistinct(overlap, n, found);
        foreach (var enemy in found)
        {
            if (enemy == null || enemy.IsDead) continue;
            bool onOut = hitOut.Contains(enemy), onBack = hitBack.Contains(enemy);
            if (!RogueRules.BladeCanHit(leg, onOut, onBack)) continue;
            (leg == RogueRules.BladeLeg.Out ? hitOut : hitBack).Add(enemy);
            float factor = volley == null ? 1f
                : VolleyRules.HitFactor(volley.RegisterHit(enemy.GetInstanceID()), enemy.IsBoss || enemy.IsMiniBoss);
            Hit(enemy, damage * factor);
            if (projectileCards) SpawnCardChildren(enemy, damage * factor);
        }
    }

    // ---------- Shuriken ----------
    private void TickShuriken()
    {
        if (leg == RogueRules.BladeLeg.Back) { ReturnHome(); return; }
        if (target == null || target.IsDead) { ReleaseTarget(); if (!PickNextTarget()) return; }

        Vector2 to = (Vector2)target.transform.position - (Vector2)transform.position;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= Mathf.Max(step, WorldHitRadius))
        {
            var hit = target;
            ReleaseTarget();
            hitOut.Add(hit);
            Hit(hit, damage);
            if (shatterPercent > 0f) SpawnShatter(hit);
            targetsLeft--;
            if (targetsLeft <= 0) leg = RogueRules.BladeLeg.Back;
            else PickNextTarget();
            return;
        }
        direction = to.normalized;
        Move(direction);
    }

    // Escolhe o próximo alvo (não acertado por esta, espalhando pela Volley, boss > mini boss > perto). Sem alvo = volta.
    private bool PickNextTarget()
    {
        int n = Physics2D.OverlapCircle(transform.position, seekRadius, ContactFilter(), overlap);
        EnemyController.CollectDistinct(overlap, n, found);
        distances.Clear(); ranks.Clear(); hitByThis.Clear(); claims.Clear();
        for (int i = found.Count - 1; i >= 0; i--) if (found[i] == null || found[i].IsDead) found.RemoveAt(i);
        foreach (var e in found)
        {
            distances.Add(Vector2.Distance(transform.position, e.transform.position));
            ranks.Add(e.IsBoss ? 2 : e.IsMiniBoss ? 1 : 0);
            hitByThis.Add(hitOut.Contains(e));
            claims.Add(volley != null ? volley.Claims(e.GetInstanceID()) : 0);
        }
        int best = RogueRules.PickShurikenTarget(distances, ranks, hitByThis, claims, seekRadius);
        if (best < 0) { leg = RogueRules.BladeLeg.Back; return false; }
        target = found[best];
        volley?.Claim(target.GetInstanceID());
        return true;
    }

    private void ReleaseTarget()
    {
        if (target != null) volley?.Unclaim(target.GetInstanceID());
        target = null;
    }

    // ---------- Estilhaço ----------
    private void TickShard()
    {
        Move(direction);
        if (traveled >= range) { Destroy(gameObject); return; }
        int n = Physics2D.OverlapCircle(transform.position, WorldHitRadius, ContactFilter(), overlap);
        EnemyController.CollectDistinct(overlap, n, found);
        foreach (var enemy in found)
        {
            if (enemy == null || enemy.IsDead || ReferenceEquals(enemy, ignore)) continue;
            Hit(enemy, damage);
            Destroy(gameObject);
            return;
        }
    }

    // ---------- Comum ----------
    private float WorldHitRadius => hitRadius * Mathf.Abs(transform.lossyScale.x);

    private ContactFilter2D ContactFilter()
    {
        var f = new ContactFilter2D();
        f.SetLayerMask(enemies);
        f.useTriggers = true;
        return f;
    }

    private void Move(Vector2 dir)
    {
        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(dir * step);
        traveled += step;
    }

    // Volta perseguindo o dono. false = sumiu (chegou ou o dono não existe mais).
    private bool ReturnHome()
    {
        if (owner == null) { Destroy(gameObject); return false; }
        Vector2 to = (Vector2)owner.position - (Vector2)transform.position;
        float step = speed * Time.deltaTime;
        if (to.magnitude <= Mathf.Max(step, RogueRules.BoomerangCatchRadius)) { Destroy(gameObject); return false; }
        direction = to.normalized;
        Move(direction);
        return true;
    }

    private void Hit(EnemyController enemy, float amount)
    {
        using (StatSource.Push(statSource)) HeroDamage.Direct(enemy, amount, ability, pierce: true, from: cloneSource);
        Sfx.Play(SoundId.ClericBoltHit); // provisório
    }

    // Cartas de projétil no bumerangue (como a RogueBomb): Divisão e Ricochete viram estilhaços.
    private void SpawnCardChildren(EnemyController hit, float hitDamage)
    {
        var t = RunSettings.Current;
        if (t == null) return;
        if (ProjectileCards.SplitChance > 0f && Random.value < ProjectileCards.SplitChance)
        {
            SpawnShard(ProjectileCards.Rotate(direction, 45f), hitDamage * t.shardDamagePercent, hit, 1f);
            SpawnShard(ProjectileCards.Rotate(direction, -45f), hitDamage * t.shardDamagePercent, hit, 1f);
        }
        if (ProjectileCards.Ricochet)
        {
            var next = ProjectileCards.RicochetTarget(transform.position, hit);
            if (next != null) SpawnShard(((Vector2)(next.transform.position - transform.position)).normalized, hitDamage * t.ricochetDamagePercent, hit, 1f);
        }
    }

    private void SpawnShatter(EnemyController hit)
    {
        foreach (float angle in UltimateCardRules.ShardAngles)
            SpawnShard(ProjectileCards.Rotate(direction, angle), damage * shatterPercent, hit, UltimateCardRules.ShardScale);
    }

    private void SpawnShard(Vector2 dir, float shardDamage, EnemyController source, float scale)
    {
        if (SourcePrefab == null) return;
        var obj = Instantiate(SourcePrefab, transform.position, Quaternion.identity, transform.parent);
        obj.transform.localScale = transform.localScale * scale;
        var shard = obj.GetComponent<RogueBlade>();
        if (shard == null) return;
        using (CloneSource.Enter(cloneSource))
        using (StatSource.Push(statSource))
            shard.LaunchShard(dir, shardDamage, speed, RogueRules.BoomerangRange * 0.5f, enemies, ability, source);
    }
}
