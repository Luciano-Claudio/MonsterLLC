using System.Collections.Generic;
using UnityEngine;

// Ativação do Gunslinger (2026-12-11, docs/superpowers/specs/2026-12-11-gunslinger-ativacao-design.md): a bala deixou
// de ser hitscan e virou um projétil pequeno e muito rápido — assim TODAS as cartas de projétil (Núcleo de Gravidade,
// Perfura-Vento, Olho do Predador, Prisma, Ricochete, Magnetita) valem para ele, sem itens exclusivos.
// Acerto por varredura do trecho andado no quadro (CircleCast), não por trigger: a 60 u/s a bala anda ~1 unidade por
// quadro e atravessaria monstros pequenos sem disparar o trigger. Visual = risco de 1 pixel criado no código (como as
// faíscas do PixelBurstPool) — o Gunslinger não tem sprite de bala. Esqueleto copiado do ClericProjectile.
public class GunslingerBullet : MonoBehaviour, IPooledProjectile
{
    [SerializeField] private GameObject impactVfxPrefab;   // GunslingerImpactVfx — o mesmo do hitscan antigo
    [SerializeField] private float impactVfxDuration = 0.5f;
    [SerializeField] private LayerMask enemyLayerMask;
    [SerializeField] private float hitRadius = 0.15f;       // 🔢 raio da varredura (tamanho cheio; Gravity Core multiplica)
    [SerializeField] private SpriteRenderer tracer;

    private Vector2 direction;
    private float damage, speed, maxDistance, distanceTraveled, critBonus, patchSeconds, patchScale;
    private int pierceLeft; // -1 = ilimitado
    private CardAbility ability;
    private bool forceCrit, fire, isChild, done;
    private CloneSource cloneSource;
    private string statSource;
    private EnemyController steerTarget;
    private EnemyController lockTarget; // mira assistida do Deadeye: persegue este até acertar
    private float launchSpeed, launchDistance;
    private readonly HashSet<EnemyController> alreadyHit = new();

