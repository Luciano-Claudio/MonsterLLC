using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Ativação do Blood Mage (2026-12-12): Sacrifício (custo de vida, sangria, Shift na tela) e Invocador (Elementais temporários).
public class BloodMageRulesTests
{
    [Test] public void Spec_ids() { Assert.AreEqual(true, BloodMageRules.SacrificeFor("bloodmage_sacrifice")); Assert.AreEqual(false, BloodMageRules.SacrificeFor("bloodmage_summoner")); Assert.IsNull(BloodMageRules.SacrificeFor("x")); }
    [Test] public void Cost_five_percent_with_cards() { Assert.AreEqual(50f, BloodMageRules.Cost(1000f, 0f), 1e-3f); Assert.AreEqual(25f, BloodMageRules.Cost(1000f, 0.5f), 1e-3f); Assert.AreEqual(0f, BloodMageRules.Cost(1000f, 2f), 1e-3f); }
    [Test] public void Block_below_ten_percent() { Assert.IsTrue(BloodMageRules.CanPay(120f, 1000f, 20f)); Assert.IsTrue(BloodMageRules.CanPay(100f, 1000f, 0f)); Assert.IsFalse(BloodMageRules.CanPay(119f, 1000f, 20f)); Assert.IsFalse(BloodMageRules.CanPay(50f, 1000f, 0f)); }
    [Test] public void Heal_much_more_on_bleeding() { Assert.AreEqual(1f, BloodMageRules.HealPerTarget(100f, false, 0f), 1e-4f); Assert.AreEqual(100f, BloodMageRules.HealPerTarget(100f, true, 0f), 1e-4f); Assert.AreEqual(150f, BloodMageRules.HealPerTarget(100f, true, 0.5f), 1e-4f); }
    [Test] public void Split_heal_caps_orbs_keeps_total() { var s = BloodMageRules.SplitHeal(300f, 200); Assert.AreEqual(20, s.Length); Assert.AreEqual(300f, s.Sum(), 1e-2f); Assert.AreEqual(3, BloodMageRules.SplitHeal(30f, 3).Length); Assert.AreEqual(0, BloodMageRules.SplitHeal(30f, 0).Length); }
    // Passada de DoT (2026-12-14): Sacrifício = golpe 40%, sangramento 100% do golpe por segundo por 4 s; a onda da Ultimate segue em 20%.
    [Test] public void Sacrifice_dot_pass() { Assert.AreEqual(0.4f, BloodMageRules.HitShare(true), 1e-4f); Assert.AreEqual(1f, BloodMageRules.HitShare(false), 1e-4f); Assert.AreEqual(1f, BloodMageRules.BleedFraction, 1e-4f); Assert.AreEqual(4f, BloodMageRules.BleedSeconds, 1e-4f); Assert.AreEqual(0.2f, BloodMageRules.UltBleedFraction, 1e-4f); }
    [Test] public void Temporary_cap() { Assert.AreEqual(0, BloodMageRules.TemporariesToRemove(5, 5, 10)); Assert.AreEqual(5, BloodMageRules.TemporariesToRemove(10, 5, 10)); }
    [Test] public void Projectiles_capped_at_ten() { Assert.AreEqual(1, BloodMageRules.Projectiles(0f, 0)); Assert.AreEqual(4, BloodMageRules.Projectiles(1f, 2)); Assert.AreEqual(9, BloodMageRules.Projectiles(4f, 4)); Assert.AreEqual(10, BloodMageRules.Projectiles(4f, 5)); Assert.AreEqual(10, BloodMageRules.Projectiles(6f, 5)); }
    [Test] public void Ring_points() { var p = BloodMageRules.RingPoints(Vector2.zero, 4, 1.5f); Assert.AreEqual(4, p.Length); Assert.AreEqual(1.5f, p[0].x, 1e-4f); Assert.AreEqual(1.5f, p[1].y, 1e-4f); }
    // Ultimate em grupos (usuário, 2026-12-12): anel nasce no maior grupo; o próximo foge da área dos anteriores.
    [Test] public void Ring_target_prefers_biggest_group_then_avoids_used_area()
    {
        var pos = new List<Vector2> { new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(10.5f, 0) };
        Assert.Less(BloodMageRules.RingTarget(pos, new List<Vector2>(), 2f), 3);
        Assert.GreaterOrEqual(BloodMageRules.RingTarget(pos, new List<Vector2> { new Vector2(0, 0) }, 2f), 3);
        Assert.Less(BloodMageRules.RingTarget(pos, new List<Vector2> { new Vector2(0, 0), new Vector2(10, 0) }, 2f), 3); // sem saída: repete o maior
        Assert.AreEqual(-1, BloodMageRules.RingTarget(new List<Vector2>(), new List<Vector2>(), 2f));
    }

    [Test] public void Ult_rings_one_plus_card() { Assert.AreEqual(1, BloodMageRules.UltRings(0f)); Assert.AreEqual(5, BloodMageRules.UltRings(4f)); }
}
