using UnityEngine;

// 2026-12-05 — poeira esparsa do Badlands (Weather_Effects "Arid"). Poucos grãos de areia de 1–2 px passando com o
// vento em volta da câmera — dá movimento e cara de lugar seco sem cobrir a tela (a tempestade em camada cheia foi
// rejeitada pelo usuário: deixava tudo laranja e sem nitidez). Criada em runtime pelo WeatherEffects.
[System.Serializable]
public class DriftingDustConfig
{
    [Tooltip("Quantos grãos ao mesmo tempo (em volta da câmera).")]
    public int count = 40;
    [Tooltip("Unidades por segundo.")]
    public Vector2 wind = new Vector2(-6f, -1.5f);
    [Tooltip("Variação de velocidade entre os grãos (0.3 = de 70% a 130%).")]
    [Range(0f, 1f)] public float speedVariation = 0.3f;
    [Tooltip("Ondulação vertical (unidades) — o grão não anda em linha reta.")]
    public float wobble = 0.4f;
    public Color color = new Color32(255, 236, 200, 200);
    [Tooltip("Parte dos grãos com 2 px (o resto tem 1 px).")]
    [Range(0f, 1f)] public float bigChance = 0.3f;
    public string sortingLayer = "Foreground";
    public int sortingOrder = 1001;
}

public class DriftingDust : MonoBehaviour
{
    private const float PixelsPerUnit = 8f;

    private DriftingDustConfig config;
    private Transform[] grains;
    private Vector2[] positions;
    private float[] speed, phase;
    private bool placed;
    private System.Random rng;
    private Texture2D texture;
    private Sprite sprite;
    private float clock;

    public static DriftingDust Create(Transform parent, DriftingDustConfig config, int seed)
    {
        var go = new GameObject("Drifting_Dust");
        go.transform.SetParent(parent, false);
        var dust = go.AddComponent<DriftingDust>();
        dust.Build(config, seed);
        return dust;
    }

    private void Build(DriftingDustConfig cfg, int seed)
    {
        config = cfg;
        rng = new System.Random(seed);
        texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PixelsPerUnit); // 1 px de sprite

        int n = Mathf.Max(0, cfg.count);
        grains = new Transform[n];
        positions = new Vector2[n];
        speed = new float[n];
        phase = new float[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject($"Grain_{i}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            var c = cfg.color;
            c.a *= 0.6f + 0.4f * (float)rng.NextDouble(); // uns mais fracos que outros
            sr.color = c;
            sr.sortingLayerName = cfg.sortingLayer;
            sr.sortingOrder = cfg.sortingOrder;
            float px = rng.NextDouble() < cfg.bigChance ? 2f : 1f;
            go.transform.localScale = new Vector3(px, px, 1f);
            grains[i] = go.transform;
            speed[i] = 1f + cfg.speedVariation * (float)(rng.NextDouble() * 2 - 1);
            phase[i] = (float)(rng.NextDouble() * Mathf.PI * 2);
        }
    }

    public void Tick(Camera cam, float dt)
    {
        if (cam == null) return;
        clock += dt;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        var half = new Vector2(halfW + 1f, halfH + 1f); // 1 unidade de folga: o grão nasce fora da tela
        for (int i = 0; i < grains.Length; i++)
        {
            if (!placed)
                positions[i] = c + new Vector2((float)(rng.NextDouble() * 2 - 1) * half.x, (float)(rng.NextDouble() * 2 - 1) * half.y);
            positions[i] = TiledOverlayRules.WrapAround(positions[i] + config.wind * (speed[i] * dt), c, half);
            float wob = Mathf.Sin(clock * 2f * speed[i] + phase[i]) * config.wobble;
            Vector2 p = CloudShadowRules.SnapToPixel(positions[i] + new Vector2(0f, wob), PixelsPerUnit);
            grains[i].position = new Vector3(p.x, p.y, 0f);
        }
        placed = true;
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
