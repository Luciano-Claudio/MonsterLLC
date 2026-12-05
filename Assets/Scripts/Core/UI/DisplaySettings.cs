using UnityEngine;

// 2026-12-04 — aba Display das configurações (Main_Menu e _TestScene). Salvo em PlayerPrefs, mesmo
// padrão do AudioVolumeSettings. Quem aplica no jogo é o DisplaySettingsApplier (tela, FPS, V-Sync,
// filtro de cor e zoom da CinemachineCamera).
public static class DisplayRules
{
    // Camera Max Zoom Out = OrthographicSize da CinemachineCamera (pedido do usuário: 10 a 15, padrão 12).
    public const float ZoomMin = 10f, ZoomMax = 15f, ZoomDefault = 12f;

    public const float ColorDefault = 1f;
    public const float BrightnessMin = 0.5f, BrightnessMax = 1.5f;
    public const float ContrastMin = 0.5f, ContrastMax = 1.5f;
    public const float SaturationMin = 0f, SaturationMax = 2f;

    public static readonly int[] FpsOptions = { 30, 60, 120, 144, 240, -1 }; // -1 = ilimitado
    public static readonly string[] FpsLabels = { "30", "60", "120", "144", "240", "UNLIMITED" };
    public const int FpsDefaultIndex = 1;

    public static readonly string[] ScreenModeLabels = { "FULLSCREEN", "BORDERLESS", "WINDOWED" };
    public const int ScreenModeDefault = 0;
    public static readonly string[] VSyncLabels = { "OFF", "ON" };

    public static int TargetFrameRate(int index) =>
        FpsOptions[index >= 0 && index < FpsOptions.Length ? index : FpsDefaultIndex];

    // O Pixel Perfect só aceita tamanhos altura/(2·PPU·k), k inteiro. Escolhe o mais perto do alvo DENTRO
    // de [min, max]; se nenhum cabe (tela minúscula), o mais perto do alvo.
    public static float PixelPerfectZoom(float target, int screenHeight, int ppu, float min = ZoomMin, float max = ZoomMax)
    {
        if (screenHeight <= 0 || ppu <= 0 || target <= 0f) return ZoomDefault;
        float unit = screenHeight / (2f * ppu);
        int kFirst = Mathf.Max(1, Mathf.CeilToInt(unit / max - 1e-4f));
        int kLast = Mathf.FloorToInt(unit / min + 1e-4f);
        float best = -1f;
        for (int k = kFirst; k <= kLast; k++)
        {
            float size = unit / k;
            if (best < 0f || Mathf.Abs(size - target) < Mathf.Abs(best - target)) best = size;
        }
        return best > 0f ? best : unit / Mathf.Max(1, Mathf.RoundToInt(unit / target));
    }

    // Brilho: 0,5 = -1 EV (metade), 1 = neutro. Contraste e saturação na escala -100..100 do ColorAdjustments.
    public static float PostExposure(float brightness) => Mathf.Log(Mathf.Clamp(brightness, BrightnessMin, BrightnessMax), 2f);
    public static float ContrastValue(float contrast) => (Mathf.Clamp(contrast, ContrastMin, ContrastMax) - 1f) * 100f;
    public static float SaturationValue(float saturation) => (Mathf.Clamp(saturation, SaturationMin, SaturationMax) - 1f) * 100f;

    public static bool IsColorNeutral(float brightness, float contrast, float saturation) =>
        Mathf.Approximately(brightness, ColorDefault) && Mathf.Approximately(contrast, ColorDefault) && Mathf.Approximately(saturation, ColorDefault);

    public static string Label(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}

public enum DisplayOption { ScreenMode, VSync, FpsIndex, Zoom, Brightness, Contrast, Saturation }

public static class DisplaySettings
{
    private static readonly string[] Keys = { "display.screen_mode", "display.vsync", "display.fps", "display.zoom", "display.brightness", "display.contrast", "display.saturation" };
    private static readonly float[] Defaults =
    {
        DisplayRules.ScreenModeDefault, 0f, DisplayRules.FpsDefaultIndex, DisplayRules.ZoomDefault,
        DisplayRules.ColorDefault, DisplayRules.ColorDefault, DisplayRules.ColorDefault,
    };
    private static readonly float[] cache = new float[Keys.Length];
    private static bool loaded;

    public static event System.Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { loaded = false; Changed = null; }

    public static float Get(DisplayOption o)
    {
        if (!loaded) Load();
        return cache[(int)o];
    }

    public static int GetInt(DisplayOption o) => Mathf.RoundToInt(Get(o));

    public static void Set(DisplayOption o, float value)
    {
        if (!loaded) Load();
        cache[(int)o] = Clamp(o, value);
        PlayerPrefs.SetFloat(Keys[(int)o], cache[(int)o]);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void ResetDefaults()
    {
        if (!loaded) Load();
        for (int i = 0; i < Keys.Length; i++)
        {
            cache[i] = Defaults[i];
            PlayerPrefs.SetFloat(Keys[i], cache[i]);
        }
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static float Clamp(DisplayOption o, float v)
    {
        if (float.IsNaN(v)) return Defaults[(int)o];
        switch (o)
        {
            case DisplayOption.ScreenMode: return Mathf.Clamp(Mathf.Round(v), 0, DisplayRules.ScreenModeLabels.Length - 1);
            case DisplayOption.VSync: return v >= 0.5f ? 1f : 0f;
            case DisplayOption.FpsIndex: return Mathf.Clamp(Mathf.Round(v), 0, DisplayRules.FpsOptions.Length - 1);
            case DisplayOption.Zoom: return Mathf.Clamp(v, DisplayRules.ZoomMin, DisplayRules.ZoomMax);
            case DisplayOption.Brightness: return Mathf.Clamp(v, DisplayRules.BrightnessMin, DisplayRules.BrightnessMax);
            case DisplayOption.Contrast: return Mathf.Clamp(v, DisplayRules.ContrastMin, DisplayRules.ContrastMax);
            default: return Mathf.Clamp(v, DisplayRules.SaturationMin, DisplayRules.SaturationMax);
        }
    }

    private static void Load()
    {
        for (int i = 0; i < Keys.Length; i++) cache[i] = Clamp((DisplayOption)i, PlayerPrefs.GetFloat(Keys[i], Defaults[i]));
        loaded = true;
    }
}
