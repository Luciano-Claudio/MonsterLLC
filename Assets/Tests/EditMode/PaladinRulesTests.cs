using NUnit.Framework;

// Ativação do Paladin (2026-12-11): especializações, bolha da Divine Aegis, martelos, espadas e Stun do Judgment.
public class PaladinRulesTests
{
    [Test] public void Spec_ids() { Assert.AreEqual(true, PaladinRules.AegisFor("paladin_divine_aegis")); Assert.AreEqual(false, PaladinRules.AegisFor("paladin_judgment")); Assert.IsNull(PaladinRules.AegisFor("x")); }
    [Test] public void Bubble_is_quarter_of_current() { Assert.AreEqual(100f, PaladinRules.BubbleHealth(400f, 500f, 0), 1e-4f); Assert.AreEqual(150f, PaladinRules.BubbleHealth(400f, 500f, 2), 1e-4f); }
    [Test] public void Bubble_never_empty() { Assert.AreEqual(25f, PaladinRules.BubbleHealth(1f, 500f, 0), 1e-4f); }
    [Test] public void Hammers() { Assert.AreEqual(1, PaladinRules.HammerCount(0f, 0)); Assert.AreEqual(16, PaladinRules.HammerCount(10f, 5)); }
    [Test] public void Blades() { Assert.AreEqual(2, PaladinRules.BladeCount(0)); Assert.AreEqual(4, PaladinRules.BladeCount(1)); Assert.AreEqual(8, PaladinRules.BladeCount(2)); Assert.AreEqual(8, PaladinRules.BladeCount(5)); }
    [Test] public void Stun() { Assert.AreEqual(1f, PaladinRules.JudgmentStun(0f)); Assert.AreEqual(3f, PaladinRules.JudgmentStun(2f)); }
}