    private static Sprite pixel;
    private static readonly RaycastHit2D[] Buffer = new RaycastHit2D[16];
    private static readonly ContactFilter2D BaseFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };

    public float Damage => damage;
    public bool Fire => fire;

    public void ResetForReuse()
    {
        distanceTraveled = 0f; isChild = false; done = false; steerTarget = null; lockTarget = null;
        cloneSource = null; statSource = null; alreadyHit.Clear();
    }

    // pierce: quantos monstros a bala ainda atravessa depois do 1º (0 = para no 1º, −1 = ilimitado).
    // patchSeconds > 0 = deixa pocinha de fogo no fim (Hellfire); patchScale = tamanho dela.
    public void Launch(Vector2 dir, float bulletDamage, CardAbility bulletAbility, float bulletSpeed, float bulletMaxDistance,
        int pierce, bool alwaysCrit, float bonusCrit, bool applyFire, float firePatchSeconds, float firePatchScale,
        CloneSource from = null)
    {
        cloneSource = from ?? CloneSource.Current;
        statSource = StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.SkillFor(bulletAbility));
        if (!isChild) transform.localScale *= ProjectileCards.SizeFactor; // Gravity Core (filha já nasce na escala do pai)
        Begin(dir, bulletDamage, bulletAbility, bulletSpeed, bulletMaxDistance, pierce, alwaysCrit, bonusCrit, applyFire, firePatchSeconds, firePatchScale);
    }

    private void Begin(Vector2 dir, float bulletDamage, CardAbility bulletAbility, float bulletSpeed, float bulletMaxDistance,
        int pierce, bool alwaysCrit, float bonusCrit, bool applyFire, float firePatchSeconds, float firePatchScale)
    {
        direction = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.up;
        damage = bulletDamage; ability = bulletAbility;
        launchSpeed = bulletSpeed; launchDistance = bulletMaxDistance;
        speed = bulletSpeed * ProjectileCards.SpeedFactor;              // Perfura-Vento
        maxDistance = bulletMaxDistance * ProjectileCards.SpeedFactor;
        pierceLeft = pierce; forceCrit = alwaysCrit; critBonus = bonusCrit;
        fire = applyFire; patchSeconds = firePatchSeconds; patchScale = firePatchScale;
        EnsureTracer();
        LodestoneMagnets.Add(transform); // Magnetita
        ApplyRotation();
    }

    // Mira assistida (Deadeye, usuário 2026-12-11): a bala vira para o alvo a cada quadro até acertá-lo — nunca erra se
    // havia monstro para onde mirou. Depois do acerto segue reta (perfuração). Alcance estica até o alvo se precisar.
    public void LockOn(EnemyController target)
    {
        lockTarget = target;
        if (target == null) return;
        float need = (((Vector2)target.transform.position - (Vector2)transform.position).magnitude + 1f) * ProjectileCards.SpeedFactor;
        if (maxDistance < need) maxDistance = need;
    }

    private void EnsureTracer()
    {
        if (tracer == null) return;
        if (pixel == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
        tracer.sprite = pixel;
        tracer.color = fire ? new Color(1f, 0.55f, 0.15f) : new Color(1f, 0.92f, 0.6f); // Hellfire laranja, Deadeye dourado
    }

    private void Update()
    {
        if (!GameplayGate.IsActive || done) return;

        var steered = ProjectileCards.Steer(transform.position, direction, ref steerTarget, Time.deltaTime); // Olho do Predador
        if (steered != direction) { direction = steered; ApplyRotation(); }
        if (lockTarget != null)
        {
            if (lockTarget.IsDead || alreadyHit.Contains(lockTarget)) lockTarget = null;
            else
            {
                Vector2 to = (Vector2)lockTarget.transform.position - (Vector2)transform.position;
                if (to.sqrMagnitude > 0.0001f) { direction = to.normalized; ApplyRotation(); }
            }
        }

        float step = Mathf.Min(speed * Time.deltaTime, maxDistance - distanceTraveled);
        if (step <= 0f) { Finish(transform.position); return; }

        Vector2 from = transform.position;
        var filter = BaseFilter; filter.SetLayerMask(enemyLayerMask);
        int count = Physics2D.CircleCast(from, hitRadius * Mathf.Abs(transform.localScale.x), direction, filter, Buffer, step);
        System.Array.Sort(Buffer, 0, count, HitDistance.Instance);
        for (int i = 0; i < count; i++)
        {
            if (!Buffer[i].collider.CompareTag("Enemy")) continue; // hitboxes de ataque dos monstros estão no mesmo layer
            var enemy = Buffer[i].collider.GetComponent<EnemyController>();
            if (enemy == null || enemy.IsDead || !alreadyHit.Add(enemy)) continue;
            Hit(enemy, Buffer[i].point);
            if (pierceLeft == 0) { Finish(Buffer[i].point); return; }
            if (pierceLeft > 0) pierceLeft--;
        }

        transform.position = from + direction * step;
        distanceTraveled += step;
        if (distanceTraveled >= maxDistance) Finish(transform.position);
    }

    private void Hit(EnemyController enemy, Vector2 point)
    {
        using (StatSource.Push(statSource))
            HeroDamage.Direct(enemy, damage, ability, pierce: true, from: cloneSource, critBonus: critBonus, forceCrit: forceCrit);
        if (fire && !enemy.IsDead)
        {
            var status = enemy.GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffect(StatusEffectType.Fire, GunslingerRules.FireSeconds, GunslingerRules.FireDps(damage));
        }
        SpawnImpact(point);
        SpawnCardChildren(enemy);
    }

    private void SpawnImpact(Vector2 at)
    {
        if (impactVfxPrefab == null) return;
        var vfx = Instantiate(impactVfxPrefab, at, Quaternion.identity, HeroController.HerosContainer);
        Destroy(vfx, impactVfxDuration);
    }

    // Prisma (2 estilhaços a ±45°) e Ricochete (1 salto) — filhas não geram filhas nem pocinha.
    private void SpawnCardChildren(EnemyController hit)
    {
        if (isChild) return;
        var t = RunSettings.Current;
        if (t == null) return;
        if (ProjectileCards.SplitChance > 0f && Random.value < ProjectileCards.SplitChance)
        {
            SpawnChild(ProjectileCards.Rotate(direction, 45f), damage * t.shardDamagePercent, hit);
            SpawnChild(ProjectileCards.Rotate(direction, -45f), damage * t.shardDamagePercent, hit);
        }
        if (ProjectileCards.Ricochet)
        {
            var next = ProjectileCards.RicochetTarget(transform.position, hit);
            if (next != null) SpawnChild(((Vector2)(next.transform.position - transform.position)).normalized, damage * t.ricochetDamagePercent, hit);
        }
    }

    private void SpawnChild(Vector2 dir, float childDamage, EnemyController source)
    {
        var obj = HeroProjectilePool.SpawnLike(gameObject, transform.position, transform.parent);
        obj.transform.localScale = transform.localScale;
        var child = obj.GetComponent<GunslingerBullet>();
        child.isChild = true;
        child.alreadyHit.Add(source);
        child.cloneSource = cloneSource;
        child.statSource = statSource;
        child.Begin(dir, childDamage, ability, launchSpeed, launchDistance, 0, false, critBonus, fire, 0f, 0f);
    }

    private void Finish(Vector2 at)
    {
        if (done) return;
        done = true;
        if (patchSeconds > 0f && !isChild) DropPatch(at);
        HeroProjectilePool.Release(gameObject);
    }

    // Pocinha do Hellfire = a poça da carta Rastro de Chamas (mesmo prefab), menor e mais curta.
    private void DropPatch(Vector2 at)
    {
        var prefab = RunSettings.Current != null ? RunSettings.Current.vfxFlameTrail : null;
        if (prefab == null) return;
        var obj = HeroProjectilePool.Spawn(prefab, at, HeroController.HerosContainer);
        obj.transform.localScale = Vector3.one * patchScale;
        Sfx.Play(SoundId.GunslingerFirePatch); // som provisório (o SoundLibrary limita vozes/intervalo)
        // Luz fraca na pocinha (o prefab não tem). Pool reaproveita o objeto → anexa só 1 vez e liga/desliga a cada uso.
        // Ultimate fica sem luz: o anel solta ~40 pocinhas juntas (40 Light2D pesam no WebGL).
        var fl = obj.GetComponentInChildren<FireLight>(true);
        if (fl == null) fl = FireLight.Attach(obj.transform, 1.5f, 0.12f, LightFlashPool.Fire);
        fl.On = ability != CardAbility.Ultimate;
        var patch = obj.GetComponent<FlameTrailPatch>();
        if (patch != null) patch.Launch(GunslingerRules.FireDps(damage), patchSeconds);
    }

    private void ApplyRotation()
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f; // o risco aponta para "cima"
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private sealed class HitDistance : IComparer<RaycastHit2D>
    {
        public static readonly HitDistance Instance = new();
        public int Compare(RaycastHit2D a, RaycastHit2D b) => a.distance.CompareTo(b.distance);
    }
}
