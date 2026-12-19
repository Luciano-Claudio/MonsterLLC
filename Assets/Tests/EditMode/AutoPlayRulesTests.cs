using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Auto Play (feedback da alpha, 2026-12-06: "tem que clicar em tudo"): a IA mira, ataca só com monstro
// no alcance, solta a Ultimate em grupo/chefe e usa o Shift de cada herói; o jogador só anda.
public class AutoPlayRulesTests
{
    [Test] public void Attacks_when_button_held_even_without_auto() => Assert.IsTrue(AutoPlayRules.WantsPrimary(held: true, autoPlay: false, enemyInRange: false));
    [Test] public void Auto_attacks_only_with_enemy_in_range()
    {
        Assert.IsTrue(AutoPlayRules.WantsPrimary(held: false, autoPlay: true, enemyInRange: true));
        Assert.IsFalse(AutoPlayRules.WantsPrimary(held: false, autoPlay: true, enemyInRange: false), "sem monstro no alcance não fica atacando o vento");
        Assert.IsFalse(AutoPlayRules.WantsPrimary(held: false, autoPlay: false, enemyInRange: true));
    }

    [Test] public void In_range_uses_squared_distance()
    {
        Assert.IsTrue(AutoPlayRules.InRange(9f, 3f));
        Assert.IsFalse(AutoPlayRules.InRange(9.1f, 3f));
    }

    // 2026-12-12 (usuário): o limite é a tela visível (meia largura), não 10 fixo.
    [Test] public void Range_is_capped_to_the_visible_screen()
    {
        AutoPlayRules.SetView(20f, 11.25f);
        Assert.AreEqual(20f, AutoPlayRules.CapRange(30f));
        Assert.AreEqual(15f, AutoPlayRules.CapRange(15f));
        AutoPlayRules.SetView(10f, 5f);
        Assert.AreEqual(10f, AutoPlayRules.CapRange(15f));
        AutoPlayRules.SetView(AutoPlayRules.DefaultViewHalfWidth, AutoPlayRules.DefaultViewHalfHeight);
    }
    [Test] public void Short_range_is_kept() => Assert.AreEqual(3f, AutoPlayRules.CapRange(3f));
    [Test] public void Sees_only_what_is_on_screen()
    {
        AutoPlayRules.SetView(20f, 11.25f);
        Assert.IsTrue(AutoPlayRules.OnScreen(new Vector2(19f, 0f)));
        Assert.IsFalse(AutoPlayRules.OnScreen(new Vector2(0f, 12f)));
        Assert.AreEqual(Mathf.Sqrt(20f * 20f + 11.25f * 11.25f), AutoPlayRules.ScanRadius, 1e-3f);
        AutoPlayRules.SetView(AutoPlayRules.DefaultViewHalfWidth, AutoPlayRules.DefaultViewHalfHeight);
    }

    [Test] public void Ultimate_waits_for_a_crowd()
    {
        Assert.IsFalse(AutoPlayRules.ShouldUseUltimate(nearCount: 5, bossNear: false));
        Assert.IsTrue(AutoPlayRules.ShouldUseUltimate(nearCount: 6, bossNear: false));
    }
    [Test] public void Ultimate_fires_on_a_boss() => Assert.IsTrue(AutoPlayRules.ShouldUseUltimate(nearCount: 0, bossNear: true));

    // Fúria "sempre no cooldown" (jeito que o usuário e os amigos jogam): 2 monstros perto já basta.
    [Test] public void Barbarian_fury_with_two_close_or_boss()
    {
        Assert.IsFalse(AutoPlayRules.BarbarianWantsFury(near: 1, bossNear: false));
        Assert.IsTrue(AutoPlayRules.BarbarianWantsFury(near: 2, bossNear: false));
        Assert.IsTrue(AutoPlayRules.BarbarianWantsFury(near: 0, bossNear: true));
    }

