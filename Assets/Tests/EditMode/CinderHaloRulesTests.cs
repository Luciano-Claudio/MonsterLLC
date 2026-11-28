using NUnit.Framework;

// Cinder Halo (2026-11-27): chamas orbitando por nível 3/5/7/9/12.
public class CinderHaloRulesTests
{
    [Test]
    public void Flame_count_by_level()
    {
        Assert.AreEqual(0, CinderHaloRules.FlameCount(0));
        Assert.AreEqual(3, CinderHaloRules.FlameCount(1));
        Assert.AreEqual(5, CinderHaloRules.FlameCount(2));
        Assert.AreEqual(7, CinderHaloRules.FlameCount(3));
        Assert.AreEqual(9, CinderHaloRules.FlameCount(4));
        Assert.AreEqual(12, CinderHaloRules.FlameCount(5));
        Assert.AreEqual(12, CinderHaloRules.FlameCount(6));
    }

    [Test]
    public void Negative_level_has_no_flames() => Assert.AreEqual(0, CinderHaloRules.FlameCount(-1));
}
