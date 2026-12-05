using UnityEngine;

// 2026-12-05 — camada de clima animada que cobre a câmera (docs/superpowers/specs/2026-12-05-weather-sandstorm-badlands-design.md).
// Feita pra tempestade de areia do Badlands (rejeitada — fundo laranja cheio da sprite embaçava a tela; o
// Badlands ficou com luz quente + DriftingDust) e guardada pra chuva, cuja sprite tem fundo transparente: o ladrilho animado (ex.: Sandstorm_Left,
// 16 quadros 32x32 sem costura) é repetido em 2+ camadas Tiled defasadas que andam com o vento (quebra a cara de
// papel de parede), com uma névoa leve por baixo e rajadas (manchas grandes e suaves) atravessando a tela.
// Criada em runtime pelo WeatherEffects; tudo abaixo da UI.
[System.Serializable]
public class TiledOverlayLayer
{
    [Tooltip("Unidades por segundo (o padrão anda pelo mundo).")]
    public Vector2 scrollSpeed = new Vector2(-2f, -1f);
    [Range(0f, 1f)] public float alpha = 1f;
    [Tooltip("Começa N quadros adiantada — as camadas nunca mostram o mesmo quadro.")]
    public int frameOffset;
    [Tooltip("Deslocamento inicial em pixels da sprite.")]
    public Vector2 pixelOffset;
}

[System.Serializable]
public class TiledOverlayConfig
{
    public Sprite[] frames;
    public float fps = 12f;
    [Tooltip("Tamanho do ladrilho em unidades (32 px no PPU 8 = 4).")]
    public float tileWorldSize = 4f;
    public TiledOverlayLayer[] layers =
    {
        new TiledOverlayLayer { scrollSpeed = new Vector2(-2f, -1f), alpha = 1f },
        new TiledOverlayLayer { scrollSpeed = new Vector2(-4f, -2f), alpha = 0.8f, frameOffset = 8, pixelOffset = new Vector2(13f, 7f) },
    };

    [Header("Névoa (cobre a tela toda; alpha 0 = sem névoa)")]
    public Color haze = new Color32(240, 170, 90, 40);

    [Header("Rajadas (manchas grandes e suaves atravessando a tela)")]
    public int gustCount = 4;
    public float gustSize = 24f;
    public Color gustColor = new Color(0.94f, 0.62f, 0.25f, 0.18f);
    public Vector2 gustVelocity = new Vector2(-5f, -2.5f);

    [Header("Desenho")]
    public string sortingLayer = "Foreground";
    [Tooltip("Névoa = esta ordem; camadas = +1, +2...; rajadas = acima das camadas.")]
    public int baseSortingOrder = 1001;
}

public class TiledWeatherOverlay : MonoBehaviour
{
    private const float PixelsPerUnit = 8f;

    private TiledOverlayConfig config;
    private SpriteRenderer haze;
    private SpriteRenderer[] layers;
    private Vector2[] scroll;
    private SpriteRenderer[] gusts;
    private Vector2[] gustPositions;
    private Texture2D hazeTexture, gustTexture;
    private Sprite hazeSprite, gustSprite;
    private float frameClock;
    private bool gustsPlaced;
    private System.Random rng;

