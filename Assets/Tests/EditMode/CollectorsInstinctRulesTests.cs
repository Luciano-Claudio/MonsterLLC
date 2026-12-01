using NUnit.Framework;

// Pedido do usuário (2026-11-30): Collector's Instinct dobra o raio do ímã; com Magnetic Pull 10, puxa todo o loot.
public class CollectorsInstinctRulesTests
{
    [Test]
    public void Without_the_card_radius_is_unchanged() => Assert.AreEqual(3f, CollectorsInstinctRules.Radius(3f, false, 10));

    [Test]
    public void Below_magnet_10_doubles_the_radius()
    {
        Assert.AreEqual(5f, CollectorsInstinctRules.Radius(2.5f, true, 0));
        Assert.AreEqual(8f, CollectorsInstinctRules.Radius(4f, true, 9));
    }

    [Test]
    public void At_magnet_10_pulls_all_loot() => Assert.AreEqual(CollectorsInstinctRules.AllLootRadius, CollectorsInstinctRules.Radius(4f, true, 10));
}
