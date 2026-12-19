using System.Collections.Generic;
using NUnit.Framework;

// UI fase 3 (2026-12-18): barra de efeitos ativos sob a vida — só os efeitos condicionais LIGADOS, um ícone por
// carta, com o número de agora.
public class ActiveEffectsTests
{
    [Test] public void Nothing_on_gives_empty() => Assert.AreEqual(0, ActiveEffects.Merge(new List<(CardStat, float)>()).Count);
    [Test] public void Null_gives_empty() => Assert.AreEqual(0, ActiveEffects.Merge(null).Count);

    [Test] public void Zero_value_is_dropped() =>
        Assert.AreEqual(0, ActiveEffects.Merge(new List<(CardStat, float)> { (CardStat.CrowdArmor, 0f) }).Count);

    [Test] public void Same_stat_is_summed_in_first_order()
    {
        var merged = ActiveEffects.Merge(new List<(CardStat, float)> { (CardStat.FinalStand, 0.2f), (CardStat.CrowdArmor, 0.04f), (CardStat.FinalStand, 0.1f) });
        Assert.AreEqual(2, merged.Count);
        Assert.AreEqual(CardStat.FinalStand, merged[0].stat);
        Assert.AreEqual(0.3f, merged[0].value, 1e-5f);
        Assert.AreEqual(CardStat.CrowdArmor, merged[1].stat);
    }

    [Test] public void Text_is_rounded_percent() { Assert.AreEqual("12%", ActiveEffects.Text(0.12f)); Assert.AreEqual("13%", ActiveEffects.Text(0.125f)); }
}
