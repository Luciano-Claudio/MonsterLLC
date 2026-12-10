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
    public void Vines_add_cards_and_shop_in_forest()
    {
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
    // Pedido do usuário (2026-12-09): golpes do Feral durante o Rugido envenenam — igual ao Bloodlust do
    // Barbarian (50% do dano do golpe por segundo, 3 s).
    [Test]
    public void Roar_hits_poison_half_the_hit_per_second()
    {
        Assert.AreEqual(5f, DruidRules.RoarPoisonDps(hitDamage: 10f, roarActive: true), 0.001f);
        Assert.AreEqual(3f, DruidRules.RoarPoisonSeconds, 0.001f);
    }

    [Test]
    public void No_poison_without_roar()
    {
        Assert.AreEqual(0f, DruidRules.RoarPoisonDps(10f, roarActive: false), 0.001f);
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
}
