using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Magnetita (2026-12-10, usuário): flechas, facas e vinhas puxam os monstros perto como um ímã.
// Cada monstro só é puxado pelo ímã mais perto dele; encostou, aquele ímã solta ele.
public class LodestoneRulesTests
{
    [Test]
    public void Radius_grows_from_2_to_4()
    {
        Assert.AreEqual(0f, LodestoneRules.Radius(0));
        Assert.AreEqual(2f, LodestoneRules.Radius(1), 1e-4f);
        Assert.AreEqual(3f, LodestoneRules.Radius(3), 1e-4f);
        Assert.AreEqual(4f, LodestoneRules.Radius(5), 1e-4f);
    }

    [Test]
    public void Pull_speed_grows_20_percent_per_level()
    {
        Assert.AreEqual(0f, LodestoneRules.PullSpeed(0));
        Assert.AreEqual(1.5f, LodestoneRules.PullSpeed(1), 1e-4f);
        Assert.AreEqual(2.7f, LodestoneRules.PullSpeed(5), 1e-4f);
    }

    [Test]
    public void Each_enemy_follows_only_the_closest_magnet_in_range()
    {
        var magnets = new List<Vector2> { new(3f, 0f), new(1f, 0f), new(10f, 0f) };
        var released = new List<bool> { false, false, false };
        Assert.AreEqual(1, LodestoneRules.Nearest(Vector2.zero, magnets, released, 2f));
        Assert.AreEqual(-1, LodestoneRules.Nearest(new Vector2(0f, 20f), magnets, released, 2f));
    }

    [Test]
    public void A_magnet_that_already_released_the_enemy_is_skipped()
    {
        var magnets = new List<Vector2> { new(3f, 0f), new(1f, 0f) };
        var released = new List<bool> { false, true };
        Assert.AreEqual(0, LodestoneRules.Nearest(Vector2.zero, magnets, released, 4f));
    }

    [Test]
    public void Step_moves_toward_the_magnet_and_stops_at_contact()
    {
        Vector2 p = LodestoneRules.Step(Vector2.zero, new Vector2(5f, 0f), speed: 2f, dt: 0.5f);
        Assert.AreEqual(1f, p.x, 1e-4f);
        Vector2 near = LodestoneRules.Step(new Vector2(4f, 0f), new Vector2(5f, 0f), speed: 10f, dt: 1f);
        Assert.AreEqual(5f - LodestoneRules.ContactDistance, near.x, 1e-4f);
    }

    [Test]
    public void Touching_means_inside_contact_distance()
    {
        Assert.IsTrue(LodestoneRules.Touching(Vector2.zero, new Vector2(LodestoneRules.ContactDistance, 0f)));
        Assert.IsFalse(LodestoneRules.Touching(Vector2.zero, new Vector2(2f, 0f)));
    }
}
