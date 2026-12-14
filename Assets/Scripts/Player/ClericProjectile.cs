using UnityEngine;

// Projétil do ataque primário do Cleric — persegue o monstro-alvo (Homing) até acertá-lo ou
// perdê-lo; ao acertar com reserva de dano sobrando, PARA de perseguir e continua reto na
// última direção (GDD Seção 17.6), podendo ainda perfurar outros monstros no caminho (mesmo
// comportamento de reserva-por-hit do RangerArrow). Rotação contínua do sprite durante o voo
// — mesma técnica da flecha do Ranger (GDD), não o HeroProjectile (esse troca entre 8 poses
// fixas via Animator, não rotaciona; não serve aqui porque o projétil muda de direção em
// voo). Ao esgotar a reserva num hit OU alcançar maxDistance sem acertar ninguém, toca a
// animação de impacto (orientação fixa, mesmo padrão do RogueBomb/MageFireball) antes de
// sumir de verdade.
// speed/maxDistance/knockbackForce NÃO são serializados aqui de propósito — são valores de
// upgrade, decididos pelo Cleric (controlador) e recebidos em Launch().
// Ativação do Cleric (2026-12-11): acerto por HeroDamage.Direct (crítico, cartas de dano); Penance põe Fogo;
// cartas de projétil (tamanho, velocidade, Predator's Eye depois que perde o alvo, Divisão, Ricochete, Magnetita)
// como a RangerKnife — filhas não geram filhas.
public class ClericProjectile : MonoBehaviour
{
    [SerializeField] private Animator animator; // opcional — só se houver clipe de impacto dedicado (ver Impact())

    private EnemyController homingTarget;
    private Vector2 direction;
    private float damageReserve;
    private float speed;
    private float maxDistance;
    private float knockbackForce;
    private float distanceTraveled;
    private bool isHoming = true;
    private bool impacted;

    private bool fire;
    private float fireSeconds;
    private bool isChild;
    private EnemyController ignoreTarget; // filha: o inimigo que gerou a cópia não é acertado de novo
    private EnemyController steerTarget;  // Predator's Eye, depois que o homing próprio acabou
    private float launchSpeed, launchDistance;
    private CloneSource cloneSource; // nulo = herói (clone: reflexo do herói)
    private string statSource;       // resumo da run: fonte deste lançamento

    // Julgamento (rework 2026-12-14): no acerto, o fogo vira o ClericFireJump (pula e marca). Filhas só queimam e marcam.
    private GameObject fireJumpPrefab;
    private int fireJumps;
    private LayerMask fireEnemies;

    public void SetFireJump(GameObject prefab, int jumps, LayerMask enemies)
    {
        fireJumpPrefab = prefab; fireJumps = jumps; fireEnemies = enemies;
    }

    public float DamageReserve => damageReserve;
    public bool Fire => fire;

    // Ver PhysicsUtility — sem Rigidbody2D, o trigger deste projétil às vezes nunca disparava
    // (tunelamento, bug crítico reportado pelo usuário, 2026-10-25).
    private void Awake() => PhysicsUtility.EnsureKinematicRigidbody2D(gameObject);

    // A luz do voo já vem do prefab (filho "Light", Multiply amarelada) — nada de FireLight extra aqui.
    // Polimento (etapa 4): rastro branco-dourado, sem gravidade (luz, não brasa).
    private readonly PixelTrail holyTrail = new PixelTrail(new Color(1f, 0.95f, 0.7f, 0.9f), 0.02f, 0.2f, 0f);

    public void Launch(EnemyController target, float reserve, float projectileSpeed, float projectileMaxDistance,
        float projectileKnockbackForce, bool applyFire, float applyFireSeconds)
    {
        homingTarget = target;
        isHoming = target != null;
        Vector2 dir = target != null ? ((Vector2)target.transform.position - (Vector2)transform.position).normalized : Vector2.up;
        Begin(dir, reserve, projectileSpeed, projectileMaxDistance, projectileKnockbackForce, applyFire, applyFireSeconds);
    }

    private void Begin(Vector2 dir, float reserve, float projectileSpeed, float projectileMaxDistance,
        float projectileKnockbackForce, bool applyFire, float applyFireSeconds)
    {
        cloneSource ??= CloneSource.Current;
        statSource ??= StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.Skill(0));
        direction = dir;
        damageReserve = reserve;
        launchSpeed = projectileSpeed; launchDistance = projectileMaxDistance;
        speed = projectileSpeed * ProjectileCards.SpeedFactor;              // Windpiercer
        maxDistance = projectileMaxDistance * ProjectileCards.SpeedFactor;
        if (!isChild) transform.localScale *= ProjectileCards.SizeFactor;  // Gravity Core
        knockbackForce = projectileKnockbackForce;
        fire = applyFire;
        fireSeconds = applyFireSeconds;
        LodestoneMagnets.Add(transform); // Magnetita
        ApplyRotation();
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        if (impacted) return;

