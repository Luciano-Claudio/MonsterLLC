using System.Collections.Generic;

// Loja geral (2026-12-18, docs/superpowers/specs/2026-12-18-loja-geral-design.md): o save antigo guardava níveis
// POR HERÓI. Na conversão o jogador recebe de volta 100% do ouro gasto (inclusive upgrades desligados) pelos
// preços ANTIGOS — congelados aqui, porque os assets passaram a custar ×3.
public static class LegacyShopRefund
{
    private static readonly int[] Five = { 50, 100, 300, 500, 1000 };
    private static readonly int[] ThreeHigh = { 100, 200, 500 };
    private static readonly int[] ThreeLow = { 50, 100, 300 };
    private static readonly int[] Growth = { 100, 200, 500, 1000, 2000 };

    private static readonly Dictionary<string, int[]> Prices = new()
    {
        { "perm_damage", Five }, { "perm_max_health", Five }, { "perm_armor", Five },
        { "perm_multishot", Five }, { "perm_druid_nature", Five }, { "perm_rogue_explosives", Five },
        { "perm_cleric_faith", Five }, { "perm_paladin_hammers", Five }, { "perm_gunslinger_bullets", Five },
        { "perm_assassin_blades", Five }, { "perm_bloodmage_projectiles", Five },
        { "perm_cooldown", ThreeHigh }, { "perm_ultimate_charge", ThreeHigh }, { "perm_ultimate_cost", ThreeHigh }, { "perm_magnet", ThreeHigh },
        { "perm_move_speed", ThreeLow }, { "perm_regeneration", ThreeLow }, { "perm_flame_area", ThreeLow }, { "perm_size", ThreeLow },
        { "perm_growth", Growth }, { "perm_greed", Growth }, { "perm_reroll", Growth },
        { "perm_luck", new[] { 100, 200, 500, 1000 } },
        { "perm_curse", new[] { 500, 1000, 2000, 5000, 10000 } },
        { "perm_revival", new[] { 10000 } },
    };

    // Ouro gasto para chegar ao nível `level` (níveis 1..level); id desconhecido = 0.
    public static long PriceOf(string id, int level)
    {
        if (id == null || !Prices.TryGetValue(id, out var p)) return 0;
        long sum = 0;
        for (int i = 0; i < level && i < p.Length; i++) sum += p[i];
        return sum;
    }

    public static long Total(IEnumerable<PermanentGold.HeroUpgradeLevels> heroes)
    {
        long sum = 0;
        if (heroes == null) return 0;
        foreach (var h in heroes)
            if (h?.upgrades != null)
                foreach (var u in h.upgrades)
                    if (u != null) sum += PriceOf(u.id, u.level);
        return sum;
    }
}
