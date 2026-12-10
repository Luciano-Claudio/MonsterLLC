// Rastro de Chamas (item, DoT — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md): andando, a cada
// 1 unidade nasce uma poça com o fogo do chão da ultimate do Mage (GroundedFire, 30% do tamanho) por 3 s. Quem pisa
// pega Fogo por 3 s com 10–30% (nível 1–5) do dano do herói por segundo; a mesma poça só reaplica a cada 1 s.
public static class FlameTrailRules
{
    public const float Spacing = 1f;
    public const float PatchSeconds = 3f;
    public const float PatchScale = 0.3f;
    public const float BurnSeconds = 3f;
    public const float ReapplySeconds = 1f;
    public const float TouchInterval = 0.25f;

    public static float Dps(int level) => level <= 0 ? 0f : 0.05f + 0.05f * level;

    public static bool ShouldDrop(ref float traveled, float delta)
    {
        traveled += delta;
        if (traveled < Spacing) return false;
        traveled -= Spacing;
        return true;
    }
}
