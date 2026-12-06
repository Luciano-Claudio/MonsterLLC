using NUnit.Framework;
using UnityEngine;

// Curva da horda de 25 min — feedback da alpha (2026-12-06, "muito bicho muito cedo"): de dia sobe devagar
// 5 -> 10 (min 1) -> 20 (min 3) -> 40 (min 5) -> 70 (min 8) -> 110 (min 12) -> 150 (min 16) e fica em 150;
// à noite +10% (1ª noite), +25% (2ª), +50% (3ª) e o dobro da 4ª em diante, sempre abaixo do limite (300).
public class HordeCurveTests
{
    private static int T(float t, int night = 0, float curse = 1f) => new HordeCurveSettings().TargetAlive(t, night, curse);

    [Test] public void Run_starts_low() => Assert.AreEqual(5, T(0f));
    [Test] public void Minute_one_is_10() => Assert.AreEqual(10, T(60f));
    [Test] public void Minute_three_is_20() => Assert.AreEqual(20, T(180f));
    [Test] public void Minute_five_is_40() => Assert.AreEqual(40, T(300f));
    [Test] public void Minute_eight_is_70() => Assert.AreEqual(70, T(480f));
    [Test] public void Minute_twelve_is_110() => Assert.AreEqual(110, T(720f));
    [Test] public void Minute_sixteen_is_150() => Assert.AreEqual(150, T(960f));
    [Test] public void Day_stays_150_later() => Assert.AreEqual(150, T(1200f));
    [Test] public void Grows_gradually_between_keys() => Assert.AreEqual(15, T(120f)); // 10 -> 20: metade

    [Test] public void First_night_is_plus_10_percent() => Assert.AreEqual(12, T(75f, 1));    // 11,25 × 1,1
    [Test] public void Second_night_is_plus_25_percent() => Assert.AreEqual(22, T(150f, 2)); // 17,5 × 1,25
    [Test] public void Third_night_is_plus_50_percent() => Assert.AreEqual(225, T(960f, 3)); // 150 × 1,5
    [Test] public void Fourth_night_doubles() => Assert.AreEqual(300, T(960f, 4));           // 150 × 2
    [Test] public void Later_nights_keep_doubling_under_the_cap() => Assert.AreEqual(300, T(1200f, 10));

    // Loja permanente — Maldição: +20% de horda por nível (×2 no 5), sempre abaixo do limite de 300.
    [Test] public void Curse_multiplies_the_target() => Assert.AreEqual(20, T(60f, 0, 2f));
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
