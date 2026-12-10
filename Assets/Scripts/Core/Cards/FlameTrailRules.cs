using UnityEngine;

// Rastro de Chamas (item, DoT — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md): andando, a cada
// 1 unidade nasce uma poça com o fogo do chão da ultimate do Mage (GroundedFire, 30% do tamanho) por 3 s. Quem pisa
// pega Fogo por 3 s com 10–30% (nível 1–5) do dano do herói por segundo; a mesma poça só reaplica a cada 1 s.
public static class FlameTrailRules
{
    public const float Spacing = 1f;
    public const float PatchSeconds = 3f; // nível 1
    public const float PatchScale = 0.3f; // nível 1
    public const float BurnSeconds = 3f;
    public const float ReapplySeconds = 1f;
    public const float TouchInterval = 0.25f;

    public static float Dps(int level) => level <= 0 ? 0f : 0.05f + 0.05f * level;

    // 2026-12-10 (usuário): a cada nível a poça fica +10% maior e dura +1 s (3 → 7 s no nível 5).
    public static float PatchScaleAt(int level) => PatchScale * (1f + 0.1f * (Mathf.Clamp(level, 1, 5) - 1));
    public static float PatchSecondsAt(int level) => PatchSeconds + (Mathf.Clamp(level, 1, 5) - 1);

    public static bool ShouldDrop(ref float traveled, float delta)
    {
        traveled += delta;
        if (traveled < Spacing) return false;
        traveled -= Spacing;
        return true;
    }
}
