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
// - o idioma salvo é aplicado na INICIALIZAÇÃO pelo PlayerPrefLocaleSelector do Localization Settings (mesma
//   chave daqui) — antes só valia quando o painel de Settings abria;
// - o Pseudo-Locale (texto esticado/acentuado pra achar o que falta traduzir) só aparece no Editor e nunca é salvo.
public class LanguageSelector : MonoBehaviour
{
    public const string PlayerPrefsKey = "language_locale_code";

    // Pacote alpha 0.2: no navegador o PlayerPrefs some com a build nova. Antes da 1ª cena, devolve pro
    // PlayerPrefLocaleSelector do Localization o idioma guardado no localStorage.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RestoreLanguageFromBrowserStorage()
    {
        if (!KeyValueStore.UsesBrowserStorage) return;
        string code = KeyValueStore.GetPrefString(PlayerPrefsKey, null);
        if (string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(PlayerPrefs.GetString(PlayerPrefsKey, ""))) return;
        PlayerPrefs.SetString(PlayerPrefsKey, code);
        PlayerPrefs.Save();
    }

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
            bool pseudo = locale is PseudoLocale;
            if (pseudo && !Application.isEditor) continue;
            if (locale == LocalizationSettings.SelectedLocale) selectedIndex = shown.Count;
            shown.Add(locale);
            if (pseudo) { options.Add("Pseudo (teste)"); continue; }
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
            PlayerPrefs.SetString(PlayerPrefsKey, locale.Identifier.Code); // lido pelo PlayerPrefLocaleSelector
            KeyValueStore.SetPrefString(PlayerPrefsKey, locale.Identifier.Code); // navegador: sobrevive à build nova
            KeyValueStore.SavePrefs();
        }
    }
}
