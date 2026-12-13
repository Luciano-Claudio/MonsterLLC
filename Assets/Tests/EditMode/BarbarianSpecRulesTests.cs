using NUnit.Framework;

// Rework do Barbarian (2026-12-12): Terremoto tank (Rachadura que prende + couraça) × Lâminas Despertas (espadas).
public class BarbarianSpecRulesTests
{
    [Test] public void Crack_slow_half_capped_boss_half()
    {
        Assert.AreEqual(0.5f, BarbarianSpecRules.SlowFraction(0f, false), 1e-4f);
        Assert.AreEqual(0.8f, BarbarianSpecRules.SlowFraction(0.3f, false), 1e-4f);
        Assert.AreEqual(0.8f, BarbarianSpecRules.SlowFraction(0.6f, false), 1e-4f);
        Assert.AreEqual(0.25f, BarbarianSpecRules.SlowFraction(0f, true), 1e-4f);
        Assert.AreEqual(0.4f, BarbarianSpecRules.SlowFraction(0.3f, true), 1e-4f);
    }

    [Test] public void Stone_skin_percent() => Assert.AreEqual(20f, BarbarianSpecRules.StoneSkinPercent(0.2f), 1e-3f);

    [Test] public void Blade_count_starts_one_caps_five_tank_none()
    {
        Assert.AreEqual(1, BarbarianSpecRules.BladeCount(true, 0));
        Assert.AreEqual(5, BarbarianSpecRules.BladeCount(true, 4));
        Assert.AreEqual(5, BarbarianSpecRules.BladeCount(true, 9));
        Assert.AreEqual(0, BarbarianSpecRules.BladeCount(false, 4));
    }

    [Test] public void Blade_damage() => Assert.AreEqual(2f, BarbarianSpecRules.BladeDamage(1f), 1e-4f);
}
