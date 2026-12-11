using NUnit.Framework;

// Regra do usuário (2026-11-30): toda cura é um número inteiro, arredondado pra cima, e nunca menos que 1.
public class HealRulesTests
{
    [Test]
    public void Fractional_heal_rounds_up() => Assert.AreEqual(3f, HealRules.Whole(2.1f));

    [Test]
    public void Tiny_heal_is_at_least_one() => Assert.AreEqual(1f, HealRules.Whole(0.016f));

    [Test]
    public void Whole_heal_stays_the_same()
    {
        Assert.AreEqual(2f, HealRules.Whole(2f));
        Assert.AreEqual(2f, HealRules.Whole(2.00001f)); // ruído de float não sobe 1
    }

    [Test]
    public void No_heal_stays_zero()
    {
        Assert.AreEqual(0f, HealRules.Whole(0f));
        Assert.AreEqual(0f, HealRules.Whole(-5f));
    }
}

// Balanceamento ×10 (spec 9): curas em % da vida máxima por segundo; cartas de gatilho = regeneração enquanto a
// janela de 3 s está aberta (renova, não acumula); teto de 8%/s nas curas contínuas.
public class PercentHealRulesTests
{
    [Test]
    public void Everliving_level5_is_2_percent()
    {
        Assert.AreEqual(0.005f, HealRules.RegenPercent(1), 1e-6f);
        Assert.AreEqual(0.02f, HealRules.RegenPercent(5), 1e-6f);
        Assert.AreEqual(0f, HealRules.RegenPercent(0), 1e-6f);
    }

    [Test]
    public void Shop_regen_by_level()
    {
        Assert.AreEqual(0.005f, HealRules.ShopRegenPercent(1), 1e-6f);
        Assert.AreEqual(0.008f, HealRules.ShopRegenPercent(2), 1e-6f);
        Assert.AreEqual(0.012f, HealRules.ShopRegenPercent(3), 1e-6f);
    }

    [Test]
    public void Reaper_window_renews_not_stacks()
    {
        float w = 0f;
        for (int i = 0; i < 10; i++) w = HealRules.Window(w, true, 0f);
        Assert.AreEqual(3f, w, 1e-6f);
    }

    [Test]
    public void Window_expires_after_3s()
    {
        float w = HealRules.Window(0f, true, 0f);
        w = HealRules.Window(w, false, 2.9f);
        Assert.Greater(w, 0f);
        w = HealRules.Window(w, false, 0.2f);
        Assert.AreEqual(0f, w, 1e-6f);
    }

    [Test]
    public void Continuous_heal_is_capped_at_8_percent() =>
        Assert.AreEqual(0.08f, HealRules.ContinuousPercentPerSecond(5, 3, 5, true, 5, true, 5, true, 0f), 1e-6f);

    [Test]
    public void Inactive_trigger_cards_add_nothing() =>
        Assert.AreEqual(0.02f, HealRules.ContinuousPercentPerSecond(5, 0, 5, false, 5, false, 5, false, 0f), 1e-6f);

    [Test]
    public void Other_percent_enters_the_cap() =>
        Assert.AreEqual(0.08f, HealRules.ContinuousPercentPerSecond(5, 0, 0, false, 0, false, 0, false, 0.07f), 1e-6f);

    [Test]
    public void Chalice_level3_is_12_percent() => Assert.AreEqual(0.12f, HealRules.ChalicePercent(3), 1e-6f);

    [Test]
    public void Meat_heals_10_percent_of_max() => Assert.AreEqual(100f, HealRules.MeatHeal(1000f), 1e-4f);

    // 2026-12-11 (usuário): Banquete do Ceifador cura NA HORA ao matar (2/3/4/5/6%), no máximo 1x por segundo —
    // diferente do Pacto Carmesim (regeneração ao acertar).
    [Test]
    public void Reaper_heals_instantly_once_per_second()
    {
        Assert.AreEqual(0.02f, HealRules.ReaperPercent(1), 1e-6f);
        Assert.AreEqual(0.06f, HealRules.ReaperPercent(5), 1e-6f);
        Assert.AreEqual(1f, HealRules.ReaperCooldown, 1e-6f);
        Assert.IsTrue(HealRules.ReaperReady(0f));
        Assert.IsFalse(HealRules.ReaperReady(0.3f));
    }
}
