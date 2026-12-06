using NUnit.Framework;
using UnityEngine;

// Volta de pausa forçada (alpha, 2026-12-06): ao fechar tela de cartas/especialização/câmera do chefe,
// o herói fica 2 s sem tomar dano e os monstros ficam parados mais 1 s. O menu do Esc não conta
// (pausa voluntária = exploit de invulnerabilidade).
public class ResumeGraceTests
{
    private GameObject go;
    private TimeManager tm;

    [SetUp]
    public void SetUp()
    {
        ResumeGrace.Reset();
        go = new GameObject("TimeManagerTest");
        tm = go.AddComponent<TimeManager>();
    }

    [TearDown]
    public void TearDown()
    {
        ResumeGrace.Reset();
        Object.DestroyImmediate(go);
    }

    [Test]
    public void Forced_pause_ending_starts_grace()
    {
        var cards = new object();
        tm.PauseBy(cards, forced: true);
        Assert.IsFalse(ResumeGrace.HeroImmune);
        tm.ResumeBy(cards);
        Assert.IsTrue(ResumeGrace.HeroImmune);
        Assert.IsTrue(ResumeGrace.MonstersFrozen);
    }

    [Test]
    public void Esc_menu_gives_no_grace()
    {
        var menu = new object();
        tm.PauseBy(menu);
        tm.ResumeBy(menu);
        Assert.IsFalse(ResumeGrace.HeroImmune);
        Assert.IsFalse(ResumeGrace.MonstersFrozen);
    }

    [Test]
    public void Grace_waits_until_every_pause_is_gone()
    {
        var cards = new object();
        var menu = new object();
        tm.PauseBy(cards, forced: true);
        tm.PauseBy(menu);
        tm.ResumeBy(cards);
        Assert.IsFalse(ResumeGrace.HeroImmune); // menu ainda aberto
        tm.ResumeBy(menu);
        Assert.IsTrue(ResumeGrace.HeroImmune);
    }

    [Test]
    public void Monsters_wake_after_1s_hero_after_2s()
    {
        ResumeGrace.Begin();
        ResumeGrace.Tick(1f);
        Assert.IsFalse(ResumeGrace.MonstersFrozen);
        Assert.IsTrue(ResumeGrace.HeroImmune);
        ResumeGrace.Tick(1f);
        Assert.IsFalse(ResumeGrace.HeroImmune);
    }

    [Test]
    public void Leaving_the_run_clears_grace()
    {
        var cards = new object();
        tm.PauseBy(cards, forced: true);
        tm.ResumeAll();
        Assert.IsFalse(ResumeGrace.HeroImmune);
    }
}
