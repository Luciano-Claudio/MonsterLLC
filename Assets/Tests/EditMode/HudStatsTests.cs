using NUnit.Framework;

// UI fase 4 (2026-12-18): chips de valores acima da vida. 5 sempre à mostra; o resto só quando sai do padrão.
public class HudStatsTests
{
    private static HeroStatValues Neutral() => new()
    {
        maxHealth = 100f, damage = 1f, critChance = 0.05f, critMultiplier = 2f, damageTaken = 1f,
        speed = 1f, area = 1f, cooldown = 1f, magnet = 1f, xp = 1f, gold = 1f,
    };

    [Test] public void Order_starts_with_damage_and_has_thirteen() { Assert.AreEqual(13, HudStats.Order.Length); Assert.AreEqual(HudStat.Damage, HudStats.Order[0]); }

    [Test] public void Core_five_always_visible()
    {
        foreach (var s in new[] { HudStat.Damage, HudStat.CritChance, HudStat.Armor, HudStat.Cooldown, HudStat.MoveSpeed })
            Assert.IsTrue(HudStats.Visible(s, Neutral(), 0f), s.ToString());
    }

    [Test] public void Optional_hidden_at_default()
    {
        foreach (var s in new[] { HudStat.CritDamage, HudStat.Shield, HudStat.Area, HudStat.Regen, HudStat.Lifesteal, HudStat.Magnet, HudStat.Xp, HudStat.Gold })
            Assert.IsFalse(HudStats.Visible(s, Neutral(), 0f), s.ToString());
    }

    [Test] public void Crit_damage_shows_when_changed() { var v = Neutral(); v.critMultiplier = 2.5f; Assert.IsTrue(HudStats.Visible(HudStat.CritDamage, v, 0f)); Assert.AreEqual("250%", HudStats.Value(HudStat.CritDamage, v, 0f)); }
    [Test] public void Shield_shows_amount() { Assert.IsTrue(HudStats.Visible(HudStat.Shield, Neutral(), 120f)); Assert.AreEqual(LargeNumberFormatter.Format(120), HudStats.Value(HudStat.Shield, Neutral(), 120f)); }
    [Test] public void Armor_is_blocked_percent() { var v = Neutral(); v.damageTaken = 0.68f; Assert.AreEqual("32%", HudStats.Value(HudStat.Armor, v, 0f)); }
    [Test] public void Cooldown_is_minus() { var v = Neutral(); v.cooldown = 0.8f; Assert.AreEqual("-20%", HudStats.Value(HudStat.Cooldown, v, 0f)); }
    [Test] public void Damage_is_plus() { var v = Neutral(); v.damage = 1.69f; Assert.AreEqual("+69%", HudStats.Value(HudStat.Damage, v, 0f)); }
    [Test] public void Gold_shows_when_bonus() { var v = Neutral(); v.gold = 1.3f; Assert.IsTrue(HudStats.Visible(HudStat.Gold, v, 0f)); Assert.AreEqual("+30%", HudStats.Value(HudStat.Gold, v, 0f)); }
    [Test] public void Every_stat_has_label() { foreach (var s in HudStats.Order) Assert.IsFalse(string.IsNullOrEmpty(HudStats.Label(s).Key), s.ToString()); }
}
