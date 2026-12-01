using NUnit.Framework;

// Imunidade a controle do boss (pedido do usuário, 2026-11-28): 3 controles (congelar, Stun...) em pouco
// tempo -> o boss fica imune a controle por alguns segundos.
public class CrowdControlRulesTests
{
    private const int Max = 3;
    private const float Window = 5f;
    private const float Immunity = 5f;

    private CrowdControlTracker tracker;

    [SetUp] public void Create() => tracker = new CrowdControlTracker();

    private bool Try(float now) => tracker.TryApply(now, Max, Window, Immunity);

    [Test]
    public void First_three_controls_apply_then_immune()
    {
        Assert.IsTrue(Try(0f));
        Assert.IsTrue(Try(1f));
        Assert.IsTrue(Try(2f));
        Assert.IsFalse(Try(2.5f));
        Assert.IsTrue(tracker.IsImmune(3f));
    }

    [Test]
    public void Immunity_ends_after_its_duration()
    {
        Try(0f); Try(1f); Try(2f);
        Assert.IsFalse(Try(6.9f));
        Assert.IsTrue(Try(7.1f));
        Assert.IsFalse(tracker.IsImmune(7.1f));
    }

    [Test]
    public void Controls_spread_out_never_trigger_immunity()
    {
        for (int i = 0; i < 20; i++) Assert.IsTrue(Try(i * 3f));
    }

    [Test]
    public void After_immunity_the_count_starts_over()
    {
        Try(0f); Try(1f); Try(2f);
        Assert.IsTrue(Try(7.5f));
        Assert.IsTrue(Try(8f));
        Assert.IsTrue(Try(8.5f));
        Assert.IsFalse(Try(9f));
    }
}
