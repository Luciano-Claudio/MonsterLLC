using System.Collections.Generic;
using NUnit.Framework;

// Tutorial novo (docs/superpowers/specs/2026-12-18-tutorial-design.md): avisos uma vez por run; boss explica
// antes da noite (o 1º boss casa com a 1ª noite) e a noite vira 2ª página; noite sem boss espera 3 s.
public class TutorialRunTests
{
    private static TutorialRun Run(bool enabled = true, bool endlessNight = false)
    {
        var r = new TutorialRun();
        r.Reset(enabled, endlessNight);
        return r;
    }

    [Test]
    public void Toast_shows_once_per_run()
    {
        var r = Run();
        Assert.IsTrue(r.RequestToast(TutorialTip.Chest));
        Assert.IsFalse(r.RequestToast(TutorialTip.Chest));
        Assert.AreEqual(TutorialTip.Chest, r.NextToast());
        Assert.IsNull(r.NextToast());
        Assert.IsFalse(r.RequestToast(TutorialTip.Chest));
    }

    // Bug do usuário (2026-12-22): "Skip tutorial" só fechava o cartão; noite, mercador e baú continuavam aparecendo.
    [Test]
    public void Skip_stops_every_tip_for_the_rest_of_the_run()
    {
        var r = Run();
        r.RequestToast(TutorialTip.Chest); // já na fila
        r.NightStarted();                  // noite esperando boss
        r.Skip();
        Assert.IsNull(r.NextToast());
        Assert.IsFalse(r.RequestToast(TutorialTip.Merchant));
        Assert.AreEqual(0, r.BossAppeared(false, true).Count);
        r.Tick(TutorialRun.NightWaitSeconds + 1f);
        Assert.IsNull(r.NextToast());
        Assert.IsFalse(r.Enabled);
    }

    [Test]
    public void Disabled_run_shows_nothing()
    {
        var r = Run(enabled: false);
        Assert.IsFalse(r.RequestToast(TutorialTip.Merchant));
        r.NightStarted(); r.Tick(10f);
        Assert.IsNull(r.NextToast());
        Assert.AreEqual(0, r.BossAppeared(false, true).Count);
    }

    [Test]
    public void Night_without_boss_becomes_toast_after_wait()
    {
        var r = Run();
        r.NightStarted();
        r.Tick(TutorialRun.NightWaitSeconds - 0.1f);
        Assert.IsNull(r.NextToast());
        r.Tick(0.2f);
        Assert.AreEqual(TutorialTip.Night, r.NextToast());
    }

    [Test]
    public void Boss_at_night_explains_boss_then_night_once()
    {
        var r = Run();
        r.NightStarted();
        r.Tick(1f);
        CollectionAssert.AreEqual(new[] { TutorialTip.Boss, TutorialTip.Night }, r.BossAppeared(false, true));
        r.Tick(10f);
        Assert.IsNull(r.NextToast(), "a noite já foi explicada junto com o boss");
        r.NightStarted(); r.Tick(10f);
        Assert.IsNull(r.NextToast());
    }

    [Test]
    public void Boss_by_day_then_night_toast_right_away()
    {
        var r = Run();
        CollectionAssert.AreEqual(new[] { TutorialTip.Boss }, r.BossAppeared(false, false));
        r.NightStarted();
        Assert.AreEqual(TutorialTip.Night, r.NextToast());
    }

    [Test]
    public void Endless_night_never_talks_about_night()
    {
        var r = Run(endlessNight: true);
        r.NightStarted(); r.Tick(10f);
        Assert.IsNull(r.NextToast());
        CollectionAssert.AreEqual(new[] { TutorialTip.Boss }, r.BossAppeared(false, true));
    }

    [Test]
    public void Second_boss_is_silent_but_divine_god_has_its_own()
    {
        var r = Run();
        Assert.AreEqual(1, r.BossAppeared(false, false).Count);
        Assert.AreEqual(0, r.BossAppeared(false, false).Count);
        CollectionAssert.AreEqual(new[] { TutorialTip.DivineGod }, r.BossAppeared(true, false));
        Assert.AreEqual(0, r.BossAppeared(true, false).Count);
    }

    [Test]
    public void Reset_clears_the_run()
    {
        var r = Run();
        r.RequestToast(TutorialTip.Cards); r.BossAppeared(false, false);
        r.Reset(true, false);
        Assert.IsNull(r.NextToast());
        Assert.IsTrue(r.RequestToast(TutorialTip.Cards));
        Assert.AreEqual(1, r.BossAppeared(false, false).Count);
    }
}
