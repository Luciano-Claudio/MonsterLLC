using System.Collections.Generic;
using UnityEngine;

// Projétil da Ultimate do Rogue — mesma estrutura do MageFireball (GDD Seção 13, Ground
// Target/Impact Area): voo em ÂNGULO LIVRE (rotacionado de verdade, não travado nas 8
// direções) até colidir com um monstro ou alcançar o alcance máximo, então explode em área
// (Animation Event dedicado aplica o dano de impacto, não Explode() direto — mesma separação
// Hit/End do fireball). ÚNICA diferença em relação ao Mage: sem fase "Grounded" — não deixa
// superfície persistente no chão depois da explosão, some no fim do clipe.
// speed/defaultMaxDistance/explosionRadius NÃO são serializados aqui de propósito — são
// valores de upgrade, decididos pelo Rogue (controlador) e recebidos em Launch(). Upgrades
// futuros só editam o Rogue.cs, nunca este prefab.
public class RogueBomb : MonoBehaviour
{
    [SerializeField] private Animator animator; // opcional — só se houver clipe de explosão dedicado (ver Explode())

    [Header("Debug — só pra visualização em Editor, não afeta gameplay")]
    [SerializeField] private bool showExplosionGizmo = false;
    [SerializeField] private float explosionGizmoOffsetY = 0f; // sobe o centro do gizmo/dano em relação ao pivô — mesmo padrão da Vine/EnemyController

    private Vector2 direction;
    private float damage;
    private float speed;
    private float defaultMaxDistance;
    private float explosionRadius;
    private LayerMask enemyLayerMask;
    private float distanceTraveled;
    private bool exploded;
    private bool explosionHitFired;
    private CardAbility ability = CardAbility.Ultimate; // Bloodletter: Ultimate; Bombardier: primário
    private Volley volley; // Bombardier: todas as bombas de um clique — boss só leva 1 explosão cheia

    // Cartas de projétil (ProjectileCards) — só no primário do Bombardier (mesmos efeitos da faca do
    // Ranger): ímã, velocidade/alcance, tamanho, teleguiado, Divisão e Ricochete. Filhas (divisão,
    // ricochete, estilhaço) nunca geram filhas e contam na mesma Volley.
    [System.NonSerialized] public GameObject SourcePrefab; // de onde nascem as filhas (o Rogue preenche)
    private bool projectileCards;
    private CloneSource cloneSource; // nulo = herói; bomba lançada pelo clone = o clone
    private bool isChild;
    private EnemyController ignoreTarget; // filha: passa por quem gerou ela
    private EnemyController homingTarget;
    private EnemyController contactTarget; // quem a bomba tocou (nulo = explodiu no alcance máximo)
    // Ultimate Estilhaçada (item, bomba da Ultimate do Bloodletter): 3 bombas menores na explosão.
    private float shatterPercent;
    public void SetShatter(float percent) => shatterPercent = percent;
    // Bomba gigante do Bombardeiro (rework 2026-12-14): na explosão solta `count` filhas em anel (RogueRules.RingAngles),
    // cada uma com damageShare do dano, tamanho × scale e alcance `distance`. Filhas não geram filhas.
    private int ringCount;
    private float ringDamageShare, ringScale, ringDistance;
    private readonly List<float> ringAngles = new();
    public void SetRing(int count, float damageShare, float scale, float distance)
    {
        ringCount = count; ringDamageShare = damageShare; ringScale = scale; ringDistance = distance;
    }
    public int RingCount => ringCount;
    private readonly List<EnemyController> explosionTargets = new();

    private Vector3 ExplosionCenter => transform.position + Vector3.up * explosionGizmoOffsetY;

    // Ver PhysicsUtility — sem Rigidbody2D, o trigger deste projétil às vezes nunca disparava
    // (tunelamento, bug crítico reportado pelo usuário, 2026-10-25).
    private void Awake()
    {
        PhysicsUtility.EnsureKinematicRigidbody2D(gameObject);
        // Polimento (etapa 2): luzinha do pavio durante o voo — fraca e pequena (memória da tocha do Goblin:
        // luz carregada forte vira borrão). A explosão já tem o clarão do pool.
        fuseLight = FireLight.Attach(transform, 1.2f, 0.2f, LightFlashPool.Fire);
        fuseLight.On = true;
    }