    public static TiledWeatherOverlay Create(Transform parent, string name, TiledOverlayConfig config, int seed)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var overlay = go.AddComponent<TiledWeatherOverlay>();
        overlay.Build(config, seed);
        return overlay;
    }

    private void Build(TiledOverlayConfig cfg, int seed)
    {
        config = cfg;
        rng = new System.Random(seed);
        int order = cfg.baseSortingOrder;

        hazeTexture = SolidTexture();
        hazeSprite = Sprite.Create(hazeTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        haze = NewRenderer("Haze", hazeSprite, order++);
        haze.color = cfg.haze;
        haze.enabled = cfg.haze.a > 0f;

        layers = new SpriteRenderer[cfg.layers.Length];
        scroll = new Vector2[cfg.layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            var sr = NewRenderer($"Layer_{i}", cfg.frames[0], order++);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.color = new Color(1f, 1f, 1f, cfg.layers[i].alpha);
            layers[i] = sr;
            scroll[i] = cfg.layers[i].pixelOffset / PixelsPerUnit;
        }

        gustTexture = SoftBlobTexture(32);
        gustSprite = Sprite.Create(gustTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        gusts = new SpriteRenderer[Mathf.Max(0, cfg.gustCount)];
        gustPositions = new Vector2[gusts.Length];
        for (int i = 0; i < gusts.Length; i++)
        {
            var sr = NewRenderer($"Gust_{i}", gustSprite, order);
            sr.color = cfg.gustColor;
            sr.transform.localScale = new Vector3(cfg.gustSize, cfg.gustSize * 0.6f, 1f);
            gusts[i] = sr;
        }
    }

    public void Tick(Camera cam, float dt)
    {
        if (cam == null || config.frames == null || config.frames.Length == 0) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        float tile = config.tileWorldSize;
        Vector2 cover = TiledOverlayRules.CoverSize(halfW, halfH, tile);

        haze.transform.position = new Vector3(c.x, c.y, 0f);
        haze.transform.localScale = new Vector3(cover.x, cover.y, 1f);

        frameClock += dt * config.fps;
        int baseFrame = Mathf.FloorToInt(frameClock);
        for (int i = 0; i < layers.Length; i++)
        {
            var layer = config.layers[i];
            // Repeat: a fase só importa módulo 1 ladrilho — nunca cresce sem limite numa run longa.
            scroll[i] = new Vector2(Mathf.Repeat(scroll[i].x + layer.scrollSpeed.x * dt, tile),
                                    Mathf.Repeat(scroll[i].y + layer.scrollSpeed.y * dt, tile));
            Vector2 phase = CloudShadowRules.SnapToPixel(scroll[i], PixelsPerUnit);
            Vector2 center = TiledOverlayRules.AnchorCenter(c, phase, tile);
            var sr = layers[i];
            sr.sprite = config.frames[(baseFrame + layer.frameOffset) % config.frames.Length];
            sr.size = cover;
            sr.transform.position = new Vector3(center.x, center.y, 0f);
        }

        Vector2 half = cover * 0.5f + Vector2.one * (config.gustSize * 0.5f);
        for (int i = 0; i < gusts.Length; i++)
        {
            if (!gustsPlaced)
                gustPositions[i] = c + new Vector2((float)(rng.NextDouble() * 2 - 1) * half.x, (float)(rng.NextDouble() * 2 - 1) * half.y);
            gustPositions[i] = TiledOverlayRules.WrapAround(gustPositions[i] + config.gustVelocity * dt, c, half);
            Vector2 p = CloudShadowRules.SnapToPixel(gustPositions[i], PixelsPerUnit);
            gusts[i].transform.position = new Vector3(p.x, p.y, 0f);
        }
        gustsPlaced = true;
    }

    private SpriteRenderer NewRenderer(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = config.sortingLayer;
        sr.sortingOrder = order;
        return sr;
    }

    private static Texture2D SolidTexture()
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        return t;
    }

    // Mancha branca com borda bem suave (a cor vem do SpriteRenderer). Bilinear de propósito: rajada é névoa, não pixel.
    private static Texture2D SoftBlobTexture(int size)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float r = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(r, r)) / r);
                float a = 1f - d * d * (3f - 2f * d); // smoothstep invertido
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        t.SetPixels(pixels);
        t.Apply();
        return t;
    }

    // Texturas/sprites criados em código não são assets — se não destruir, vazam a cada run.
    private void OnDestroy()
    {
        Release(hazeSprite); Release(gustSprite); Release(hazeTexture); Release(gustTexture);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
