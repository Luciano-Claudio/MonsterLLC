using NUnit.Framework;

public class CloneCardTimersTests
{
    [Test]
    public void Thorns_fire_every_half_second()
    {
        float t = 0f;
        Assert.IsFalse(CloneCardTimers.Due(ref t, 0.3f, 0.5f));
        Assert.IsTrue(CloneCardTimers.Due(ref t, 0.3f, 0.5f));
        Assert.IsFalse(CloneCardTimers.Due(ref t, 0.3f, 0.5f));
        Assert.IsTrue(CloneCardTimers.Due(ref t, 0.2f, 0.5f));
    }

    [Test]
    public void Adrenaline_every_20s()
    {
        float t = 0f;
        Assert.IsFalse(CloneCardTimers.Due(ref t, 19.9f, 20f));
        Assert.IsTrue(CloneCardTimers.Due(ref t, 0.1f, 20f));
    }

    [Test]
    public void Paused_dt_zero_never_fires()
    {
        float t = 0f;
        for (int i = 0; i < 100; i++) Assert.IsFalse(CloneCardTimers.Due(ref t, 0f, 0.5f));
    }

    [Test]
    public void Zero_interval_never_fires()
    {
        float t = 0f;
        for (int i = 0; i < 10; i++) Assert.IsFalse(CloneCardTimers.Due(ref t, 1f, 0f));
    }
}
