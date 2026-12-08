using System.Linq;
using NUnit.Framework;

// The Void (entrega 3 dos mapas-desafio): evento aleatório a cada 60 s; contagem 5..1 antes.
public class VoidEventRulesTests
{
    private static VoidEvent[] All => (VoidEvent[])System.Enum.GetValues(typeof(VoidEvent));

    [Test]
    public void Kinds_follow_the_spec()
    {
        Assert.AreEqual(10, All.Count(e => VoidEventRules.KindOf(e) == VoidEventKind.Good));
        Assert.AreEqual(7, All.Count(e => VoidEventRules.KindOf(e) == VoidEventKind.Bad));
        Assert.AreEqual(2, All.Count(e => VoidEventRules.KindOf(e) == VoidEventKind.Wild));
        Assert.AreEqual(VoidEventKind.Bad, VoidEventRules.KindOf(VoidEvent.Meteors));
        Assert.AreEqual(VoidEventKind.Wild, VoidEventRules.KindOf(VoidEvent.Teleport));
    }

    [Test]
    public void Pick_never_repeats_and_respects_kind()
    {
        var cases = new[] { (0.1f, VoidEventKind.Good), (0.5f, VoidEventKind.Bad), (0.95f, VoidEventKind.Wild) };
        foreach (var (kind01, kind) in cases)
            foreach (var last in All)
                for (float p = 0f; p < 1f; p += 0.05f)
                {
                    var e = VoidEventRules.Pick(last, kind01, p);
                    Assert.AreEqual(kind, VoidEventRules.KindOf(e));
                    Assert.AreNotEqual(last, e);
                    Assert.IsTrue(VoidEventRules.Enabled(e));
                }
        Assert.AreEqual(VoidEventKind.Good, VoidEventRules.KindOf(VoidEventRules.Pick(null, 0.44f, 0.99f)));
    }

    [Test]
    public void Meteors_is_never_picked()
    {
        Assert.IsFalse(VoidEventRules.Enabled(VoidEvent.Meteors));
        for (float p = 0f; p < 1f; p += 0.01f) Assert.AreNotEqual(VoidEvent.Meteors, VoidEventRules.Pick(null, 0.5f, p));
    }

    [Test]
    public void Countdown_shows_5_to_1()
    {
        Assert.AreEqual(5, VoidEventRules.CountdownNumber(5f));
        Assert.AreEqual(5, VoidEventRules.CountdownNumber(4.2f));
        Assert.AreEqual(4, VoidEventRules.CountdownNumber(4f));
        Assert.AreEqual(1, VoidEventRules.CountdownNumber(0.1f));
        Assert.AreEqual(0, VoidEventRules.CountdownNumber(0f));
        Assert.AreEqual(0, VoidEventRules.CountdownNumber(6f));
    }

    [Test]
    public void Durations_follow_the_spec()
    {
        Assert.AreEqual(5f, VoidEventRules.DurationOf(VoidEvent.Freeze));
        Assert.AreEqual(15f, VoidEventRules.DurationOf(VoidEvent.Fury));
        Assert.AreEqual(10f, VoidEventRules.DurationOf(VoidEvent.FreeShift));
        Assert.AreEqual(30f, VoidEventRules.DurationOf(VoidEvent.DoubleGold));
        Assert.AreEqual(20f, VoidEventRules.DurationOf(VoidEvent.Shrink));
        Assert.AreEqual(20f, VoidEventRules.DurationOf(VoidEvent.Swift));
        Assert.AreEqual(20f, VoidEventRules.DurationOf(VoidEvent.Giants));
        Assert.AreEqual(15f, VoidEventRules.DurationOf(VoidEvent.NoHeal));
        Assert.AreEqual(20f, VoidEventRules.DurationOf(VoidEvent.Regen));
        Assert.AreEqual(10f, VoidEventRules.DurationOf(VoidEvent.Clear));
        Assert.AreEqual(10f, VoidEventRules.DurationOf(VoidEvent.DoubleBoss));
        Assert.AreEqual(0f, VoidEventRules.DurationOf(VoidEvent.Teleport));
    }

    [Test]
    public void Every_event_has_a_name()
    {
        foreach (var e in All) Assert.IsFalse(string.IsNullOrEmpty(VoidEventRules.NameOf(e).Key), e.ToString());
        Assert.AreEqual("ui.void.teleport", VoidEventRules.NameOf(VoidEvent.Teleport).Key);
    }
}
