using UnityEngine;

// Abismo (item, Corpo a corpo) e Rugido do Feral (padrão) — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md.
// Puxa os monstros até perto do herói; boss e mini boss nunca são puxados.
public static class AbyssRules
{
    public const float StopDistance = 1.5f;
    public const float PullSeconds = 0.3f;
    public const float RoarRadius = 6f;
    public const float RoarStun = 1f; // Rugido do Feral: atordoamento padrão (boss: BossStun)

    public static float Radius(int level) => level <= 0 ? 0f : 3f + level;

    // 2026-12-10 (usuário): a cada 9 s no nível 1, -1 s por nível (9, 8, 7, 6, 5).
    public static float Interval(int level) => level <= 0 ? 0f : 10f - Mathf.Min(level, 5);

    // Rugido do Feral: o raio do puxão cresce junto com a duração (Endless Roar, +10% por nível) — `durationFactor` é o
    // mesmo multiplicador que alonga o Rugido.
    public static float RoarRadiusFor(float durationFactor) => RoarRadius * Mathf.Max(1f, durationFactor);

    public static bool ShouldPull(bool isBoss, bool isMiniBoss) => !isBoss && !isMiniBoss;

    public static Vector2 Destination(Vector2 enemy, Vector2 hero)
    {
        Vector2 offset = enemy - hero;
        float distance = offset.magnitude;
        return distance <= StopDistance ? enemy : hero + offset / distance * StopDistance;
    }

    public static float BossStun(float stun) => stun * 0.5f;
}
