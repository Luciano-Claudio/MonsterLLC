using System.Collections.Generic;
using UnityEngine;

// Projétil de "ida e volta" do ataque do Assassin (Deadly Dash normal e Thousand Blades
// sombrio, GDD Seção 17.9 — redesenho a pedido do usuário). Não existe mais dano contínuo ao
// longo do trajeto do PRÓPRIO Assassin: ele fica invisível no lugar (ver Assassin.cs,
// AnimationDashStartEndEvent) enquanto este projétil anda pra frente (Start), bate 1x em área
// via trigger (Effect) e volta pro ponto exato de origem (End) — ao terminar, avisa o
// Assassin pra reaparecer ali mesmo. Controlador decide TODO valor de balanceamento e repassa
// em Launch() — este script só guarda wiring (Animator/Collider), mesmo critério de todo
// projétil do projeto desde a Sprint 27b.
public class AssassinDashProjectile : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private CircleCollider2D effectCollider; // trigger — raio setado em Launch()

    private Assassin owner;
    private Vector2 direction;
    private float damage;
    private float speed;
    private float knockbackForce;
    private LayerMask enemyLayerMask;
    private CardAbility ability = CardAbility.Primary;
    private bool forceCrit;
    private bool effectHitFired;
    private readonly List<EnemyController> hitTargets = new();
    // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
    // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
    private static readonly Collider2D[] OverlapBuffer = new Collider2D[128];

    // ===================== Executor — modo estocada (2026-12-12) =====================
    // A lâmina acerta PELO CAMINHO na ida (varredura do trecho do quadro, como a GunslingerBullet), atravessa
    // `pierce` monstros, executa os fracos e dá dano dobrado em boss/mini boss. Sem acerto em área no fim.
    // Cartas de projétil (Gravity Core, Perfura-Vento, Olho do Predador, Prisma, Ricochete, Magnetita) valem.
    // Filhas (Prisma/Ricochete) só vão: somem no fim do "Start", sem netas, sem isca, sem avisar o Assassin.
    private bool thrust;
    private int hitsLeft;                // acertos que ainda faz (pierce + 1); −1 = ilimitado
    private EnemyController lockTarget;  // lâmina extra: vira para a vítima escolhida até acertá-la
    private EnemyController steerTarget; // Olho do Predador
    private float executeThreshold, eliteMultiplier;
    private bool isChild;
    private readonly HashSet<EnemyController> thrustHit = new();
    private static readonly RaycastHit2D[] CastBuffer = new RaycastHit2D[32];
    private static readonly HitDistance HitOrder = new();

    public void Launch(Assassin dashOwner, Vector2 dashDirection, float dashDamage, float projectileSpeed,
        float dashKnockbackForce, float effectRadius, LayerMask layerMask,
        CardAbility dashAbility = CardAbility.Primary, bool alwaysCrit = false)
    {
        ability = dashAbility; forceCrit = alwaysCrit;
        owner = dashOwner;
        direction = dashDirection.normalized;
        damage = dashDamage;
        speed = projectileSpeed;
        knockbackForce = dashKnockbackForce;
        enemyLayerMask = layerMask;

        if (effectCollider != null) effectCollider.radius = effectRadius;

        // Sprite de referência nasce apontando pra "cima" (N, +Y) — mesma técnica do
        // PaladinHammer/RangerArrow/MageFireball.
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // D9.1 (decisão do usuário): enquanto este projétil estiver no ar, os monstros perseguem o
        // projétil mais perto deles (HeroDecoys) em vez do Assassin.
        HeroDecoys.Register(transform);
    }

    // Chamado logo depois do Launch. Sem chamar → modo de hoje (Sombra e Thousand Blades da Sombra).
    public void ConfigureThrust(int pierce, EnemyController victim, float threshold, float eliteDamageMultiplier, bool child = false)
    {
        thrust = true; hitsLeft = pierce < 0 ? -1 : pierce + 1; lockTarget = victim; // pierce = quantos atravessa DEPOIS do 1º (como o Deadeye)
        executeThreshold = threshold; eliteMultiplier = eliteDamageMultiplier; isChild = child;
        if (child) { HeroDecoys.Unregister(transform); return; }
        transform.localScale *= ProjectileCards.SizeFactor; // Núcleo de Gravidade (filha já nasce na escala do pai)
        speed *= ProjectileCards.SpeedFactor;               // Perfura-Vento: mais rápida = vai mais longe no mesmo clipe
        LodestoneMagnets.Add(transform);                    // Magnetita
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;

        if (thrust)
        {
            bool forward = AnimatorStateCheck.IsInState(animator, "Start");
            if (!forward && isChild) { Destroy(gameObject); return; } // filha: só ida
            if (forward) { UpdateThrustForward(); return; }
        }

        // Distância implícita (velocidade × duração real do clipe), mesmo critério de todo
        // dash/projétil do projeto — "Start" anda pra frente, "End" anda de volta. Sem
        // movimento nenhum em "Effect" (parado, só o hit em área).
        float step = speed * Time.deltaTime;
        if (AnimatorStateCheck.IsInState(animator, "Start"))
            transform.position += (Vector3)(direction * step);
        else if (AnimatorStateCheck.IsInState(animator, "End"))
            transform.position -= (Vector3)(direction * step);
    }

    // Animation Event, no frame de impacto do "Effect" — 1 hit em área só (sem perseguir
    // múltiplos frames de overlap), mesmo critério do antigo Thousand Blades, agora
    // compartilhado pelos 2 ataques (Deadly Dash normal e Thousand Blades sombrio).
    public void AnimationProjectileEffectHitEvent()
    {
        if (thrust) return; // estocada acerta pelo caminho, não em área no fim
        if (effectHitFired) return;
        effectHitFired = true;

        int count = effectCollider.Overlap(ContactFilter2D.noFilter, OverlapBuffer);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(OverlapBuffer, count, hitTargets);
        foreach (var enemy in hitTargets)
        {
            // Com dashProjectileCount > 1, os raios de 2 projéteis vizinhos podem se
            // interceptar — TryClaimDashHit() garante que um monstro na intersecção só leva
            // dano do PRIMEIRO projétil que o alcançar nesta leva, nunca de 2+.
            if (owner != null && !owner.TryClaimDashHit(enemy)) continue;

            // 2026-12-12: dano pelas cartas/estatísticas (HeroDamage), não mais TakeDamage cru.
            HeroDamage.Direct(enemy, damage, ability, forceCrit: forceCrit);
            enemy.ApplyKnockback(direction, knockbackForce);
        }
        if (owner != null) owner.OnBladeStopped(transform.position); // Sombra: nasce uma sombra onde a lâmina parou
    }

    // Animation Event, no último frame do clipe "End" — o projétil já voltou pro ponto de
    // origem (via Update() acima); avisa o Assassin (passando a própria referência — com
    // dashProjectileCount > 1, o Assassin só reaparece quando TODOS os projéteis da leva
    // tiverem avisado) e se destrói.
    public void AnimationProjectileReturnedEvent()
    {
        if (isChild) { Destroy(gameObject); return; }
        HeroDecoys.Unregister(transform); // voltou — os monstros voltam a perseguir o Assassin
        if (owner != null) owner.OnDashProjectileReturned(this);
        Destroy(gameObject);
    }

    // Qualquer outro fim (troca de andar, reset, morte do Assassin destruindo a leva) também
    // libera a isca — senão os monstros ficariam perseguindo um ponto morto.
    private void OnDestroy() => HeroDecoys.Unregister(transform);

    private void UpdateThrustForward()
    {
        if (lockTarget != null && (lockTarget.IsDead || thrustHit.Contains(lockTarget))) lockTarget = null;
        if (lockTarget != null)
        {
            Vector2 to = (Vector2)lockTarget.transform.position - (Vector2)transform.position;
            if (to.sqrMagnitude > 0.0001f) SetDirection(to.normalized);
        }
        else
        {
            var steered = ProjectileCards.Steer(transform.position, direction, ref steerTarget, Time.deltaTime); // Olho do Predador
            if (steered != direction) SetDirection(steered);
        }

        float step = speed * Time.deltaTime;
        Vector2 from = transform.position;
        if (hitsLeft != 0)
        {
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = enemyLayerMask };
            float radius = (effectCollider != null ? effectCollider.radius : 0.5f) * Mathf.Abs(transform.localScale.x);
            int count = Physics2D.CircleCast(from, radius, direction, filter, CastBuffer, step);
            System.Array.Sort(CastBuffer, 0, count, HitOrder);
            for (int i = 0; i < count && hitsLeft != 0; i++)
            {
                if (!CastBuffer[i].collider.CompareTag("Enemy")) continue;
                var enemy = CastBuffer[i].collider.GetComponent<EnemyController>();
                if (enemy == null || enemy.IsDead || !thrustHit.Add(enemy)) continue;
                if (!isChild && owner != null && !owner.TryClaimDashHit(enemy)) continue; // outra lâmina da leva já pegou
                ThrustHit(enemy);
                if (hitsLeft > 0) hitsLeft--;
            }
        }
        transform.position = from + direction * step;
    }

    private void ThrustHit(EnemyController enemy)
    {
        bool elite = enemy.IsBoss || enemy.IsMiniBoss;
        HeroDamage.Direct(enemy, damage * (elite ? eliteMultiplier : 1f), ability, pierce: true, forceCrit: forceCrit);
        if (!enemy.IsDead && enemy.stats.maxHealth > 0f
            && AssassinRules.ShouldExecute(enemy.stats.health / enemy.stats.maxHealth, elite, executeThreshold))
            HeroDamage.Direct(enemy, enemy.stats.health, ability, canCrit: false, juice: false, raw: true); // execução
        if (!enemy.IsDead) enemy.ApplyKnockback(direction, knockbackForce);
        SpawnCardChildren(enemy);
    }

    // Prisma (2 estilhaços a ±45°) e Ricochete (1 salto) — mesma regra da GunslingerBullet.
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
        var obj = Instantiate(gameObject, transform.position, Quaternion.identity, transform.parent);
        obj.transform.localScale = transform.localScale;
        var child = obj.GetComponent<AssassinDashProjectile>();
        child.Launch(owner, dir, childDamage, speed, knockbackForce, effectCollider != null ? effectCollider.radius : 0.5f, enemyLayerMask, ability, false);
        child.ConfigureThrust(0, null, executeThreshold, eliteMultiplier, child: true);
        child.thrustHit.Add(source);
    }

    private void SetDirection(Vector2 dir)
    {
        direction = dir;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
    }

    private sealed class HitDistance : IComparer<RaycastHit2D>
    {
        public int Compare(RaycastHit2D a, RaycastHit2D b) => a.distance.CompareTo(b.distance);
    }
}
