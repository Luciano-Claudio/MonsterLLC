using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class DivineGodRulesTests
{
    private const float RayRadius = 3f; // hitbox do DivineRayStrike.prefab

    [TestCase(1f, 1)] [TestCase(0.7f, 1)] [TestCase(0.69f, 2)] [TestCase(0.25f, 2)] [TestCase(0.24f, 3)]
    public void Phase_follows_health(float health, int phase) => Assert.AreEqual(phase, DivineGodRules.Phase(health));

    [Test]
    public void Never_repeats_and_reaches_every_attack_of_the_phase()
    {
        for (int phase = 1; phase <= 3; phase++)
        {
            int count = phase == 1 ? 2 : 4;
            for (int last = 0; last <= 4; last++)
            {
                var seen = new HashSet<DivineAttack>();
                for (int i = 0; i <= 100; i++) seen.Add(DivineGodRules.Next((DivineAttack)last, phase, i / 100f));
                Assert.IsFalse(seen.Contains((DivineAttack)last));
                foreach (var a in seen) Assert.IsTrue((int)a >= 1 && (int)a <= count);
                Assert.AreEqual(last >= 1 && last <= count ? count - 1 : count, seen.Count);
            }
        }
    }

    [Test]
    public void No_hit_skips_the_guard()
    {
        Assert.AreEqual(100f, DivineGodRules.CapBeforeGuard(1e9f, 600f, 1000f));
        Assert.AreEqual(30f, DivineGodRules.CapBeforeGuard(30f, 600f, 1000f));
        Assert.AreEqual(0f, DivineGodRules.CapBeforeGuard(30f, 500f, 1000f));
    }

    [Test]
    public void Cross_has_no_hole_in_the_line_and_a_safe_spot_between_lines()
    {
        var points = new List<Vector2>();
        DivineGodRules.CrossOffsets(false, points);
        Assert.AreEqual(16, points.Count);
        Assert.Less(DivineGodRules.RaySpacing, RayRadius * 2f);
        Assert.Greater(Nearest(points, new Vector2(7f, 7f)), RayRadius + 0.5f);
        DivineGodRules.CrossOffsets(true, points);
        Assert.Greater(Nearest(points, new Vector2(10f, 0f)), RayRadius + 0.5f);
    }

    [Test]
    public void Ring_leaves_one_opening()
    {
        var points = new List<Vector2>();
        DivineGodRules.RingOffsets(0, points);
        Assert.AreEqual(DivineGodRules.RingSlots - 1, points.Count);
        Assert.Greater(Nearest(points, new Vector2(DivineGodRules.RingRadius, 0f)), RayRadius + 0.5f);
        Assert.Less(Nearest(points, new Vector2(-DivineGodRules.RingRadius, 0f)), 0.1f);
    }

    private static float Nearest(List<Vector2> points, Vector2 p)
    {
        float best = float.MaxValue;
        foreach (var q in points) best = Mathf.Min(best, Vector2.Distance(p, q));
        return best;
    }
}
