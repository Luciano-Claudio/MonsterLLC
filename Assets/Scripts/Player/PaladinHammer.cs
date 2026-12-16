using System.Collections.Generic;
using UnityEngine;

// Martelo arremessado (GDD Seção 17.7) — projétil reto na direção exata da mira (sem snap de
// 8 direções, diferente do HeroProjectile), sprite nasce apontando pro Norte e gira pra mira
// real (mesma técnica do RogueBomb/MageFireball/ClericProjectile). Pedido do usuário: SEM
// Animation Events neste projétil — tanto o dano em área quanto a destruição no fim do clipe
// de impacto são decididos em código, por tempo/estado, não por evento disparado pelo clipe.
// 2 dados de dano: o acerto direto (único, só o monstro realmente tocado em voo) e a explosão
// no impacto (área, sempre metade do dano recebido em Launch — não é o que "sobrou" de nada).
//
// speed/maxRange/explosionRadius NÃO são serializados aqui de propósito — são valores de
// upgrade, decididos pelo Paladin.cs (o controlador) e recebidos em Launch(). Assim, quando
// upgrades existirem, só se edita o Paladin.cs — nunca este prefab. impactDuration continua
// aqui porque é timing de animação (duração do clipe de impacto), não balanceamento.
public class PaladinHammer : MonoBehaviour
{
    [SerializeField] private Animator animator; // opcional — Idle(voo)/Impact
    [SerializeField] private float impactDuration = 0.5f; // 🔢 duração do clipe de impacto — sem Animation Event, destrói por tempo

    [Header("Debug — só pra visualização em Editor, não afeta gameplay")]
    [SerializeField] private bool showExplosionGizmo = true;
    [SerializeField] private float explosionGizmoOffsetY = 0f; // sobe o centro do gizmo/dano em relação ao pivô — mesmo padrão da Vine/RogueBomb/EnemyController

    private Vector2 direction;
    private float hitDamage;
    private float speed;
    private float maxRange;
    private float explosionRadius;
    private bool judgment;           // Judgment: todo acerto empurra e atordoa (Stun no máximo 2x por monstro)
    private float knockback;
    private CloneSource cloneSource; // nulo = herói; martelo do clone = o clone
    private LayerMask enemyLayerMask;
    private float distanceTraveled;
    private bool impacted;
    private float impactElapsed;
    private readonly List<EnemyController> explosionTargets = new();

    private Vector3 ExplosionCenter => transform.position + Vector3.up * explosionGizmoOffsetY;

    // Ver PhysicsUtility — sem Rigidbody2D, o trigger deste projétil às vezes nunca disparava
    // (tunelamento, bug crítico reportado pelo usuário, 2026-10-25).
    private FireLight warmLight; // polimento (etapa 2): luz quente fraca no voo

    private void Awake()
    {
        PhysicsUtility.EnsureKinematicRigidbody2D(gameObject);
        warmLight = FireLight.Attach(transform, 1.5f, 0.12f, LightFlashPool.Fire);
    }

    // Ativação do Paladin (2026-12-11): acerto e explosão pelo HeroDamage.Direct (cartas, crítico, resumo, hit stop);
    // judgmentHit empurra na direção do voo e atordoa pouco, até PaladinRules.PrimaryStunMax vezes por monstro.
    public void Launch(Vector2 launchDirection, float damage, LayerMask layerMask, float projectileSpeed, float projectileMaxRange, float projectileExplosionRadius,
        bool judgmentHit = false, float knockbackForce = 0f)
    {
        direction = launchDirection.normalized;
        hitDamage = damage;
        enemyLayerMask = layerMask;
        speed = projectileSpeed;
        maxRange = projectileMaxRange;
        explosionRadius = projectileExplosionRadius;
        judgment = judgmentHit;
        knockback = knockbackForce;
        if (warmLight != null) warmLight.On = true;
        cloneSource = CloneSource.Current; // Clone: acerto deste martelo é de quem lançou
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;

        if (impacted)
        {
            impactElapsed += Time.deltaTime;
            if (impactElapsed >= impactDuration) Destroy(gameObject);
            return;
        }

        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);
        distanceTraveled += step;
        if (distanceTraveled >= maxRange) Impact();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (impacted) return;
        if (!other.CompareTag("Enemy")) return;

        var enemy = other.GetComponent<EnemyController>();
        if (enemy == null) return;

        // Dano direto, único — só o monstro realmente tocado pelo martelo em voo.
        Hit(enemy, hitDamage);
        Impact();
    }

    // Chamada tanto por acerto direto quanto por fim de alcance — o dano em área sai na hora,
    // no exato momento da troca pra animação de impacto (pedido do usuário: sem Animation Event).
    private void Impact()
    {
        if (impacted) return;
        impacted = true;
        if (warmLight != null) warmLight.On = false;
        Sfx.Play(SoundId.PaladinHammerImpact); // som provisório
        LightFlashPool.Flash(ExplosionCenter, LightFlashPool.HotWhite, explosionRadius * 1.5f, 0.6f); // clarão no impacto
        impactElapsed = 0f;
        // Explosão tem orientação fixa própria, não a de voo (mesmo critério do RogueBomb/MageFireball).
        transform.rotation = Quaternion.identity;

        ApplyExplosionDamage();

        if (animator != null) animator.Play("Impact");
    }

    private void ApplyExplosionDamage()
    {
        float explosionDamage = hitDamage * 0.5f; // GDD: sempre metade do dano do Paladin recebido em Launch
        var hits = Physics2D.OverlapCircleAll(ExplosionCenter, explosionRadius, enemyLayerMask);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(hits, hits.Length, explosionTargets);
        foreach (var enemy in explosionTargets) Hit(enemy, explosionDamage);
    }

    private void Hit(EnemyController enemy, float damage)
    {
        if (enemy == null || enemy.IsDead) return;
        HeroDamage.Direct(enemy, damage, CardAbility.Primary, from: cloneSource);
        if (!judgment || enemy.IsDead) return;
        enemy.ApplyKnockback(direction, knockback); // sempre para longe de quem lançou; chefe não é empurrado
        if (!enemy.TryGetComponent<StatusEffectController>(out var status)) return;
        if (!PaladinRules.PrimaryCanStun(enemy.PaladinStunsTaken, status.IsEffectActive(StatusEffectType.Stun))) return;
        status.ApplyStatusEffect(StatusEffectType.Stun, PaladinRules.PrimaryStunSeconds, 0f);
        if (status.IsEffectActive(StatusEffectType.Stun)) enemy.PaladinStunsTaken++; // imune/limite de chefe não gasta
    }

    private void OnDrawGizmosSelected()
    {
        if (!showExplosionGizmo) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(ExplosionCenter, explosionRadius);
    }
}