    // Rework do Ranger (2026-12-14): Camuflagem saiu. Crimson estoura com muitos sangrando (ou ferido);
    // Beastmaster assobia com gente perto, ou para chamar o urso que ainda não veio.
    [Test] public void Ranger_sangria_with_many_bleeding_or_hurt()
    {
        Assert.IsTrue(AutoPlayRules.RangerWantsSangria(bleeding: 8, healthFraction: 1f));
        Assert.IsTrue(AutoPlayRules.RangerWantsSangria(bleeding: 3, healthFraction: 0.4f));
        Assert.IsFalse(AutoPlayRules.RangerWantsSangria(bleeding: 3, healthFraction: 0.9f));
        Assert.IsFalse(AutoPlayRules.RangerWantsSangria(bleeding: 0, healthFraction: 0.1f));
    }

    [Test] public void Ranger_roar_when_pressed_or_no_bear()
    {
        Assert.IsTrue(AutoPlayRules.RangerWantsRoar(near: 0, bearAlive: false));
        Assert.IsTrue(AutoPlayRules.RangerWantsRoar(near: 3, bearAlive: true));
        Assert.IsFalse(AutoPlayRules.RangerWantsRoar(near: 2, bearAlive: true));
    }

    // Semana da build (2026-12-18, usuário): a Coruja cura e ataca — sai com vida em 50% ou menos OU com muitos monstros perto.
    [Test] public void Druid_owl_when_half_health_or_crowded()
    {
        Assert.IsTrue(AutoPlayRules.DruidWantsOwl(healthFraction: 0.5f, near: 0), "50% de vida: cura");
        Assert.IsTrue(AutoPlayRules.DruidWantsOwl(healthFraction: 1f, near: AutoPlayRules.DruidOwlCrowd), "muitos perto: foge");
        Assert.IsFalse(AutoPlayRules.DruidWantsOwl(healthFraction: 0.51f, near: AutoPlayRules.DruidOwlCrowd - 1));
    }

    // Cleric (2026-12-11): Reza (cura) quando a vida cai a 60% ou menos.
    [Test] public void Cleric_heals_at_60_percent()
    {
        Assert.IsTrue(AutoPlayRules.ClericWantsHeal(0.6f));
        Assert.IsFalse(AutoPlayRules.ClericWantsHeal(0.61f));
    }

    // Julgamento (rework 2026-12-14): Reza explode as marcas — com 3+ marcados na tela, ou para se curar.
    [Test] public void Judgment_shift_at_3_marks_or_low_health()
    {
        Assert.IsTrue(AutoPlayRules.JudgmentWantsShift(markedOnScreen: 3, healthFraction: 1f));
        Assert.IsFalse(AutoPlayRules.JudgmentWantsShift(markedOnScreen: 2, healthFraction: 1f));
        Assert.IsTrue(AutoPlayRules.JudgmentWantsShift(markedOnScreen: 0, healthFraction: 0.3f));
    }

    [Test] public void Druid_roar_like_barbarian_fury()
    {
        Assert.IsTrue(AutoPlayRules.DruidWantsRoar(near: 2, bossNear: false));
        Assert.IsTrue(AutoPlayRules.DruidWantsRoar(near: 0, bossNear: true));
        Assert.IsFalse(AutoPlayRules.DruidWantsRoar(near: 1, bossNear: false));
    }

    [Test] public void Druid_leaves_need_a_full_screen_or_boss()
    {
        Assert.IsTrue(AutoPlayRules.DruidWantsLeaves(onScreen: 10, bossNear: false));
        Assert.IsFalse(AutoPlayRules.DruidWantsLeaves(onScreen: 9, bossNear: false));
        Assert.IsTrue(AutoPlayRules.DruidWantsLeaves(onScreen: 1, bossNear: true));
    }

    [Test] public void Druid_primary_range_per_form()
    {
        AutoPlayRules.SetView(20f, 11.25f);
        Assert.AreEqual(15f, AutoPlayRules.DruidPrimaryRange(feral: false, bodyScale: 1f, clawArea: 1f, vineRadius: 15f), 0.001f);
        Assert.AreEqual(3.9f, AutoPlayRules.DruidPrimaryRange(feral: true, bodyScale: 1.3f, clawArea: 1f, vineRadius: 15f), 0.001f);
        Assert.AreEqual(4.5f, AutoPlayRules.DruidPrimaryRange(feral: true, bodyScale: 1f, clawArea: 1.5f, vineRadius: 15f), 0.001f); // carta de área
    }

