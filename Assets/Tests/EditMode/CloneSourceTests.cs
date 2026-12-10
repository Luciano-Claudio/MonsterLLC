using NUnit.Framework;

public class CloneSourceTests
{
    [TearDown] public void Clean() => CloneSource.ResetCurrent();

    private static CloneSource Alive(float max) => new CloneSource { EnergyMax = max, IsAlive = () => true };

    [Test]
    public void Scope_restores_previous_source()
    {
        var a = Alive(100f); var b = Alive(100f);
        using (CloneSource.Enter(a))
        {
            using (CloneSource.Enter(b)) Assert.AreSame(b, CloneSource.Current);
            Assert.AreSame(a, CloneSource.Current);
        }
        Assert.IsNull(CloneSource.Current);
    }

    [Test]
    public void Hero_hit_affects_hero_self()
    {
        Assert.IsTrue(CloneSource.HitAffectsHeroSelf(null));
        Assert.IsFalse(CloneSource.HitAffectsHeroSelf(Alive(100f)));
    }

    [Test]
    public void Dead_clone_gets_no_energy()
    {
        var s = new CloneSource { EnergyMax = 100f };
        s.AddKillEnergy(10, 1f);
        Assert.AreEqual(0f, s.Energy);
    }

    [Test]
    public void Kill_energy_uses_hero_gain_factor()
    {
        var s = Alive(100f);
        s.AddKillEnergy(10, 2f);
        Assert.AreEqual(20f, s.Energy);
    }

    [Test]
    public void Energy_percent_caps_at_max()
    {
        var s = Alive(100f);
        s.AddEnergyPercent(60f);
        s.AddEnergyPercent(60f);
        Assert.AreEqual(100f, s.Energy);
    }

    [Test]
    public void No_kill_energy_during_lockout()
    {
        var s = Alive(100f);
        s.LockoutRemaining = 2f;
        s.AddKillEnergy(10, 1f);
        Assert.AreEqual(0f, s.Energy);
    }
}
