using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Rework do Mage (2026-12-14): Immolation (queima forte + Combustão + Brasas) × Phoenix Pact (Fênix = dano, Renascer, Revoada).
public class MageSpecRulesTests
{
    [Test] public void Hit_share_per_spec()
    {
        Assert.AreEqual(0.4f, MageSpecRules.HitShare(true, false), 1e-5f);
        Assert.AreEqual(0.5f, MageSpecRules.HitShare(false, true), 1e-5f);
        Assert.AreEqual(1f, MageSpecRules.HitShare(false, false), 1e-5f);
    }

    [Test] public void Combustion_multiplier_one_and_half_plus_card()
    {
        Assert.AreEqual(1.5f, MageSpecRules.CombustionMultiplier(0f), 1e-5f);
        Assert.AreEqual(3f, MageSpecRules.CombustionMultiplier(1.5f), 1e-5f);
    }

    [Test] public void Combustion_damage_is_remaining_times_multiplier()
    {
        Assert.AreEqual(30f, MageSpecRules.CombustionDamage(20f, 1.5f), 1e-4f);
        Assert.AreEqual(0f, MageSpecRules.CombustionDamage(-1f, 1.5f), 1e-5f);
    }

    [Test] public void Ember_cap_eight_plus_card()
    {
        Assert.AreEqual(8, MageSpecRules.EmberCap(0f));
        Assert.AreEqual(20, MageSpecRules.EmberCap(12f));
    }

    [Test] public void Phoenixes_and_flock_plus_card()
    {
        Assert.AreEqual(1, MageSpecRules.Phoenixes(0f));
        Assert.AreEqual(3, MageSpecRules.Phoenixes(2f));
        Assert.AreEqual(2, MageSpecRules.Flock(0f));
        Assert.AreEqual(5, MageSpecRules.Flock(3f));
    }

    [Test] public void Ring_point_starts_up_and_goes_counterclockwise()
    {
        var a = MageSpecRules.RingPoint(Vector2.zero, 0, 4, 1f);
        var b = MageSpecRules.RingPoint(Vector2.zero, 1, 4, 1f);
        Assert.AreEqual(0f, a.x, 1e-4f); Assert.AreEqual(1f, a.y, 1e-4f);
        Assert.AreEqual(-1f, b.x, 1e-4f); Assert.AreEqual(0f, b.y, 1e-4f);
    }

    [Test] public void Ember_over_cap_renews_the_oldest()
    {
        var e = new List<float>();
        MageSpecRules.AddEmber(e, 0f, 2);
        MageSpecRules.AddEmber(e, 1f, 2);
        MageSpecRules.AddEmber(e, 2f, 2);
        Assert.AreEqual(2, e.Count);
        Assert.AreEqual(7f, e[0], 1e-5f);
        Assert.AreEqual(6f, e[1], 1e-5f);
    }
}