    [Test] public void Mage_teleports_when_surrounded()
    {
        Assert.IsFalse(AutoPlayRules.MageWantsTeleport(near: 3));
        Assert.IsTrue(AutoPlayRules.MageWantsTeleport(near: 4));
    }

    [Test] public void Rogue_rolls_when_surrounded()
    {
        Assert.IsFalse(AutoPlayRules.RogueWantsRoll(surround: 2));
        Assert.IsTrue(AutoPlayRules.RogueWantsRoll(surround: 3));
    }

    [Test] public void Escape_points_away_from_the_crowd()
    {
        Vector2 d = AutoPlayRules.EscapeDirection(Vector2.zero, new Vector2(2f, 0f), Vector2.up);
        Assert.AreEqual(-1f, d.x, 1e-4f);
        Assert.AreEqual(0f, d.y, 1e-4f);
    }
    [Test] public void Escape_uses_fallback_when_crowd_is_on_top() =>
        Assert.AreEqual(Vector2.up, AutoPlayRules.EscapeDirection(Vector2.one, Vector2.one, Vector2.up));

    [Test] public void Auto_play_is_on_by_default() => Assert.AreEqual(1f, DisplayRules.AutoPlayDefault);
    // 3 toggles (alpha, 2026-12-06): Ataque, Ult e Shift automáticos, cada um liga/desliga sozinho.
    static readonly DisplayOption[] AutoToggles = { DisplayOption.AutoAttack, DisplayOption.AutoUltimate, DisplayOption.AutoShift };

    [Test] public void Auto_toggles_clamp_to_on_off()
    {
        foreach (var o in AutoToggles)
        {
            Assert.AreEqual(1f, DisplaySettings.Clamp(o, 0.7f), o.ToString());
            Assert.AreEqual(0f, DisplaySettings.Clamp(o, 0.2f), o.ToString());
            Assert.AreEqual(1f, DisplaySettings.Clamp(o, float.NaN), o + ": valor inválido = padrão (ligado)");
        }
    }

    // Teleporte do Mage: entre 16 pontos no alcance máximo, o que tem MENOS monstros em volta.
    [Test] public void Mage_teleport_picks_the_empty_side()
    {
        var enemies = new System.Collections.Generic.List<Vector2> { new Vector2(10f, 0f), new Vector2(10f, 1f), new Vector2(0f, 10f), new Vector2(0f, -10f) };
        Vector2 d = AutoPlayRules.SafestDirection(Vector2.zero, enemies, 10f, preferred: Vector2.right);
        Assert.AreEqual(-1f, d.x, 1e-3f, "lado direito/cima/baixo tem monstro: vai pra esquerda");
        Assert.AreEqual(0f, d.y, 1e-3f);
    }

    [Test] public void Mage_teleport_ties_follow_the_escape_direction()
    {
        Vector2 d = AutoPlayRules.SafestDirection(Vector2.zero, new System.Collections.Generic.List<Vector2>(), 10f, preferred: Vector2.up);
        Assert.AreEqual(0f, d.x, 1e-3f);
        Assert.AreEqual(1f, d.y, 1e-3f);
    }

    [Test] public void Mage_teleport_result_is_a_unit_vector()
    {
        var enemies = new System.Collections.Generic.List<Vector2> { new Vector2(3f, 3f) };
        Assert.AreEqual(1f, AutoPlayRules.SafestDirection(new Vector2(5f, 5f), enemies, 10f, Vector2.down).magnitude, 1e-4f);
    }

