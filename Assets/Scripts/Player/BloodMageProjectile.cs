using System.Collections.Generic;
using UnityEngine;

// Primário do Blood Mage — projétil reto em 1 de 8 direções fixas, com RESERVA de dano: vai
// pro Impact assim que a reserva esgotar OU a distância máxima ser alcançada, o que vier
// primeiro (GDD Seção 17.10/13). Reserva padrão = o próprio dano (BloodMage.cs,
// damageReserveMultiplier = 1) — cada projétil vale exatamente 1 hit por padrão; só perfura
// mais de 1 monstro se esse multiplicador for upado. Sem valor de balanceamento próprio —
// tudo recebido via Launch() (convenção desde a Sprint 27b).
public class BloodMageProjectile : MonoBehaviour
{
    [SerializeField] private Animator animator; // opcional — só se houver clipe de impacto dedicado

    private Vector2 direction;
    private float hitDamage; // dano de um hit "cheio"
    private float remainingReserve;
    private LayerMask enemyLayerMask;
    private float speed;
    private float maxDistance;
    private float distanceTraveled;
    private bool impacted;
    private readonly HashSet<EnemyController> hitEnemies = new HashSet<EnemyController>();
    private CardAbility ability = CardAbility.Primary;
    private float bleedFraction;  // Sacrifício: fração do dano do acerto por segundo (0 = sem sangramento)
    private float bleedSeconds;
    private CloneSource source;   // clone que lançou (nulo = herói)
    // Invocador (mega KillSummon): avisado quando o acerto mata.
    public System.Action<EnemyController> OnKill;
    // Cartas de projétil (2026-12-20) — mesmo padrão do ClericProjectile; filhos nunca geram filhos.
    private bool isChild;
    private EnemyController steerTarget;
    private float launchSpeed, launchDistance;

    // Ver PhysicsUtility — sem Rigidbody2D, o trigger deste projétil às vezes nunca disparava
    // (tunelamento, bug crítico reportado pelo usuário, 2026-10-25).
    private void Awake() => PhysicsUtility.EnsureKinematicRigidbody2D(gameObject);

    public void Launch(Vector2 dir, float fullHitDamage, float reserve, LayerMask layerMask, float projectileSpeed, float maxTravelDistance,
        CardAbility hitAbility = CardAbility.Primary, float bleedFractionPerSecond = 0f, float bleedDuration = 0f, CloneSource from = null)
    {
        ability = hitAbility;
        bleedFraction = bleedFractionPerSecond;
        bleedSeconds = bleedDuration;
        source = from;
        direction = dir.normalized;
        hitDamage = fullHitDamage;
        remainingReserve = reserve;
        enemyLayerMask = layerMask;
        launchSpeed = projectileSpeed; launchDistance = maxTravelDistance;
        speed = projectileSpeed * ProjectileCards.SpeedFactor;              // Windpiercer
        maxDistance = maxTravelDistance * ProjectileCards.SpeedFactor;
        if (!isChild) transform.localScale *= ProjectileCards.SizeFactor;  // Gravity Core
        ApplyRotation();
    }

    private void ApplyRotation()
    {
        // Sprite de referência nasce apontando pra "cima" (N, +Y) — mesma técnica do
        // PaladinHammer/RangerArrow/MageFireball.
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        if (impacted) return;

        var steered = ProjectileCards.Steer(transform.position, direction, ref steerTarget, Time.deltaTime); // Predator's Eye
        if (steered != direction) { direction = steered; ApplyRotation(); }

        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);
        distanceTraveled += step;
        if (distanceTraveled >= maxDistance) Impact();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (impacted) return;
        // Mesmo filtro do PaladinHammer/RangerArrow — monstros têm hitboxes de ataque
        // Untagged (AttackHitbox_N/S/E/W) como filhos; sem isso, o projétil já "gasta" o
        // OnTriggerEnter2D contra elas (GetComponent falha, early return) antes de alcançar o
        // corpo principal de verdade, dependendo da ordem física dos contatos no frame.
        if (!other.CompareTag("Enemy")) return;

        var enemy = other.GetComponent<EnemyController>();
        if (enemy == null || hitEnemies.Contains(enemy) || HealthSystem.IsDead(enemy.stats.health)) return;
        hitEnemies.Add(enemy);

        float damageDealt = Mathf.Min(hitDamage, remainingReserve);
        // Ativação (2026-12-12): dano pelas cartas (crítico, multiplicadores, efeitos de acerto).
        var hit = HeroDamage.Direct(enemy, damageDealt, ability, from: source);
        BloodMageBleed.Apply(enemy, hit.damage, bleedFraction, bleedSeconds);
        if (hit.killed) OnKill?.Invoke(enemy);
        SpawnCardChildren(enemy, damageDealt);
        remainingReserve -= damageDealt;

        if (remainingReserve <= 0f) Impact();
    }

    private void SpawnCardChildren(EnemyController hit, float damageDealt)
    {
        if (isChild || damageDealt <= 0f) return;
        var t = RunSettings.Current;
        if (ProjectileCards.SplitChance > 0f && Random.value < ProjectileCards.SplitChance) // Shattered Prism
        {
            SpawnChild(ProjectileCards.Rotate(direction, 45f), damageDealt * t.shardDamagePercent, hit);
            SpawnChild(ProjectileCards.Rotate(direction, -45f), damageDealt * t.shardDamagePercent, hit);
        }
        if (!ProjectileCards.Ricochet) return; // Ricochet Fate
        var next = ProjectileCards.RicochetTarget(transform.position, hit);
        if (next != null) SpawnChild((Vector2)(next.transform.position - transform.position), damageDealt * t.ricochetDamagePercent, hit);
    }

    private void SpawnChild(Vector2 dir, float damage, EnemyController origin)
    {
        var obj = Instantiate(gameObject, transform.position, Quaternion.identity, transform.parent);
        obj.transform.localScale = transform.localScale;
        var child = obj.GetComponent<BloodMageProjectile>();
        child.isChild = true;
        child.hitEnemies.Add(origin); // não acerta de novo quem gerou a cópia
        child.OnKill = OnKill;
        child.Launch(dir, damage, damage, enemyLayerMask, launchSpeed, launchDistance, ability, bleedFraction, bleedSeconds, source);
    }

    private void Impact()
    {
        if (impacted) return;
        impacted = true;
        transform.rotation = Quaternion.identity;

        if (animator != null)
        {
            animator.SetTrigger("ImpactTrigger"); // destruição vem de AnimationImpactEndEvent
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Animation Event, no fim do clipe de impacto (só chamado se houver Animator dedicado).
    public void AnimationImpactEndEvent()
    {
        Destroy(gameObject);
    }
}
