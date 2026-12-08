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

    // Pacote alpha 0.2 (Task 7): Ímã 0,05% e Congelar 0,01% por monstro morto; congelar 5 s (boss 2,5 s).
    [Test]
    public void Ima_sai_abaixo_de_0_05_por_cento()
    {
        Assert.IsTrue(LootDropRules.RollsMagnet(0.0004));
        Assert.IsFalse(LootDropRules.RollsMagnet(0.0005));
    }

    [Test]
    public void Congelar_sai_abaixo_de_0_01_por_cento()
    {
        Assert.IsTrue(LootDropRules.RollsFreeze(0.00009));
        Assert.IsFalse(LootDropRules.RollsFreeze(0.0001));
    }

    [Test]
    public void Congelar_dura_5s_e_metade_no_boss()
    {
        Assert.AreEqual(5f, LootDropRules.FreezeSeconds(false), 1e-6f);
        Assert.AreEqual(2.5f, LootDropRules.FreezeSeconds(true), 1e-6f);
    }
}