    // Trava de segurança (Shift e Ultimate): habilidade automática nunca lê o mouse; apertada pelo jogador sempre lê.
    [Test] public void Assassin_shadow_teleports_when_crowded() { Assert.IsTrue(AutoPlayRules.AssassinShadowWantsShift(3)); Assert.IsFalse(AutoPlayRules.AssassinShadowWantsShift(2)); }
    [Test] public void Blood_sacrifice_drains_when_low_and_bleeding() { Assert.IsTrue(AutoPlayRules.BloodSacrificeWantsShift(0.5f, 3)); Assert.IsFalse(AutoPlayRules.BloodSacrificeWantsShift(0.7f, 5)); Assert.IsFalse(AutoPlayRules.BloodSacrificeWantsShift(0.5f, 2)); }
    [Test] public void Blood_summoner_drains_with_enemy_in_range() { Assert.IsTrue(AutoPlayRules.BloodSummonerWantsShift(true)); Assert.IsFalse(AutoPlayRules.BloodSummonerWantsShift(false)); }
    // Shift do Gunslinger (2026-12-19): sai com monstro no alcance da bala; boss no alcance tem prioridade no tiro.
    [Test] public void Gunslinger_shift_targets_nearest_in_range()
    {
        var pos = new List<Vector2> { new(9f, 0f), new(3f, 0f), new(20f, 0f) };
        var boss = new List<bool> { false, false, false };
        Assert.AreEqual(1, AutoPlayRules.GunslingerShiftTarget(Vector2.zero, pos, boss, 10f));
    }
    [Test] public void Gunslinger_shift_prefers_boss_in_range()
    {
        var pos = new List<Vector2> { new(2f, 0f), new(8f, 0f) };
        var boss = new List<bool> { false, true };
        Assert.AreEqual(1, AutoPlayRules.GunslingerShiftTarget(Vector2.zero, pos, boss, 10f));
    }
    [Test] public void Gunslinger_shift_ignores_boss_out_of_range()
    {
        var pos = new List<Vector2> { new(2f, 0f), new(15f, 0f) };
        var boss = new List<bool> { false, true };
        Assert.AreEqual(0, AutoPlayRules.GunslingerShiftTarget(Vector2.zero, pos, boss, 10f));
    }
    [Test] public void Gunslinger_shift_waits_without_enemy_in_range()
    {
        var pos = new List<Vector2> { new(12f, 0f) };
        Assert.AreEqual(-1, AutoPlayRules.GunslingerShiftTarget(Vector2.zero, pos, new List<bool> { true }, 10f));
    }
    [Test] public void Paladin_bashes_when_surrounded() { Assert.IsTrue(AutoPlayRules.PaladinWantsBash(3)); Assert.IsFalse(AutoPlayRules.PaladinWantsBash(2)); }
    [Test] public void Auto_ability_ignores_the_mouse() => Assert.IsFalse(AutoPlayRules.ReadsPlayerAim(AbilitySource.Auto));
    [Test] public void Player_ability_reads_the_mouse() => Assert.IsTrue(AutoPlayRules.ReadsPlayerAim(AbilitySource.Player));
    // Shift com mira em andamento: quem apertou manda na mira até o fim (o Auto Play não mira por cima do Shift à mão).
    [Test] public void Manual_shift_keeps_the_player_aim_even_with_auto_play() =>
        Assert.AreEqual(AbilitySource.Player, AutoPlayRules.ShiftAimOwner(true, true, AbilitySource.Player));
    [Test] public void Auto_shift_keeps_the_auto_aim() =>
        Assert.AreEqual(AbilitySource.Auto, AutoPlayRules.ShiftAimOwner(true, true, AbilitySource.Auto));
    [Test] public void No_shift_or_shift_without_aim_has_no_owner()
    {
        Assert.IsNull(AutoPlayRules.ShiftAimOwner(false, true, AbilitySource.Player));
        Assert.IsNull(AutoPlayRules.ShiftAimOwner(true, false, AbilitySource.Player));
    }

    // Auto Play sempre começa ligado ao abrir o jogo (o toggle só vale pra sessão atual).
    [Test] public void Auto_toggles_are_session_only()
    {
        foreach (var o in AutoToggles) Assert.IsTrue(DisplayRules.IsSessionOnly(o), o.ToString());
    }
    [Test] public void Display_options_are_still_saved() => Assert.IsFalse(DisplayRules.IsSessionOnly(DisplayOption.Zoom));
    [Test] public void Session_option_ignores_the_saved_value() =>
        Assert.AreEqual(1f, DisplayRules.InitialValue(DisplayOption.AutoShift, saved: 0f, fallback: DisplayRules.AutoPlayDefault));
    [Test] public void Saved_option_uses_the_saved_value() =>
        Assert.AreEqual(2f, DisplayRules.InitialValue(DisplayOption.Zoom, saved: 2f, fallback: 1f));

