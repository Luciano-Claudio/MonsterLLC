using NUnit.Framework;

// Feedback alpha 0.3 (2026-12-10): "tem duas setas e não sei qual é a mais perto" — a seta cresce com a proximidade.
public class WorldPointerRulesTests
{
    [Test] public void Close_target_gets_the_biggest_arrow() => Assert.AreEqual(1.3f, WorldPointerRules.Scale(10f), 1e-4f);
    [Test] public void Far_target_gets_the_smallest_arrow() => Assert.AreEqual(0.7f, WorldPointerRules.Scale(150f), 1e-4f);
    [Test] public void Midway_is_in_between() => Assert.AreEqual(1f, WorldPointerRules.Scale(67.5f), 1e-4f);
    [Test] public void Nearer_is_always_bigger() => Assert.Greater(WorldPointerRules.Scale(66f), WorldPointerRules.Scale(119f));
}
