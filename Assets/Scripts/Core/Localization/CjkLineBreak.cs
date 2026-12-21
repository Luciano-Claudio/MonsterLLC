using System;
using System.Text.RegularExpressions;

// O TextMeshPro quebra a linha entre quaisquer dois caracteres japoneses/chineses: parte palavras em katakana no meio
// (クールダウ/ン) e deixa "（" sozinho no fim da linha. <nobr> segura esses trechos juntos, sem mexer na tradução.
public static class CjkLineBreak
{
    private const string Opening = "[（「『]";
    private static readonly Regex JapaneseRun = new(Opening + "?[ァ-ヴー]{3,}|" + Opening + "[ぁ-ヿ一-鿿]", RegexOptions.CultureInvariant);
    private static readonly Regex ChineseRun = new(Opening + "[一-鿿]", RegexOptions.CultureInvariant);

    public static string Glue(string text, string localeCode)
    {
        if (string.IsNullOrEmpty(text) || localeCode == null) return text;
        var run = localeCode.StartsWith("ja", StringComparison.OrdinalIgnoreCase) ? JapaneseRun
            : localeCode.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? ChineseRun : null;
        return run == null ? text : run.Replace(text, "<nobr>$0</nobr>");
    }
}
