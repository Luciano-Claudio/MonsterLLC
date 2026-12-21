using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

// Põe a fonte certa (chinesa ou japonesa) na frente quando o idioma muda — regra em CjkFontOrder. Roda sozinho.
public static class CjkFontSwitcher
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged; // antes dos textos, que se inscrevem depois
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded; // a cena nova pode trazer uma fonte que ainda não estava carregada
        Application.quitting -= Restore;
        Application.quitting += Restore; // no Editor o asset fica na memória: volta à ordem do disco
    }

    private static void HandleLocaleChanged(Locale locale) => Apply(locale != null ? locale.Identifier.Code : null);

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => HandleLocaleChanged(
        LocalizationSettings.HasSettings && LocalizationSettings.InitializationOperation.IsDone ? LocalizationSettings.SelectedLocale : null);

    private static void Restore() => Apply(null);

    private static void Apply(string localeCode)
    {
        bool changed = false;
        foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (!CjkFontOrder.Arrange(font.fallbackFontAssetTable, f => f.name, localeCode)) continue;
            font.ReadFontAssetDefinition(); // o TMP guarda o caractere já encontrado: sem isto ele continua com a fonte antiga
            changed = true;
        }
        if (!changed) return;
        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            text.havePropertiesChanged = true;
            text.SetAllDirty();
        }
    }
}
