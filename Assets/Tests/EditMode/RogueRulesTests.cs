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

    [Test]
    public void Pulse_area()
    {
        Assert.AreEqual(2f, RogueRules.PulseAreaFactor(true, 5));
        Assert.AreEqual(1.3f, RogueRules.PulseAreaFactor(false, 3), 1e-5f);
    }

    [Test]
    public void Poison()
    {
        Assert.AreEqual(5f, RogueRules.PoisonDps(10f));
        Assert.AreEqual(0f, RogueRules.PoisonDps(0f));
    }

    // Auto Play: a bomba detona no ponto previsto do alvo, nunca além do alcance máximo.
    [Test]
    public void Auto_bomb_detonates_at_the_target()
    {
        Assert.AreEqual(6f, RogueRules.AutoBombDistance(6f, 10f));
        Assert.AreEqual(10f, RogueRules.AutoBombDistance(14f, 10f));
        Assert.AreEqual(RogueRules.AutoBombMinDistance, RogueRules.AutoBombDistance(0.2f, 10f));
    }

    // 2026-12-11 (usuário): pulso com 10 ticks por segundo, cada um com metade do dano do tick antigo (1/s).
    [Test]
    public void Pulse_ticks_ten_times_a_second_with_half_damage()
    {
        Assert.AreEqual(0.1f, RogueRules.PulseTickInterval, 1e-6f);
        Assert.AreEqual(50f, RogueRules.PulseTickDamage(100f), 1e-4f);
        Assert.AreEqual(500f, RogueRules.PulseDps(100f), 1e-3f); // 10 ticks × 50
    }

    // 2026-12-11 (usuário): bomba e explosão maiores — Bombardier 2×, Bloodletter 4×.
    [Test]
    public void Bomb_size_by_spec()
    {
        Assert.AreEqual(2f, RogueRules.BombSizeFactor(true));
        Assert.AreEqual(4f, RogueRules.BombSizeFactor(false));
    }
}