    // Mira inteligente do Ranger: atira onde o monstro VAI estar quando a flecha chegar.
    [Test] public void Lead_on_a_still_target_is_straight()
    {
        Assert.IsTrue(AutoPlayRules.TryIntercept(Vector2.zero, new Vector2(5f, 0f), Vector2.zero, 10f, out Vector2 d));
        Assert.AreEqual(1f, d.x, 1e-4f);
        Assert.AreEqual(0f, d.y, 1e-4f);
    }

    [Test] public void Lead_aims_ahead_of_a_moving_target()
    {
        // Alvo a 10 à direita andando pra cima a 5/s; flecha a 10/s -> encontra em (10, 5,77), t = 1,155 s.
        Assert.IsTrue(AutoPlayRules.TryIntercept(Vector2.zero, new Vector2(10f, 0f), new Vector2(0f, 5f), 10f, out Vector2 d));
        Assert.AreEqual(30f, Vector2.Angle(Vector2.right, d), 0.1f);
        Assert.Greater(d.y, 0f);
    }

    // Bomba do Bombardier explode no ponto de encontro (não passa do alvo).
    [Test] public void Intercept_point_is_where_the_projectile_meets_the_target()
    {
        Assert.IsTrue(AutoPlayRules.TryInterceptPoint(Vector2.zero, new Vector2(10f, 0f), new Vector2(0f, 5f), 10f, out Vector2 p));
        Assert.AreEqual(10f, p.x, 0.01f);
        Assert.AreEqual(5.77f, p.y, 0.01f);
    }

    [Test] public void Intercept_point_of_a_still_target_is_the_target()
    {
        Assert.IsTrue(AutoPlayRules.TryInterceptPoint(new Vector2(1f, 1f), new Vector2(4f, 5f), Vector2.zero, 8f, out Vector2 p));
        Assert.AreEqual(4f, p.x, 1e-4f);
        Assert.AreEqual(5f, p.y, 1e-4f);
    }

    // Bombardier (usuário 2026-12-10): prefere onde tem mais monstros juntos, não o mais perto.
    [Test] public void Cluster_prefers_the_group_over_the_nearest()
    {
        var p = new List<Vector2> { new Vector2(2f, 0f), new Vector2(6f, 0f), new Vector2(6.5f, 0.5f), new Vector2(6f, 1f) };
        Assert.AreEqual(1, AutoPlayRules.BestClusterIndex(p, Vector2.zero, 10f, 1.5f));
    }

    [Test] public void Cluster_ties_go_to_the_nearest()
    {
        var p = new List<Vector2> { new Vector2(5f, 0f), new Vector2(2f, 0f), new Vector2(0f, 8f) };
        Assert.AreEqual(1, AutoPlayRules.BestClusterIndex(p, Vector2.zero, 10f, 1.5f));
    }

    [Test] public void Cluster_ignores_groups_out_of_range()
    {
        var p = new List<Vector2> { new Vector2(3f, 0f), new Vector2(20f, 0f), new Vector2(20.5f, 0f), new Vector2(20f, 0.5f) };
        Assert.AreEqual(0, AutoPlayRules.BestClusterIndex(p, Vector2.zero, 10f, 1.5f));
        Assert.AreEqual(-1, AutoPlayRules.BestClusterIndex(new List<Vector2> { new Vector2(30f, 0f) }, Vector2.zero, 10f, 1.5f));
    }

    [Test] public void Lead_gives_up_on_a_target_faster_than_the_arrow() =>
        Assert.IsFalse(AutoPlayRules.TryIntercept(Vector2.zero, new Vector2(5f, 0f), new Vector2(20f, 0f), 10f, out _));

    [Test] public void Lead_ignores_absurdly_long_intercepts() =>
        Assert.IsFalse(AutoPlayRules.TryIntercept(Vector2.zero, new Vector2(100f, 0f), new Vector2(0f, 1f), 10f, out _), "mais de MaxLeadSeconds: atira direto");

    // Mira do Mage gira até o alvo (como mexer o mouse), sem pular.
    [Test] public void Aim_turns_at_most_the_allowed_angle()
    {
        Vector2 d = AutoPlayRules.RotateToward(Vector2.right, Vector2.up, 30f);
        Assert.AreEqual(30f, Vector2.Angle(Vector2.right, d), 0.01f);
        Assert.Greater(d.y, 0f);
    }

