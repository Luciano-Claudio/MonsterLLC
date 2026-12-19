using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI fase 2 (2026-12-18, docs/superpowers/specs/2026-12-18-ui-fase2-selecao-loading-design.md): painel fixo à
// direita da escolha de herói e de mapa — substitui o popup de hover. Os cards avisam aqui quando o mouse passa
// ou o controle foca (HeroCardHoverUI/WorldCardHoverUI). Filhos achados pelo nome: Portrait (fundo do card),
// Portrait/Icon (herói por cima; mapa não tem), Name, Stats, Body.
public class MenuDetailPanelUI : MonoBehaviour
{
    private Image portrait, portraitIcon;
    private TMP_Text nameText, statsText, bodyText;
    private bool wired;

    // Quem preencheu por último. O idioma (pt-BR) pode terminar de carregar depois que a tela abre — os rótulos da
    // cena se atualizam sozinhos (LocalizedStaticText); o painel refaz o texto pelo mesmo gatilho.
    public System.Action LastPresenter { get; set; }

    private void OnEnable()
    {
        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        var init = UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation;
        if (!init.IsDone) init.Completed += _ => Refresh();
    }

    private void OnDisable() => UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;

    private void HandleLocaleChanged(UnityEngine.Localization.Locale _)
    {
        var init = UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation;
        if (init.IsDone) Refresh(); else init.Completed += _ => Refresh();
    }

    private void Refresh() { if (this != null && isActiveAndEnabled) LastPresenter?.Invoke(); }

    private void Wire()
    {
        if (wired) return;
        wired = true;
        portrait = transform.Find("Portrait")?.GetComponent<Image>();
        portraitIcon = transform.Find("Portrait/Icon")?.GetComponent<Image>();
        nameText = transform.Find("Name")?.GetComponent<TMP_Text>();
        statsText = transform.Find("Stats")?.GetComponent<TMP_Text>();
        bodyText = transform.Find("Body")?.GetComponent<TMP_Text>();
    }

    public void Show(Sprite cardImage, Sprite icon, string title, string stats, string body)
    {
        Wire();
        if (portrait != null) { portrait.sprite = cardImage; portrait.enabled = cardImage != null; }
        if (portraitIcon != null) { portraitIcon.sprite = icon; portraitIcon.enabled = icon != null; }
        if (nameText != null) nameText.text = title;
        if (statsText != null) { statsText.text = stats ?? ""; statsText.gameObject.SetActive(!string.IsNullOrEmpty(stats)); }
        if (bodyText != null) bodyText.text = body ?? "";
    }
}
