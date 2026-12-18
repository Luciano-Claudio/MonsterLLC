using NUnit.Framework;

// Rework do Barbarian (2026-12-12): Terremoto tank (Rachadura que prende + couraça) × Lâminas Despertas (espadas).
public class BarbarianSpecRulesTests
{
    [Test] public void Crack_slow_half_capped_boss_half()
    {
        Assert.AreEqual(0.5f, BarbarianSpecRules.SlowFraction(0f, false), 1e-4f);
        Assert.AreEqual(0.8f, BarbarianSpecRules.SlowFraction(0.3f, false), 1e-4f);
        Assert.AreEqual(0.8f, BarbarianSpecRules.SlowFraction(0.6f, false), 1e-4f);
        Assert.AreEqual(0.25f, BarbarianSpecRules.SlowFraction(0f, true), 1e-4f);
        Assert.AreEqual(0.4f, BarbarianSpecRules.SlowFraction(0.3f, true), 1e-4f);
    }

    [Test] public void Stone_skin_percent() => Assert.AreEqual(20f, BarbarianSpecRules.StoneSkinPercent(0.2f), 1e-3f);

    [Test] public void Blade_damage() => Assert.AreEqual(2f, BarbarianSpecRules.BladeDamage(1f), 1e-4f);
    // Lâminas Despertas ranged (2026-12-18): espada arremessada acerta 1 + cartas + loja; Fúria = voa 2x mais rápido.
    [Test] public void Sword_hits_start_at_one()
    {
        Assert.AreEqual(1, BarbarianSpecRules.SwordHits(0f, 0));
        Assert.AreEqual(4, BarbarianSpecRules.SwordHits(2f, 1));
    }
    [Test] public void Sword_faster_in_fury() => Assert.AreEqual(2f * BarbarianSpecRules.SwordSpeed(false), BarbarianSpecRules.SwordSpeed(true), 1e-4f);
    // Ranged: a Fúria não espera monstro colado — sai com chefe na tela ou 5+ na tela.
    [Test] public void Blades_fury_by_screen()
    {
        Assert.IsTrue(AutoPlayRules.BarbarianBladesWantsFury(5, false));
        Assert.IsFalse(AutoPlayRules.BarbarianBladesWantsFury(4, false));
        Assert.IsTrue(AutoPlayRules.BarbarianBladesWantsFury(0, true));
    }

    // Tempestade de Espadas (Ultimate do Lâminas, 2026-12-18): leque de 5 espadas teleguiadas, 3 acertos cada;
    // Thunder Storm = +espadas; Espada Ricocheteante e Força Bárbara = +acertos.
    [Test] public void Storm_swords_start_at_five()
    {
        Assert.AreEqual(5, BarbarianSpecRules.StormSwords(0f));
        Assert.AreEqual(8, BarbarianSpecRules.StormSwords(3f));
    }

    [Test] public void Storm_hits_start_at_three()
    {
        Assert.AreEqual(3, BarbarianSpecRules.StormHits(0f, 0));
        Assert.AreEqual(6, BarbarianSpecRules.StormHits(2f, 1));
    }
}
