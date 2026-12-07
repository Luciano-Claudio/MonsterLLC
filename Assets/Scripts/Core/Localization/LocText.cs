using System.Collections.Generic;
using System.Text.RegularExpressions;

// Tradução, Fase 0 (docs/superpowers/plans/2026-12-07-traducao.md) — regras puras do texto traduzido.
// - Tradução faltando nunca mostra a chave crua: cai no inglês.
// - Os números das cartas ficam fora do texto ({0}, {1}...): todo idioma tem que ter os mesmos marcadores do
//   inglês (a ordem pode mudar), senão string.Format quebra ou some um valor.
public static class LocText
{
    public static string OrFallback(string translated, string english) =>
        string.IsNullOrWhiteSpace(translated) ? english : translated;

    private static readonly Regex Marker = new Regex(@"\{(\d+)(?:[,:][^}]*)?\}");

    // Índices distintos dos marcadores {n} (com ou sem formato, ex.: {0:0.#}), em ordem crescente.
    public static int[] Placeholders(string text)
    {
        var set = new SortedSet<int>();
        if (!string.IsNullOrEmpty(text))
            foreach (Match m in Marker.Matches(text)) set.Add(int.Parse(m.Groups[1].Value));
        var result = new int[set.Count];
        set.CopyTo(result);
        return result;
    }

    public static bool SamePlaceholders(string english, string translated)
    {
        var a = Placeholders(english);
        var b = Placeholders(translated);
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}
