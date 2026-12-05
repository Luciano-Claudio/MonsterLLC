using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// 2026-12-05 — Weather_Effects por mapa (docs/superpowers/specs/2026-12-05-weather-nuvens-heartlands-design.md).
// Badlands = árido: poeira esparsa (DriftingDust) + luz quente (DayNightLightController).
// Dreadwood = chuva: camadas da Rain_Left (TiledWeatherOverlay) + respingos (RainSplashes) + trovão (ThunderFlash) + luz nublada.
// Heartlands = sombras de nuvem procedurais (RuleTile Clouds) num Tilemap próprio que anda
// com o vento. O ruído vive no "espaço da nuvem" (células do Tilemap); o Grid inteiro é que se desloca. Só pinta
// as células que a câmera vê + margem, repintando apenas as faixas que entram/saem. Some aos poucos à noite.
public class WeatherEffects : MonoBehaviour
{
    [Header("Sombras de nuvem (Heartlands)")]
    [SerializeField] private TileBase cloudTile; // Assets/Sprites/Terrian/Weather_Effects/Cloud_Shadows/Clouds.asset
    [SerializeField] private Vector2 windDirection = new Vector2(1f, 0.35f);
    [Tooltip("Unidades por segundo.")]
    [SerializeField] private float windSpeed = 0.6f;
    [Tooltip("Pequeno = nuvens grandes; grande = nuvens pequenas e picotadas.")]
    [SerializeField] private float noiseScale = 0.06f;
    [Range(0f, 1f)]
    [Tooltip("Fração aproximada do céu coberta por nuvem.")]
    [SerializeField] private float coverage = 0.35f;
    [Tooltip("Células extras pintadas fora da tela (a RuleTile já vê os vizinhos certos antes da borda aparecer).")]
    [SerializeField] private int margin = 3;
    [Tooltip("Segundos pra sumir ao anoitecer / voltar ao amanhecer.")]
    [SerializeField] private float nightFadeSeconds = 2f;

    [Header("Árido (Badlands) — poeira esparsa; a luz quente fica no DayNightLightController")]
    [SerializeField] private DriftingDustConfig dust = new DriftingDustConfig();

    [Header("Chuva (Dreadwood) — camadas da Rain_Left, respingos da Rain_Splash e trovão da Thunder")]
    [SerializeField] private TiledOverlayConfig rain = RainDefaults();
    [SerializeField] private RainSplashConfig splashes = new RainSplashConfig();
    [SerializeField] private ThunderConfig thunder = new ThunderConfig();

    [Header("Desenho")]
    [SerializeField] private string sortingLayer = "Foreground";
    [SerializeField] private int sortingOrder = 1000;

    private Transform gridTransform;
    private Tilemap tilemap;
    private WeatherKind active = WeatherKind.None;
    private Vector2 offset;
    private float seedX, seedY;
    private RectInt painted;
    private bool hasPainted;
    private float alpha = 1f;
    private DriftingDust dustEffect;
    private TiledWeatherOverlay rainEffect;
    private RainSplashes splashEffect;
    private ThunderFlash thunderEffect;

    // Chuva = mesmo esquema de camadas da tempestade, mas sem névoa nem rajadas (overlay cheio embaça a tela).
    private static TiledOverlayConfig RainDefaults() => new TiledOverlayConfig
    {
        fps = 10f,
        layers = new[]
        {
            new TiledOverlayLayer { scrollSpeed = new Vector2(-1f, -2f), alpha = 1f },
            new TiledOverlayLayer { scrollSpeed = new Vector2(-2f, -4f), alpha = 0.6f, frameOffset = 2, pixelOffset = new Vector2(11f, 19f) },
        },
        haze = new Color(0f, 0f, 0f, 0f),
        gustCount = 0,
    };

    private readonly List<RectInt> toClear = new();
    private readonly List<RectInt> toPaint = new();
    private readonly Dictionary<int, TileBase[]> blocks = new();

    private void Awake() => EnsureTilemap();

    private void OnEnable() => GameEvents.OnHeroSpawned += HandleHeroSpawned;
    private void OnDisable() => GameEvents.OnHeroSpawned -= HandleHeroSpawned;

    private void HandleHeroSpawned(Transform hero)
    {
        var run = MainMenuUI.CurrentRun;
        Begin(MapCatalog.WeatherOf(run?.map), run != null ? run.worldSeed : 0);
    }