    [Test] public void Aim_snaps_when_close_enough()
    {
        Vector2 d = AutoPlayRules.RotateToward(Vector2.right, new Vector2(1f, 0.1f), 30f);
        Assert.AreEqual(0f, Vector2.Angle(new Vector2(1f, 0.1f), d), 0.01f);
    }

    [Test] public void Aim_turns_the_short_way()
    {
        Vector2 d = AutoPlayRules.RotateToward(Vector2.right, Vector2.down, 30f);
        Assert.Less(d.y, 0f, "pra baixo é o caminho mais curto");
    }

    // Mira humana: o tiro automático ainda erra — desvio aleatório de até ±AimErrorDegrees.
    [Test] public void Aim_error_stays_within_the_limit()
    {
        Vector2 lo = AutoPlayRules.ApplyAimError(Vector2.right, 0f);
        Vector2 hi = AutoPlayRules.ApplyAimError(Vector2.right, 1f);
        Assert.AreEqual(AutoPlayRules.AimErrorDegrees, Vector2.Angle(Vector2.right, lo), 0.01f);
        Assert.AreEqual(AutoPlayRules.AimErrorDegrees, Vector2.Angle(Vector2.right, hi), 0.01f);
        Assert.Less(lo.y * hi.y, 0f, "um pra cada lado");
    }
    [Test] public void Aim_error_middle_roll_is_exact() =>
        Assert.AreEqual(0f, Vector2.Angle(Vector2.right, AutoPlayRules.ApplyAimError(Vector2.right, 0.5f)), 0.01f);

    // 2026-12-10 (usuário): o Auto Play do Mage enxerga mais longe quando a chama cresce (área do Primário e tamanho).
    [Test]
    public void Mage_range_grows_with_primary_area()
    {
        Assert.AreEqual(4.5f, AutoPlayRules.MagePrimaryRange(1f, 1f, 1f), 1e-4f);
        Assert.AreEqual(6.75f, AutoPlayRules.MagePrimaryRange(1f, 1.5f, 1f), 1e-4f);
        Assert.AreEqual(9f, AutoPlayRules.MagePrimaryRange(1f, 1f, 2f), 1e-4f);
        AutoPlayRules.SetView(10f, 5f);
        Assert.AreEqual(10f, AutoPlayRules.MagePrimaryRange(2f, 2f, 1f), 1e-4f);
        AutoPlayRules.SetView(AutoPlayRules.DefaultViewHalfWidth, AutoPlayRules.DefaultViewHalfHeight);
    }
    // Cabeçada automática do urso (2026-12-14, usuário): se salvar > boss > multidão > mini boss.
    [Test] public void Headbutt_escapes_when_low_and_surrounded() => Assert.AreEqual(HeadbuttGoal.Escape, AutoPlayRules.DruidHeadbuttGoal(0.2f, 2, true, 20, true));
    [Test] public void Headbutt_low_but_alone_does_not_escape() => Assert.AreEqual(HeadbuttGoal.Crowd, AutoPlayRules.DruidHeadbuttGoal(0.2f, 0, false, 6, false));
    [Test] public void Headbutt_prefers_boss_over_crowd() => Assert.AreEqual(HeadbuttGoal.Boss, AutoPlayRules.DruidHeadbuttGoal(1f, 0, true, 20, true));
    [Test] public void Headbutt_prefers_crowd_over_mini_boss() => Assert.AreEqual(HeadbuttGoal.Crowd, AutoPlayRules.DruidHeadbuttGoal(1f, 0, false, 6, true));
    [Test] public void Headbutt_goes_for_mini_boss_last() => Assert.AreEqual(HeadbuttGoal.MiniBoss, AutoPlayRules.DruidHeadbuttGoal(1f, 0, false, 5, true));
    [Test] public void Headbutt_waits_with_nothing_worth_it() => Assert.AreEqual(HeadbuttGoal.None, AutoPlayRules.DruidHeadbuttGoal(1f, 3, false, 5, false));
    [Test] public void Count_within_radius() => Assert.AreEqual(2, AutoPlayRules.CountWithin(new[] { new UnityEngine.Vector2(0, 0), new UnityEngine.Vector2(1, 0), new UnityEngine.Vector2(5, 0) }, UnityEngine.Vector2.zero, 2f));
}
