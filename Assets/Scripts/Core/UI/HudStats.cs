// UI fase 4 (2026-12-18 — docs/superpowers/specs/2026-12-18-ui-fase4-hud-valores-design.md): os valores que o jogador
// não vê em outro lugar, como chips acima da vida (HudStatStripUI). Vida e projéteis ficam de fora (já aparecem).
// 5 sempre à mostra; os outros só quando saem do padrão, para o começo da run não ficar cheio.
public enum HudStat { Damage, CritChance, CritDamage, Armor, Shield, Cooldown, MoveSpeed, Area, Regen, Lifesteal, Magnet, Xp, Gold }

public static class HudStats
{
    public static readonly HudStat[] Order =
    {
        HudStat.Damage, HudStat.CritChance, HudStat.CritDamage, HudStat.Armor, HudStat.Shield, HudStat.Cooldown,
        HudStat.MoveSpeed, HudStat.Area, HudStat.Regen, HudStat.Lifesteal, HudStat.Magnet, HudStat.Xp, HudStat.Gold,
    };

    public static bool AlwaysShown(HudStat s) =>
        s == HudStat.Damage || s == HudStat.CritChance || s == HudStat.Armor || s == HudStat.Cooldown || s == HudStat.MoveSpeed;

    private const float Eps = 0.0005f;
    private static bool Off(float multiplier) => multiplier > 1f - Eps && multiplier < 1f + Eps;

    public static bool Visible(HudStat s, HeroStatValues v, float shield)
    {
        if (AlwaysShown(s)) return true;
        return s switch
        {
            HudStat.CritDamage => v.critMultiplier > 2f + Eps || v.critMultiplier < 2f - Eps,
            HudStat.Shield => shield > 0.5f,
            HudStat.Area => !Off(v.area),
            HudStat.Regen => v.regenPerSecond > 0f,
            HudStat.Lifesteal => v.lifesteal > 0f,
            HudStat.Magnet => !Off(v.magnet),
            HudStat.Xp => !Off(v.xp),
            HudStat.Gold => !Off(v.gold),
            _ => false,
        };
    }

    public static string Value(HudStat s, HeroStatValues v, float shield) => s switch
    {
        HudStat.Damage => HeroStatSheet.Signed(v.damage - 1f),
        HudStat.CritChance => HeroStatSheet.Pct(v.critChance),
        HudStat.CritDamage => HeroStatSheet.Pct(v.critMultiplier),
        HudStat.Armor => HeroStatSheet.Pct(1f - v.damageTaken),
        HudStat.Shield => LargeNumberFormatter.Format(shield),
        HudStat.Cooldown => HeroStatSheet.Signed(v.cooldown - 1f),
        HudStat.MoveSpeed => HeroStatSheet.Signed(v.speed - 1f),
        HudStat.Area => HeroStatSheet.Signed(v.area - 1f),
        HudStat.Regen => HeroStatSheet.PerSecond(v.regenPerSecond),
        HudStat.Lifesteal => HeroStatSheet.PerSecond(v.lifesteal),
        HudStat.Magnet => HeroStatSheet.Signed(v.magnet - 1f),
        HudStat.Xp => HeroStatSheet.Signed(v.xp - 1f),
        _ => HeroStatSheet.Signed(v.gold - 1f),
    };

    public static LocString Label(HudStat s) => s switch
    {
        HudStat.Damage => UiStrings.StatDamage,
        HudStat.CritChance => UiStrings.StatCritChance,
        HudStat.CritDamage => UiStrings.StatCritDamage,
        HudStat.Armor => UiStrings.StatArmor,
        HudStat.Shield => UiStrings.StatShield,
        HudStat.Cooldown => UiStrings.StatCooldown,
        HudStat.MoveSpeed => UiStrings.StatSpeed,
        HudStat.Area => UiStrings.StatArea,
        HudStat.Regen => UiStrings.StatRegen,
        HudStat.Lifesteal => UiStrings.StatLifesteal,
        HudStat.Magnet => UiStrings.StatMagnet,
        HudStat.Xp => UiStrings.StatXp,
        _ => UiStrings.StatGold,
    };
}
