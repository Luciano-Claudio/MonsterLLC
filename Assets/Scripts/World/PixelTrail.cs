using UnityEngine;

// 2026-12-05 — etapa 4 do polimento visual (docs/superpowers/specs/2026-12-05-etapa4-particulas-rastros-design.md):
// rastro de projétil em pixels soltos (PixelBurstPool), sem TrailRenderer (faixa lisa borrada). O projétil chama
// Tick no próprio Update, só enquanto voa. Cada partícula é independente: projétil reaproveitado pelo pool não
// desenha linha do lugar antigo pro novo.
public class PixelTrail
{
    private readonly Color color;
    private readonly float interval, life, gravity;
    private readonly int sizePx;
    private float timer;

    public PixelTrail(Color color, float interval, float life, float gravity, int sizePx = 1)
    {
        this.color = color;
        this.interval = Mathf.Max(0.005f, interval);
        this.life = life;
        this.gravity = gravity;
        this.sizePx = sizePx;
    }

    public static PixelTrail Arrow() => new(new Color(1f, 1f, 0.9f, 0.9f), 0.02f, 0.12f, 0f);
    public static PixelTrail Ember() => new(new Color(1f, 0.55f, 0.2f), 0.03f, 0.4f, 3f);
    public static PixelTrail Arcane() => new(new Color(0.7f, 0.5f, 1f), 0.02f, 0.25f, 0f);
    // Projétil de monstro, na cor da paleta dele — 2 px e mais longo que o do herói (exagerado de propósito: é perigo).
    public static PixelTrail Danger(Color color) => new(color, 0.025f, 0.3f, 0f, 2);

    public void Tick(Vector2 position, float dt)
    {
        timer += dt;
        while (timer >= interval)
        {
            timer -= interval;
            Vector2 jitter = new(Random.Range(-1, 2) / 8f, Random.Range(-1, 2) / 8f); // ±1 px
            PixelBurstPool.Emit(position + jitter, Vector2.zero, gravity, life * Random.Range(0.8f, 1.2f), color, sizePx, front: true);
        }
    }
}
