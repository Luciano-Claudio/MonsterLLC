using UnityEngine;

// 2026-12-04 — aba Display das configurações (Main_Menu e _TestScene). Salvo em PlayerPrefs, mesmo
// padrão do AudioVolumeSettings. Quem aplica no jogo é o DisplaySettingsApplier (tela, FPS, V-Sync,
// filtro de cor e zoom da CinemachineCamera).
public static class DisplayRules
{
    // Camera Max Zoom Out = OrthographicSize da CinemachineCamera. Pedido: 10 a 15, padrão 12; opção B
    // (2026-12-04): o Pixel Perfect só deixa 2 tamanhos nessa faixa em 1080p, então aceitamos os degraus
    // reais entre 9,5 e 17 (4 em 1080p: 9,64 / 11,25 / 13,50 / 16,88).
    public const float ZoomMin = 9.5f, ZoomMax = 17f, ZoomDefault = 12f;

    public const float ColorDefault = 1f;
    public const float BrightnessMin = 0.5f, BrightnessMax = 1.5f;
    public const float ContrastMin = 0.5f, ContrastMax = 1.5f;
    public const float SaturationMin = 0f, SaturationMax = 2f;

    public static readonly int[] FpsOptions = { 30, 60, 120, 144, 240, -1 }; // -1 = ilimitado
    public static readonly LocString[] FpsLabels =
    {
        new(null, "30"), new(null, "60"), new(null, "120"), new(null, "144"), new(null, "240"), UiStrings.FpsUnlimited, // sem chave = igual em todo idioma
    };
    public const int FpsDefaultIndex = 1;

    public static readonly LocString[] ScreenModeLabels = { UiStrings.ScreenFullscreen, UiStrings.ScreenBorderless, UiStrings.ScreenWindowed };
    public const int ScreenModeDefault = 0;
    public static readonly LocString[] VSyncLabels = { UiStrings.OptionOff, UiStrings.OptionOn };

    // 2026-12-06 — Auto Play (feedback da alpha), em 3 toggles no painel de Skills (AutoPlayToggle):
    // AutoAttack (IA mira e solta o primário; desligado = mira no mouse), AutoUltimate e AutoShift.
    // Os 3 começam ligados.
    public const float AutoPlayDefault = 1f;

    // Opção só da sessão: sempre começa no padrão ao abrir o jogo (pedido do usuário: Auto Play sempre ON no
    // início), o valor salvo é ignorado.
    public static bool IsSessionOnly(DisplayOption o) =>
        o == DisplayOption.AutoAttack || o == DisplayOption.AutoUltimate || o == DisplayOption.AutoShift;
    public static float InitialValue(DisplayOption o, float saved, float fallback) => IsSessionOnly(o) ? fallback : saved;

    public static int TargetFrameRate(int index) =>
        FpsOptions[index >= 0 && index < FpsOptions.Length ? index : FpsDefaultIndex];

    // O Pixel Perfect só aceita tamanhos altura/(2·PPU·k), k inteiro. Devolve esses tamanhos dentro de
    // [ZoomMin, ZoomMax], do menor pro maior; se nenhum cabe (tela minúscula), só o mais perto do padrão.
    public static float[] ZoomSteps(int screenHeight, int ppu)
    {
        if (screenHeight <= 0 || ppu <= 0) return new[] { ZoomDefault };
        float unit = screenHeight / (2f * ppu);
        int kFirst = Mathf.Max(1, Mathf.CeilToInt(unit / ZoomMax - 1e-4f));
        int kLast = Mathf.FloorToInt(unit / ZoomMin + 1e-4f);
        var steps = new System.Collections.Generic.List<float>();
        for (int k = kLast; k >= kFirst; k--) steps.Add(unit / k); // k maior = tamanho menor
        if (steps.Count == 0) steps.Add(unit / Mathf.Max(1, Mathf.RoundToInt(unit / ZoomDefault)));
        return steps.ToArray();
    }

    public static int NearestStep(float[] steps, float target)
    {
        int best = 0;
        for (int i = 1; i < steps.Length; i++)
            if (Mathf.Abs(steps[i] - target) < Mathf.Abs(steps[best] - target)) best = i;
        return best;
    }