    // Começo de run: apaga o que sobrou da run anterior (domain reload OFF) e liga o efeito do mapa.
    public void Begin(WeatherKind kind, int worldSeed)
    {
        EnsureTilemap();
        tilemap.ClearAllTiles();
        hasPainted = false;
        offset = Vector2.zero;
        gridTransform.position = Vector3.zero;
        seedX = WorldHash.Hash2DFloat(1, 0, channel: 950, seed: worldSeed) * 10000f;
        seedY = WorldHash.Hash2DFloat(0, 1, channel: 950, seed: worldSeed) * 10000f;
        DestroyDust();
        active = kind;
        if (kind == WeatherKind.CloudShadows && cloudTile == null) active = WeatherKind.None;
        if (kind == WeatherKind.Arid) dustEffect = DriftingDust.Create(transform, dust, worldSeed);
        if (kind == WeatherKind.Rain)
        {
            if (rain.frames != null && rain.frames.Length > 0) rainEffect = TiledWeatherOverlay.Create(transform, "Rain", rain, worldSeed);
            splashEffect = RainSplashes.Create(transform, splashes, worldSeed + 1);
            thunderEffect = ThunderFlash.Create(transform, thunder, worldSeed + 2);
        }
        alpha = IsNight() ? 0f : 1f;
        ApplyAlpha();
    }

    private void DestroyDust()
    {
        Kill(dustEffect); dustEffect = null;
        Kill(rainEffect); rainEffect = null;
        Kill(splashEffect); splashEffect = null;
        Kill(thunderEffect); thunderEffect = null;
    }

    private static void Kill(Component c)
    {
        if (c == null) return;
        if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject);
    }

    private void LateUpdate()
    {
        if (active == WeatherKind.None) return;
        if (HeroController.Instance == null) { Stop(); return; } // voltou pro menu
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        if (active == WeatherKind.Arid) { dustEffect.Tick(cam, Time.deltaTime); return; } // continua à noite
        if (active == WeatherKind.Rain)
        {
            float dt = Time.deltaTime;
            if (rainEffect != null) rainEffect.Tick(cam, dt);
            splashEffect.Tick(cam, dt);
            thunderEffect.Tick(cam, dt);
            return;
        }

        Vector2 dir = windDirection.sqrMagnitude > 0f ? windDirection.normalized : Vector2.right;
        offset += dir * (windSpeed * Time.deltaTime);
        Vector2 snapped = CloudShadowRules.SnapToPixel(offset);
        gridTransform.position = new Vector3(snapped.x, snapped.y, 0f);

        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        RefreshCells(CloudShadowRules.VisibleCells(c - new Vector2(halfW, halfH), c + new Vector2(halfW, halfH), snapped, margin));

        float target = IsNight() ? 0f : 1f;
        float step = nightFadeSeconds > 0f ? Time.deltaTime / nightFadeSeconds : 1f;
        float next = Mathf.MoveTowards(alpha, target, step);
        if (!Mathf.Approximately(next, alpha)) { alpha = next; ApplyAlpha(); }
    }

    private void Stop()
    {
        active = WeatherKind.None;
        tilemap.ClearAllTiles();
        hasPainted = false;
        DestroyDust();
    }

    private void RefreshCells(RectInt now)
    {
        if (hasPainted && now.Equals(painted)) return;
        if (!hasPainted) { toClear.Clear(); toPaint.Clear(); toPaint.Add(now); }
        else CloudShadowRules.Diff(painted, now, toClear, toPaint);
        foreach (var r in toClear) Fill(r, false);
        foreach (var r in toPaint) Fill(r, true);
        painted = now;
        hasPainted = true;
    }

    private void Fill(RectInt r, bool paint)
    {
        int n = r.width * r.height;
        if (n <= 0) return;
        // Faixas quase sempre têm o mesmo tamanho (1 linha/coluna da tela) — 1 array por tamanho, sem lixo por frame.
        if (!blocks.TryGetValue(n, out var block)) blocks[n] = block = new TileBase[n];
        int i = 0;
        for (int y = r.yMin; y < r.yMax; y++) // SetTilesBlock: x varia mais rápido
            for (int x = r.xMin; x < r.xMax; x++)
                block[i++] = paint && CloudShadowRules.IsCloud(x, y, seedX, seedY, noiseScale, coverage) ? cloudTile : null;
        tilemap.SetTilesBlock(new BoundsInt(r.xMin, r.yMin, 0, r.width, r.height, 1), block);
    }

    private static bool IsNight() => DayTimer.Instance != null && DayTimer.Instance.IsNight;

    private void ApplyAlpha()
    {
        var color = tilemap.color;
        color.a = alpha;
        tilemap.color = color;
    }

    private void EnsureTilemap()
    {
        if (tilemap != null) return;
        var gridObj = new GameObject("Cloud_Grid", typeof(Grid));
        gridObj.transform.SetParent(transform, false);
        gridTransform = gridObj.transform;
        var mapObj = new GameObject("Cloud_Shadows", typeof(Tilemap), typeof(TilemapRenderer));
        mapObj.transform.SetParent(gridTransform, false);
        tilemap = mapObj.GetComponent<Tilemap>();
        var renderer = mapObj.GetComponent<TilemapRenderer>();
        renderer.sortingLayerName = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        renderer.mode = TilemapRenderer.Mode.Chunk;
    }
}
