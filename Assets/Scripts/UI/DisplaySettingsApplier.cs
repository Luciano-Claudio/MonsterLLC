using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 2026-12-04 — aplica a aba Display (DisplaySettings) no jogo: modo de tela, V-Sync, Max FPS, filtro de cor
// (Brightness/Contrast/Saturation num Volume global criado aqui) e o Camera Max Zoom Out (OrthographicSize
// da CinemachineCamera que tem CinemachinePixelPerfect — só a da _TestScene; a do menu não tem e fica intocada).
// O zoom é escolhido entre os tamanhos que o Pixel Perfect aceita (DisplayRules.PixelPerfectZoom) e
// recalculado quando a resolução muda.
public static class DisplaySettingsApplier
{
    public const int FallbackPpu = 8; // PPU das artes (PixelPerfectCamera da _TestScene) — usado no menu, sem câmera pixel perfect

    private static Runner runner;
    private static ColorAdjustments color;
    private static int appliedScreenMode = -1;

    // Último tamanho aplicado na câmera do jogo (o punch zoom do HitFeelController volta pra ele).
    public static float AppliedLensSize { get; private set; } = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        runner = null;
        color = null;
        appliedScreenMode = -1;
        AppliedLensSize = -1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        DisplaySettings.Changed -= ApplyAll;
        DisplaySettings.Changed += ApplyAll;

        var go = new GameObject("[DisplaySettings]") { hideFlags = HideFlags.HideInHierarchy };
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<Runner>();
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        color = profile.Add<ColorAdjustments>(true);
        volume.sharedProfile = profile;

        ApplyAll();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyAll();

    public static void ApplyAll()
    {
        ApplyScreen();
        ApplyFrameRate();
        ApplyColor();
        ApplyZoom();
    }

    // Só mexe na janela quando o modo muda (mexer no brilho não pode redimensionar a janela).
    private static void ApplyScreen()
    {
        int mode = DisplaySettings.GetInt(DisplayOption.ScreenMode);
        if (mode == appliedScreenMode) return;
        appliedScreenMode = mode;
        if (Application.isEditor) return;
        // WebGL (itch.io): quem manda no tamanho é a página. SetResolution com o tamanho do monitor deixava o
        // canvas interno em 1920x1080 dentro do quadro de 960x600 e só o canto de cima aparecia (cortado).
        // Tela cheia no navegador é pelo botão do próprio itch.io.
        if (Application.platform == RuntimePlatform.WebGLPlayer) return;
        int w = Display.main.systemWidth, h = Display.main.systemHeight;
        switch (mode)
        {
            case 0: Screen.SetResolution(w, h, FullScreenMode.ExclusiveFullScreen); break;
            case 1: Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow); break;
            default:
                int ww = Mathf.Min(1280, w * 2 / 3), wh = Mathf.Min(720, h * 2 / 3);
                Screen.SetResolution(ww, wh, FullScreenMode.Windowed);
                break;
        }
    }

    // Com V-Sync ligado o Unity ignora o targetFrameRate — o FPS fica preso na taxa do monitor.
    private static void ApplyFrameRate()
    {
        bool vsync = DisplaySettings.GetInt(DisplayOption.VSync) == 1;
        QualitySettings.vSyncCount = vsync ? 1 : 0;
        Application.targetFrameRate = vsync ? -1 : DisplayRules.TargetFrameRate(DisplaySettings.GetInt(DisplayOption.FpsIndex));
    }

    // Pós-processamento só liga nas câmeras quando o filtro não está neutro (padrão = imagem igual a antes).
    private static void ApplyColor()
    {
        float b = DisplaySettings.Get(DisplayOption.Brightness);
        float c = DisplaySettings.Get(DisplayOption.Contrast);
        float s = DisplaySettings.Get(DisplayOption.Saturation);
        if (color != null)
        {
            color.postExposure.Override(DisplayRules.PostExposure(b));
            color.contrast.Override(DisplayRules.ContrastValue(c));
            color.saturation.Override(DisplayRules.SaturationValue(s));
        }
        bool post = !DisplayRules.IsColorNeutral(b, c, s);
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data != null) data.renderPostProcessing = post;
        }
    }

    public static void ApplyZoom()
    {
        float target = DisplaySettings.Get(DisplayOption.Zoom);
        foreach (var vcam in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (vcam.GetComponent<CinemachinePixelPerfect>() == null) continue; // câmera do menu
            float size = RealZoom(target);
            var lens = vcam.Lens;
            lens.OrthographicSize = size;
            vcam.Lens = lens;
            AppliedLensSize = size;
        }
    }

    // Tamanho que a câmera vai ter de verdade com esse valor salvo.
    public static float RealZoom(float target)
    {
        var steps = ZoomSteps();
        return steps[DisplayRules.NearestStep(steps, target)];
    }

    // Degraus pixel perfect que existem no monitor/janela atual (o slider da aba anda por eles).
    public static float[] ZoomSteps()
    {
        var cam = Camera.main;
        var ppc = cam != null ? cam.GetComponent<PixelPerfectCamera>() : null;
        int height = cam != null ? cam.pixelHeight : Screen.height;
        return DisplayRules.ZoomSteps(height, ppc != null ? ppc.assetsPPU : FallbackPpu);
    }

    private class Runner : MonoBehaviour
    {
        private int lastHeight;

        private void LateUpdate()
        {
            var cam = Camera.main;
            int h = cam != null ? cam.pixelHeight : Screen.height;
            if (h == lastHeight) return;
            lastHeight = h;
            ApplyZoom(); // janela redimensionada / modo de tela trocado: outros tamanhos pixel perfect
        }
    }
}
