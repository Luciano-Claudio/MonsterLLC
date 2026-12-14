using UnityEngine;
using NUnit.Framework;

// Ativação do Paladin (2026-12-11): especializações, bolha da Divine Aegis, martelos, espadas e Stun do Judgment.
public class PaladinRulesTests
{
    [Test] public void Spec_ids() { Assert.AreEqual(true, PaladinRules.AegisFor("paladin_divine_aegis")); Assert.AreEqual(false, PaladinRules.AegisFor("paladin_judgment")); Assert.IsNull(PaladinRules.AegisFor("x")); }
    [Test] public void Bubble_is_quarter_of_current() { Assert.AreEqual(100f, PaladinRules.BubbleHealth(400f, 500f, 0), 1e-4f); Assert.AreEqual(150f, PaladinRules.BubbleHealth(400f, 500f, 2), 1e-4f); }
    [Test] public void Charges_add_quarter_each() { Assert.AreEqual(100f, PaladinRules.AddCharges(0f, 1, 400f, 500f, 0), 1e-4f); Assert.AreEqual(300f, PaladinRules.AddCharges(100f, 2, 400f, 500f, 0), 1e-4f); }
    [Test] public void Charges_cap_at_max() { Assert.AreEqual(500f, PaladinRules.AddCharges(450f, 2, 400f, 500f, 0), 1e-4f); }
    [Test] public void Charges_use_greater_aegis() { Assert.AreEqual(150f, PaladinRules.AddCharges(0f, 1, 400f, 500f, 2), 1e-4f); }
    [Test] public void Charges_per_action() { Assert.AreEqual(1, PaladinRules.ShiftCharges); Assert.AreEqual(2, PaladinRules.UltimateCharges); }
    [Test] public void Boss_pick_nearest()
    {
        Assert.AreEqual(1, PaladinRules.PickBoss(new[] { new Vector2(10f, 0f), new Vector2(3f, 0f) }, Vector2.zero));
        Assert.AreEqual(-1, PaladinRules.PickBoss(new Vector2[0], Vector2.zero));
    }
    [Test] public void Bubble_never_empty() { Assert.AreEqual(25f, PaladinRules.BubbleHealth(1f, 500f, 0), 1e-4f); }
    [Test] public void Hammers() { Assert.AreEqual(1, PaladinRules.HammerCount(0f, 0)); Assert.AreEqual(16, PaladinRules.HammerCount(10f, 5)); }
    [Test] public void Blades() { Assert.AreEqual(2, PaladinRules.BladeCount(0)); Assert.AreEqual(4, PaladinRules.BladeCount(1)); Assert.AreEqual(8, PaladinRules.BladeCount(2)); Assert.AreEqual(8, PaladinRules.BladeCount(5)); }
    [Test] public void Stun() { Assert.AreEqual(1f, PaladinRules.JudgmentStun(0f)); Assert.AreEqual(3f, PaladinRules.JudgmentStun(2f)); }
}
