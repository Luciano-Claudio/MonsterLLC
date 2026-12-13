using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 5 do polimento visual (suco do combate): hit stop, manchas no chão, gelo, vinheta de vida baixa.
public class JuiceRulesTests
{
    [Test]
    public void Hit_stop_only_for_hits_that_matter()
    {
        Assert.AreEqual(0.1f, JuiceRules.HitStopSeconds(killed: true, bossLike: true, ultimateFirstHit: false, crit: false), 1e-4f);
        Assert.AreEqual(0.05f, JuiceRules.HitStopSeconds(false, false, ultimateFirstHit: true, false), 1e-4f);
        Assert.AreEqual(0.033f, JuiceRules.HitStopSeconds(false, bossLike: true, false, crit: true), 1e-4f);
        Assert.AreEqual(0f, JuiceRules.HitStopSeconds(killed: true, bossLike: false, false, crit: true), "monstro comum não trava");
        Assert.AreEqual(0f, JuiceRules.HitStopSeconds(false, true, false, false), "golpe comum em boss não trava");
    }

    [Test]
    public void Hit_stop_has_a_minimum_gap()
    {
        Assert.IsFalse(JuiceRules.CanHitStop(10.3f, 10f));
        Assert.IsTrue(JuiceRules.CanHitStop(10.4f, 10f));
    }

    [Test]
    public void Splat_color_by_monster_family()
    {
        var blood = JuiceRules.SplatColorFor("Goblin(Clone)");
        Assert.AreNotEqual(blood, JuiceRules.SplatColorFor("Slime_Green(Clone)"));
        Assert.AreNotEqual(JuiceRules.SplatColorFor("Slime_Green"), JuiceRules.SplatColorFor("Mother_Slime_Blue"));
        Assert.AreNotEqual(blood, JuiceRules.SplatColorFor("Skeleton_Warrior"));
        Assert.AreEqual(blood, JuiceRules.SplatColorFor(null));
        Assert.Greater(JuiceRules.SplatColorFor("Slime_Green").g, JuiceRules.SplatColorFor("Slime_Green").r, "slime é verde");
    }

    [Test]
    public void Splat_shape_is_deterministic_and_full_at_the_center()
    {
        for (int shape = 0; shape < 8; shape++)
        {
            Assert.IsTrue(JuiceRules.SplatPixel(shape, 6, 6, 12));
            Assert.IsFalse(JuiceRules.SplatPixel(shape, 0, 0, 12), "canto vazio");
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 12; x++)
                    Assert.AreEqual(JuiceRules.SplatPixel(shape, x, y, 12), JuiceRules.SplatPixel(shape, x, y, 12));
        }
        bool differ = false;
        for (int y = 0; y < 12 && !differ; y++)
            for (int x = 0; x < 12; x++)
                if (JuiceRules.SplatPixel(0, x, y, 12) != JuiceRules.SplatPixel(1, x, y, 12)) { differ = true; break; }
        Assert.IsTrue(differ, "formatos diferentes");
    }

    [Test]
    public void Low_health_vignette_grows_as_health_drops()
    {
        Assert.AreEqual(0f, JuiceRules.VignetteLowHealth(0.5f, 0f));
        Assert.AreEqual(0f, JuiceRules.VignetteLowHealth(0.31f, 0.3f));
        for (float t = 0f; t < 2f; t += 0.1f)
        {
            Assert.That(JuiceRules.VignetteLowHealth(0.2f, t), Is.InRange(0.35f, 0.55f));
            Assert.GreaterOrEqual(JuiceRules.VignetteLowHealth(0.05f, t) + 1e-4f, JuiceRules.VignetteLowHealth(0.25f, t));
        }
    }

    [Test]
    public void Frozen_base_color_is_bluish()
    {
        var c = JuiceRules.BaseColor(Color.white, frozen: true);
        Assert.Less(c.r, c.b);
        Assert.AreEqual(Color.white, JuiceRules.BaseColor(Color.white, frozen: false));
    }

    [Test]
    public void Enrage_sem_tom_mantem_cor_e_no_maximo_fica_avermelhado()
    {
        Assert.AreEqual(Color.white, JuiceRules.BaseColor(Color.white, false, 0f));
        var max = JuiceRules.BaseColor(Color.white, false, 1f);
        Assert.AreEqual(1f, max.r, 1e-4f);
        Assert.AreEqual(0.45f, max.g, 1e-4f);
        Assert.AreEqual(0.45f, max.b, 1e-4f);
    }

    // Rework do Ranger (2026-12-14): marca âmbar / pulso vermelho por cima da cor do monstro.
    [Test] public void Extra_tint_multiplies_on_top()
    {
        var amber = new Color(1f, 0.75f, 0.3f, 1f);
        Assert.AreEqual(amber, JuiceRules.BaseColor(Color.white, false, 0f, amber));
        Assert.AreEqual(Color.white, JuiceRules.BaseColor(Color.white, false, 0f, null));
    }
}
