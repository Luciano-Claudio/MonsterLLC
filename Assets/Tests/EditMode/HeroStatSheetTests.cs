using NUnit.Framework;

// UI fase 3 (2026-12-18): aba Status da pausa — a ficha do herói. Os valores chegam prontos (as mesmas contas do
// combate, em HeroController/HeroDamage); aqui só a ordem das 14 linhas e o jeito de escrever cada número.
public class HeroStatSheetTests
{
    private static HeroStatValues Neutral() => new()
    {
        maxHealth = 100f, damage = 1f, critChance = 0.05f, critMultiplier = 2f, damageTaken = 1f, regenPerSecond = 0f,
        speed = 1f, area = 1f, cooldown = 1f, projectiles = 0, magnet = 1f, xp = 1f, gold = 1f, lifesteal = 0f,
    };

    private static string Value(HeroStatValues v, LocString label)
    {
        foreach (var (l, value) in HeroStatSheet.Rows(v)) if (l.Key == label.Key) return value;
        Assert.Fail("linha não encontrada: " + label.Key);
        return null;
    }

    [Test] public void Has_fourteen_rows_in_spec_order()
    {
        var rows = HeroStatSheet.Rows(Neutral());
        Assert.AreEqual(14, rows.Count);
        Assert.AreEqual(UiStrings.StatMaxHealth.Key, rows[0].label.Key);
        Assert.AreEqual(UiStrings.StatCritChance.Key, rows[2].label.Key);
        Assert.AreEqual(UiStrings.StatLifesteal.Key, rows[13].label.Key);
    }

    [Test] public void Damage_bonus_is_signed_percent() { var v = Neutral(); v.damage = 1.85f; Assert.AreEqual("+85%", Value(v, UiStrings.StatDamage)); }
    [Test] public void No_bonus_is_zero_percent() => Assert.AreEqual("0%", Value(Neutral(), UiStrings.StatDamage));
    [Test] public void Crit_chance_is_percent() { var v = Neutral(); v.critChance = 0.25f; Assert.AreEqual("25%", Value(v, UiStrings.StatCritChance)); }
    [Test] public void Crit_damage_is_total_percent() { var v = Neutral(); v.critMultiplier = 2.5f; Assert.AreEqual("250%", Value(v, UiStrings.StatCritDamage)); }
    [Test] public void Reduction_is_what_is_blocked() { var v = Neutral(); v.damageTaken = 0.7f; Assert.AreEqual("30%", Value(v, UiStrings.StatReduction)); }
    [Test] public void Cooldown_shows_minus() { var v = Neutral(); v.cooldown = 0.8f; Assert.AreEqual("-20%", Value(v, UiStrings.StatCooldown)); }
    [Test] public void Projectiles_are_plus_count() { var v = Neutral(); v.projectiles = 2; Assert.AreEqual("+2", Value(v, UiStrings.StatProjectiles)); }
    [Test] public void Regen_is_percent_per_second() { var v = Neutral(); v.regenPerSecond = 0.012f; Assert.AreEqual("1.2%/s", Value(v, UiStrings.StatRegen)); }
    [Test] public void Max_health_uses_large_number_format() { var v = Neutral(); v.maxHealth = 1500f; Assert.AreEqual(LargeNumberFormatter.Format(1500), Value(v, UiStrings.StatMaxHealth)); }

    // As contas abaixo são as que o HeroController usa no golpe recebido e na regeneração (um ponto só).
    [Test] public void Damage_taken_factor_multiplies_parts_and_cards() =>
        Assert.AreEqual(0.36f, HeroStatSheet.DamageTakenFactor(new[] { 0.2f, 0.5f }, 0.9f), 1e-5f);

    [Test] public void Regen_sums_shop_cards_by_map_perks_and_hero() =>
        Assert.AreEqual(HealRules.ShopRegenPercent(2) + HealRules.RegenPercent(3) * 0.5f + 0.01f + 0.002f,
            HeroStatSheet.RegenPercent(shopLevel: 2, cardLevel: 3, mapHeal: 0.5f, perkPercent: 1f, heroRegen: 0.002f), 1e-6f);
}
