using NUnit.Framework;

// 2026-12-18 (usuário): tiros do Gunslinger "demoram muito pra terminar" — corte com fade curto.
public class SfxCutRulesTests
{
    [Test] public void Without_max_plays_the_whole_clip() => Assert.AreEqual(1.6f, SfxCutRules.Duration(1.6f, 0f, 0f, 1f), 0.0001f);
    [Test] public void Max_duration_cuts_a_long_clip() => Assert.AreEqual(0.3f, SfxCutRules.Duration(1.6f, 0f, 0.3f, 1f), 0.0001f);
    [Test] public void Short_clip_is_never_stretched() => Assert.AreEqual(0.2f, SfxCutRules.Duration(0.2f, 0f, 0.3f, 1f), 0.0001f);
    [Test] public void Offset_is_skipped_before_the_cut() => Assert.AreEqual(0.5f, SfxCutRules.Duration(0.7f, 0.2f, 0.6f, 1f), 0.0001f);
    [Test] public void Higher_pitch_plays_the_clip_faster() => Assert.AreEqual(0.8f, SfxCutRules.Duration(1.6f, 0f, 0f, 2f), 0.0001f);

    [Test] public void Full_volume_before_the_fade() => Assert.AreEqual(1f, SfxCutRules.FadeMultiplier(0.2f));
    [Test] public void Half_volume_halfway_through_the_fade() => Assert.AreEqual(0.5f, SfxCutRules.FadeMultiplier(SfxCutRules.FadeSeconds / 2f), 0.0001f);
    [Test] public void Silent_at_the_cut() => Assert.AreEqual(0f, SfxCutRules.FadeMultiplier(0f));
}
