using NUnit.Framework;

// Ativação do Cleric (2026-12-11): Penance (magias põem Fogo) e Benediction (regeneração passiva).
public class ClericRulesTests
{
    [Test]
    public void Spec_ids()
    {
        Assert.AreEqual(true, ClericRules.PenanceFor("cleric_penance"));
        Assert.AreEqual(false, ClericRules.PenanceFor("cleric_benediction"));
        Assert.IsNull(ClericRules.PenanceFor("x"));
    }

    [Test]
    public void Heal_wave_is_2_5_percent() => Assert.AreEqual(8f, ClericRules.HealWave(320f), 1e-4f);

    [Test]
    public void Fire()
    {
        Assert.AreEqual(20f, ClericRules.FireDps(40f));
        Assert.AreEqual(0f, ClericRules.FireDps(0f));
    }

    [Test]
    public void Regen()
    {
        Assert.AreEqual(0.01f, ClericRules.RegenPercent(true, 0), 1e-6f);
        Assert.AreEqual(0.022f, ClericRules.RegenPercent(true, 3), 1e-6f); // 1% + tabela de regeneração (1,2% no nível 3)
        Assert.AreEqual(0f, ClericRules.RegenPercent(false, 3));
    }

    [Test]
    public void Projectiles()
    {
        Assert.AreEqual(1, ClericRules.ProjectileCount(0f, 0));
        Assert.AreEqual(16, ClericRules.ProjectileCount(10f, 5));
    }
}
