using NUnit.Framework;
using UnityEngine;

// Pacote alpha 0.2 (2026-12-08): 1 boss por tier, sorteado entre os do tier, a cada 2:30.
public class BossDrawTests
{
    private static readonly int[] AllBosses = { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5, 6, 6, 6, 7, 7, 8, 9, 9, 9, 10 };

    [Test]
    public void UmPorTierEmOrdem()
    {
        var idx = BossDraw.PickPerTier(AllBosses, n => 0);
        Assert.AreEqual(10, idx.Length);
        for (int t = 1; t <= 10; t++) Assert.AreEqual(t, AllBosses[idx[t - 1]]);
    }

    [Test]
    public void SorteiaDentroDoTier()
    {
        var idx = BossDraw.PickPerTier(AllBosses, n => n - 1);
        Assert.AreEqual(2, idx[0]);   // último do tier 1
        Assert.AreEqual(19, idx[6]);  // tier 7: o 2º dos dois dragões
        Assert.AreEqual(20, idx[7]);  // tier 8: só o Balrog
        Assert.AreEqual(24, idx[9]);  // tier 10: só o Divine God
    }

    [Test]
    public void TierSemBossViraMenosUm()
    {
        var idx = BossDraw.PickPerTier(new[] { 1, 10 }, n => 0);
        Assert.AreEqual(0, idx[0]);
        Assert.AreEqual(-1, idx[1]);
        Assert.AreEqual(1, idx[9]);
    }

    [Test]
    public void DezBossesACada150Segundos()
    {
        var settings = ScriptableObject.CreateInstance<RunSettings>();
        settings.bossIntervalSeconds = 150f;
        var s = new RunSchedule(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, settings);
        Assert.AreEqual(150f, s.BossSpawnSecond(0));
        Assert.AreEqual(1500f, s.BossSpawnSecond(9));
        Assert.AreEqual(1500f, s.FinalBossSecond);
        Assert.AreEqual(1, s.SlotsDueBy(299f));
        Assert.AreEqual(2, s.SlotsDueBy(300f));
        Object.DestroyImmediate(settings);
    }
}
