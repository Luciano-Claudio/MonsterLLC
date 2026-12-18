using System.Collections.Generic;
using NUnit.Framework;

// Loja geral (2026-12-18): o save antigo (níveis por herói) devolve 100% do ouro pelos preços ANTIGOS.
public class LegacyShopRefundTests
{
    private static PermanentGold.HeroUpgradeLevels Hero(string key, params (string id, int level, bool off)[] ups)
    {
        var h = new PermanentGold.HeroUpgradeLevels { heroKey = key };
        foreach (var u in ups) h.upgrades.Add(new PermanentGold.UpgradeLevel { id = u.id, level = u.level, disabled = u.off });
        return h;
    }

    [Test] public void Damage_level_3_refunds_450() => Assert.AreEqual(450, LegacyShopRefund.PriceOf("perm_damage", 3));
    [Test] public void Unknown_id_refunds_0() => Assert.AreEqual(0, LegacyShopRefund.PriceOf("perm_nada", 3));

    [Test]
    public void Sums_every_hero() => Assert.AreEqual(650, LegacyShopRefund.Total(new List<PermanentGold.HeroUpgradeLevels>
    {
        Hero("Barbarian", ("perm_damage", 2, false)),
        Hero("Ranger", ("perm_damage", 1, false)),
        Hero("Mage", ("perm_flame_area", 3, false)),
    }));

    [Test]
    public void Disabled_upgrades_also_refund() =>
        Assert.AreEqual(150, LegacyShopRefund.Total(new List<PermanentGold.HeroUpgradeLevels> { Hero("Barbarian", ("perm_damage", 2, true)) }));
}
