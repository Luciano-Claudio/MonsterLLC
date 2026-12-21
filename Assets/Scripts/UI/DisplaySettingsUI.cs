using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

// 2026-12-04 — aba Display das configurações: Settings/Display/Viewport/Content/{Brightness, Contrast, Saturation,
// Camera-Max_Zoom_Out}/{Slider,Value}, {V-Sync,Max_FPS,Fullscreen}/<nome>_Dropdown e Reset_Default — mesma estrutura
// no Main_Menu e na _TestScene. Adicionado sozinho pelo SettingsTabsUI; acha tudo por nome (igual SoundSettingsUI).
// O bloco Theme tem o próprio componente (UIThemeToggles) e o Reset Default não mexe nele.
public class DisplaySettingsUI : MonoBehaviour
{
    private struct SliderRow { public Slider slider; public TMP_Text label; public DisplayOption option; }

    private SliderRow[] sliders;
    private float[] zoomSteps = { DisplayRules.ZoomDefault };
    private TMP_Dropdown screenMode, vsync, fps;
    private bool refreshing;

    private void Awake()
    {
        var content = transform.Find("Viewport/Content");
        if (content == null) content = transform;

        sliders = new[]
        {
            Row(content, "Brightness", DisplayOption.Brightness, DisplayRules.BrightnessMin, DisplayRules.BrightnessMax),
            Row(content, "Contrast", DisplayOption.Contrast, DisplayRules.ContrastMin, DisplayRules.ContrastMax),
            Row(content, "Saturation", DisplayOption.Saturation, DisplayRules.SaturationMin, DisplayRules.SaturationMax),
            Row(content, "Camera-Max_Zoom_Out", DisplayOption.Zoom, DisplayRules.ZoomMin, DisplayRules.ZoomMax),
        };

        screenMode = Dropdown(content, "Fullscreen/Fullscreen_Dropdown", DisplayRules.ScreenModeLabels, DisplayOption.ScreenMode);
        // No navegador o modo de tela não faz nada (DisplaySettingsApplier ignora): esconde a linha.
        if (Application.platform == RuntimePlatform.WebGLPlayer) content.Find("Fullscreen")?.gameObject.SetActive(false);
        vsync = Dropdown(content, "V-Sync/V-Sync_Dropdown", DisplayRules.VSyncLabels, DisplayOption.VSync);
        fps = Dropdown(content, "Max_FPS/Max_FPS_Dropdown", DisplayRules.FpsLabels, DisplayOption.FpsIndex);

        var reset = content.Find("Reset_Default");
        var button = reset != null ? reset.GetComponent<Button>() : null;
        if (button != null) button.onClick.AddListener(() => { DisplaySettings.ResetDefaults(); Refresh(); });
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        RefreshLabelsWhenLocaleReady();
    }

    private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;

    // O seletor de idioma fica nesta mesma janela: as opções dos dropdowns acompanham a troca.
    private void HandleLocaleChanged(Locale _) => RefreshLabelsWhenLocaleReady();

    private void RefreshLabelsWhenLocaleReady()
    {
        RefreshLabels();
        var init = LocalizationSettings.InitializationOperation;
        if (!init.IsDone) init.Completed += _ => { if (this != null && isActiveAndEnabled) RefreshLabels(); };
    }

    private void RefreshLabels()
    {
        Translate(screenMode, DisplayRules.ScreenModeLabels);
        Translate(vsync, DisplayRules.VSyncLabels);
        Translate(fps, DisplayRules.FpsLabels);
        Refresh(); // valores dos sliders: ponto ou vírgula
    }

    private static void Translate(TMP_Dropdown d, LocString[] labels)
    {
        if (d == null) return;
        for (int i = 0; i < labels.Length; i++) d.options[i].text = Loc.Ui(labels[i]);
        d.RefreshShownValue();
    }

