using UnityEngine;

// Bosque Sagrado (upgrade do Druid Floresta — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md):
// parado por 2 s, a cada 3 s brotam 1/2/3 vinhas (nível) nos monstros mais próximos num raio de 6. Andou, zera.
public static class SacredGroveRules
{
    public const float StillSeconds = 2f;
    public const float Interval = 3f;
    public const float Radius = 6f;
    public const int MaxVines = 3;

    public static int VinesPerPulse(int level) => Mathf.Clamp(level, 0, MaxVines);

    public static bool ShouldPulse(float stillSeconds, ref float sincePulse, float dt)
    {
        if (stillSeconds < StillSeconds) { sincePulse = 0f; return false; }
        sincePulse += dt;
        if (sincePulse < Interval) return false;
        sincePulse = 0f;
        return true;
    }
}
