using NUnit.Framework;

// Cartas de Ultimate, 2ª leva (2026-12-10): Automática, Leque e Estilhaçada.
public class UltimateCardRulesTests
{
    [Test]
    public void Auto_interval_by_level()
    {
        Assert.AreEqual(0f, UltimateCardRules.AutoInterval(0));
        Assert.AreEqual(40f, UltimateCardRules.AutoInterval(1));
        Assert.AreEqual(30f, UltimateCardRules.AutoInterval(3));
        Assert.AreEqual(20f, UltimateCardRules.AutoInterval(5));
        Assert.AreEqual(20f, UltimateCardRules.AutoInterval(9));
    }

    [Test]
    public void Auto_due_only_after_interval()
    {
        Assert.IsFalse(UltimateCardRules.AutoDue(39.9f, 1));
        Assert.IsTrue(UltimateCardRules.AutoDue(40f, 1));
        Assert.IsFalse(UltimateCardRules.AutoDue(999f, 0));
    }

    [Test]
    public void Fan_offsets_are_centered()
    {
        CollectionAssert.AreEqual(new[] { 0f }, UltimateCardRules.FanOffsets(1, 15f));
        CollectionAssert.AreEqual(new[] { -7.5f, 7.5f }, UltimateCardRules.FanOffsets(2, 15f));
        CollectionAssert.AreEqual(new[] { -15f, 0f, 15f }, UltimateCardRules.FanOffsets(3, 15f));
    }

    [Test]
    public void Run_reset_clears_auto_clock()
    {
        CardRunState.AutoUltimateElapsed = 33f;
        CardRunState.Reset();
        Assert.AreEqual(0f, CardRunState.AutoUltimateElapsed);
    }

    [Test]
    public void Shatter_percent_by_level()
    {
        Assert.AreEqual(0f, UltimateCardRules.ShatterPercent(0));
        Assert.AreEqual(0.25f, UltimateCardRules.ShatterPercent(1), 1e-6f);
        Assert.AreEqual(0.40f, UltimateCardRules.ShatterPercent(4), 1e-6f);
        Assert.AreEqual(0.50f, UltimateCardRules.ShatterPercent(5), 1e-6f);
        Assert.AreEqual(0.50f, UltimateCardRules.ShatterPercent(8), 1e-6f);
    }
}
