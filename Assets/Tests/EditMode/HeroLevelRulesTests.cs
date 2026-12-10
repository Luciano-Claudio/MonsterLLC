using NUnit.Framework;

// Etapas 1+2 — curva de nível até 60 (spec 6.2): 1º nível em 15 XP; o 40 tem que ser bem possível
// até o minuto 25 (~3.400 XP acumulados); o 60 é só pra quem quebra o jogo (~15.000). Subir de
// nível não dá status — só abre as cartas.
public class HeroLevelRulesTests
{
    [Test] public void First_level_costs_5() => Assert.AreEqual(5, HeroLevelRules.XpToNext(1)); // pedido do usuário (2026-11-25): 15 era alto demais
    // Alpha (2026-12-06): o amigo morria na 1ª/2ª noite (min 1-3) com nível 2-3 — começo bem mais barato.
    [Test] public void Level_2_costs_5() => Assert.AreEqual(5, HeroLevelRules.XpToNext(2));
    [Test] public void Levels_3_and_4_cost_10() { Assert.AreEqual(10, HeroLevelRules.XpToNext(3)); Assert.AreEqual(10, HeroLevelRules.XpToNext(4)); }
    [Test] public void From_level_5_costs_5_times_level_minus_2() { Assert.AreEqual(15, HeroLevelRules.XpToNext(5)); Assert.AreEqual(210, HeroLevelRules.XpToNext(44)); }
    [Test] public void Steep_tail_from_45_is_unchanged() => Assert.AreEqual(260, HeroLevelRules.XpToNext(45));

    // Pedido do usuário (2026-11-25): só múltiplos de 5, e cada nível mais caro que o anterior.
    [Test]
    public void Every_cost_is_a_multiple_of_5_and_strictly_increasing()
    {
        long prev = 0;
        for (int l = 1; l < 60; l++)
        {
            long xp = HeroLevelRules.XpToNext(l);
            Assert.AreEqual(0, xp % 5, "nível " + l);
            if (l > 4) Assert.Greater(xp, prev, "nível " + l); // 1-2 e 3-4 empatam de propósito (começo)
            else Assert.GreaterOrEqual(xp, prev, "nível " + l);
            prev = xp;
        }
    }
    [Test] public void Level_40_costs_190() => Assert.AreEqual(190, HeroLevelRules.XpToNext(40));
    [Test] public void Level_59_costs_1495() => Assert.AreEqual(1495, HeroLevelRules.XpToNext(59));
    // 2026-12-10 (usuário): sem nível máximo. Do 60 em diante, cada nível custa +30% do anterior
    // (arredondado PRA CIMA no múltiplo de 5): 1495 × 1,3 = 1943,5 -> 1945; 1945 × 1,3 = 2528,5 -> 2530.
    [Test] public void Level_60_costs_30_percent_more_than_59() => Assert.AreEqual(1945, HeroLevelRules.XpToNext(60));
    [Test] public void Level_61_costs_30_percent_more_than_60() => Assert.AreEqual(2530, HeroLevelRules.XpToNext(61));

    [Test]
    public void Past_60_every_cost_is_a_multiple_of_5_and_about_30_percent_more()
    {
        for (int l = 60; l < 90; l++)
        {
            long prev = HeroLevelRules.XpToNext(l - 1), xp = HeroLevelRules.XpToNext(l);
            Assert.AreEqual(0, xp % 5, "nível " + l);
            Assert.GreaterOrEqual(xp, prev * 1.3, "nível " + l);
            Assert.Less(xp, prev * 1.3 + 5, "nível " + l);
        }
    }

    [Test] public void Very_high_levels_never_overflow() => Assert.Greater(HeroLevelRules.XpToNext(500), 0);

    [Test]
    public void Cumulative_xp_to_40_and_to_60()
    {
        long to40 = 0, to60 = 0;
        for (int l = 1; l <= 59; l++)
        {
            if (l <= 39) to40 += HeroLevelRules.XpToNext(l);
            to60 += HeroLevelRules.XpToNext(l);
        }
        Assert.AreEqual(3530, to40);
        Assert.AreEqual(15340, to60);
    }

    [Test]
    public void One_level_up()
    {
        var r = HeroLevelRules.AddXp(1, 0, 5);
        Assert.AreEqual(2, r.level);
        Assert.AreEqual(0, r.xpIntoLevel);
        Assert.AreEqual(1, r.levelsGained);
    }

    // Review Focus 1 — várias gemas de uma vez sobem vários níveis.
    [Test]
    public void Several_levels_at_once()
    {
        var r = HeroLevelRules.AddXp(1, 0, 5 + 5 + 3);
        Assert.AreEqual(3, r.level);
        Assert.AreEqual(3, r.xpIntoLevel);
        Assert.AreEqual(2, r.levelsGained);
    }

    [Test]
    public void Level_60_keeps_leveling()
    {
        var r = HeroLevelRules.AddXp(60, 0, 1945 + 2530 + 7);
        Assert.AreEqual(62, r.level);
        Assert.AreEqual(7, r.xpIntoLevel);
        Assert.AreEqual(2, r.levelsGained);
    }
}
