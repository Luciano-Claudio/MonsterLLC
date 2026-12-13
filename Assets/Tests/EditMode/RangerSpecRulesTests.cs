using NUnit.Framework;

// Rework do Ranger (2026-12-14): Crimson Arrow (pilhas de sangramento + Sangria) × Beastmaster (marca, Rugido, Matilha).
public class RangerSpecRulesTests
{
    [Test] public void Bleed_stacks_five_plus_card()
    {
        Assert.AreEqual(5, RangerSpecRules.BleedStacks(0f));
        Assert.AreEqual(10, RangerSpecRules.BleedStacks(5f));
    }

    [Test] public void Orb_heal_one_percent_plus_card()
    {
        Assert.AreEqual(0.01f, RangerSpecRules.OrbHeal(0f), 1e-5f);
        Assert.AreEqual(0.04f, RangerSpecRules.OrbHeal(0.03f), 1e-5f);
    }

    [Test] public void Orbs_capped_at_twenty()
    {
        Assert.AreEqual(7, RangerSpecRules.Orbs(7));
        Assert.AreEqual(20, RangerSpecRules.Orbs(35));
    }

    [Test] public void Wolves_three_plus_card()
    {
        Assert.AreEqual(3, RangerSpecRules.Wolves(0f));
        Assert.AreEqual(6, RangerSpecRules.Wolves(3f));
    }

    [Test] public void Mark_multiplier_half_plus_card()
    {
        Assert.AreEqual(1.5f, RangerSpecRules.MarkMultiplier(0f), 1e-4f);
        Assert.AreEqual(2.5f, RangerSpecRules.MarkMultiplier(1f), 1e-4f);
    }

    [Test] public void Detonate_damage_is_dps_times_remaining()
    {
        Assert.AreEqual(25f, RangerSpecRules.DetonateDamage(10f, 2.5f), 1e-4f);
        Assert.AreEqual(0f, RangerSpecRules.DetonateDamage(10f, -1f), 1e-4f);
    }
}
