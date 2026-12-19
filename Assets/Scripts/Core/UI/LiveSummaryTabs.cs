using System.Collections.Generic;

// UI fase 3 (2026-12-18): o botão Build da pausa abre a janela do resumo (RunSummaryScreen.ShowLive) com uma aba a
// mais NA FRENTE — Status, a ficha do herói (HeroStatSheet). As outras são as do fim da run, deslocadas de 1.
public static class LiveSummaryTabs
{
    public static int Count(int summaryCount) => summaryCount + 1;
    public static bool IsStatus(int tab) => tab == 0;
    public static int SummaryTab(int tab) => tab - 1;
    public static LocString Name(int tab, System.Func<int, LocString> summaryName) =>
        IsStatus(tab) ? UiStrings.SummaryTabStatus : summaryName(SummaryTab(tab));

    // Sem herói = vazio (a tela mostra "—").
    public static List<(string name, string value)> StatusRows(HeroStatValues? stats, System.Func<LocString, string> tr)
    {
        var rows = new List<(string name, string value)>();
        if (stats == null) return rows;
        foreach (var (label, value) in HeroStatSheet.Rows(stats.Value)) rows.Add((label.In(tr), value));
        return rows;
    }
}
