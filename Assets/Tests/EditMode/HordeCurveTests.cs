using NUnit.Framework;
using UnityEngine;

// Curva da horda de 25 min. Histórico: 150 no min 4 ("muito bicho muito cedo") -> 150 só no min 16 ("MUITO
// pouco") -> meio-termo 50/80/120 nos min 3/5/8 -> amigos (2026-12-07): "ainda muito monstro nos min 3 a 7".
// Agora: 10 -> 20 (min 1) -> 30 (min 2) -> 40 (min 3) -> 55 (min 5) -> 75 (min 7) -> 100 (min 9) -> 130 (min 11)
// -> 150 (min 13) e fica em 150. Noites mais suaves no começo: 1ª igual ao dia, +5%, +10%, +15%, +25%, +50%,
// +75% e o dobro da 8ª em diante, sempre abaixo do limite (300).
public class HordeCurveTests
{
    private static int T(float t, int night = 0, float curse = 1f) => new HordeCurveSettings().TargetAlive(t, night, curse);

    [Test] public void Run_starts_with_10() => Assert.AreEqual(10, T(0f));
    [Test] public void Minute_one_is_20() => Assert.AreEqual(20, T(60f));
    [Test] public void Minute_two_is_30() => Assert.AreEqual(30, T(120f));
    [Test] public void Minute_three_is_40() => Assert.AreEqual(40, T(180f));
    [Test] public void Minute_five_is_55() => Assert.AreEqual(55, T(300f));
    [Test] public void Minute_seven_is_75() => Assert.AreEqual(75, T(420f));
    [Test] public void Minute_nine_is_100() => Assert.AreEqual(100, T(540f));
    [Test] public void Minute_eleven_is_130() => Assert.AreEqual(130, T(660f));
    [Test] public void Minute_thirteen_is_150() => Assert.AreEqual(150, T(780f));
    [Test] public void Day_stays_150_later() => Assert.AreEqual(150, T(1200f));
    [Test] public void Grows_gradually_between_keys() => Assert.AreEqual(65, T(360f)); // 55 -> 75: metade

    [Test] public void First_night_adds_nothing() => Assert.AreEqual(20, T(60f, 1));
    [Test] public void Second_night_is_plus_5_percent() => Assert.AreEqual(105, T(540f, 2));
    [Test] public void Third_night_is_plus_10_percent() => Assert.AreEqual(110, T(540f, 3));
    [Test] public void Fourth_night_is_plus_15_percent() => Assert.AreEqual(115, T(540f, 4));
    [Test] public void Fifth_night_is_plus_25_percent() => Assert.AreEqual(125, T(540f, 5));
    [Test] public void Sixth_night_is_plus_50_percent() => Assert.AreEqual(150, T(540f, 6));
    [Test] public void Seventh_night_is_plus_75_percent() => Assert.AreEqual(175, T(540f, 7));
    [Test] public void Eighth_night_doubles() => Assert.AreEqual(200, T(540f, 8));
    [Test] public void Later_nights_keep_doubling_under_the_cap() => Assert.AreEqual(300, T(1200f, 10));

    // Amanhecer (2026-12-07): o excesso da noite some fora da tela até voltar à meta do dia, aos poucos.
    [Test] public void No_excess_removes_nobody() => Assert.AreEqual(0, HordeCull.ToRemove(150, 150, 20));
    [Test] public void Excess_is_removed_up_to_the_frame_budget() => Assert.AreEqual(20, HordeCull.ToRemove(300, 150, 20));
    [Test] public void Small_excess_is_removed_whole() => Assert.AreEqual(7, HordeCull.ToRemove(157, 150, 20));

    [Test]
    public void Only_monsters_outside_the_view_are_removed()
    {
        var center = Vector2.zero;
        Assert.IsFalse(HordeCull.IsOffScreen(new Vector2(5f, 3f), center, 10f, 6f, 1f));  // dentro
        Assert.IsFalse(HordeCull.IsOffScreen(new Vector2(10.5f, 0f), center, 10f, 6f, 1f)); // na borda (margem)
        Assert.IsTrue(HordeCull.IsOffScreen(new Vector2(12f, 0f), center, 10f, 6f, 1f));
        Assert.IsTrue(HordeCull.IsOffScreen(new Vector2(0f, -7.5f), center, 10f, 6f, 1f));
    }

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
