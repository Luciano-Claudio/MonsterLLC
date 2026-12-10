using System.Collections.Generic;
using NUnit.Framework;

public class RunStatsRulesTests
{
    [Test]
    public void SplitProportional_DividesByWeight()
    {
        var r = RunStatsRules.SplitProportional(90f, new[] { 1f, 2f });
        Assert.AreEqual(30f, r[0], 0.001f);
        Assert.AreEqual(60f, r[1], 0.001f);
    }

    [Test]
    public void SplitProportional_ZeroWeights_AllZero()
    {
        var r = RunStatsRules.SplitProportional(10f, new[] { 0f, 0f });
        Assert.AreEqual(0f, r[0]);
        Assert.AreEqual(0f, r[1]);
    }

    [Test]
    public void SplitMultiplicative_EqualFactors_SplitGainEqually()
    {
        var r = RunStatsRules.SplitMultiplicative(100f, new[] { 2f, 2f });
        Assert.AreEqual(150f, r[0], 0.01f);
        Assert.AreEqual(150f, r[1], 0.01f);
    }

    [Test]
    public void SplitMultiplicative_NeutralFactor_Zero()
    {
        var r = RunStatsRules.SplitMultiplicative(100f, new[] { 1f });
        Assert.AreEqual(0f, r[0], 0.001f);
    }

    [Test]
    public void Percents_LargestRemainder_SumsTo100()
    {
        CollectionAssert.AreEqual(new[] { 34, 33, 33 }, RunStatsRules.Percents(new double[] { 1, 1, 1 }));
    }

    [Test]
    public void Percents_AllZero_AllZero()
    {
        CollectionAssert.AreEqual(new[] { 0, 0 }, RunStatsRules.Percents(new double[] { 0, 0 }));
    }

    [Test]
    public void Ranked_DescendingThenById()
    {
        var r = RunStatsRules.Ranked(new Dictionary<string, double> { { "b", 5 }, { "a", 5 }, { "c", 9 } });
        CollectionAssert.AreEqual(new[] { "c", "a", "b" }, r.ConvertAll(p => p.Key));
    }
}
