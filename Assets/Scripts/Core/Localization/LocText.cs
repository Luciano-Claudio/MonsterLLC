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

    // Chave estável a partir do texto em inglês: "Choose a card!" -> "txt.choose_a_card". Tags de rich text e
    // símbolos saem; no máximo 40 caracteres depois do prefixo. Textos iguais dividem a mesma chave.
    public static string KeyFor(string prefix, string english)
    {
        string plain = Regex.Replace(english ?? "", "<[^>]+>", " ").ToLowerInvariant();
        plain = Regex.Replace(plain, "[^a-z0-9]+", "_").Trim('_');
        if (plain.Length > 40) plain = plain.Substring(0, 40).TrimEnd('_');
        return prefix + "." + (plain.Length > 0 ? plain : "empty");
    }

    // Pelo menos 2 letras? Número/símbolo ("4.1k", "00:00", "90/90") e tecla solta ("Q") não são traduzidos.
    public static bool HasLetters(string text) =>
        !string.IsNullOrEmpty(text) && Regex.Matches(Regex.Replace(text, "<[^>]+>", ""), @"\p{L}").Count >= 2;

    public static bool SamePlaceholders(string english, string translated)
    {
        var a = Placeholders(english);
        var b = Placeholders(translated);
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}
