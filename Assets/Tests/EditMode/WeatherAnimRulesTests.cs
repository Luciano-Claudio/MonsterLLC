using NUnit.Framework;

// 2026-12-05 — chuva do Dreadwood: respingos no chão e trovão tocam a animação 1 vez e somem.
public class WeatherAnimRulesTests
{
    [Test]
    public void Frame_advances_with_time()
    {
        Assert.AreEqual(0, WeatherAnimRules.FrameAt(0f, 12f, 3));
        Assert.AreEqual(0, WeatherAnimRules.FrameAt(0.08f, 12f, 3));
        Assert.AreEqual(1, WeatherAnimRules.FrameAt(0.09f, 12f, 3));
        Assert.AreEqual(2, WeatherAnimRules.FrameAt(0.2f, 12f, 3));
    }

    [Test]
    public void Finished_animation_returns_minus_one()
    {
        Assert.AreEqual(-1, WeatherAnimRules.FrameAt(0.25f, 12f, 3)); // 3 quadros a 12 fps = 0.25 s
        Assert.AreEqual(-1, WeatherAnimRules.FrameAt(5f, 12f, 4));
    }

    [Test]
    public void Empty_or_invalid_never_plays()
    {
        Assert.AreEqual(-1, WeatherAnimRules.FrameAt(0f, 12f, 0));
        Assert.AreEqual(-1, WeatherAnimRules.FrameAt(0f, 0f, 3));
        Assert.AreEqual(-1, WeatherAnimRules.FrameAt(-0.1f, 12f, 3)); // ainda esperando o atraso inicial
    }

    [Test]
    public void Next_delay_stays_in_range()
    {
        Assert.AreEqual(12f, WeatherAnimRules.NextDelay(0f, 12f, 30f), 1e-4f);
        Assert.AreEqual(30f, WeatherAnimRules.NextDelay(1f, 12f, 30f), 1e-4f);
        Assert.AreEqual(21f, WeatherAnimRules.NextDelay(0.5f, 12f, 30f), 1e-4f);
        Assert.AreEqual(12f, WeatherAnimRules.NextDelay(0.7f, 12f, 5f), 1e-4f); // max < min: usa o min
    }
}
