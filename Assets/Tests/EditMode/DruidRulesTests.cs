using NUnit.Framework;

// Ativação do Druid (2026-12-09): contas puras do Druid — vinhas, escala do urso e forma pela especialização.
public class DruidRulesTests
{
    [Test]
    public void Vines_base_only()
    {
        Assert.AreEqual(1, DruidRules.VineCount(baseCount: 1, cardProjectiles: 0f, permanentLevel: 0, feral: false));
    }

    [Test]
    public void Vines_add_one_per_card_level_and_one_per_shop_level_in_forest()
    {
        // 2026-12-11 (usuário): +2 por carta deixou o Druid roubado — volta a +1 por carta (o veneno já ajuda).
        Assert.AreEqual(6, DruidRules.VineCount(1, 2f, 3, feral: false));
    }

    [Test]
    public void Shop_level_gives_no_vines_in_feral()
    {
        Assert.AreEqual(3, DruidRules.VineCount(1, 2f, 3, feral: true));
    }

    [Test]
    public void Bear_grows_five_percent_per_shop_level()
    {
        Assert.AreEqual(1.25f, DruidRules.ElkScale(baseScale: 1f, cardSizeFactor: 1f, permanentLevel: 5, feral: true), 0.001f);
    }

    [Test]
    public void Bear_size_multiplies_cards_and_shop()
    {
        Assert.AreEqual(1.32f, DruidRules.ElkScale(1f, 1.2f, 2, feral: true), 0.001f);
    }

    [Test]
    public void Shop_level_gives_no_size_in_forest()
    {
        Assert.AreEqual(1f, DruidRules.ElkScale(1f, 1f, 5, feral: false), 0.001f);
    }

    [Test]
    public void Spec_picks_the_form()
    {
        Assert.AreEqual(true, DruidRules.FeralFor("druid_primal_fury"));
        Assert.AreEqual(false, DruidRules.FeralFor("druid_verdant_grace"));
        Assert.IsNull(DruidRules.FeralFor("x"));
    }
    // Pedido do usuário (2026-12-10): todo golpe do Feral (garra e cabeçada) envenena, não só no Rugido —
    // 50% do dano do golpe por segundo, 3 s.
    [Test]
    public void Every_feral_hit_poisons_half_the_hit_per_second()
    {
        Assert.AreEqual(5f, DruidRules.FeralPoisonDps(hitDamage: 10f), 0.001f);
        Assert.AreEqual(3f, DruidRules.FeralPoisonSeconds, 0.001f);
    }

    [Test]
    public void Human_form_has_base_scale_one()
    {
        Assert.AreEqual(1f, DruidRules.BodyScale(elkForm: false, elkBase: 1.5f, permanentLevel: 5, feral: true), 0.001f);
    }

    [Test]
    public void Bear_form_uses_elk_base_and_shop()
    {
        Assert.AreEqual(1.875f, DruidRules.BodyScale(elkForm: true, elkBase: 1.5f, permanentLevel: 5, feral: true), 0.001f);
    }

    [Test]
    public void Ground_crack_lasts_longer_with_cards()
    {
        Assert.AreEqual(3.9f, DruidRules.GroundCrackSeconds(baseSeconds: 3f, cardFactor: 1.3f), 0.001f);
        Assert.AreEqual(3f, DruidRules.GroundCrackSeconds(3f, 1f), 0.001f);
    }

    // 2026-12-10 (usuário): a vinha do Druid Floresta envenena (tag Dot) — 50% do dano do golpe por segundo, por 3 s.
    [Test]
    public void Forest_vine_poison_is_half_the_hit_per_second_for_3_seconds()
    {
        Assert.AreEqual(50f, DruidRules.VinePoisonDps(100f), 1e-4f);
        Assert.AreEqual(0f, DruidRules.VinePoisonDps(0f));
        Assert.AreEqual(3f, DruidRules.VinePoisonSeconds);
    }

    // 2026-12-11 (usuário): o Rugido cura 3% da vida máxima por inimigo atordoado, até 5 (15%).
    [Test] public void Roar_heals_three_percent_per_stunned_enemy() => Assert.AreEqual(43.2f, DruidRules.RoarHeal(720f, 2), 0.001f);
    [Test] public void Roar_heal_stops_at_five_enemies() => Assert.AreEqual(108f, DruidRules.RoarHeal(720f, 12), 0.001f);
    [Test] public void Roar_with_no_one_stunned_heals_nothing() => Assert.AreEqual(0f, DruidRules.RoarHeal(720f, 0), 0.001f);
    // Rework 2026-12-14: Couro Grosso só no urso, somado ao Rugido com teto.
    [Test] public void Thick_hide_does_nothing_in_verdant() => Assert.AreEqual(0f, DruidRules.DamageReductionPercent(false, true, 50f, 0.3f), 0.001f);
    [Test] public void Thick_hide_three_levels_is_thirty_percent() => Assert.AreEqual(30f, DruidRules.DamageReductionPercent(true, false, 50f, 0.3f), 0.001f);
    [Test] public void Thick_hide_plus_roar_stops_at_cap() => Assert.AreEqual(80f, DruidRules.DamageReductionPercent(true, true, 50f, 0.3f), 0.001f);
    [Test] public void Roar_alone_keeps_fifty_percent() => Assert.AreEqual(50f, DruidRules.DamageReductionPercent(true, true, 50f, 0f), 0.001f);

    [Test] public void Poison_is_full_damage_per_second() => Assert.AreEqual(40f, DruidRules.PoisonDps(40f), 0.001f);
    [Test] public void Poison_never_negative() => Assert.AreEqual(0f, DruidRules.PoisonDps(-1f), 0.001f);

    [Test] public void Fungus_targets_three_base() => Assert.AreEqual(3, DruidRules.FungusTargets(0f));
    [Test] public void Fungus_targets_add_spores() => Assert.AreEqual(6, DruidRules.FungusTargets(3f));

    [Test] public void Fungus_prefers_nearest_unpoisoned() =>
        Assert.AreEqual(0, DruidRules.PickFungusTarget(new[] { 2f, 1f, 5f }, new[] { false, true, false }, 8f));
    [Test] public void Fungus_takes_poisoned_when_nothing_else() =>
        Assert.AreEqual(0, DruidRules.PickFungusTarget(new[] { 1f, 3f }, new[] { true, true }, 8f));
    [Test] public void Fungus_ignores_out_of_radius() =>
        Assert.AreEqual(-1, DruidRules.PickFungusTarget(new[] { 9f }, new[] { false }, 8f));
    [Test] public void Fungus_with_no_enemies_has_no_target() =>
        Assert.AreEqual(-1, DruidRules.PickFungusTarget(new float[0], new bool[0], 8f));
}
