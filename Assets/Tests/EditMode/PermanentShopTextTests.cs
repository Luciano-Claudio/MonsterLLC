using NUnit.Framework;
using UnityEngine;

// Loja geral (2026-12-18): o painel mostra o efeito em número, "agora → próximo".
public class PermanentShopTextTests
{
    private PermanentUpgradeDefinition Def(PermanentStat stat, float value, int max)
    {
        var d = ScriptableObject.CreateInstance<PermanentUpgradeDefinition>();
        d.stat = stat; d.valuePerLevel = value; d.maxLevel = max;
        return d;
    }

    private static string En(LocString s) => s.English;

    [Test] public void Damage_2_is_plus_40_percent() => Assert.AreEqual("+40%", PermanentShopText.Effect(Def(PermanentStat.Damage, 0.2f, 5), 2));
    [Test] public void Cooldown_2_is_minus_40_percent() => Assert.AreEqual("-40%", PermanentShopText.Effect(Def(PermanentStat.Cooldown, 0.2f, 3), 2));
    [Test] public void Level_0_is_dash() => Assert.AreEqual("—", PermanentShopText.Effect(Def(PermanentStat.Damage, 0.2f, 5), 0));
    [Test] public void Reroll_3_is_plus_3() => Assert.AreEqual("+3", PermanentShopText.Effect(Def(PermanentStat.Reroll, 1f, 5), 3));
    [Test] public void Regen_uses_the_shop_table() => Assert.AreEqual("+0.8%/s", PermanentShopText.Effect(Def(PermanentStat.Regen, 0.001f, 3), 2));
    [Test] public void Signature_3_is_plus_3() => Assert.AreEqual("+3", PermanentShopText.Effect(Def(PermanentStat.Signature, 1f, 5), 3));

    [Test]
    public void Shows_now_and_next() =>
        Assert.AreEqual("Now: +40%   Next: +60%", PermanentShopText.NowNext(Def(PermanentStat.Damage, 0.2f, 5), 2, En));

    [Test]
    public void Maxed_shows_only_now() =>
        Assert.AreEqual("Now: +100%", PermanentShopText.NowNext(Def(PermanentStat.Damage, 0.2f, 5), 5, En));
}