    // "PANTALLA COMPLETA" não cabe no tamanho da cena: encolhe só o que precisar.
    private static void ShrinkToFit(TMP_Text t)
    {
        if (t == null || t.enableAutoSizing) return;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = Mathf.Min(t.fontSizeMin, t.fontSize);
        t.enableAutoSizing = true;
    }

    private SliderRow Row(Transform content, string name, DisplayOption option, float min, float max)
    {
        var row = content.Find(name);
        var r = new SliderRow
        {
            option = option,
            slider = row != null ? row.Find("Slider")?.GetComponent<Slider>() : null,
            label = row != null ? row.Find("Value")?.GetComponent<TMP_Text>() : null,
        };
        if (r.slider != null && option == DisplayOption.Zoom)
        {
            // Zoom: o slider anda pelos ÍNDICES dos degraus pixel perfect do monitor atual (estala, sem área morta).
            r.slider.wholeNumbers = true;
            r.slider.onValueChanged.AddListener(i =>
            {
                if (refreshing) return;
                float size = zoomSteps[Mathf.Clamp(Mathf.RoundToInt(i), 0, zoomSteps.Length - 1)];
                DisplaySettings.Set(option, size);
                SetLabel(r, size);
            });
        }
        else if (r.slider != null)
        {
            r.slider.minValue = min;
            r.slider.maxValue = max;
            r.slider.wholeNumbers = false;
            r.slider.onValueChanged.AddListener(v =>
            {
                if (refreshing) return;
                DisplaySettings.Set(option, v);
                SetLabel(r, v);
            });
        }
        return r;
    }

    private TMP_Dropdown Dropdown(Transform content, string path, LocString[] labels, DisplayOption option)
    {
        var t = content.Find(path);
        var d = t != null ? t.GetComponent<TMP_Dropdown>() : null;
        if (d == null) return null;
        d.ClearOptions();
        d.AddOptions(new System.Collections.Generic.List<string>(System.Array.ConvertAll(labels, l => l.English)));
        ShrinkToFit(d.captionText);
        ShrinkToFit(d.itemText);
        d.onValueChanged.AddListener(i =>
        {
            if (refreshing) return;
            DisplaySettings.Set(option, i);
            UpdateFpsInteractable();
        });
        return d;
    }

    private void Refresh()
    {
        if (sliders == null) return;
        refreshing = true;
        zoomSteps = DisplaySettingsApplier.ZoomSteps(); // a resolução pode ter mudado desde a última vez
        foreach (var r in sliders)
        {
            float v = DisplaySettings.Get(r.option);
            if (r.option == DisplayOption.Zoom)
            {
                int index = DisplayRules.NearestStep(zoomSteps, v);
                if (r.slider != null)
                {
                    r.slider.minValue = 0;
                    r.slider.maxValue = Mathf.Max(0, zoomSteps.Length - 1);
                    r.slider.interactable = zoomSteps.Length > 1;
                    r.slider.SetValueWithoutNotify(index);
                }
                SetLabel(r, zoomSteps[index]);
                continue;
            }
            if (r.slider != null) r.slider.SetValueWithoutNotify(v);
            SetLabel(r, v);
        }
        if (screenMode != null) screenMode.SetValueWithoutNotify(DisplaySettings.GetInt(DisplayOption.ScreenMode));
        if (vsync != null) vsync.SetValueWithoutNotify(DisplaySettings.GetInt(DisplayOption.VSync));
        if (fps != null) fps.SetValueWithoutNotify(DisplaySettings.GetInt(DisplayOption.FpsIndex));
        UpdateFpsInteractable();
        refreshing = false;
    }

    // V-Sync ligado = o Unity ignora o Max FPS; o dropdown fica apagado pra não parecer quebrado.
    private void UpdateFpsInteractable()
    {
        if (fps != null) fps.interactable = DisplaySettings.GetInt(DisplayOption.VSync) == 0;
    }

    // Zoom já chega aqui como o tamanho REAL do degrau; o resto mostra o próprio valor.
    private static void SetLabel(SliderRow r, float v)
    {
        if (r.label != null) r.label.text = DisplayRules.Label(v);
    }
}
