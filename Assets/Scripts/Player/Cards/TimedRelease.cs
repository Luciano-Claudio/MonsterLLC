using UnityEngine;

// Efeito de carta com tempo de vida (2026-11-27): conta só com o jogo rodando (GameplayGate) e, no fim,
// volta para a fila (HeroProjectilePool) em vez de ser destruído. Tempo infinito = fica até CardVfx.Stop.
public class TimedRelease : MonoBehaviour, IPooledProjectile
{
    private float remaining;
    private bool armed;

    public float Remaining => remaining;

    public void Arm(float seconds)
    {
        remaining = seconds;
        armed = true;
    }

    public void ResetForReuse()
    {
        remaining = 0f;
        armed = false;
    }

    private void Update() => Tick(Time.deltaTime);

    public void Tick(float deltaTime)
    {
        if (!armed || !GameplayGate.IsActive) return;
        remaining -= deltaTime;
        if (remaining > 0f) return;
        armed = false;
        HeroProjectilePool.Release(gameObject);
    }
}
