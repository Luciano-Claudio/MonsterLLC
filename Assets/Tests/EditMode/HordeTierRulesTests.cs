using System.Collections.Generic;
using NUnit.Framework;

// Adendo alpha 0.2: com boss vivo de um tier que o cronograma já deixou pra trás, a horda se divide igualmente
// entre os tiers dos bosses vivos e o(s) tier(s) do cronograma.
public class HordeTierRulesTests
{
    private static readonly List<int> None = new();

    [Test]
    public void SemBoss_segueOCronograma()
    {
        Assert.AreEqual(4, HordeTierRules.Roll(1, 4, 1f, 4, None, 0.9f));
        Assert.AreEqual(3, HordeTierRules.Roll(2, 3, 0.5f, 4, None, 0.25f));
        Assert.AreEqual(4, HordeTierRules.Roll(2, 3, 0.5f, 4, None, 0.75f));
    }

    [Test]
    public void BossT3VivoComCronogramaT4_meioAMeio()
    {
        var alive = new List<int> { 3 };
        Assert.AreEqual(3, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.25f));
        Assert.AreEqual(4, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.75f));
    }

    [Test]
    public void BossT4VivoNaRampaT4ParaT5_segueARampa()
    {
        var alive = new List<int> { 4 };
        Assert.AreEqual(4, HordeTierRules.Roll(2, 4, 0.8f, 5, alive, 0.7f));
        Assert.AreEqual(5, HordeTierRules.Roll(2, 4, 0.8f, 5, alive, 0.9f));
    }

    [Test]
    public void DoisBossesT3eT4ComCronogramaT4_meioAMeio()
    {
        var alive = new List<int> { 4, 3 };
        Assert.AreEqual(3, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.25f));
        Assert.AreEqual(4, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.75f));
    }

    [Test]
    public void TresTiers_divideEmTercos()
    {
        var alive = new List<int> { 2, 3, 3 };
        Assert.AreEqual(2, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.1f));
        Assert.AreEqual(3, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.5f));
        Assert.AreEqual(4, HordeTierRules.Roll(1, 4, 1f, 4, alive, 0.9f));
    }
}
