using UnityEngine;

// Avatar (item, todos — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md): a cada 30 s o herói
// cresce até 4× em 0,5 s, fica dourado com +50% de dano por 6–10 s (nível 1–5) e encolhe nos últimos 0,5 s.
public static class AvatarRules
{
    public const float Cooldown = 30f;
    public const float GrowSeconds = 0.5f;
    public const float SizeMultiplier = 4f;
    public const float DamageBonus = 0.5f;
    public const float DamageTakenWhileGiant = 0.5f; // 2026-12-10 (usuário): gigante toma -50% de dano

    // Multiplicador do dano recebido com a escala atual do Avatar (qualquer escala acima de 1 = gigante).
    public static float DamageTakenFactor(float avatarScale) => avatarScale > 1f ? DamageTakenWhileGiant : 1f;

    public static float Duration(int level) => level <= 0 ? 0f : 5f + level;

    // Escala no instante `elapsed` de um Avatar de `duration` s: sobe 1→4, segura, desce 4→1; fora = exatamente 1.
    public static float ScaleAt(float elapsed, float duration)
    {
        if (duration <= 0f || elapsed <= 0f || elapsed >= duration) return 1f;
        float grow = Mathf.Min(GrowSeconds, duration * 0.5f);
        float k = Mathf.Min(Mathf.Clamp01(elapsed / grow), Mathf.Clamp01((duration - elapsed) / grow));
        return Mathf.Lerp(1f, SizeMultiplier, k);
    }
}
