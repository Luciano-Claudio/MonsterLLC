using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

// Idioma que a pessoa escolheu na lista das configurações (LanguageSelector); sem escolha = null, e vale o do computador.
// Lê direto do KeyValueStore: no navegador a escolha fica no localStorage e sobrevive à build nova.
// Não é o PlayerPrefLocaleSelector do Unity porque ele grava também o idioma achado sozinho na 1ª abertura.
[Serializable]
public class ChosenLocaleSelector : IStartupLocaleSelector
{
    public Locale GetStartupLocale(ILocalesProvider availableLocales)
    {
        string code = KeyValueStore.GetPrefString(LanguageSelector.PlayerPrefsKey, null);
        return string.IsNullOrEmpty(code) ? null : availableLocales.GetLocale(code);
    }
}
