using NUnit.Framework;

public class LoadingTipsTests
{
    [TestCase(0f)] [TestCase(0.15f)] [TestCase(0.5f)] [TestCase(0.99f)]
    public void Next_never_repeats_current(float r) => Assert.AreNotEqual(3, LoadingTips.Next(3, 20, r));

    [TestCase(0f)] [TestCase(0.5f)] [TestCase(0.999f)]
    public void Next_stays_in_range(float r)
    {
        int n = LoadingTips.Next(-1, 20, r);
        Assert.That(n, Is.InRange(0, 19));
    }

    [Test] public void Single_tip_returns_zero() => Assert.AreEqual(0, LoadingTips.Next(0, 1, 0.7f));
    [Test] public void Five_seconds_per_tip() => Assert.AreEqual(5f, LoadingTips.SecondsPerTip);
}
