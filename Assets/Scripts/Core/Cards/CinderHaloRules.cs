// Cinder Halo (docs/superpowers/specs/2026-11-27-efeitos-cartas-design.md, 1.1): chamas orbitando por nível.
public static class CinderHaloRules
{
    private static readonly int[] FlamesByLevel = { 0, 3, 5, 7, 9, 12 }; // 🔢

    public static int FlameCount(int level)
    {
        if (level <= 0) return 0;
        return FlamesByLevel[level < FlamesByLevel.Length ? level : FlamesByLevel.Length - 1];
    }
}
