using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Ativação do Assassin (2026-12-12): Executor (estocada, vítimas, execução, golpe pelas costas) e Sombra (sombras-isca).
public class AssassinRulesTests
{
    [Test] public void Spec_ids() { Assert.AreEqual(true, AssassinRules.ExecutorFor("assassin_executor")); Assert.AreEqual(false, AssassinRules.ExecutorFor("assassin_shadow")); Assert.IsNull(AssassinRules.ExecutorFor("x")); }
    [Test] public void Blades_have_no_cap() { Assert.AreEqual(1, AssassinRules.Blades(0f, 0)); Assert.AreEqual(4, AssassinRules.Blades(1f, 2)); Assert.AreEqual(10, AssassinRules.Blades(4f, 5)); }
    // Sombra (2026-12-12, usuário): 5 lâminas fecham o círculo; a 6ª em diante abre outro anel, 2 raios de acerto mais longe, também de 75° em 75°.
    [Test] public void Shadow_rings_of_five()
    {
        var a = new List<float>(); var r = new List<float>();
        AssassinRules.ShadowBladeLayout(7, 75f, 2.5f, 3f, a, r);
        CollectionAssert.AreEqual(new[] { -150f, -75f, 0f, 75f, 150f, -37.5f, 37.5f }, a);
        CollectionAssert.AreEqual(new[] { 2.5f, 2.5f, 2.5f, 2.5f, 2.5f, 8.5f, 8.5f }, r);
        AssassinRules.ShadowBladeLayout(11, 75f, 2.5f, 3f, a, r);
        Assert.AreEqual(11, a.Count); Assert.AreEqual(14.5f, r[10], 1e-4f); Assert.AreEqual(0f, a[10], 1e-4f);
    }
    [Test] public void Threshold() { Assert.AreEqual(0.15f, AssassinRules.Threshold(false, 0f), 1e-4f); Assert.AreEqual(0.25f, AssassinRules.Threshold(false, 0.10f), 1e-4f); Assert.AreEqual(0.30f, AssassinRules.Threshold(true, 0f), 1e-4f); }
    [Test] public void Execute_only_common_below_threshold() { Assert.IsTrue(AssassinRules.ShouldExecute(0.10f, false, 0.15f)); Assert.IsFalse(AssassinRules.ShouldExecute(0.20f, false, 0.15f)); Assert.IsFalse(AssassinRules.ShouldExecute(0.05f, true, 0.15f)); Assert.IsFalse(AssassinRules.ShouldExecute(0f, false, 0.15f)); }
    [Test] public void Victims_most_wounded_first_in_range()
    {
        var p = new List<Vector2> { new(2, 0), new(3, 0), new(30, 0), new(1, 0) };
        var h = new List<float> { 0.9f, 0.2f, 0.01f, 0.2f };
        CollectionAssert.AreEqual(new[] { 3, 1, 0 }, AssassinRules.VictimOrder(Vector2.zero, p, h, 10f));
    }
    [Test] public void Backstab_lands_behind() { var b = AssassinRules.BackstabPoint(Vector2.zero, new Vector2(5, 0), 0.8f); Assert.AreEqual(5.8f, b.x, 1e-4f); Assert.AreEqual(0f, b.y, 1e-4f); }
    [Test] public void Mini_boss_sees_only_when_flag() { Assert.IsTrue(AssassinRules.HiddenFrom(true, false, true, false)); Assert.IsFalse(AssassinRules.HiddenFrom(true, false, true, true)); Assert.IsFalse(AssassinRules.HiddenFrom(true, true, false, false)); Assert.IsTrue(AssassinRules.HiddenFrom(true, false, false, true)); Assert.IsFalse(AssassinRules.HiddenFrom(false, false, false, true)); }
    [Test] public void Ult_extension_capped_at_10s() { Assert.AreEqual(1f, AssassinRules.UltExtension(0f, 1f), 1e-4f); Assert.AreEqual(0.5f, AssassinRules.UltExtension(9.5f, 1f), 1e-4f); Assert.AreEqual(0f, AssassinRules.UltExtension(10f, 1f), 1e-4f); Assert.AreEqual(0f, AssassinRules.UltExtension(3f, 0f), 1e-4f); }
    [Test] public void Shadow_cap() { Assert.AreEqual(0, AssassinRules.ShadowsToRemove(7, 5, 12)); Assert.AreEqual(3, AssassinRules.ShadowsToRemove(10, 5, 12)); }
    [Test] public void Fuse_blinks_faster_near_explosion() { Assert.AreEqual(0.4f, AssassinRules.FusePeriod(2f, 2f), 1e-4f); Assert.AreEqual(0.08f, AssassinRules.FusePeriod(0f, 2f), 1e-4f); Assert.Less(AssassinRules.FusePeriod(0.5f, 2f), AssassinRules.FusePeriod(1.5f, 2f)); }
    [Test] public void Shadow_fades_in_and_out() { Assert.AreEqual(0f, AssassinRules.ShadowFade(0f, 2f), 1e-4f); Assert.AreEqual(1f, AssassinRules.ShadowFade(0.5f, 1f), 1e-4f); Assert.AreEqual(0.5f, AssassinRules.ShadowFade(1f, 0.15f), 1e-4f); Assert.AreEqual(0f, AssassinRules.ShadowFade(1f, 0f), 1e-4f); }
    [Test] public void Boss_bonus_is_1_5x() => Assert.AreEqual(1.5f, AssassinRules.EliteDamageMultiplier, 1e-4f);
    [Test] public void Ult_forced_crit_only_on_commons() { Assert.IsTrue(AssassinRules.ForceCrit(true, false)); Assert.IsFalse(AssassinRules.ForceCrit(true, true)); Assert.IsFalse(AssassinRules.ForceCrit(false, false)); }
    [Test] public void Blade_is_not_a_decoy_only_shadows_are() { Assert.IsFalse(AssassinRules.BladeIsDecoy); Assert.IsTrue(AssassinRules.ShadowIsDecoy); }
    [Test] public void Blade_shadow_pops_half_damage_radius_1() { Assert.AreEqual(25f, AssassinRules.ShadowPopDamage(50f), 1e-4f); Assert.AreEqual(1f, AssassinRules.ShadowPopRadius, 1e-4f); }
    [Test] public void Shadow_cap_is_20() => Assert.AreEqual(20, AssassinRules.MaxShadows);
    // Auto Play ataca até onde a lâmina acerta: voo + raio de acerto; na Sombra, o anel de fora (anéis de 5, +2 raios cada).
    [Test] public void Auto_play_reach_follows_blades()
    {
        Assert.AreEqual(5.625f, AssassinRules.AttackReach(false, 5, 2.625f, 3f), 1e-4f);
        Assert.AreEqual(11.625f, AssassinRules.AttackReach(false, 6, 2.625f, 3f), 1e-4f);
        Assert.AreEqual(17.625f, AssassinRules.AttackReach(false, 11, 2.625f, 3f), 1e-4f);
        Assert.AreEqual(10f, AssassinRules.AttackReach(true, 9, 7f, 3f), 1e-4f); // Executor: estocada reta, sem anéis
    }
    // Nerf do Executor (2026-12-12, usuário): 1ª lâmina cheia, da 2ª em diante 50%; Sombra não muda.
    [Test] public void Executor_extra_blades_half_damage()
    {
        Assert.AreEqual(1f, AssassinRules.BladeDamageFactor(true, 0), 1e-4f);
        Assert.AreEqual(0.5f, AssassinRules.BladeDamageFactor(true, 1), 1e-4f);
        Assert.AreEqual(0.5f, AssassinRules.BladeDamageFactor(true, 7), 1e-4f);
        Assert.AreEqual(1f, AssassinRules.BladeDamageFactor(false, 3), 1e-4f);
    }

    // Clone Ninja (2026-12-18, usuário): o primário sai de um clone; depois de atacar ele fica 2 s, chama os monstros
    // comuns e golpeia quem encosta com 20% do dano a cada 0,5 s; no máximo 6 vivos (o mais velho some).
    [Test] public void Ninja_strike_twenty_percent() => Assert.AreEqual(20f, AssassinRules.NinjaStrike(100f), 1e-4f);

    [Test] public void Ninjas_cap_six()
    {
        Assert.AreEqual(0, AssassinRules.NinjasToRemove(5, 1));
        Assert.AreEqual(1, AssassinRules.NinjasToRemove(6, 1));
    }
}
