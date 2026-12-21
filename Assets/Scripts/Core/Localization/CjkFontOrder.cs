using System;
using System.Collections.Generic;

// Chinês e japonês usam os mesmos códigos Unicode para caracteres DESENHADOS de jeito diferente (直, 骨, 画...).
// O TextMeshPro fica com a primeira fonte da lista que tem o caractere, então quem vem antes depende do idioma:
// japonês = Noto Sans JP primeiro; os outros = Noto Sans SC primeiro.
public static class CjkFontOrder
{
    public const string Chinese = "NotoSansSC";
    public const string Japanese = "NotoSansJP";

    public static string PreferredFor(string localeCode) =>
        localeCode != null && localeCode.StartsWith("ja", StringComparison.OrdinalIgnoreCase) ? Japanese : Chinese;

    // Troca a chinesa e a japonesa de lugar se estiverem na ordem errada; as outras fontes não saem do lugar.
    // Devolve true se mudou alguma coisa.
    public static bool Arrange<T>(IList<T> fonts, Func<T, string> nameOf, string localeCode)
    {
        if (fonts == null) return false;
        string preferred = PreferredFor(localeCode), other = preferred == Japanese ? Chinese : Japanese;
        int p = IndexOf(fonts, nameOf, preferred), o = IndexOf(fonts, nameOf, other);
        if (p < 0 || o < 0 || p < o) return false;
        (fonts[p], fonts[o]) = (fonts[o], fonts[p]);
        return true;
    }

    private static int IndexOf<T>(IList<T> fonts, Func<T, string> nameOf, string prefix)
    {
        for (int i = 0; i < fonts.Count; i++)
        {
            string name = fonts[i] == null ? null : nameOf(fonts[i]);
            if (name != null && name.StartsWith(prefix, StringComparison.Ordinal)) return i;
        }
        return -1;
    }
}
