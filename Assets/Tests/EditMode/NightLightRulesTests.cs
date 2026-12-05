using NUnit.Framework;

// 2026-12-05 — etapa 3 do polimento visual (noite com clima): um número único de escuridão (0 dia, 1 noite)
// que fogos, vagalumes e raios de luz leem.
public class NightLightRulesTests
{
    [TestCase(0.85f, 0f)]
    [TestCase(0.45f, 1f)]
    [TestCase(0.65f, 0.5f)]
    [TestCase(1.2f, 0f)]
    [TestCase(0.1f, 1f)]
    public void Darkness_is_zero_by_day_one_at_night_and_linear_between(float intensity, float expected)
    {
        Assert.AreEqual(expected, NightLightRules.Darkness01(intensity, 0.85f, 0.45f), 1e-4f);
    }

    [Test]
    public void Darkness_is_zero_when_day_is_not_brighter_than_night()
    {
        Assert.AreEqual(0f, NightLightRules.Darkness01(0.5f, 0.4f, 0.6f));
        Assert.AreEqual(0f, NightLightRules.Darkness01(0.5f, 0.5f, 0.5f));
    }

    [Test]
    public void Firefly_blink_stays_in_range_and_changes_over_time()
    {
        float min = 1f, max = 0f;
        for (float t = 0f; t < 20f; t += 0.05f)
        {
            float b = NightLightRules.FireflyBlink(t, 3.7f);
            Assert.That(b, Is.InRange(0f, 1f));
            min = UnityEngine.Mathf.Min(min, b);
            max = UnityEngine.Mathf.Max(max, b);
        }
        Assert.Greater(max - min, 0.5f);
    }
}
