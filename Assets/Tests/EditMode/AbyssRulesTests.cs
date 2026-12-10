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

    // Rugido do Feral (padrão desde 2026-12-10, decisão do usuário): atordoa 1 s; boss/mini boss 0,5 s.
    [Test]
    public void Feral_roar_stuns_one_second_half_on_bosses()
    {
        Assert.AreEqual(1f, AbyssRules.RoarStun);
        Assert.AreEqual(0.5f, AbyssRules.BossStun(AbyssRules.RoarStun));
    }

    [Test] public void Boss_stun_is_half() => Assert.AreEqual(1f, AbyssRules.BossStun(2f));

    // 2026-12-10 (usuário): o Abismo começa a cada 9 s e perde 1 s por nível (9, 8, 7, 6, 5).
    [Test]
    public void Interval_drops_one_second_per_level()
    {
        Assert.AreEqual(0f, AbyssRules.Interval(0));
        Assert.AreEqual(9f, AbyssRules.Interval(1));
        Assert.AreEqual(5f, AbyssRules.Interval(5));
    }

    // Endless Roar: o mesmo +10% por nível da duração aumenta o raio do puxão (6 → 12 no nível 10).
    [Test]
    public void Roar_radius_grows_with_endless_roar()
    {
        Assert.AreEqual(6f, AbyssRules.RoarRadiusFor(1f), 1e-4f);
        Assert.AreEqual(12f, AbyssRules.RoarRadiusFor(2f), 1e-4f);
    }
}
