using System;
using System.Globalization;

// Número com casa decimal que aparece pro jogador: ponto ou vírgula conforme o idioma do JOGO (nunca o do Windows).
// Só pra texto de tela — save e leitura de valores continuam no InvariantCulture.
public static class NumberText
{
    private static readonly string[] CommaLanguages = { "pt", "fr", "de", "it", "ru" };

    // Quem sabe o idioma atual é o Loc; null (testes, Editor parado) = ponto.
    public static Func<bool> UsesComma;

    public static bool LocaleUsesComma(string code) =>
        !string.IsNullOrEmpty(code) && Array.IndexOf(CommaLanguages, code.Split('-', '_')[0].ToLowerInvariant()) >= 0;

    public static string Format(double value, string format)
    {
        string s = value.ToString(format, CultureInfo.InvariantCulture);
        return s.IndexOf('.') >= 0 && UsesComma != null && UsesComma() ? s.Replace('.', ',') : s;
    }

    // float separado: passar por double mudaria o arredondamento (0.15f vira 0.150000006).
    public static string Format(float value, string format)
    {
        string s = value.ToString(format, CultureInfo.InvariantCulture);
        return s.IndexOf('.') >= 0 && UsesComma != null && UsesComma() ? s.Replace('.', ',') : s;
    }
}
