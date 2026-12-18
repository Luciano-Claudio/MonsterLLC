using System.IO;
using NUnit.Framework;
using UnityEngine;

// Loja geral (2026-12-18): a Arma Lendária (perm_signature) é 1 upgrade da conta, e cada herói usa o nível do seu
// jeito (catálogo real + save temporário).
public class LegendaryWeaponTests
{
    private string path;

    [SetUp]
    public void SetUp()
    {
        path = Path.Combine(Application.temporaryCachePath, "profile_signature_test.json");
        if (File.Exists(path)) File.Delete(path);
        PermanentGold.UseFileForTests(path);
    }

    [TearDown]
    public void TearDown()
    {
        PermanentBonuses.Reset();
        PermanentGold.UseFileForTests(null);
        if (File.Exists(path)) File.Delete(path);
    }

    private static void Signature(int level) => PermanentGold.GetOrAddLevel("perm_signature").level = level;

    [Test] public void Signature_5_gives_Mage_50_percent_flame() { Signature(5); PermanentBonuses.Build("Mage"); Assert.AreEqual(1.5f, PermanentBonuses.FlameAreaFactor, 1e-4f); }
    [Test] public void Signature_5_gives_Ranger_5_arrows() { Signature(5); PermanentBonuses.Build("Ranger"); Assert.AreEqual(5, PermanentBonuses.ExtraArrows); }

    [Test]
    public void Signature_5_gives_Barbarian_size_and_ricochets()
    {
        Signature(5);
        PermanentBonuses.Build("Barbarian");
        Assert.AreEqual(1.25f, PermanentBonuses.SizeFactor, 1e-4f);
        Assert.AreEqual(5, PermanentBonuses.SizeLevel);
    }

    [Test] public void Signature_5_gives_Druid_level_5() { Signature(5); PermanentBonuses.Build("Druid"); Assert.AreEqual(5, PermanentBonuses.DruidNatureLevel); }
    [Test] public void Signature_does_not_leak_to_other_heroes() { Signature(5); PermanentBonuses.Build("Mage"); Assert.AreEqual(0, PermanentBonuses.ExtraArrows); }
    [Test] public void Unknown_hero_is_neutral() { Signature(5); PermanentBonuses.Build("Nobody"); Assert.AreEqual(1f, PermanentBonuses.FlameAreaFactor, 1e-4f); }

    [Test]
    public void Shop_has_16_upgrades_with_signature_last()
    {
        var shop = PermanentUpgradeCatalog.Load().Shop;
        Assert.AreEqual(16, shop.Count);
        Assert.AreEqual("perm_signature", shop[15].id);
        Assert.AreEqual(5, shop[15].maxLevel);
        CollectionAssert.AreEqual(new[] { 150, 300, 900, 1500, 3000 }, shop[15].prices);
    }

    [Test]
    public void Damage_prices_are_tripled()
    {
        foreach (var d in PermanentUpgradeCatalog.Load().Shop)
            if (d.id == "perm_damage") { CollectionAssert.AreEqual(new[] { 150, 300, 900, 1500, 3000 }, d.prices); return; }
        Assert.Fail("perm_damage fora da loja");
    }
}
