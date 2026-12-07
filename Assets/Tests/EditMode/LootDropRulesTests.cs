using NUnit.Framework;

// Loja permanente — loot de boss e dado de reroll (docs/superpowers/specs/2026-11-26-loja-permanente-design.md).
public class LootDropRulesTests
{
    [Test]
    public void Stat_item_chance_goes_from_10_to_50_with_luck()
    {
        Assert.AreEqual(0.10f, LootDropRules.StatItemChance(0), 1e-5f);
        Assert.AreEqual(0.30f, LootDropRules.StatItemChance(2), 1e-5f);
        Assert.AreEqual(0.50f, LootDropRules.StatItemChance(4), 1e-5f);
    }

    [Test]
    public void Dice_chance_doubles_at_luck_4()
    {
        Assert.AreEqual(0.01f, LootDropRules.DiceChance(false, 0), 1e-6f);
        Assert.AreEqual(0.02f, LootDropRules.DiceChance(false, 4), 1e-6f);
        Assert.AreEqual(0.05f, LootDropRules.DiceChance(true, 0), 1e-6f);
        Assert.AreEqual(0.10f, LootDropRules.DiceChance(true, 4), 1e-6f);
    }

    [Test]
    public void Negative_luck_counts_as_zero()
    {
        Assert.AreEqual(0.10f, LootDropRules.StatItemChance(-3), 1e-5f);
        Assert.AreEqual(0.01f, LootDropRules.DiceChance(false, -3), 1e-6f);
    }

    // Luck também dá +10% por nível de chance de 1 baú extra e de 1 vendedor extra na run.
    [Test]
    public void Extra_chest_or_vendor_chance_is_10_percent_per_luck()
    {
        Assert.AreEqual(0f, LootDropRules.ExtraRewardChance(0), 1e-6f);
        Assert.AreEqual(0.40f, LootDropRules.ExtraRewardChance(4), 1e-6f);
        Assert.IsTrue(LootDropRules.RollsExtraReward(4, 0.39));
        Assert.IsFalse(LootDropRules.RollsExtraReward(4, 0.40));
        Assert.IsFalse(LootDropRules.RollsExtraReward(0, 0.0));
    }

    // Meat: 5% em monstro comum (amigos 2026-12-07: 1% era raro demais) e 5% em mini boss/boss.
    [Test]
    public void Meat_drops_5_percent_from_monsters_and_bosses()
    {
        Assert.AreEqual(0.05f, LootDropRules.MeatChance(false), 1e-6f);
        Assert.AreEqual(0.05f, LootDropRules.MeatChance(true), 1e-6f);
    }
}
