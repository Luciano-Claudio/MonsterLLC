using NUnit.Framework;
using UnityEngine;

public class MeteorRulesTests
{
    [Test]
    public void Item_drops_2_to_6_meteors_by_level()
    {
        Assert.AreEqual(0, MeteorRules.ItemCount(0));
        Assert.AreEqual(2, MeteorRules.ItemCount(1));
        Assert.AreEqual(3, MeteorRules.ItemCount(2));
        Assert.AreEqual(4, MeteorRules.ItemCount(3));
        Assert.AreEqual(5, MeteorRules.ItemCount(4));
        Assert.AreEqual(6, MeteorRules.ItemCount(5));
        Assert.AreEqual(6, MeteorRules.ItemCount(9));
        Assert.AreEqual(0, MeteorRules.ItemCount(-1));
    }

    [Test]
    public void Shower_takes_25_percent_of_monsters_and_10_of_bosses()
    {
        Assert.AreEqual(250f, MeteorRules.ShowerDamage(1000f, bossOrMini: false), 0.001f);
        Assert.AreEqual(100f, MeteorRules.ShowerDamage(1000f, bossOrMini: true), 0.001f);
    }

    [Test]
    public void Shower_takes_20_percent_of_hero_max_health()
    {
        Assert.AreEqual(40f, MeteorRules.HeroDamage(200f), 0.001f);
    }

    [Test]
    public void Stun_is_1s_and_half_on_bosses()
    {
        Assert.AreEqual(1f, MeteorRules.StunFor(false), 0.001f);
        Assert.AreEqual(0.5f, MeteorRules.StunFor(true), 0.001f);
    }

    [Test]
    public void Meteor_falls_from_upper_right_and_lands_on_target()
    {
        Assert.IsFalse(MeteorRules.Visible(MeteorRules.FallSeconds + 0.01f));
        Assert.IsTrue(MeteorRules.Visible(MeteorRules.FallSeconds));
        var start = MeteorRules.FallOffset(MeteorRules.FallSeconds);
        Assert.Greater(start.x, 0f);
        Assert.Greater(start.y, 0f);
        Assert.AreEqual(Vector2.zero, MeteorRules.FallOffset(0f));
        Assert.AreEqual(Vector2.zero, MeteorRules.FallOffset(-1f));
    }

    [Test]
    public void Blast_reaches_1_5_units()
    {
        Assert.IsTrue(MeteorRules.InBlast(Vector2.zero, new Vector2(1.5f, 0f)));
        Assert.IsFalse(MeteorRules.InBlast(Vector2.zero, new Vector2(1.6f, 0f)));
    }

    [Test]
    public void Shower_points_land_1_to_6_units_from_center()
    {
        for (float a = 0f; a < 1f; a += 0.1f)
            for (float r = 0f; r <= 1f; r += 0.25f)
            {
                float d = MeteorRules.ShowerPoint(Vector2.zero, a, r).magnitude;
                Assert.GreaterOrEqual(d, 1f - 0.001f);
                Assert.LessOrEqual(d, 6f + 0.001f);
            }
        Assert.AreEqual(1f, MeteorRules.ShowerPoint(Vector2.zero, 0f, 0f).magnitude, 0.001f);
        Assert.AreEqual(6f, MeteorRules.ShowerPoint(Vector2.zero, 0f, 1f).magnitude, 0.001f);
    }
}
