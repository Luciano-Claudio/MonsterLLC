using UnityEngine;

// 2026-12-05 — riscos de vento do Heartlands: linhas horizontais curtas (1 px de altura) que aparecem, correm com o
// vento e somem suave, nascendo em lugares aleatórios da tela. Horizontais de propósito: pixel art inclinado serrilha.
// Criado em runtime pelo WeatherEffects.
[System.Serializable]
public class WindStreakConfig
{
    [Tooltip("Quantos riscos podem estar na tela ao mesmo tempo.")]
    public int count = 10;
    [Tooltip("Unidades por segundo (mais rápido que as nuvens/folhas).")]
    public Vector2 wind = new Vector2(9f, 1.5f);
    [Tooltip("Comprimento em pixels (sorteado entre min e max).")]
    public int minLength = 6;
    public int maxLength = 14;
    [Tooltip("Segundos de vida de cada risco (aparece e some nesse tempo).")]
    public float lifetime = 1.1f;
    [Tooltip("Espera (s) até o risco nascer de novo em outro lugar.")]
    public float minDelay = 0.3f;
    public float maxDelay = 2f;
    public Color color = new Color(1f, 1f, 1f, 0.35f);
    public string sortingLayer = "Foreground";
    public int sortingOrder = 1003;
}

public class WindStreaks : MonoBehaviour
{
    private const float PixelsPerUnit = 8f;

    private WindStreakConfig config;
    private SpriteRenderer[] streaks;
    private Vector2[] positions;
    private float[] age; // < 0 = esperando pra nascer
    private System.Random rng;
    private Texture2D texture;
    private Sprite sprite;

    public static WindStreaks Create(Transform parent, WindStreakConfig config, int seed)
    {
        var go = new GameObject("Wind_Streaks");
        go.transform.SetParent(parent, false);
        var w = go.AddComponent<WindStreaks>();
        w.Build(config, seed);
        return w;
    }

    private void Build(WindStreakConfig cfg, int seed)
    {
        config = cfg;
        rng = new System.Random(seed);
        texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PixelsPerUnit); // 1 px
        int n = Mathf.Max(0, cfg.count);
        streaks = new SpriteRenderer[n];
        positions = new Vector2[n];
        age = new float[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject($"Streak_{i}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = cfg.sortingLayer;
            sr.sortingOrder = cfg.sortingOrder;
            sr.enabled = false;
            streaks[i] = sr;
            age[i] = -(float)rng.NextDouble() * cfg.maxDelay; // começam espalhados no tempo
        }
    }

    public void Tick(Camera cam, float dt)
    {
        if (cam == null) return;
        float life = Mathf.Max(0.05f, config.lifetime);
        for (int i = 0; i < streaks.Length; i++)
        {
            bool waiting = age[i] < 0f;
            age[i] += dt;
            if (waiting && age[i] >= 0f) Respawn(i, cam);
            var sr = streaks[i];
            if (age[i] < 0f) { sr.enabled = false; continue; }
            if (age[i] >= life)
            {
                sr.enabled = false;
                age[i] = -WeatherAnimRules.NextDelay((float)rng.NextDouble(), config.minDelay, config.maxDelay);
                continue;
            }
            positions[i] += config.wind * dt;
            Vector2 p = CloudShadowRules.SnapToPixel(positions[i], PixelsPerUnit);
            sr.transform.position = new Vector3(p.x, p.y, 0f);
            var c = config.color;
            c.a *= WeatherAnimRules.FadeEnvelope(age[i] / life);
            sr.color = c;
            sr.enabled = true;
        }
    }

    private void Respawn(int i, Camera cam)
    {
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        positions[i] = c + new Vector2((float)(rng.NextDouble() * 2 - 1) * halfW, (float)(rng.NextDouble() * 2 - 1) * halfH);
        int len = rng.Next(Mathf.Max(1, config.minLength), Mathf.Max(config.minLength, config.maxLength) + 1);
        streaks[i].transform.localScale = new Vector3(len, 1f, 1f); // sprite de 1 px: escala = pixels
    }

    // Textura/sprite criados em código não são assets — se não destruir, vazam a cada run.
    private void OnDestroy()
    {
        Release(sprite);
        Release(texture);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
