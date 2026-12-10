using NUnit.Framework;

// Rastro de Chamas (1ª leva de cartas impactantes): andando, a cada 1 unidade nasce fogo no chão.
public class FlameTrailRulesTests
{
    [Test]
    public void Dps_by_level()
    {
        Assert.AreEqual(0f, FlameTrailRules.Dps(0));
        Assert.AreEqual(0.10f, FlameTrailRules.Dps(1), 1e-4f);
        Assert.AreEqual(0.30f, FlameTrailRules.Dps(5), 1e-4f);
    }

    [Test]
    public void Drops_every_one_unit_walked()
    {
        float t = 0f;
        Assert.IsFalse(FlameTrailRules.ShouldDrop(ref t, 0.6f));
        Assert.IsTrue(FlameTrailRules.ShouldDrop(ref t, 0.6f));
        Assert.AreEqual(0.2f, t, 1e-4f);
    }

    [Test]
    public void Standing_still_drops_nothing()
    {
        float t = 0f;
        Assert.IsFalse(FlameTrailRules.ShouldDrop(ref t, 0f));
    }

    // 2026-12-10 (usuário): a poça cresce +10% e dura +1 s por nível (3 → 7 s).
    [Test]
    public void Patch_grows_and_lasts_longer_by_level()
    {
        Assert.AreEqual(0.30f, FlameTrailRules.PatchScaleAt(1), 1e-4f);
        Assert.AreEqual(0.42f, FlameTrailRules.PatchScaleAt(5), 1e-4f);
        Assert.AreEqual(3f, FlameTrailRules.PatchSecondsAt(1), 1e-4f);
        Assert.AreEqual(7f, FlameTrailRules.PatchSecondsAt(5), 1e-4f);
    }
}
