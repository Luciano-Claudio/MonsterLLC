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
    // Pedido do usuário (2026-11-30): Reaper's Feast a cada 10 kills, Crimson Pact a cada 10 golpes.
    [Test]
    public void Batch_completes_every_ten()
    {
        float counter = 0f; int total = 0;
        for (int i = 0; i < 9; i++) total += HealRules.Batches(ref counter, 1f, HealRules.KillHealEvery);
        Assert.AreEqual(0, total, "9 kills: nada");
        total += HealRules.Batches(ref counter, 1f, HealRules.KillHealEvery);
        Assert.AreEqual(1, total, "10º kill: cura");
        Assert.AreEqual(0f, counter, 1e-4f);
    }

    [Test]
    public void Mage_flame_ticks_count_as_a_third_of_a_hit()
    {
        float counter = 0f; int total = 0;
        for (int i = 0; i < 29; i++) total += HealRules.Batches(ref counter, 1f / 3f, HealRules.LifestealHitsEvery);
        Assert.AreEqual(0, total, "29 ticks (< 10 golpes): nada");
        total += HealRules.Batches(ref counter, 1f / 3f, HealRules.LifestealHitsEvery);
        Assert.AreEqual(1, total, "30 ticks = 10 golpes: cura");
    }

    [Test]
    public void Regen_ticks_every_ten_seconds() => Assert.AreEqual(10f, HealRules.FlatRegenInterval);
}
