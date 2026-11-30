using NUnit.Framework;

// Regra do usuário (2026-11-30): toda cura é um número inteiro, arredondado pra cima, e nunca menos que 1.
public class HealRulesTests
{
    [Test]
    public void Fractional_heal_rounds_up() => Assert.AreEqual(3f, HealRules.Whole(2.1f));

    [Test]
    public void Tiny_heal_is_at_least_one() => Assert.AreEqual(1f, HealRules.Whole(0.016f));

    [Test]
    public void Whole_heal_stays_the_same()
    {
        Assert.AreEqual(2f, HealRules.Whole(2f));
        Assert.AreEqual(2f, HealRules.Whole(2.00001f)); // ruído de float não sobe 1
    }

    [Test]
    public void No_heal_stays_zero()
    {
        Assert.AreEqual(0f, HealRules.Whole(0f));
        Assert.AreEqual(0f, HealRules.Whole(-5f));
    }
}

// Curas fixas (decisão do usuário 2026-11-30): o texto da carta mostra uma % "fake", a cura é um inteiro por nível.
public class FlatHealRulesTests
{
    [Test]
    public void Shop_regeneration_heals_1_3_5_per_tick()
    {
        Assert.AreEqual(0, HealRules.ShopRegenPerTick(0));
        Assert.AreEqual(1, HealRules.ShopRegenPerTick(1));
        Assert.AreEqual(3, HealRules.ShopRegenPerTick(2));
        Assert.AreEqual(5, HealRules.ShopRegenPerTick(3));
        Assert.AreEqual(5, HealRules.ShopRegenPerTick(4));
    }

    [Test]
    public void Everliving_heart_level_plus_shop_per_tick()
    {
        Assert.AreEqual(0, HealRules.RegenPerTick(0, 0));
        Assert.AreEqual(1, HealRules.RegenPerTick(1, 0));
        Assert.AreEqual(5, HealRules.RegenPerTick(5, 0));
        Assert.AreEqual(8, HealRules.RegenPerTick(3, 3));
    }
}
