using System.Collections.Generic;
using UnityEngine;

// Poça do Rastro de Chamas (2026-12-10): clipe GroundedFire do Mage em loop; perto do fim toca Disapear e, no evento
// AnimationDisappearEndEvent, volta para a fila. Incendeia quem estiver dentro (FlameTrailRules). Para na pausa.
public class FlameTrailPatch : MonoBehaviour, IPooledProjectile
{
    private const float DisappearSeconds = 0.375f; // duração do clipe Disapear
    [SerializeField] private float touchRadius = 1f; // raio no tamanho cheio do sprite (a escala do objeto multiplica)

    private Animator animator;
    private float elapsed, touchTimer, dps, lifetime = FlameTrailRules.PatchSeconds;
    private bool disappearing;
    private readonly Dictionary<EnemyController, float> touched = new();
    private readonly Collider2D[] buffer = new Collider2D[128];
    private readonly List<EnemyController> hits = new();

    public void Launch(float damagePerSecond, float seconds = FlameTrailRules.PatchSeconds)
    {
        if (animator == null) animator = GetComponent<Animator>();
        dps = damagePerSecond;
        lifetime = seconds;
        if (animator != null) animator.Play("GroundedFire", 0, 0f);
    }

    public void ResetForReuse()
    {
        elapsed = 0f; touchTimer = 0f; disappearing = false; touched.Clear();
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        float dt = Time.deltaTime;
        elapsed += dt;
        if (!disappearing && elapsed >= lifetime - DisappearSeconds)
        {
            disappearing = true;
            if (animator != null) animator.Play("Disapear", 0, 0f); else HeroProjectilePool.Release(gameObject);
        }
        touchTimer += dt;
        if (disappearing || touchTimer < FlameTrailRules.TouchInterval) return;
        touchTimer = 0f;
        Burn();
    }

    private void Burn()
    {
        float radius = touchRadius * Mathf.Abs(transform.lossyScale.x);
        int n = Physics2D.OverlapCircle(transform.position, radius, ContactFilter2D.noFilter, buffer);
        if (n == 0) return;
        EnemyController.CollectDistinct(buffer, n, hits);
        foreach (var enemy in hits)
        {
            if (enemy == null || enemy.IsDead) continue;
            if (touched.TryGetValue(enemy, out float until) && until > elapsed) continue;
            var status = enemy.GetComponent<StatusEffectController>();
            if (status == null) continue;
            status.ApplyStatusEffect(StatusEffectType.Fire, FlameTrailRules.BurnSeconds, dps);
            touched[enemy] = elapsed + FlameTrailRules.ReapplySeconds;
        }
    }

    // Animation Event, fim do clipe Disapear.
    public void AnimationDisappearEndEvent() => HeroProjectilePool.Release(gameObject);
}