    private FireLight fuseLight;
    // Polimento (etapa 4): fagulhas do pavio, laranja, caindo (gravidade positiva, como as brasas do Mage).
    private readonly PixelTrail fuseSparks = new PixelTrail(new Color(1f, 0.6f, 0.2f), 0.04f, 0.3f, 3f);

    public void Launch(Vector2 dir, float bombDamage, LayerMask layerMask, float bombSpeed, float maxDistance, float bombExplosionRadius,
        CardAbility bombAbility, Volley bombVolley)
    {
        cloneSource = CloneSource.Current; // Clone: acerto desta bomba é de quem lançou
        ability = bombAbility;
        volley = bombVolley;
        direction = dir.normalized;
        damage = bombDamage;
        enemyLayerMask = layerMask;
        speed = bombSpeed;
        defaultMaxDistance = maxDistance;
        explosionRadius = bombExplosionRadius;

        projectileCards = bombAbility == CardAbility.Primary;
        if (projectileCards)
        {
            LodestoneMagnets.Add(transform); // Magnetita
            speed *= ProjectileCards.SpeedFactor;              // Windpiercer
            defaultMaxDistance *= ProjectileCards.SpeedFactor;
            if (!isChild)
            {
                // Gravity Core: a bomba E a explosão crescem juntas (o clipe da explosão segue a escala).
                transform.localScale *= ProjectileCards.SizeFactor;
                explosionRadius *= ProjectileCards.SizeFactor;
            }
        }

        // Sprite de referência nasce apontando pra "cima" (N, +Y) — mesma técnica da
        // RangerArrow/EnemyProjectile/MageFireball.
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // Auto Play do Bombardier: detona no ponto previsto do alvo (chamado logo após Launch).
    public void SetDetonateDistance(float distance)
    {
        if (distance > 0f) defaultMaxDistance = distance;
    }

    // Bomba gigante no automático (2026-12-15): passa por cima de quem está no caminho e só explode no ponto marcado.
    private bool flyOver;
    public void FlyOverTo(float distance) { flyOver = true; SetDetonateDistance(distance); }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        if (exploded) return;

        // position direto (espaço de mundo), não Translate — o Transform está rotacionado,
        // então os eixos locais giraram junto (mesmo motivo da RangerArrow/MageFireball).
        if (projectileCards)
        {
            var steered = ProjectileCards.Steer(transform.position, direction, ref homingTarget, Time.deltaTime, volley); // Predator's Eye
            if (steered != direction)
            {
                direction = steered;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            }
        }
        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);
        distanceTraveled += step;
        fuseSparks.Tick(transform.position, Time.deltaTime);
        if (distanceTraveled >= defaultMaxDistance) Explode();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (exploded || flyOver) return;
        // "Colide" = colide com um monstro — nunca dano de contato direto, só interrompe o
        // voo e detona a explosão.
        var enemy = other.GetComponent<EnemyController>();
        if (enemy == null || ReferenceEquals(enemy, ignoreTarget)) return;
        contactTarget = enemy;
        Explode();
    }

    private void Explode()
    {
        if (exploded) return; // evita detonar 2x se Update() e OnTriggerEnter2D colidirem no mesmo frame
        exploded = true;
        explosionHitFired = false;
        if (fuseLight != null) fuseLight.On = false; // explosão = clarão do pool
        // A rotação em ângulo livre só faz sentido durante o voo — a explosão tem orientação
        // fixa própria, não a de voo (mesmo critério do MageFireball).
        transform.rotation = Quaternion.identity;

        if (animator != null)
        {
            animator.SetTrigger("ExplodeTrigger"); // dano vem de AnimationExplodeHitEvent()
        }
        else
        {
            // Sem Animator/clipe dedicado, não existe Animation Event pra disparar o dano —
            // aplica na hora e some (placeholder aceitável).
            ApplyExplosionDamage();
            Destroy(gameObject);
        }
    }

    // Animation Event, no frame de impacto do clipe de explosão — dano em área (só chamado se
    // um Animator dedicado estiver configurado no prefab — ver Explode()).
    public void AnimationExplodeHitEvent()
    {
        if (explosionHitFired) return;
        explosionHitFired = true;
        ApplyExplosionDamage();
    }

    private void ApplyExplosionDamage()
    {
        LightFlashPool.Flash(ExplosionCenter, LightFlashPool.Fire, explosionRadius * 1.5f, 1f); // etapa 2: clarão
        Sfx.Play(SoundId.RogueBombExplode); // sistema de som (provisório)
        var hits = Physics2D.OverlapCircleAll(ExplosionCenter, explosionRadius, enemyLayerMask);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(hits, hits.Length, explosionTargets);
        EnemyController source = contactTarget;
        foreach (var enemy in explosionTargets)
        {
            if (ReferenceEquals(enemy, ignoreTarget)) continue; // filha não acerta quem gerou ela
            float factor = volley == null ? 1f
                : VolleyRules.HitFactor(volley.RegisterHit(enemy.GetInstanceID()), enemy.IsBoss || enemy.IsMiniBoss);
            HeroDamage.Direct(enemy, damage * factor, ability, from: cloneSource);
            if (source == null) source = enemy;
        }
        if (!isChild && source != null) SpawnCardChildren(source);
        // Bomba gigante do Bombardeiro (rework 2026-12-14): anel de bombinhas, acertando alguém ou não.
        if (!isChild && ringCount > 0)
        {
            RogueRules.RingAngles(ringCount, ringAngles);
            foreach (float angle in ringAngles)
                SpawnChild(ProjectileCards.Rotate(direction, angle), ringDamageShare, null, ringScale, ringDistance);
        }
    }

    // Filhas por carta — só quando a explosão acertou alguém.
    private void SpawnCardChildren(EnemyController hit)
    {
        var t = RunSettings.Current;
        if (projectileCards)
        {
            if (ProjectileCards.SplitChance > 0f && Random.value < ProjectileCards.SplitChance)
            {
                SpawnChild(ProjectileCards.Rotate(direction, 45f), t.shardDamagePercent, hit, 1f);
                SpawnChild(ProjectileCards.Rotate(direction, -45f), t.shardDamagePercent, hit, 1f);
            }
            if (ProjectileCards.Ricochet)
            {
                // Salto por cima dos outros até um monstro fora desta explosão (2026-12-15: mirando no mais perto, a filha
                // explodia na hora, em cima da primeira, e a carta parecia não funcionar).
                CardEffectsUtil.Nearby(transform.position, explosionRadius + t.ricochetRange, hit, ricochetTargets);
                ricochetDistances.Clear();
                foreach (var e in ricochetTargets) ricochetDistances.Add(Vector2.Distance(e.transform.position, transform.position));
                int pick = RogueRules.BombRicochetIndex(ricochetDistances, explosionRadius, t.ricochetRange);
                if (pick >= 0)
                {
                    var child = SpawnChild(((Vector2)(ricochetTargets[pick].transform.position - transform.position)).normalized, t.ricochetDamagePercent, hit, 1f);
                    if (child != null) child.FlyOverTo(Mathf.Max(RogueRules.AutoBombMinDistance, ricochetDistances[pick]));
                }
            }
        }
        if (shatterPercent > 0f)
            foreach (float angle in UltimateCardRules.ShardAngles)
                SpawnChild(ProjectileCards.Rotate(direction, angle), shatterPercent, hit, UltimateCardRules.ShardScale);
    }

    private readonly List<EnemyController> ricochetTargets = new();
    private readonly List<float> ricochetDistances = new();

    private RogueBomb SpawnChild(Vector2 dir, float percent, EnemyController source, float scale, float distanceOverride = -1f)
    {
        if (SourcePrefab == null) return null;
        var obj = Instantiate(SourcePrefab, transform.position, Quaternion.identity, transform.parent);
        obj.transform.localScale = transform.localScale * scale;
        var child = obj.GetComponent<RogueBomb>();
        if (child == null) return null;
        child.SourcePrefab = SourcePrefab;
        child.isChild = true;
        child.ignoreTarget = source;
        float distance = distanceOverride > 0f ? distanceOverride
            : scale < 1f ? defaultMaxDistance * 0.5f : defaultMaxDistance; // estilhaço: metade do alcance (como no Mage)
        // speed/distância já trazem o SpeedFactor do pai — a filha não multiplica de novo.
        bool cards = projectileCards;
        child.Launch(dir, damage * percent, enemyLayerMask, speed, distance, explosionRadius * scale, ability, volley);
        child.cloneSource = cloneSource; // filha da bomba do clone continua sendo do clone
        if (cards) { child.speed = speed; child.defaultMaxDistance = distance; }
        return child;
    }

    // Animation Event, no último frame do clipe de explosão (só chamado se um Animator
    // dedicado estiver configurado no prefab — ver Explode()).
    public void AnimationExplodeEndEvent()
    {
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showExplosionGizmo) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(ExplosionCenter, explosionRadius);
    }
}
