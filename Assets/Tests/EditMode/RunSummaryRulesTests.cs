using NUnit.Framework;

// D9.5 — tela "Resumo total" da morte: "Sobreviveu X dias" conta só os dias completos.
public class RunSummaryRulesTests
{
    [Test] public void DiedOnDay3_Survived2() => Assert.AreEqual(2, RunSummaryRules.DaysSurvived(3));
    [Test] public void DiedOnDay1_Survived0() => Assert.AreEqual(0, RunSummaryRules.DaysSurvived(1));
    [Test] public void InvalidDay_Survived0() => Assert.AreEqual(0, RunSummaryRules.DaysSurvived(0));

    // Etapas 1+2 — tempo sobrevivido no Resumo (mm:ss) e o resultado da run.
    [Test] public void Time_is_minutes_and_seconds() => Assert.AreEqual("12:05", RunSummaryRules.FormatTime(725.9f));
    [Test] public void Time_over_25_minutes_keeps_counting() => Assert.AreEqual("26:40", RunSummaryRules.FormatTime(1600f));
    [Test] public void Negative_time_is_zero() => Assert.AreEqual("00:00", RunSummaryRules.FormatTime(-3f));
    [Test] public void Result_text() { Assert.AreEqual("Victory", RunSummaryRules.ResultText(true)); Assert.AreEqual("Defeat", RunSummaryRules.ResultText(false)); }

    // 2026-12-04: GameOver_Painel/Victory_Painel mostram o gold coletado NA RUN ("Total: XG").
    [Test] public void Gold_text_uses_large_number_format()
    {
        Assert.AreEqual("0G", RunSummaryRules.GoldText(0));
        Assert.AreEqual("850G", RunSummaryRules.GoldText(850));
        Assert.AreEqual("1.5kG", RunSummaryRules.GoldText(1500));
    }

    [TearDown] public void ClearRunGold() => RunGold.Reset();

    [Test] public void Run_gold_counts_only_this_run()
    {
        RunGold.Reset();
        RunGold.Add(30);
        RunGold.Add(12);
        RunGold.Add(0);
        RunGold.Add(-5);
        Assert.AreEqual(42, RunGold.Amount);
        RunGold.Reset();
        Assert.AreEqual(0, RunGold.Amount, "run nova começa do zero");
    }

    // Resumo completo: linhas de uma aba (maior primeiro), % somando 100 e barra relativa à maior.
    [Test]
    public void Shares_are_ranked_sum_100_and_bar_relative_to_top()
    {
        var map = new System.Collections.Generic.Dictionary<string, double> { { "a", 10 }, { "b", 30 }, { "c", 10 } };
        var rows = RunSummaryRules.Shares(map);
        Assert.AreEqual(3, rows.Count);
        Assert.AreEqual("b", rows[0].Id);
        int sum = 0; foreach (var r in rows) sum += r.Percent;
        Assert.AreEqual(100, sum);
        Assert.AreEqual(1f, rows[0].Bar, 1e-4f);
        Assert.AreEqual(1f / 3f, rows[1].Bar, 1e-4f);
    }

    [Test]
    public void Shares_of_nothing_is_empty()
    {
        Assert.AreEqual(0, RunSummaryRules.Shares(new System.Collections.Generic.Dictionary<string, double>()).Count);
        Assert.AreEqual(0, RunSummaryRules.Shares(new System.Collections.Generic.Dictionary<string, double> { { "a", 0 } }).Count, "zero não vira linha");
    }

    [Test]
    public void Dps_is_zero_without_time()
    {
        Assert.AreEqual(0.0, RunSummaryRules.PerSecond(500, 0f), 1e-9);
        Assert.AreEqual(5.0, RunSummaryRules.PerSecond(500, 100f), 1e-9);
    }

    // Feedback 2026-12-10: popup da carta no resumo usa o nível que ela chegou na run (o herói já sumiu na morte).
    [Test] public void Card_source_id_gives_card_id()
    {
        Assert.AreEqual("item_x", RunSummaryRules.CardIdOf(StatSource.Card("item_x")));
        Assert.IsNull(RunSummaryRules.CardIdOf("skill:0"));
        Assert.IsNull(RunSummaryRules.CardIdOf(null));
    }

    [Test] public void Picked_level_is_the_last_level_reached()
    {
        RunStats.Reset();
        RunStats.AddCardPick("item_x", 1, 30f);
        RunStats.AddCardPick("item_x", 3, 300f);
        Assert.AreEqual(3, RunSummaryRules.PickedLevel(RunStats.CardPicks, "item_x"));
        Assert.AreEqual(1, RunSummaryRules.PickedLevel(RunStats.CardPicks, "item_never_picked"));
        RunStats.Reset();
    }
}
