using UnityEngine;

// Efeito que voa de um ponto até um alvo (Soul Furnace: gotinha do monstro morto até o herói). Anda só com o
// jogo rodando; quem devolve para a fila é o TimedRelease do CardVfx (mesma duração do voo).
public class FlyToTarget : MonoBehaviour, IPooledProjectile
{
    private Vector3 from;
    private Transform target;
    private float duration;
    private float elapsed;

    public void Fly(Vector3 start, Transform to, float seconds)
    {
        from = start;
        target = to;
        duration = Mathf.Max(0.01f, seconds);
        elapsed = 0f;
        transform.position = start;
    }

    public void ResetForReuse()
    {
        target = null;
        elapsed = 0f;
    }

    private void Update() => Tick(Time.deltaTime);

    public void Tick(float deltaTime)
    {
        if (target == null || !GameplayGate.IsActive) return;
        elapsed += deltaTime;
        transform.position = Vector3.Lerp(from, target.position, Mathf.Clamp01(elapsed / duration));
        if (elapsed >= duration) HeroProjectilePool.Release(gameObject);
    }
}