        // Alvo morreu/destruído antes de alcançar — GDD não cobre esse caso; tratado como o
        // mesmo desfecho de "acertou com reserva sobrando": para de perseguir, continua reto.
        if (isHoming && homingTarget == null) isHoming = false;

        if (isHoming)
        {
            direction = ((Vector2)homingTarget.transform.position - (Vector2)transform.position).normalized;
            ApplyRotation();
        }
        else
        {
            var steered = ProjectileCards.Steer(transform.position, direction, ref steerTarget, Time.deltaTime); // Predator's Eye
            if (steered != direction) { direction = steered; ApplyRotation(); }
        }

        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);
        distanceTraveled += step;
        holyTrail.Tick(transform.position, Time.deltaTime);
        if (distanceTraveled >= maxDistance) Impact();
    }

    private void ApplyRotation()
    {
        // Mesmo ajuste do EnemyProjectile/RangerArrow — sprite de referência aponta pra "cima".
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (impacted) return;

        var enemy = other.GetComponent<EnemyController>();
        if (enemy == null || enemy.IsDead) return;
        if (ReferenceEquals(enemy, ignoreTarget)) return;

        float damageDealt = Mathf.Min(damageReserve, enemy.stats.health);
        using (StatSource.Push(statSource)) HeroDamage.Direct(enemy, damageDealt, CardAbility.Primary, pierce: true, from: cloneSource);
        enemy.ApplyKnockback(direction, knockbackForce);
        Sfx.Play(SoundId.ClericBoltHit);
        if (fire)
            using (StatSource.Push(statSource))
            using (CloneSource.Enter(cloneSource))
                ClericFireJump.Ignite(isChild ? null : fireJumpPrefab, enemy, damageDealt, fireSeconds, isChild ? 0 : fireJumps, fireEnemies);
        SpawnCardChildren(enemy, damageDealt);

        damageReserve -= damageDealt;
        if (damageReserve <= 0f) { Impact(); return; }

        isHoming = false; // reserva sobrando — para de perseguir, segue reto (GDD)
        if (enemy == homingTarget) homingTarget = null;
    }

    // Penance: 50% do dano do acerto por segundo (ClericRules.FireDps). Usado também pela Oração (Cleric.cs).
    public static void ApplyFire(EnemyController enemy, float hitDamage, float seconds)
    {
        if (enemy == null || enemy.IsDead || seconds <= 0f) return;
        float dps = ClericRules.FireDps(hitDamage);
        if (dps <= 0f) return;
        var status = enemy.GetComponent<StatusEffectController>();
        if (status != null) status.ApplyStatusEffect(StatusEffectType.Fire, seconds, dps);
    }

    private void SpawnCardChildren(EnemyController hit, float damageDealt)
    {
        if (isChild || damageDealt <= 0f) return;
        var t = RunSettings.Current;
        if (ProjectileCards.SplitChance > 0f && Random.value < ProjectileCards.SplitChance)
        {
            SpawnChild(ProjectileCards.Rotate(direction, 45f), damageDealt * t.shardDamagePercent, hit);
            SpawnChild(ProjectileCards.Rotate(direction, -45f), damageDealt * t.shardDamagePercent, hit);
        }
        if (ProjectileCards.Ricochet)
        {
            var next = ProjectileCards.RicochetTarget(transform.position, hit);
            if (next != null) SpawnChild(((Vector2)(next.transform.position - transform.position)).normalized, damageDealt * t.ricochetDamagePercent, hit);
        }
    }

    private void SpawnChild(Vector2 dir, float reserve, EnemyController source)
    {
        var obj = Instantiate(gameObject, transform.position, Quaternion.identity, transform.parent);
        obj.transform.localScale = transform.localScale; // mesma escala do pai
        var child = obj.GetComponent<ClericProjectile>();
        child.isChild = true;
        child.ignoreTarget = source;
        child.isHoming = false;
        child.cloneSource = cloneSource; // cópia do projétil do clone continua sendo do clone
        child.statSource = statSource;
        child.Begin(dir.normalized, reserve, launchSpeed, launchDistance, knockbackForce, fire, fireSeconds);
    }

    // Esgotou a reserva num hit OU alcançou maxDistance sem acertar ninguém — os 2 únicos
    // jeitos do projétil "acabar" (GDD).
    private void Impact()
    {
        if (impacted) return; // evita disparar 2x se Update() e OnTriggerEnter2D colidirem no mesmo frame
        impacted = true;

        // A rotação em ângulo livre só faz sentido durante o voo — a animação de impacto tem
        // orientação fixa própria, não a de voo (mesmo critério do RogueBomb/MageFireball).
        transform.rotation = Quaternion.identity;

        if (animator != null) animator.SetTrigger("ImpactTrigger");
        else Destroy(gameObject); // sem Animator/clipe dedicado, some na hora (placeholder aceitável)
    }

    // Animation Event, no último frame do clipe de impacto (só chamado se um Animator
    // dedicado estiver configurado no prefab — ver Impact()).
    public void AnimationImpactEndEvent()
    {
        Destroy(gameObject);
    }
}
