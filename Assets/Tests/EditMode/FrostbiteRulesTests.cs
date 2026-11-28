using NUnit.Framework;

// Frostbite Charm (pedido do usuário, 2026-11-28): chance de congelar por nível 5/8/12/16/20% — números
// redondos, sem quebrados.
public class FrostbiteRulesTests
{
    [Test]
    public void Chance_by_level()
    {
        Assert.AreEqual(0f, FrostbiteRules.Chance(0, FrostbiteRules.DefaultChances), 1e-6f);
        Assert.AreEqual(0.05f, FrostbiteRules.Chance(1, FrostbiteRules.DefaultChances), 1e-6f);
        Assert.AreEqual(0.08f, FrostbiteRules.Chance(2, FrostbiteRules.DefaultChances), 1e-6f);
        Assert.AreEqual(0.12f, FrostbiteRules.Chance(3, FrostbiteRules.DefaultChances), 1e-6f);
        Assert.AreEqual(0.16f, FrostbiteRules.Chance(4, FrostbiteRules.DefaultChances), 1e-6f);
        Assert.AreEqual(0.20f, FrostbiteRules.Chance(5, FrostbiteRules.DefaultChances), 1e-6f);
        Assert.AreEqual(0.20f, FrostbiteRules.Chance(6, FrostbiteRules.DefaultChances), 1e-6f);
    }

    [Test]
    public void Empty_table_never_freezes() => Assert.AreEqual(0f, FrostbiteRules.Chance(3, new float[0]), 1e-6f);
}
