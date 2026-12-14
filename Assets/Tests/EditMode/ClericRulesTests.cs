using UnityEngine;
using NUnit.Framework;

// Ativação do Cleric (2026-12-11): Penance (magias põem Fogo) e Benediction (regeneração passiva).
public class ClericRulesTests
{
    [Test]
    public void Spec_ids()
    {
        Assert.AreEqual(true, ClericRules.PenanceFor("cleric_penance"));
        Assert.AreEqual(false, ClericRules.PenanceFor("cleric_benediction"));
        Assert.IsNull(ClericRules.PenanceFor("x"));
    }

    [Test]
    public void Heal_wave_is_2_5_percent() => Assert.AreEqual(8f, ClericRules.HealWave(320f), 1e-4f);

    [Test]
    public void Fire()
    {
        Assert.AreEqual(20f, ClericRules.FireDps(40f));
        Assert.AreEqual(0f, ClericRules.FireDps(0f));
    }

    [Test]
    public void Regen()
    {
        Assert.AreEqual(0.01f, ClericRules.RegenPercent(true, 0), 1e-6f);
        Assert.AreEqual(0.022f, ClericRules.RegenPercent(true, 3), 1e-6f); // 1% + tabela de regeneração (1,2% no nível 3)
        Assert.AreEqual(0f, ClericRules.RegenPercent(false, 3));
    }

    [Test]
    public void Projectiles()
    {
        Assert.AreEqual(1, ClericRules.ProjectileCount(0f, 0));
        Assert.AreEqual(16, ClericRules.ProjectileCount(10f, 5));
    }

    // Rework do Cleric (2026-12-14): fogo que pula, marcas que explodem, orbes e Santuário.
    [Test] public void Fire_jumps() { Assert.AreEqual(3, ClericRules.FireJumps(0f)); Assert.AreEqual(4, ClericRules.FireJumps(1f)); }

    [Test]
    public void Pick_jump_target()
    {
        Assert.AreEqual(2, ClericRules.PickJumpTarget(new[] { 3f, 1f, 2f }, new[] { false, true, false }, new[] { false, false, false }, 4f));
        Assert.AreEqual(0, ClericRules.PickJumpTarget(new[] { 3f, 1f }, new[] { false, false }, new[] { false, true }, 4f));
        Assert.AreEqual(-1, ClericRules.PickJumpTarget(new[] { 5f }, new[] { false }, new[] { false }, 4f));
        Assert.AreEqual(-1, ClericRules.PickJumpTarget(new float[0], new bool[0], new bool[0], 4f));
    }

    [Test]
    public void Mark_heal()
    {
        Assert.AreEqual(10f, ClericRules.MarkHealCap(0), 1e-4f);
        Assert.AreEqual(20f, ClericRules.MarkHealCap(2), 1e-4f);
        Assert.AreEqual(2f, ClericRules.MarkHealPercent(4, 10f), 1e-4f);
        Assert.AreEqual(10f, ClericRules.MarkHealPercent(40, 10f), 1e-4f);
        Assert.AreEqual(0f, ClericRules.MarkHealPercent(0, 10f), 1e-4f);
    }

    [Test]
    public void Orbs()
    {
        Assert.AreEqual(1, ClericRules.OrbCount(0f, 0));
        Assert.AreEqual(4, ClericRules.OrbCount(2f, 1));
        Assert.AreEqual(UnityEngine.Mathf.PI / 2f, ClericRules.OrbSlotAngle(1, 4, 0f), 1e-4f);
        Assert.IsTrue(ClericRules.OrbCanContactHit(float.NegativeInfinity, 0f));
        Assert.IsFalse(ClericRules.OrbCanContactHit(1f, 1.4f));
        Assert.IsTrue(ClericRules.OrbCanContactHit(1f, 1.5f));
    }

    [Test]
    public void Sanctuary_heal() { Assert.AreEqual(10f, ClericRules.SanctuaryHealPercent(0), 1e-4f); Assert.AreEqual(15f, ClericRules.SanctuaryHealPercent(1), 1e-4f); }

    // Cobra de fogo (2026-12-14): o 1º monstro leva o acerto cheio, os seguintes metade; serpenteia e aterrissa no alvo.
    [Test]
    public void Snake_hit_factor() { Assert.AreEqual(1f, ClericRules.SnakeHitFactor(0)); Assert.AreEqual(0.5f, ClericRules.SnakeHitFactor(1)); Assert.AreEqual(0.5f, ClericRules.SnakeHitFactor(3)); }

    [Test]
    public void Orb_bounces_three_hits_with_falling_damage()
    {
        Assert.AreEqual(2, ClericRules.OrbBounces(ricochetFate: false));
        Assert.AreEqual(3, ClericRules.OrbBounces(ricochetFate: true));
        Assert.AreEqual(1f, ClericRules.OrbBounceFactor(0));
        Assert.AreEqual(0.75f, ClericRules.OrbBounceFactor(1));
        Assert.AreEqual(0.5f, ClericRules.OrbBounceFactor(2));
        Assert.AreEqual(0.5f, ClericRules.OrbBounceFactor(3));
    }

    [Test]
    public void Snake_wave_lands_on_target()
    {
        Assert.AreEqual(0f, ClericRules.SnakeWaveOffset(traveled: 3.7f, remaining: 0f), 1e-4f);
        float mid = 0f;
        for (float d = 0f; d < 4f; d += 0.1f) mid = Mathf.Max(mid, Mathf.Abs(ClericRules.SnakeWaveOffset(d, 5f)));
        Assert.AreEqual(ClericRules.SnakeWaveAmplitude, mid, 0.05f);
    }
}
