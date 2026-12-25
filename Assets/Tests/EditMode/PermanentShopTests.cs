using System.IO;
using NUnit.Framework;
using UnityEngine;

// Loja permanente (docs/superpowers/specs/2026-11-26-loja-permanente-design.md): comprar 1 nível por vez,
// vender tudo devolve 100% (inclusive as desligadas), níveis da conta (loja geral 2026-12-18), save antigo/corrompido carrega.
public class PermanentShopTests
{
    private string path;
    private PermanentUpgradeDefinition a, b, single;

    [SetUp]
    public void SetUp()
    {
        path = Path.Combine(Application.temporaryCachePath, "profile_shop_test.json");
        if (File.Exists(path)) File.Delete(path);
        PermanentGold.UseFileForTests(path);
        a = Def("perm_test_a", 5, new[] { 50, 100, 300, 500, 1000 });
        b = Def("perm_test_b", 3, new[] { 100, 200, 500, 1000, 2000 });
        single = Def("perm_test_single", 1, new[] { 10000 });
    }

    [TearDown]
    public void TearDown()
    {
        PermanentGold.UseFileForTests(null);
        if (File.Exists(path)) File.Delete(path);
        Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(single);
    }

    private static PermanentUpgradeDefinition Def(string id, int max, int[] prices)
    {
        var d = ScriptableObject.CreateInstance<PermanentUpgradeDefinition>();
        d.id = id; d.maxLevel = max; d.prices = prices;
        return d;
    }

    [Test]
    public void Buy_spends_price_and_raises_level()
    {
        PermanentGold.Add(400);
        Assert.IsTrue(PermanentShop.Buy(a));
        Assert.AreEqual(1, PermanentShop.Level(a.id));
        Assert.AreEqual(350, PermanentGold.Amount);
        Assert.IsTrue(PermanentShop.Buy(a));
        Assert.AreEqual(250, PermanentGold.Amount);
        Assert.AreEqual(300, PermanentShop.NextPrice(a, PermanentShop.Level(a.id)));
    }

    [Test]
    public void Cannot_buy_without_gold_or_past_max()
    {
        PermanentGold.Add(40);
        Assert.IsFalse(PermanentShop.Buy(a));
        Assert.AreEqual(40, PermanentGold.Amount);
        Assert.AreEqual(0, PermanentShop.Level(a.id));

        PermanentGold.Add(20000);
        Assert.IsTrue(PermanentShop.Buy(single));
        Assert.IsFalse(PermanentShop.Buy(single));
        Assert.AreEqual(-1, PermanentShop.NextPrice(single, 1));
        Assert.AreEqual(1, PermanentShop.Level(single.id));
    }

    [Test]
    public void RefundAll_returns_everything_even_if_disabled()
    {
        PermanentGold.Add(250);
        PermanentShop.Buy(a);
        PermanentShop.Buy(a);
        PermanentShop.Buy(b);
        Assert.AreEqual(0, PermanentGold.Amount);
        PermanentShop.SetActive(b.id, false);
        Assert.AreEqual(0, PermanentShop.EffectiveLevel(b.id));
        Assert.AreEqual(2, PermanentShop.EffectiveLevel(a.id));

        long refunded = PermanentShop.RefundAll(new[] { a, b });
        Assert.AreEqual(250, refunded);
        Assert.AreEqual(250, PermanentGold.Amount);
        Assert.AreEqual(0, PermanentShop.Level(a.id));
        Assert.AreEqual(0, PermanentShop.Level(b.id));
        Assert.IsTrue(PermanentShop.IsActive(b.id));
    }

    // Loja geral (2026-12-18): o nível comprado vale para todos os heróis.
    [Test]
    public void Bought_level_counts_for_every_hero()
    {
        PermanentGold.GetOrAddLevel("perm_damage").level = 1;
        PermanentBonuses.Build("Mage");
        Assert.AreEqual(1.4f, PermanentBonuses.DamageFactor, 0.0001f);
        PermanentBonuses.Build("Ranger");
        Assert.AreEqual(1.4f, PermanentBonuses.DamageFactor, 0.0001f);
        PermanentBonuses.Reset();
    }

    [Test]
    public void Levels_survive_a_reload()
    {
        PermanentGold.Add(1000);
        PermanentShop.Buy(a);
        PermanentShop.SetActive(a.id, false);
        PermanentGold.UseFileForTests(path); // relê do disco
        Assert.AreEqual(1, PermanentShop.Level(a.id));
        Assert.IsFalse(PermanentShop.IsActive(a.id));
        Assert.AreEqual(950, PermanentGold.Amount);
    }

    [Test]
    public void Old_profile_with_only_gold_loads()
    {
        File.WriteAllText(path, "{\"gold\": 7}");
        PermanentGold.UseFileForTests(path);
        Assert.AreEqual(7, PermanentGold.Amount);
        Assert.AreEqual(0, PermanentShop.Level(a.id));
    }

    [Test]
    public void Corrupt_profile_loads_empty()
    {
        File.WriteAllText(path, "{lixo");
        PermanentGold.UseFileForTests(path);
        Assert.AreEqual(0, PermanentGold.Amount);
        Assert.AreEqual(0, PermanentShop.Level(a.id));
    }

    // Revisão final: um profile corrompido não pode ser apagado pela próxima gravação — vira profile.json.corrupt.
    [Test]
    public void Corrupt_profile_is_backed_up_before_being_replaced()
    {
        File.WriteAllText(path, "{lixo");
        if (File.Exists(path + ".corrupt")) File.Delete(path + ".corrupt");
        PermanentGold.UseFileForTests(path);
        PermanentGold.Add(3);
        Assert.IsTrue(File.Exists(path + ".corrupt"), "cópia do arquivo corrompido");
        Assert.AreEqual("{lixo", File.ReadAllText(path + ".corrupt"));
        PermanentGold.UseFileForTests(path);
        Assert.AreEqual(3, PermanentGold.Amount);
        Assert.IsFalse(File.Exists(path + ".tmp"), "gravação atômica não deixa .tmp");
        File.Delete(path + ".corrupt");
    }

    [Test]
    public void Total_spent_sums_the_bought_levels()
    {
        Assert.AreEqual(0, PermanentShop.TotalSpent(a, 0));
        Assert.AreEqual(450, PermanentShop.TotalSpent(a, 3));
        Assert.AreEqual(1950, PermanentShop.TotalSpent(a, 5));
    }
}
