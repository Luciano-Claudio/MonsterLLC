using NUnit.Framework;
using UnityEngine;

// Abismo (1ª leva de cartas impactantes) e o Rugido do Feral: puxar monstros para perto do herói.
public class AbyssRulesTests
{
    [Test]
    public void Radius_by_level()
    {
        Assert.AreEqual(0f, AbyssRules.Radius(0));
        Assert.AreEqual(4f, AbyssRules.Radius(1));
        Assert.AreEqual(8f, AbyssRules.Radius(5));
    }

    [Test]
    public void Bosses_are_never_pulled()
    {
        Assert.IsFalse(AbyssRules.ShouldPull(true, false));
        Assert.IsFalse(AbyssRules.ShouldPull(false, true));
        Assert.IsTrue(AbyssRules.ShouldPull(false, false));
    }

    [Test] public void Pulls_to_stop_distance() => Assert.AreEqual(new Vector2(1.5f, 0f), AbyssRules.Destination(new Vector2(6f, 0f), Vector2.zero));

    [Test] public void Already_close_stays() => Assert.AreEqual(new Vector2(1f, 0f), AbyssRules.Destination(new Vector2(1f, 0f), Vector2.zero));

    [Test] public void Boss_stun_is_half() => Assert.AreEqual(1f, AbyssRules.BossStun(2f));
}