    public static float PixelPerfectZoom(float target, int screenHeight, int ppu)
    {
        var steps = ZoomSteps(screenHeight, ppu);
        return steps[NearestStep(steps, target)];
    }

    // Brilho: 0,5 = -1 EV (metade), 1 = neutro. Contraste e saturação na escala -100..100 do ColorAdjustments.
    public static float PostExposure(float brightness) => Mathf.Log(Mathf.Clamp(brightness, BrightnessMin, BrightnessMax), 2f);
    public static float ContrastValue(float contrast) => (Mathf.Clamp(contrast, ContrastMin, ContrastMax) - 1f) * 100f;
    public static float SaturationValue(float saturation) => (Mathf.Clamp(saturation, SaturationMin, SaturationMax) - 1f) * 100f;

    public static bool IsColorNeutral(float brightness, float contrast, float saturation) =>
        Mathf.Approximately(brightness, ColorDefault) && Mathf.Approximately(contrast, ColorDefault) && Mathf.Approximately(saturation, ColorDefault);

    public static string Label(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}

public enum DisplayOption { ScreenMode, VSync, FpsIndex, Zoom, Brightness, Contrast, Saturation, AutoAttack, AutoUltimate, AutoShift }

public static class DisplaySettings
{
    private static readonly string[] Keys = { "display.screen_mode", "display.vsync", "display.fps", "display.zoom", "display.brightness", "display.contrast", "display.saturation", "gameplay.auto_play", "gameplay.auto_ultimate", "gameplay.auto_shift" };
    private static readonly float[] Defaults =
    {
        DisplayRules.ScreenModeDefault, 0f, DisplayRules.FpsDefaultIndex, DisplayRules.ZoomDefault,
        DisplayRules.ColorDefault, DisplayRules.ColorDefault, DisplayRules.ColorDefault,
        DisplayRules.AutoPlayDefault, DisplayRules.AutoPlayDefault, DisplayRules.AutoPlayDefault,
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
        KeyValueStore.SetPrefFloat(Keys[(int)o], cache[(int)o]);
        KeyValueStore.SavePrefs();
        Changed?.Invoke();
    }

    public static void ResetDefaults()
    {
        if (!loaded) Load();
        for (int i = 0; i < Keys.Length; i++)
        {
            cache[i] = Defaults[i];
            KeyValueStore.SetPrefFloat(Keys[i], cache[i]);
        }
        KeyValueStore.SavePrefs();
        Changed?.Invoke();
    }

    public static float Clamp(DisplayOption o, float v)
    {
        if (float.IsNaN(v)) return Defaults[(int)o];
        switch (o)
        {
            case DisplayOption.ScreenMode: return Mathf.Clamp(Mathf.Round(v), 0, DisplayRules.ScreenModeLabels.Length - 1);
            case DisplayOption.VSync:
            case DisplayOption.AutoAttack:
            case DisplayOption.AutoUltimate:
            case DisplayOption.AutoShift: return v >= 0.5f ? 1f : 0f;
            case DisplayOption.FpsIndex: return Mathf.Clamp(Mathf.Round(v), 0, DisplayRules.FpsOptions.Length - 1);
            case DisplayOption.Zoom: return Mathf.Clamp(v, DisplayRules.ZoomMin, DisplayRules.ZoomMax);
            case DisplayOption.Brightness: return Mathf.Clamp(v, DisplayRules.BrightnessMin, DisplayRules.BrightnessMax);
            case DisplayOption.Contrast: return Mathf.Clamp(v, DisplayRules.ContrastMin, DisplayRules.ContrastMax);
            default: return Mathf.Clamp(v, DisplayRules.SaturationMin, DisplayRules.SaturationMax);
        }
    }

    private static void Load()
    {
        for (int i = 0; i < Keys.Length; i++)
            cache[i] = Clamp((DisplayOption)i, DisplayRules.InitialValue((DisplayOption)i, KeyValueStore.GetPrefFloat(Keys[i], Defaults[i]), Defaults[i]));
        loaded = true;
    }
}
