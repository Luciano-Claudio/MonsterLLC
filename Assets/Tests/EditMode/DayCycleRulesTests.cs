using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual: o dia de 60 s vira amanhecer → dia → entardecer, e a noite de 30 s
// sai do entardecer e volta clareando pro amanhecer. Cores puras na paleta de teste pra ler fácil.
public class DayCycleRulesTests
{
    private static readonly DayPalette P = new DayPalette
    {
        dawn = new Color(1f, 0f, 0f), dawnIntensity = 0.75f,
        day = new Color(0f, 1f, 0f), dayIntensity = 0.85f,
        dusk = new Color(0f, 0f, 1f), duskIntensity = 0.75f,
        night = new Color(0.5f, 0.5f, 0.5f), nightIntensity = 0.45f,
    };

    private static void Near(Color expected, Color actual)
    {
        Assert.AreEqual(expected.r, actual.r, 0.02f, "r");
        Assert.AreEqual(expected.g, actual.g, 0.02f, "g");
        Assert.AreEqual(expected.b, actual.b, 0.02f, "b");
    }

    [Test]
    public void Run_starts_at_dawn()
    {
        var (c, i) = DayCycleRules.Evaluate(P, 0f, 60f, 30f, false);
        Near(P.dawn, c);
        Assert.AreEqual(0.75f, i, 0.01f);
    }

    [Test]
    public void Middle_of_the_day_is_neutral_day()
    {
        var (c, i) = DayCycleRules.Evaluate(P, 30f, 60f, 30f, false);
        Near(P.day, c);
        Assert.AreEqual(0.85f, i, 0.01f);
        Near(P.day, DayCycleRules.Evaluate(P, 12f, 60f, 30f, false).color); // f = 0,2: já é dia
    }

    [Test]
    public void Dawn_blends_into_day()
    {
        Near(new Color(0.5f, 0.5f, 0f), DayCycleRules.Evaluate(P, 6f, 60f, 30f, false).color); // f = 0,1
    }

    [Test]
    public void End_of_the_day_is_dusk()
    {
        Near(P.dusk, DayCycleRules.Evaluate(P, 59.99f, 60f, 30f, false).color);
    }

    [Test]
    public void Middle_of_the_night_is_night()
    {
        var (c, i) = DayCycleRules.Evaluate(P, 75f, 60f, 30f, false);
        Near(P.night, c);
        Assert.AreEqual(0.45f, i, 0.01f);
    }

    [Test]
    public void End_of_the_night_brightens_back_to_dawn()
    {
        Near(P.dawn, DayCycleRules.Evaluate(P, 89.99f, 60f, 30f, false).color);
    }

    [Test]
    public void Cycle_repeats()
    {
        Near(DayCycleRules.Evaluate(P, 30f, 60f, 30f, false).color, DayCycleRules.Evaluate(P, 120f, 60f, 30f, false).color);
    }

    [Test]
    public void Forced_night_wins_over_the_cycle()
    {
        var (c, i) = DayCycleRules.Evaluate(P, 30f, 60f, 30f, true);
        Near(P.night, c);
        Assert.AreEqual(0.45f, i, 0.01f);
    }

    [Test]
    public void Empty_cycle_is_plain_day()
    {
        Near(P.day, DayCycleRules.Evaluate(P, 30f, 0f, 0f, false).color);
    }
}
