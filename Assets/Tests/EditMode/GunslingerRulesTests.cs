using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Ativação do Gunslinger (2026-12-11): Deadeye (rifle, perfura, crítico) e Hellfire (leque de fogo, pocinha).
public class GunslingerRulesTests
{
    [Test] public void Spec_ids() { Assert.AreEqual(true, GunslingerRules.DeadeyeFor("gunslinger_deadeye")); Assert.AreEqual(false, GunslingerRules.DeadeyeFor("gunslinger_hellfire")); Assert.IsNull(GunslingerRules.DeadeyeFor("x")); }
    [Test] public void Fan_sums_one_and_half_bullets() { Assert.AreEqual(12f, GunslingerRules.PelletDamage(40f), 1e-4f); Assert.AreEqual(60f, GunslingerRules.PelletDamage(40f) * GunslingerRules.FanPellets, 1e-4f); }
    [Test] public void Fan_angles() { Assert.AreEqual(-20f, GunslingerRules.FanAngle(0, 5, 40f), 1e-4f); Assert.AreEqual(0f, GunslingerRules.FanAngle(2, 5, 40f), 1e-4f); Assert.AreEqual(20f, GunslingerRules.FanAngle(4, 5, 40f), 1e-4f); Assert.AreEqual(0f, GunslingerRules.FanAngle(0, 1, 40f), 1e-4f); }
    [Test] public void Volleys() { Assert.AreEqual(1, GunslingerRules.Volleys(0f, 0)); Assert.AreEqual(9, GunslingerRules.Volleys(3f, 5)); }
    // Shift = 1º tiro a mais na próxima rajada do primário (2026-12-19).
    [Test] public void Shift_adds_first_shot_to_volley() { Assert.AreEqual(4, GunslingerRules.ShotsWithShift(3, true)); Assert.AreEqual(3, GunslingerRules.ShotsWithShift(3, false)); }
    [Test] public void Ultimate_shots() { Assert.AreEqual(5, GunslingerRules.UltimateShots(0)); Assert.AreEqual(8, GunslingerRules.UltimateShots(1)); Assert.AreEqual(12, GunslingerRules.UltimateShots(2)); Assert.AreEqual(12, GunslingerRules.UltimateShots(4)); }
    [Test] public void Pierce() { Assert.AreEqual(3, GunslingerRules.DeadeyePierce(0f)); Assert.AreEqual(5, GunslingerRules.DeadeyePierce(2f)); }
    [Test] public void Hellfire_shorter_and_slower() { Assert.AreEqual(5f, GunslingerRules.Range(false, 10f), 1e-4f); Assert.AreEqual(10f, GunslingerRules.Range(true, 10f), 1e-4f); Assert.AreEqual(1.5f, GunslingerRules.Cooldown(false, 1f), 1e-4f); Assert.AreEqual(1f, GunslingerRules.Cooldown(true, 1f), 1e-4f); }
    [Test] public void Fire_dps() { Assert.AreEqual(6f, GunslingerRules.FireDps(12f), 1e-4f); }
    [Test] public void Only_hellfire_parent_bullets_leave_patch() { Assert.IsTrue(GunslingerRules.SpawnsPatch(false, false)); Assert.IsFalse(GunslingerRules.SpawnsPatch(false, true)); Assert.IsFalse(GunslingerRules.SpawnsPatch(true, false)); }
    // Revisão final: a Ultimate do Deadeye busca alvo num raio maior que o alcance do rifle — a bala tem que chegar nele.
    [Test] public void Deadeye_ult_bullet_reaches_target_beyond_rifle_range() { Assert.GreaterOrEqual(GunslingerRules.UltimateBulletRange(10f, 15f), 15f); Assert.AreEqual(10f, GunslingerRules.UltimateBulletRange(10f, 4f), 1e-4f); }
    // Usuário (2026-12-11): Deadeye nunca erra se houver monstro para onde mirou; sem monstro no cone, pode errar.
    [Test] public void Aim_assist_picks_enemy_closest_to_aim_line()
    {
        var e = new List<Vector2> { new(3, 2), new(5, 0.5f), new(-4, 0) };
        Assert.AreEqual(1, GunslingerRules.AimAssistTarget(Vector2.zero, Vector2.right, e, 10f, GunslingerRules.AimAssistHalfAngle));
    }
    [Test] public void Aim_assist_ignores_out_of_range_and_outside_cone()
    {
        var e = new List<Vector2> { new(20, 0), new(0, 5), new(-4, 0) };
        Assert.AreEqual(-1, GunslingerRules.AimAssistTarget(Vector2.zero, Vector2.right, e, 10f, GunslingerRules.AimAssistHalfAngle));
        Assert.AreEqual(0, GunslingerRules.AimAssistTarget(Vector2.zero, Vector2.right, new List<Vector2> { new(4, 2) }, 10f, GunslingerRules.AimAssistHalfAngle));
    }
    [Test] public void Best_line_prefers_crowd_behind()
    {
        var e = new List<Vector2> { new(0, 3), new(4, 0), new(6, 0), new(8, 0) };
        Assert.AreEqual(1, GunslingerRules.BestLineTarget(Vector2.zero, e, 10f, 0.5f));
        Assert.AreEqual(-1, GunslingerRules.BestLineTarget(Vector2.zero, new List<Vector2> { new(20, 0) }, 10f, 0.5f));
    }

    // 2026-12-15 (usuário): com várias balas, o Tiro Certeiro não atira todas na mesma direção — só insiste no monstro
    // que sobrevive; senão procura o vivo mais perto, em qualquer direção.
    private static int Next(int current, bool[] doomed, params Vector2[] enemies) =>
        GunslingerRules.NextBurstTarget(Vector2.zero, enemies, doomed, current, 10f);

    [Test]
    public void Rajada_insiste_no_monstro_que_sobrevive() =>
        Assert.AreEqual(1, Next(1, new[] { false, false }, new Vector2(-1, 0), new Vector2(5, 0)));

    [Test]
    public void Rajada_troca_para_o_mais_perto_mesmo_atras_quando_o_alvo_morre()
    {
        Assert.AreEqual(1, Next(-1, new[] { false, false }, new Vector2(5, 0), new Vector2(-2, 0)));
        Assert.AreEqual(2, Next(0, new[] { true, false, false }, new Vector2(1, 0), new Vector2(5, 0), new Vector2(-2, 0)));
    }

    [Test]
    public void Rajada_sem_outro_vivo_atira_no_condenado_e_fora_do_alcance_em_ninguem()
    {
        Assert.AreEqual(0, Next(0, new[] { true }, new Vector2(3, 0)));
        Assert.AreEqual(-1, Next(-1, new[] { false }, new Vector2(11, 0)));
    }
}
