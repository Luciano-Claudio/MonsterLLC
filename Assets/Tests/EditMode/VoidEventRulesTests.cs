using System.Linq;
using NUnit.Framework;
using UnityEngine;

// The Void (entrega 3 dos mapas-desafio): evento aleatório entre os bosses; contagem 5..1 antes.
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
    public void Meteors_can_be_picked()
    {
        Assert.IsTrue(VoidEventRules.Enabled(VoidEvent.Meteors));
        bool seen = false;
        for (float p = 0f; p < 1f; p += 0.01f) seen |= VoidEventRules.Pick(null, 0.5f, p) == VoidEvent.Meteors;
        Assert.IsTrue(seen);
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

    // Boss duplo: 2 bosses do tier atual; se o tier só tiver 1, o 2º é do tier anterior.
    [Test]
    public void Double_boss_falls_back_to_previous_tier()
    {
        var tiers = new[] { 1, 2, 2, 3, 4, 4 };
        VoidEventRules.PickDoubleBoss(tiers, 2, 0f, 0.99f, out int a, out int b);
        Assert.AreEqual(2, tiers[a]); Assert.AreEqual(2, tiers[b]); Assert.AreNotEqual(a, b);
        VoidEventRules.PickDoubleBoss(tiers, 3, 0.5f, 0.5f, out a, out b);
        Assert.AreEqual(3, a); Assert.AreEqual(2, tiers[b]);
        VoidEventRules.PickDoubleBoss(tiers, 1, 0.5f, 0.5f, out a, out b);
        Assert.AreEqual(0, a); Assert.AreEqual(-1, b); // tier 1 sozinho e sem tier 0: um boss só
        VoidEventRules.PickDoubleBoss(tiers, 7, 0.5f, 0.5f, out a, out b);
        Assert.AreEqual(-1, a); Assert.AreEqual(-1, b);
    }

    // 2026-12-09 (pedido do usuário): eventos longe do relógio do boss — 50 s e 110 s depois de cada boss
    // (1º boss 60 s, um a cada 160 s), nada antes do 1º boss nem depois do boss final (25:00).
    private const float First = 60f, Every = 160f, Final = 1500f;

    [Test]
    public void Events_come_50_and_110_seconds_after_each_boss()
    {
        Assert.AreEqual(30f, VoidEventRules.NextEventSecond(0f, First, Every, Final), 0.001f, "1 antes do 1º boss");
        Assert.AreEqual(110f, VoidEventRules.NextEventSecond(30f, First, Every, Final), 0.001f);
        Assert.AreEqual(170f, VoidEventRules.NextEventSecond(110f, First, Every, Final), 0.001f);
        Assert.AreEqual(270f, VoidEventRules.NextEventSecond(170f, First, Every, Final), 0.001f);
        Assert.AreEqual(330f, VoidEventRules.NextEventSecond(300f, First, Every, Final), 0.001f);
    }

    [Test]
    public void No_event_after_the_final_boss()
    {
        Assert.AreEqual(1450f, VoidEventRules.NextEventSecond(1400f, First, Every, Final), 0.001f);
        Assert.IsTrue(float.IsPositiveInfinity(VoidEventRules.NextEventSecond(1450f, First, Every, Final)));
    }

    [Test]
    public void Event_countdown_never_overlaps_a_boss_countdown()
    {
        int count = 0;
        for (float t = VoidEventRules.NextEventSecond(0f, First, Every, Final); !float.IsPositiveInfinity(t); t = VoidEventRules.NextEventSecond(t, First, Every, Final))
        {
            count++;
            for (float boss = First; boss <= Final; boss += Every)
                Assert.GreaterOrEqual(Mathf.Abs(t - boss), t < First ? 25f : 50f, $"evento {t} perto do boss {boss}");
        }
        Assert.AreEqual(19, count);
    }

    [Test]
    public void No_events_without_a_boss_interval() =>
        Assert.IsTrue(float.IsPositiveInfinity(VoidEventRules.NextEventSecond(0f, First, 0f, Final)));

    [Test]
    public void Double_boss_is_never_picked_with_a_boss_alive()
    {
        bool seenWithoutBoss = false;
        for (float p = 0f; p < 1f; p += 0.01f)
        {
            Assert.AreNotEqual(VoidEvent.DoubleBoss, VoidEventRules.Pick(null, 0.5f, p, bossAlive: true));
            seenWithoutBoss |= VoidEventRules.Pick(null, 0.5f, p, bossAlive: false) == VoidEvent.DoubleBoss;
        }
        Assert.IsTrue(seenWithoutBoss);
    }

    // 2026-12-09: texto The_Void_Timer_Event_Duration — o que falta do evento com duração.
    [Test]
    public void Duration_label_counts_whole_seconds_and_hides_at_zero()
    {
        Assert.AreEqual("15s", VoidEventRules.DurationLabel(15f));
        Assert.AreEqual("15s", VoidEventRules.DurationLabel(14.2f));
        Assert.AreEqual("1s", VoidEventRules.DurationLabel(0.3f));
        Assert.IsNull(VoidEventRules.DurationLabel(0f));
        Assert.IsNull(VoidEventRules.DurationLabel(-1f));
    }
}
