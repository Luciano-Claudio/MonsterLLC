using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;

// Liga o Language_Dropdown (Settings/Header, Main_Menu e _TestScene) ao idioma real do jogo —
// GDD Seção 1 (Sistema de Tradução). Populado em runtime a partir das Locales cadastradas no
// LocalizationSettings, não hardcoded, pra não precisar mexer aqui a cada idioma novo.
// Tradução, Fase 0 (docs/superpowers/plans/2026-12-07-traducao.md):
// - o idioma salvo é aplicado na INICIALIZAÇÃO pelo ChosenLocaleSelector do Localization Settings (mesma
//   chave daqui) — antes só valia quando o painel de Settings abria;
// - o Pseudo-Locale (texto esticado/acentuado pra achar o que falta traduzir) não aparece na lista (2026-12-09).
public class LanguageSelector : MonoBehaviour
{
    public const string PlayerPrefsKey = "language_locale_code";

    private TMP_Dropdown dropdown;
    private readonly List<Locale> shown = new List<Locale>();

    private void Awake()
    {
        dropdown = GetComponent<TMP_Dropdown>();
        PopulateOptions();
        dropdown.onValueChanged.AddListener(HandleValueChanged);
    }

    private void OnEnable()
    {
        if (dropdown != null) PopulateOptions(); // idioma pode ter mudado com o painel fechado
    }

    private void PopulateOptions()
    {
        shown.Clear();
        var options = new List<string>();
        int selectedIndex = 0;

        foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
        {
            if (locale is PseudoLocale) continue; // 2026-12-09 (usuário): o "Pseudo (teste)" saiu da lista, nem no Editor
            if (locale == LocalizationSettings.SelectedLocale) selectedIndex = shown.Count;
            shown.Add(locale);
            // NativeName vem em minúscula em alguns idiomas ("português (Brasil)") — 1ª letra maiúscula.
            var culture = locale.Identifier.CultureInfo;
            options.Add(culture.TextInfo.ToUpper(culture.NativeName[0]) + culture.NativeName.Substring(1));
        }

        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        dropdown.SetValueWithoutNotify(selectedIndex); // não dispara HandleValueChanged de novo
    }

    private void HandleValueChanged(int index)
    {
        if (index < 0 || index >= shown.Count) return;
        var locale = shown[index];
        LocalizationSettings.SelectedLocale = locale;
        if (!(locale is PseudoLocale))
        {
            KeyValueStore.SetPrefString(PlayerPrefsKey, locale.Identifier.Code); // lido pelo ChosenLocaleSelector
            KeyValueStore.SavePrefs();
        }
    }
}
