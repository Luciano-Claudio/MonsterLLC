using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;

// Enquanto a pessoa não escolhe um idioma: o jogo abre no idioma do computador (ou do navegador). Fica no Localization Settings
// DEPOIS do ChosenLocaleSelector (a escolha da pessoa sempre ganha) e ANTES do inglês fixo.
// Não é o SystemLocaleSelector do Unity porque ele não liga "pt" (o que o navegador informa) a "pt-BR".
[Serializable]
public class ComputerLocaleSelector : IStartupLocaleSelector
{
    public Locale GetStartupLocale(ILocalesProvider availableLocales)
    {
        var codes = new List<string>();
        foreach (var l in availableLocales.Locales)
            if (l != null && !(l is PseudoLocale)) codes.Add(l.Identifier.Code);

        string code = null;
#if !UNITY_WEBGL || UNITY_EDITOR // no navegador a cultura do .NET não é a da pessoa: só vale o systemLanguage
        code = LocaleMatch.Pick(CultureInfo.CurrentUICulture.Name, codes);
#endif
        if (code == null && Application.systemLanguage != SystemLanguage.Unknown)
            code = LocaleMatch.Pick(new LocaleIdentifier(Application.systemLanguage).Code, codes);
        return code != null ? availableLocales.GetLocale(code) : null;
    }
}
