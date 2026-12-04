using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 2026-12-04 — bloco "Theme" (Main Menu e Settings > Display). Cada Toggle filho direto é ligado ao tema
// com o MESMO NOME do GameObject (= nome da pasta em UI_On_Game). Tema novo: duplicar um toggle e
// renomear. Toggle sem pasta correspondente fica desativado, com aviso no console.
public class UIThemeToggles : MonoBehaviour
{
    private readonly List<(Toggle toggle, string theme)> toggles = new();

    private void Awake()
    {
        foreach (Transform child in transform)
        {
            var toggle = child.GetComponent<Toggle>();
            if (toggle == null) continue;
            string theme = child.name;
            if (UITheme.Catalog == null || !UITheme.Catalog.Has(theme))
            {
                Debug.LogWarning($"[UITheme] toggle '{theme}' não tem pasta de tema em UI_On_Game — desativado.", toggle);
                toggle.interactable = false;
                continue;
            }
            toggles.Add((toggle, theme));
            toggle.onValueChanged.AddListener(on => OnToggle(toggle, theme, on));
        }
    }

    private void OnEnable()
    {
        UITheme.Changed += Sync;
        Sync(UITheme.Current);
    }

    private void OnDisable() => UITheme.Changed -= Sync;

    private void OnToggle(Toggle toggle, string theme, bool on)
    {
        if (on) UITheme.Set(theme);
        else if (UITheme.Current == theme) toggle.SetIsOnWithoutNotify(true); // clicar no já ligado não desliga
        Sync(UITheme.Current);
    }

    private void Sync(string current)
    {
        foreach (var (toggle, theme) in toggles) toggle.SetIsOnWithoutNotify(theme == current);
    }
}
