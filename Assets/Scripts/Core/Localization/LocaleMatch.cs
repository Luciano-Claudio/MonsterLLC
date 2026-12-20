using System;
using System.Collections.Generic;

// Qual idioma do jogo combina com o do computador: o código exato primeiro, depois a mesma língua de qualquer país
// ("es-MX" → "es", "pt" ou "pt-PT" → "pt-BR"). Nada combina = null (quem chama cai no inglês).
public static class LocaleMatch
{
    public static string Pick(string system, IEnumerable<string> available)
    {
        if (string.IsNullOrEmpty(system) || available == null) return null;
        string sameLanguage = null;
        foreach (var code in available)
        {
            if (string.Equals(code, system, StringComparison.OrdinalIgnoreCase)) return code;
            if (sameLanguage == null && string.Equals(Language(code), Language(system), StringComparison.OrdinalIgnoreCase)) sameLanguage = code;
        }
        return sameLanguage;
    }

    private static string Language(string code) => code.Split('-', '_')[0];
}
