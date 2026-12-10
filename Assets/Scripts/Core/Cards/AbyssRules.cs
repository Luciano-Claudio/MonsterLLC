using UnityEngine;

// Abismo (item, Corpo a corpo) e Rugido do Feral (padrão) — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md.
// Puxa os monstros até perto do herói; boss e mini boss nunca são puxados.
public static class AbyssRules
{
    public const float Interval = 8f;
    public const float StopDistance = 1.5f;
    public const float PullSeconds = 0.3f;
    public const float RoarRadius = 6f;
    public const float RoarStun = 1f; // Rugido do Feral: atordoamento padrão (boss: BossStun)

    public static float Radius(int level) => level <= 0 ? 0f : 3f + level;

    public static bool ShouldPull(bool isBoss, bool isMiniBoss) => !isBoss && !isMiniBoss;

    public static Vector2 Destination(Vector2 enemy, Vector2 hero)
    {
        Vector2 offset = enemy - hero;
        float distance = offset.magnitude;
        return distance <= StopDistance ? enemy : hero + offset / distance * StopDistance;
    }

    public static float BossStun(float stun) => stun * 0.5f;
}
