using UnityEngine;

// D9.5 — tela "Resumo total" da morte (decisão do usuário, 2026-11-21): "Sobreviveu X dias" conta
// só os dias completos — morreu no dia 3, sobreviveu 2; no dia 1, 0.
public static class RunSummaryRules
{
    public static int DaysSurvived(int dayOfDeath) => Mathf.Max(0, dayOfDeath - 1);

    // Etapas 1+2 — tempo sobrevivido (mm:ss, segundos inteiros) e o resultado da run.
    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    public static string ResultText(bool victory, System.Func<LocString, string> tr = null) => (victory ? UiStrings.SummaryVictory : UiStrings.SummaryDefeat).In(tr);

    // 2026-12-04: "Total: XG" — gold coletado na run, no mesmo formato do indicador de gold.
    public static string GoldText(long gold) => LargeNumberFormatter.Format(gold) + "G";

    // Resumo completo (feedback alpha 0.3): uma linha por fonte, maior primeiro, % somando 100 (maior resto)
    // e barra relativa à maior (1 = a maior). Fontes com 0 não viram linha.
    public struct Share { public string Id; public double Value; public int Percent; public float Bar; }

    public static System.Collections.Generic.List<Share> Shares(System.Collections.Generic.IReadOnlyDictionary<string, double> values)
    {
        var positive = new System.Collections.Generic.Dictionary<string, double>();
        foreach (var kv in values) if (kv.Value > 0) positive[kv.Key] = kv.Value;
        var ranked = RunStatsRules.Ranked(positive);
        var list = new System.Collections.Generic.List<double>();
        foreach (var r in ranked) list.Add(r.Value);
        var pct = RunStatsRules.Percents(list);
        var rows = new System.Collections.Generic.List<Share>();
        double top = ranked.Count > 0 ? ranked[0].Value : 0;
        for (int i = 0; i < ranked.Count; i++)
            rows.Add(new Share { Id = ranked[i].Key, Value = ranked[i].Value, Percent = pct[i], Bar = top > 0 ? (float)(ranked[i].Value / top) : 0f });
        return rows;
    }

    public static double PerSecond(double total, float seconds) => seconds > 0f ? total / seconds : 0;

    // Fonte "card:<id>" -> id da carta (null se a fonte não é carta). Ícone e popup das linhas do resumo.
    public static string CardIdOf(string sourceId) =>
        sourceId != null && sourceId.StartsWith("card:") ? sourceId.Substring(5) : null;

    // Nível que a carta chegou na run (1 se não está nos picks — ex.: carta dada sem escolha).
    public static int PickedLevel(System.Collections.Generic.IReadOnlyList<RunStats.CardPick> picks, string cardId)
    {
        if (picks != null)
            foreach (var p in picks) if (p.Id == cardId) return Mathf.Max(1, p.Level);
        return 1;
    }
}
