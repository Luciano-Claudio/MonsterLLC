using NUnit.Framework;

// Bosque Sagrado (1ª leva de cartas impactantes): Druid Floresta parado 2 s → vinhas a cada 3 s.
public class SacredGroveRulesTests
{
    [Test]
    public void Vines_by_level()
    {
        Assert.AreEqual(0, SacredGroveRules.VinesPerPulse(0));
        Assert.AreEqual(3, SacredGroveRules.VinesPerPulse(3));
        Assert.AreEqual(3, SacredGroveRules.VinesPerPulse(9));
    }

    [Test]
    public void Needs_two_seconds_still()
    {
        float s = 0f;
        Assert.IsFalse(SacredGroveRules.ShouldPulse(1.9f, ref s, 5f));
    }

    [Test]
    public void Pulses_every_three_seconds_while_still()
    {
        float s = 0f;
        Assert.IsFalse(SacredGroveRules.ShouldPulse(2f, ref s, 2.9f));
        Assert.IsTrue(SacredGroveRules.ShouldPulse(2f, ref s, 0.1f));
        Assert.AreEqual(0f, s, 1e-4f);
    }
}
