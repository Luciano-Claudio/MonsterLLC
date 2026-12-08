using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Ashlands (entrega 2 dos mapas-desafio): carta cai do céu a cada 60 s; sombra 2 s; 15 s no chão.
public class SkyCardRulesTests
{
    [Test]
    public void Phase_falls_for_2s_stays_15s_then_gone()
    {
        Assert.AreEqual(SkyCardPhase.Falling, SkyCardRules.PhaseAt(1.9f));
        Assert.AreEqual(SkyCardPhase.Landed, SkyCardRules.PhaseAt(2f));
        Assert.AreEqual(SkyCardPhase.Landed, SkyCardRules.PhaseAt(16.9f));
        Assert.AreEqual(SkyCardPhase.Gone, SkyCardRules.PhaseAt(17f));
    }

    [Test]
    public void Shadow_grows_from_40_to_100_percent()
    {
        Assert.AreEqual(0.4f, SkyCardRules.ShadowScale(0f), 1e-4f);
        Assert.AreEqual(0.7f, SkyCardRules.ShadowScale(1f), 1e-4f);
        Assert.AreEqual(1f, SkyCardRules.ShadowScale(5f), 1e-4f);
    }

    [Test]
    public void Drops_every_60_seconds()
    {
        float t = 0f;
        Assert.IsFalse(SkyCardRules.DueToDrop(ref t, 59f));
        Assert.IsTrue(SkyCardRules.DueToDrop(ref t, 2f));
        Assert.AreEqual(1f, t, 1e-4f);
    }

    [Test]
    public void Only_landed_card_can_be_taken_and_hero_wins_ties()
    {
        Assert.AreEqual(SkyCardTaker.None, SkyCardRules.Taker(SkyCardPhase.Falling, 0f, 0f));
        Assert.AreEqual(SkyCardTaker.Hero, SkyCardRules.Taker(SkyCardPhase.Landed, 0.5f, 0.1f));
        Assert.AreEqual(SkyCardTaker.Monster, SkyCardRules.Taker(SkyCardPhase.Landed, 4f, 0.5f));
        Assert.AreEqual(SkyCardTaker.None, SkyCardRules.Taker(SkyCardPhase.Landed, 4f, 4f));
    }

    [Test]
    public void Lures_the_5_nearest_within_8_units()
    {
        var m = new List<Vector2> { new(1, 0), new(9, 0), new(2, 0), new(3, 0), new(4, 0), new(5, 0), new(6, 0) };
        var r = new List<int>();
        SkyCardRules.PickLured(m, Vector2.zero, r);
        CollectionAssert.AreEqual(new[] { 0, 2, 3, 4, 5 }, r);
    }

    // Ajuste do teste no Play (2026-12-08): com atração desde a sombra os monstros já esperavam em cima do ponto e o
    // herói nunca ganhava. A sombra é a vantagem do herói; os monstros só correm quando a carta toca o chão.
    [Test]
    public void Monsters_only_race_after_the_card_lands()
    {
        Assert.IsFalse(SkyCardRules.LuresAt(SkyCardPhase.Falling));
        Assert.IsTrue(SkyCardRules.LuresAt(SkyCardPhase.Landed));
        Assert.IsFalse(SkyCardRules.LuresAt(SkyCardPhase.Gone));
    }

    // Card_Ashlands (desenho do usuário): 12 quadros da carta girando, em loop.
    [Test]
    public void Card_frame_loops_at_10_fps()
    {
        Assert.AreEqual(0, SkyCardRules.FrameAt(0f, 12));
        Assert.AreEqual(5, SkyCardRules.FrameAt(0.55f, 12));
        Assert.AreEqual(0, SkyCardRules.FrameAt(1.2f, 12));
        Assert.AreEqual(0, SkyCardRules.FrameAt(3f, 0));
    }
}
