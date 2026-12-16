using System.Collections.Generic;
using NUnit.Framework;

// Ativação do Rogue (2026-12-10): Bloodletter (o Rogue de hoje + Poison) e Bombardier (bomba no primário, pulso na Ultimate).
public class RogueRulesTests
{
    [Test]
    public void Spec_ids()
    {
        Assert.AreEqual(true, RogueRules.BombardierFor("rogue_bombardier"));
        Assert.AreEqual(false, RogueRules.BombardierFor("rogue_bloodletter"));
        Assert.IsNull(RogueRules.BombardierFor("x"));
    }

    [Test]
    public void Energy()
    {
        Assert.AreEqual(1f, RogueRules.EnergyMultiplier(true));
        Assert.AreEqual(4f, RogueRules.EnergyMultiplier(false));
    }

    [Test]
    public void Bomb_count()
    {
        Assert.AreEqual(1, RogueRules.BombCount(0f, 0));
        Assert.AreEqual(14, RogueRules.BombCount(10f, 3));
    }

    [Test]
    public void Fan_like_paladin_without_cap()
    {
        var r = new List<float>();
        RogueRules.FanAngles(1, 1f, r); CollectionAssert.AreEqual(new[] { 0f }, r);
        RogueRules.FanAngles(2, 1f, r); CollectionAssert.AreEqual(new[] { 0f, 15f }, r);
        RogueRules.FanAngles(2, -1f, r); CollectionAssert.AreEqual(new[] { 0f, -15f }, r);
        RogueRules.FanAngles(3, 1f, r); CollectionAssert.AreEqual(new[] { 0f, 15f, -15f }, r);
        RogueRules.FanAngles(11, 1f, r); Assert.AreEqual(11, r.Count); Assert.Contains(75f, r);
    }

    // Auto Play: a bomba detona no ponto previsto do alvo, nunca além do alcance máximo.
    [Test]
    public void Auto_bomb_detonates_at_the_target()
    {
        Assert.AreEqual(6f, RogueRules.AutoBombDistance(6f, 10f));
        Assert.AreEqual(10f, RogueRules.AutoBombDistance(14f, 10f));
        Assert.AreEqual(RogueRules.AutoBombMinDistance, RogueRules.AutoBombDistance(0.2f, 10f));
    }

    // 2026-12-11 (usuário): bomba e explosão maiores — Bombardier 2×, Bloodletter 4×.
    [Test]
    public void Bomb_size_by_spec()
    {
        Assert.AreEqual(2f, RogueRules.BombSizeFactor(true));
        Assert.AreEqual(4f, RogueRules.BombSizeFactor(false));
    }

    // Rework 2026-12-14: Dançarino de Lâminas (bumerangue + shurikens) e Bombardeiro 100% bombas.
    [Test]
    public void Boomerang_count_from_cards_and_shop()
    {
        Assert.AreEqual(1, RogueRules.BoomerangCount(0f, 0));
        Assert.AreEqual(3, RogueRules.BoomerangCount(2f, 0));
        Assert.AreEqual(16, RogueRules.BoomerangCount(10f, 5));
    }

    // Destino do Ricochete (2026-12-15): a bomba pula para fora da própria explosão; antes explodia no mesmo lugar.
    [Test]
    public void Bomb_ricochet_leaves_the_blast()
    {
        Assert.AreEqual(2, RogueRules.BombRicochetIndex(new[] { 1f, 6f, 4f, 2f }, 3f, 4f)); // o mais perto FORA
        Assert.AreEqual(1, RogueRules.BombRicochetIndex(new[] { 1f, 2.5f, 9f }, 3f, 4f));   // ninguém fora no alcance: o mais longe dentro
        Assert.AreEqual(-1, RogueRules.BombRicochetIndex(new[] { 9f }, 3f, 4f));
    }

    [Test]
    public void Blade_hits_once_per_leg()
    {
        Assert.IsTrue(RogueRules.BladeCanHit(RogueRules.BladeLeg.Out, false, false));
        Assert.IsFalse(RogueRules.BladeCanHit(RogueRules.BladeLeg.Out, true, false));
        Assert.IsTrue(RogueRules.BladeCanHit(RogueRules.BladeLeg.Back, true, false));
        Assert.IsFalse(RogueRules.BladeCanHit(RogueRules.BladeLeg.Back, true, true));
    }

    [Test]
    public void Shuriken_count_and_targets()
    {
        Assert.AreEqual(8, RogueRules.ShurikenCount(0f));
        Assert.AreEqual(12, RogueRules.ShurikenCount(4f));
        Assert.AreEqual(3, RogueRules.ShurikenTargets(0f));
        Assert.AreEqual(6, RogueRules.ShurikenTargets(3f));
    }

    [Test]
    public void Shuriken_target_spreads_and_prefers_boss()
    {
        bool F = false, T = true;
        Assert.AreEqual(2, RogueRules.PickShurikenTarget(new[] { 5f, 2f, 3f }, new[] { 0, 0, 2 }, new[] { F, F, F }, new[] { 0, 0, 0 }, 12f));
        Assert.AreEqual(1, RogueRules.PickShurikenTarget(new[] { 5f, 2f, 3f }, new[] { 0, 0, 2 }, new[] { F, F, F }, new[] { 0, 0, 1 }, 12f));
        Assert.AreEqual(0, RogueRules.PickShurikenTarget(new[] { 5f, 2f }, new[] { 0, 0 }, new[] { F, T }, new[] { 0, 0 }, 12f));
        Assert.AreEqual(-1, RogueRules.PickShurikenTarget(new[] { 20f }, new[] { 2 }, new[] { F }, new[] { 0 }, 12f));
        Assert.AreEqual(-1, RogueRules.PickShurikenTarget(new float[0], new int[0], new bool[0], new int[0], 12f));
    }

    [Test]
    public void Giant_bomb_shards_in_a_ring()
    {
        Assert.AreEqual(6, RogueRules.GiantBombShards(0f));
        Assert.AreEqual(8, RogueRules.GiantBombShards(2f));
        var r = new List<float>();
        RogueRules.RingAngles(6, r);
        CollectionAssert.AreEqual(new[] { 0f, 60f, 120f, 180f, 240f, 300f }, r);
    }

    [Test]
    public void Roll_bombs_spread_along_the_roll_and_push_sideways()
    {
        Assert.AreEqual(3, RogueRules.RollBombPairs(0f));
        Assert.IsFalse(RogueRules.RollBombDue(0.1f, 1f, 3, 0));
        Assert.IsTrue(RogueRules.RollBombDue(0.2f, 1f, 3, 0));
        Assert.IsFalse(RogueRules.RollBombDue(0.4f, 1f, 3, 1));
        Assert.IsTrue(RogueRules.RollBombDue(0.6f, 1f, 3, 1));
        Assert.AreEqual(new UnityEngine.Vector2(0f, 1f), RogueRules.RollSidePush(new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(0f, 1f)));
        Assert.AreEqual(new UnityEngine.Vector2(0f, -1f), RogueRules.RollSidePush(new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(0f, -1f)));
        Assert.AreEqual(new UnityEngine.Vector2(0f, 1f), RogueRules.RollSidePush(new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(1f, 0f)));
    }
}
