using NUnit.Framework;

// The Void: efeitos com duração (Fúria, Shift livre, Ouro em dobro, Sem cura, Velozes...).
public class VoidEventStateTests
{
    [SetUp] public void SetUp() => VoidEventState.Reset();
    [TearDown] public void TearDown() => VoidEventState.Reset();

    [Test]
    public void Effect_lasts_its_seconds_then_ends()
    {
        VoidEventState.Start(VoidEvent.Fury, 15f);
        VoidEventState.Tick(14.9f);
        Assert.IsTrue(VoidEventState.Active(VoidEvent.Fury));
        VoidEventState.Tick(0.2f);
        Assert.IsFalse(VoidEventState.Active(VoidEvent.Fury));
    }

    [Test]
    public void Swift_speeds_monsters_by_half()
    {
        Assert.AreEqual(1f, VoidEventState.MonsterSpeed);
        VoidEventState.Start(VoidEvent.Swift, 20f);
        Assert.AreEqual(1.5f, VoidEventState.MonsterSpeed);
    }

    [Test]
    public void Double_gold_doubles()
    {
        Assert.AreEqual(1, VoidEventState.GoldFactor);
        VoidEventState.Start(VoidEvent.DoubleGold, 30f);
        Assert.AreEqual(2, VoidEventState.GoldFactor);
    }

    [Test]
    public void Reset_clears_everything()
    {
        VoidEventState.Start(VoidEvent.NoHeal, 15f);
        VoidEventState.Start(VoidEvent.FreeShift, 10f);
        VoidEventState.Reset();
        Assert.IsFalse(VoidEventState.Active(VoidEvent.NoHeal));
        Assert.IsFalse(VoidEventState.Active(VoidEvent.FreeShift));
    }
}
