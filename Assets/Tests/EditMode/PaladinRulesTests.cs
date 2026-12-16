using UnityEngine;
using NUnit.Framework;

// Ativação do Paladin (2026-12-11): especializações, bolha da Divine Aegis, martelos, espadas e Stun do Judgment.
public class PaladinRulesTests
{
    [Test] public void Spec_ids() { Assert.AreEqual(true, PaladinRules.AegisFor("paladin_divine_aegis")); Assert.AreEqual(false, PaladinRules.AegisFor("paladin_judgment")); Assert.IsNull(PaladinRules.AegisFor("x")); }
    [Test] public void Bubble_is_quarter_of_current() { Assert.AreEqual(100f, PaladinRules.BubbleHealth(400f, 500f, 0), 1e-4f); Assert.AreEqual(150f, PaladinRules.BubbleHealth(400f, 500f, 2), 1e-4f); }
    [Test] public void Charges_add_quarter_each() { Assert.AreEqual(100f, PaladinRules.AddCharges(0f, 1, 400f, 500f, 0), 1e-4f); Assert.AreEqual(300f, PaladinRules.AddCharges(100f, 2, 400f, 500f, 0), 1e-4f); }
    [Test] public void Charges_cap_at_max() { Assert.AreEqual(500f, PaladinRules.AddCharges(450f, 2, 400f, 500f, 0), 1e-4f); }
    [Test] public void Charges_use_greater_aegis() { Assert.AreEqual(150f, PaladinRules.AddCharges(0f, 1, 400f, 500f, 2), 1e-4f); }
    [Test] public void Charges_per_action() { Assert.AreEqual(1, PaladinRules.ShiftCharges); Assert.AreEqual(2, PaladinRules.UltimateCharges); }
    [Test] public void Boss_pick_nearest()
    {
        Assert.AreEqual(1, PaladinRules.PickBoss(new[] { new Vector2(10f, 0f), new Vector2(3f, 0f) }, Vector2.zero));
        Assert.AreEqual(-1, PaladinRules.PickBoss(new Vector2[0], Vector2.zero));
    }
    [Test] public void Bubble_never_empty() { Assert.AreEqual(25f, PaladinRules.BubbleHealth(1f, 500f, 0), 1e-4f); }
    [Test] public void Hammers() { Assert.AreEqual(1, PaladinRules.HammerCount(0f, 0)); Assert.AreEqual(16, PaladinRules.HammerCount(10f, 5)); }
    [Test] public void Blades() { Assert.AreEqual(2, PaladinRules.BladeCount(0)); Assert.AreEqual(4, PaladinRules.BladeCount(1)); Assert.AreEqual(8, PaladinRules.BladeCount(2)); Assert.AreEqual(8, PaladinRules.BladeCount(5)); }
    // 2026-12-15 (usuário): o ataque básico do Judgment empurra sempre e atordoa 0,5 s, no máximo 2x por monstro.
    [Test] public void Primary_stun_is_short() { Assert.AreEqual(0.5f, PaladinRules.PrimaryStunSeconds, 1e-4f); }
    [Test] public void Primary_stun_twice_then_immune()
    {
        Assert.IsTrue(PaladinRules.PrimaryCanStun(0, false));
        Assert.IsTrue(PaladinRules.PrimaryCanStun(1, false));
        Assert.IsFalse(PaladinRules.PrimaryCanStun(2, false));
    }
    // Golpe + explosão do mesmo martelo (ou vários martelos juntos) não gastam os 2 de uma vez.
    [Test] public void Primary_stun_not_spent_while_stunned() { Assert.IsFalse(PaladinRules.PrimaryCanStun(0, true)); }
    [Test] public void Primary_knockback_grows_with_card() { Assert.AreEqual(6f, PaladinRules.PrimaryKnockback(1f), 1e-4f); Assert.AreEqual(12f, PaladinRules.PrimaryKnockback(2f), 1e-4f); }
    [Test] public void Auto_sky_hammer_boss_or_more_than_ten()
    {
        Assert.IsTrue(AutoPlayRules.WantsScreenUltimate(1, true));
        Assert.IsFalse(AutoPlayRules.WantsScreenUltimate(10, false));
        Assert.IsTrue(AutoPlayRules.WantsScreenUltimate(11, false));
    }
    // Ultimate manual: ponto do mouse ganha de chefe e horda; sem ponto, chefe > horda > frente do clone.
    [Test] public void Sky_hammer_target_order()
    {
        Vector2 mouse = new Vector2(9f, 9f), boss = new Vector2(1f, 0f), crowd = new Vector2(2f, 0f), front = new Vector2(3f, 0f);
        Assert.AreEqual(mouse, PaladinRules.SkyHammerTarget(mouse, boss, crowd, front));
        Assert.AreEqual(boss, PaladinRules.SkyHammerTarget(null, boss, crowd, front));
        Assert.AreEqual(crowd, PaladinRules.SkyHammerTarget(null, null, crowd, front));
        Assert.AreEqual(front, PaladinRules.SkyHammerTarget(null, null, null, front));
    }
}
