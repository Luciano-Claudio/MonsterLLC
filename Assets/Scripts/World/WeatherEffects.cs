using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// 2026-12-05 — Weather_Effects por mapa (docs/superpowers/specs/2026-12-05-weather-nuvens-heartlands-design.md).
// Badlands = árido: poeira esparsa (DriftingDust) + luz quente (DayNightLightController).
// Ashlands = vulcânico: cinzas pretas + faíscas raras (2x DriftingDust) + luz avermelhada.
// The Void = névoa procedural por shader (VoidFog) + partículas roxas subindo (DriftingDust).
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
    [SerializeField] private float windSpeed = 1.2f; // era 0.6; usuário pediu mais rápido (2026-12-05)
    [Tooltip("Pequeno = nuvens grandes; grande = nuvens pequenas e picotadas.")]
    [SerializeField] private float noiseScale = 0.06f;
    [Range(0f, 1f)]
    [Tooltip("Fração aproximada do céu coberta por nuvem.")]
    [SerializeField] private float coverage = 0.35f;
    [Tooltip("Células extras pintadas fora da tela (a RuleTile já vê os vizinhos certos antes da borda aparecer).")]
    [SerializeField] private int margin = 3;
    [Tooltip("Segundos pra sumir ao anoitecer / voltar ao amanhecer.")]
    [SerializeField] private float nightFadeSeconds = 2f;

    [Header("Heartlands — folhas ao vento e riscos de vento (junto das nuvens)")]
    [SerializeField] private DriftingDustConfig leaves = new DriftingDustConfig
    {
        count = 16, wind = new Vector2(3f, 0.8f), speedVariation = 0.4f, wobble = 0.9f, bigChance = 0.6f,
        palette = new Color[]
        {
            new Color32(26, 91, 55, 255),   // verde-escuro (sombra da grama)
            new Color32(68, 137, 26, 255),  // verde
            new Color32(170, 205, 80, 255), // verde-claro
            new Color32(214, 172, 60, 255), // amarelada
            new Color32(196, 112, 42, 255), // alaranjada
        },
        sortingOrder = 1002,
    };
    [SerializeField] private WindStreakConfig windStreaks = new WindStreakConfig();

    [Header("Heartlands e Dreadwood — vagalumes (somem de dia; seguem DayNightLightController.Darkness01)")]
    [SerializeField] private DriftingDustConfig fireflies = new DriftingDustConfig
    {
        count = 30, wind = new Vector2(0.3f, 0.2f), speedVariation = 0.5f, wobble = 1.2f, bigChance = 0.1f,
        palette = new Color[]
        {
            new Color(1f, 0.95f, 0.5f, 1f),  // amarelo
            new Color(0.75f, 1f, 0.45f, 1f), // verde-amarelado
        },
        fireflyBlink = true, unlit = true, sortingOrder = 1003,
    };

    [Header("Árido (Badlands) — poeira esparsa; a luz quente fica no DayNightLightController")]
    [SerializeField] private DriftingDustConfig dust = new DriftingDustConfig();

    [Header("Vulcânico (Ashlands) — cinzas pretas + faíscas raras; a luz avermelhada fica no DayNightLightController")]
    [SerializeField] private DriftingDustConfig ash = new DriftingDustConfig
    {
        count = 120, wind = new Vector2(-1.5f, -1f), speedVariation = 0.4f, wobble = 0.6f,
        // Cinza claro (2026-12-05): o chão do Ashlands é quase preto (33,23,25) — cinza escura sumia nele.
        color = new Color32(165, 152, 150, 220), bigChance = 0.4f,
    };
    [SerializeField] private DriftingDustConfig sparks = new DriftingDustConfig
    {
        count = 20, wind = new Vector2(0.5f, 2.5f), speedVariation = 0.5f, wobble = 0.5f,
        color = new Color32(255, 160, 60, 255), bigChance = 0.2f, flicker = 0.7f, flickerSpeed = 10f, unlit = true,
        sortingOrder = 1002,
    };

    [Header("The Void — névoa por shader + partículas roxas subindo")]
    [Tooltip("Assets/Shaders/Weather/VoidFog.mat (shader MonsterLLC/Weather/VoidFog). Ajuste a névoa no material.")]
    [SerializeField] private Material voidFogMaterial;
    [SerializeField] private int voidFogSortingOrder = 1001;
    [SerializeField] private DriftingDustConfig voidMotes = new DriftingDustConfig
    {
        count = 18, wind = new Vector2(0.3f, 0.9f), speedVariation = 0.5f, wobble = 0.7f,
        color = new Color32(176, 120, 255, 220), bigChance = 0.35f, flicker = 0.6f, flickerSpeed = 3f, unlit = true,
        sortingOrder = 1002,
    };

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
    private AmbientLife ambientEffect;
    private Vector2 offset;
    private float seedX, seedY;
    private RectInt painted;
    private bool hasPainted;
    private float alpha = 1f;
    private DriftingDust dustEffect;
    private DriftingDust ashEffect, sparksEffect, motesEffect, leavesEffect, firefliesEffect;
    private WindStreaks streaksEffect;
    private VoidFog fogEffect;
    private TiledWeatherOverlay rainEffect;
    private RainSplashes splashEffect;
    private ThunderFlash thunderEffect;

    // Chuva = mesmo esquema de camadas da tempestade, mas sem névoa nem rajadas (overlay cheio embaça a tela).
    private static TiledOverlayConfig RainDefaults() => new TiledOverlayConfig
    {
        fps = 10f,
        // 1 camada só (2026-12-05): com 2 o usuário achou densa demais — a densidade fica igual à da sprite.
        layers = new[] { new TiledOverlayLayer { scrollSpeed = new Vector2(-1f, -2f), alpha = 1f } },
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
        if (active == WeatherKind.CloudShadows)
        {
            leavesEffect = DriftingDust.Create(transform, leaves, worldSeed + 4);
            streaksEffect = WindStreaks.Create(transform, windStreaks, worldSeed + 5);
        }
        if (active == WeatherKind.CloudShadows || kind == WeatherKind.Rain)
            firefliesEffect = DriftingDust.Create(transform, fireflies, worldSeed + 6);
        if (kind == WeatherKind.Arid) dustEffect = DriftingDust.Create(transform, dust, worldSeed);
        if (kind == WeatherKind.Volcanic)
        {
            ashEffect = DriftingDust.Create(transform, ash, worldSeed);
            sparksEffect = DriftingDust.Create(transform, sparks, worldSeed + 1);
        }
        if (kind == WeatherKind.VoidFog)
        {
            if (voidFogMaterial != null) fogEffect = VoidFog.Create(transform, voidFogMaterial, sortingLayer, voidFogSortingOrder);
            motesEffect = DriftingDust.Create(transform, voidMotes, worldSeed + 3);
        }
        if (kind == WeatherKind.Rain)
        {
            if (rain.frames != null && rain.frames.Length > 0) rainEffect = TiledWeatherOverlay.Create(transform, "Rain", rain, worldSeed);
            splashEffect = RainSplashes.Create(transform, splashes, worldSeed + 1);
            thunderEffect = ThunderFlash.Create(transform, thunder, worldSeed + 2);
        }
        ambientEffect = AmbientLife.Create(transform, kind, worldSeed + 7); // etapa 6: bichos, pegadas, poças, pedrinhas
        alpha = IsNight() ? 0f : 1f;
        ApplyAlpha();
    }

    private void DestroyDust()
    {
        Kill(dustEffect); dustEffect = null;
        Kill(ashEffect); ashEffect = null;
        Kill(sparksEffect); sparksEffect = null;
        Kill(motesEffect); motesEffect = null;
        Kill(leavesEffect); leavesEffect = null;
        Kill(firefliesEffect); firefliesEffect = null;
        Kill(streaksEffect); streaksEffect = null;
        Kill(fogEffect); fogEffect = null;
        Kill(rainEffect); rainEffect = null;
        Kill(splashEffect); splashEffect = null;
        Kill(thunderEffect); thunderEffect = null;
        Kill(ambientEffect); ambientEffect = null;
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
        if (firefliesEffect != null)
        {
            firefliesEffect.globalAlpha = DayNightLightController.Darkness01;
            firefliesEffect.Tick(cam, Time.deltaTime);
        }
        if (active == WeatherKind.VoidFog)
        {
            if (fogEffect != null) fogEffect.Tick(cam);
            motesEffect.Tick(cam, Time.deltaTime);
            return;
        }
        if (active == WeatherKind.Volcanic)
        {
            ashEffect.Tick(cam, Time.deltaTime);
            sparksEffect.Tick(cam, Time.deltaTime);
            return;
        }
        if (active == WeatherKind.Rain)
        {
            float dt = Time.deltaTime;
            if (rainEffect != null) rainEffect.Tick(cam, dt);
            splashEffect.Tick(cam, dt);
            thunderEffect.Tick(cam, dt);
            return;
        }

        // Heartlands: folhas e riscos de vento junto das nuvens (continuam à noite; só as sombras somem).
        if (leavesEffect != null) leavesEffect.Tick(cam, Time.deltaTime);
        if (streaksEffect != null) streaksEffect.Tick(cam, Time.deltaTime);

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
