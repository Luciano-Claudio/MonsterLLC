using NUnit.Framework;

// UI fase 3 (2026-12-18): o botão Build da pausa abre a janela do resumo com uma 1ª aba nova, Status (ficha do
// herói); as outras são as mesmas do fim da run, com os números da run até agora.
public class RunSummaryTabsLiveTests
{
    private static LocString Summary(int i) => i == 0 ? UiStrings.SummaryTabSummary : UiStrings.SummaryTabBuild;

    [Test] public void Live_has_one_more_tab() => Assert.AreEqual(7, LiveSummaryTabs.Count(6));
    [Test] public void Status_is_first() => Assert.AreEqual(UiStrings.SummaryTabStatus.Key, LiveSummaryTabs.Name(0, Summary).Key);
    [Test] public void Then_the_summary_tabs_shifted_by_one()
    {
        Assert.AreEqual(UiStrings.SummaryTabSummary.Key, LiveSummaryTabs.Name(1, Summary).Key);
        Assert.AreEqual(0, LiveSummaryTabs.SummaryTab(1));
        Assert.IsTrue(LiveSummaryTabs.IsStatus(0));
        Assert.IsFalse(LiveSummaryTabs.IsStatus(1));
    }

    [Test] public void Status_rows_are_the_sheet_translated()
    {
        var stats = new HeroStatValues { maxHealth = 100f, damage = 1f, critMultiplier = 2f, damageTaken = 1f, speed = 1f, area = 1f, cooldown = 1f, magnet = 1f, xp = 1f, gold = 1f };
        var rows = LiveSummaryTabs.StatusRows(stats, s => "T:" + s.Key);
        Assert.AreEqual(14, rows.Count);
        Assert.AreEqual("T:" + UiStrings.StatMaxHealth.Key, rows[0].name);
    }

    [Test] public void Status_without_hero_is_empty() => Assert.AreEqual(0, LiveSummaryTabs.StatusRows(null, null).Count);
}
