using NUnit.Framework;
using UnityEngine;

// Curva da horda de 25 min — meio-termo (2026-12-06): a curva antiga (150 no min 4) foi criticada na alpha
// ("muito bicho muito cedo") e a primeira correção (150 só no min 16) ficou parada demais. Agora:
// 10 -> 20 (min 1) -> 35 (min 2) -> 50 (min 3) -> 80 (min 5) -> 120 (min 8) -> 150 (min 10) e fica em 150;
// à noite +10% (1ª noite), +25% (2ª), +50% (3ª) e o dobro da 4ª em diante, sempre abaixo do limite (300).
public class HordeCurveTests
{
    private static int T(float t, int night = 0, float curse = 1f) => new HordeCurveSettings().TargetAlive(t, night, curse);

    [Test] public void Run_starts_with_10() => Assert.AreEqual(10, T(0f));
    [Test] public void Minute_one_is_20() => Assert.AreEqual(20, T(60f));
    [Test] public void Minute_two_is_35() => Assert.AreEqual(35, T(120f));
    [Test] public void Minute_three_is_50() => Assert.AreEqual(50, T(180f));
    [Test] public void Minute_five_is_80() => Assert.AreEqual(80, T(300f));
    [Test] public void Minute_eight_is_120() => Assert.AreEqual(120, T(480f));
    [Test] public void Minute_ten_is_150() => Assert.AreEqual(150, T(600f));
    [Test] public void Day_stays_150_later() => Assert.AreEqual(150, T(1200f));
    [Test] public void Grows_gradually_between_keys() => Assert.AreEqual(65, T(240f)); // 50 -> 80: metade

    // Alpha (2026-12-06): o amigo morria na 1ª/2ª noite — escada mais longa, o dobro só na 7ª (min 10).
    [Test] public void First_night_adds_nothing() => Assert.AreEqual(24, T(75f, 1));          // 23,75 × 1
    [Test] public void Second_night_is_plus_10_percent() => Assert.AreEqual(47, T(150f, 2)); // 42,5 × 1,1
    [Test] public void Third_night_is_plus_20_percent() => Assert.AreEqual(180, T(960f, 3)); // 150 × 1,2
    [Test] public void Fourth_night_is_plus_35_percent() => Assert.AreEqual(162, T(480f, 4)); // 120 × 1,35
    [Test] public void Fifth_night_is_plus_50_percent() => Assert.AreEqual(180, T(480f, 5));  // 120 × 1,5
    [Test] public void Sixth_night_is_plus_75_percent() => Assert.AreEqual(210, T(480f, 6));  // 120 × 1,75
    [Test] public void Seventh_night_doubles() => Assert.AreEqual(240, T(480f, 7));           // 120 × 2
    [Test] public void Later_nights_keep_doubling_under_the_cap() => Assert.AreEqual(300, T(1200f, 10));

    // Loja permanente — Maldição: +20% de horda por nível (×2 no 5), sempre abaixo do limite de 300.
    [Test] public void Curse_multiplies_the_target() => Assert.AreEqual(40, T(60f, 0, 2f));
    [Test] public void Curse_respects_the_cap() => Assert.AreEqual(300, T(960f, 0, 3f));

    [Test]
    public void Night_never_exceeds_cap()
    {
        var s = new HordeCurveSettings { dayTargetBySecond = HordeCurveSettings.LinearCurve(new Vector2(0f, 400f), new Vector2(1500f, 400f)) };
        Assert.AreEqual(300, s.TargetAlive(900f, 5));
        Assert.AreEqual(300, s.TargetAlive(900f, 0));
    }

    // Qual noite é, pelo segundo da run (60 s de dia + 30 s de noite): 0 = dia.
    [Test]
    public void Night_number_from_run_second()
    {
        Assert.AreEqual(0, RunSchedule.NightNumber(30f, 60f, 30f));
        Assert.AreEqual(1, RunSchedule.NightNumber(60f, 60f, 30f));
        Assert.AreEqual(1, RunSchedule.NightNumber(89f, 60f, 30f));
        Assert.AreEqual(0, RunSchedule.NightNumber(90f, 60f, 30f));
        Assert.AreEqual(2, RunSchedule.NightNumber(150f, 60f, 30f));
        Assert.AreEqual(4, RunSchedule.NightNumber(330f, 60f, 30f));
    }

    [Test]
    public void RangedGate_Day1_BlocksBefore30()
    {
        Assert.IsTrue(RangedGate.Blocks(1, 29.9f, 30f));
        Assert.IsFalse(RangedGate.Blocks(1, 30f, 30f));
    }

    [Test] public void RangedGate_Day2_NeverBlocks() => Assert.IsFalse(RangedGate.Blocks(2, 0f, 30f));

    [Test]
    public void HordeClock_AdvancesWhenActive()
    {
        var c = new HordeClock();
        c.Reset(0f);
        c.Tick(1f, true);
        Assert.AreEqual(1f, c.Elapsed, 1e-5f);
    }

    [Test]
    public void HordeClock_DoesNotAdvanceWhenInactive()
    {
        var c = new HordeClock();
        c.Reset(0f);
        c.Tick(1f, false);
        Assert.AreEqual(0f, c.Elapsed, 1e-5f);
    }

    [Test]
    public void HordeClock_ResetUsesOffset()
    {
        var c = new HordeClock();
        c.Reset(180f);
        Assert.AreEqual(180f, c.Elapsed, 1e-5f);
    }
}
