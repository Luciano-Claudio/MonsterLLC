using NUnit.Framework;

public class ThornRulesTests
{
    [Test] public void Thorn_grows_with_the_hero_body() => Assert.AreEqual(3f, ThornRules.Scale(settingScale: 1f, heroBodyScale: 3f), 0.0001f);
    [Test] public void Thorn_keeps_the_setting_scale_at_normal_size() => Assert.AreEqual(1.5f, ThornRules.Scale(1.5f, 1f), 0.0001f);
}
