using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 3 do polimento visual (docs/superpowers/specs/2026-12-05-etapa3-noite-design.md): raios de
// luz de dia no Heartlands e no Dreadwood. Até 4 luzes 2D tipo Sprite (Multiply, fracas) com uma faixa diagonal
// desenhada por código: clareiam o chão em faixas — é luz, não imagem por cima da tela (sem véu). Cada raio nasce
// perto da câmera, deriva devagar, aparece e some (LightRayRules.Strength) e apaga à noite (1 − Darkness01).
// Criado em runtime pelo DayNightLightController; mapas sem raios desligam tudo.
public class LightRays : MonoBehaviour
{
    public const int MaxRays = 4;
    public const int CookieWidth = 32, CookieHeight = 96;
    private const float PixelsPerUnit = 8f;

    public float intensity = 0.35f;
    public float minLife = 8f, maxLife = 14f;
    public float scale = 1.5f;
    public Vector2 drift = new(0.2f, -0.1f);
    public Color color = new(1f, 0.95f, 0.8f);

    private static LightRays instance;

    private Light2D[] rays;
    private float[] age, life;
    private bool[] placed;
    private Texture2D texture;
    private Sprite cookie;
    private System.Random rng;
    private bool enabledForMap;

    public static bool Wants(WeatherKind kind) => kind == WeatherKind.CloudShadows || kind == WeatherKind.Rain;

    public static LightRays Ensure(WeatherKind kind, int worldSeed)
    {
        if (instance == null)
        {
            var go = new GameObject("Light_Rays");
            instance = go.AddComponent<LightRays>();
            instance.Build();
        }
        instance.Begin(Wants(kind), worldSeed);
        return instance;
    }

    public Sprite Cookie => cookie;
    public int VisibleCount
    {
        get { int n = 0; foreach (var r in rays) if (r.enabled) n++; return n; }
    }

    private void Build()
    {
        texture = new Texture2D(CookieWidth, CookieHeight, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        var px = new Color[CookieWidth * CookieHeight];
        for (int y = 0; y < CookieHeight; y++)
            for (int x = 0; x < CookieWidth; x++)
                px[y * CookieWidth + x] = new Color(1f, 1f, 1f, LightRayRules.StripeAlpha(x, y, CookieWidth, CookieHeight));
        texture.SetPixels(px);
        texture.Apply();
        cookie = Sprite.Create(texture, new Rect(0, 0, CookieWidth, CookieHeight), new Vector2(0.5f, 0.5f), PixelsPerUnit);

        rays = new Light2D[MaxRays];
        age = new float[MaxRays];
        life = new float[MaxRays];
        placed = new bool[MaxRays];
        for (int i = 0; i < MaxRays; i++)
        {
            var child = new GameObject("Ray_" + i);
            child.transform.SetParent(transform, false);
            child.transform.localScale = new Vector3(scale, scale, 1f);
            var l = child.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Sprite;
            l.lightCookieSprite = cookie;
            l.blendStyleIndex = 0; // Multiply: só clareia o que já está lá
            l.color = color;
            l.intensity = 0f;
            l.enabled = false;
            rays[i] = l;
        }
    }

    // Troca de mapa/run: liga ou desliga tudo e espalha as idades, para os 4 raios não nascerem juntos.
    public void Begin(bool on, int worldSeed)
    {
        enabledForMap = on;
        rng = new System.Random(worldSeed ^ 0x5A17);
        for (int i = 0; i < rays.Length; i++)
        {
            rays[i].enabled = false;
            placed[i] = false;
            life[i] = Mathf.Lerp(minLife, maxLife, (float)rng.NextDouble());
            age[i] = life[i] * (i / (float)rays.Length) - life[i]; // negativo = ainda esperando a vez
        }
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null) Tick(cam.transform.position, new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize), Time.deltaTime);
    }

    // Público pro eval.
    public void Tick(Vector2 center, Vector2 halfSize, float dt)
    {
        if (!enabledForMap) return;
        float day = 1f - DayNightLightController.Darkness01;
        for (int i = 0; i < rays.Length; i++)
        {
            var l = rays[i];
            age[i] += dt;
            if (age[i] < 0f) { if (l.enabled) l.enabled = false; continue; }
            if (!placed[i] || age[i] >= life[i]) Respawn(i, center, halfSize);
            l.transform.position += (Vector3)(drift * dt);
            float a = intensity * day * LightRayRules.Strength(age[i] / life[i]);
            bool on = a > 0.005f;
            if (l.enabled != on) l.enabled = on;
            if (on) l.intensity = a;
        }
    }

    private void Respawn(int i, Vector2 center, Vector2 halfSize)
    {
        age[i] = 0f;
        placed[i] = true;
        life[i] = Mathf.Lerp(minLife, maxLife, (float)rng.NextDouble());
        var p = center + new Vector2(((float)rng.NextDouble() * 2f - 1f) * halfSize.x * 0.8f, ((float)rng.NextDouble() * 2f - 1f) * halfSize.y * 0.8f);
        rays[i].transform.position = new Vector3(p.x, p.y, 0f);
    }

    // Textura/sprite criados em código não são assets — se não destruir, vazam.
    private void OnDestroy()
    {
        if (instance == this) instance = null;
        Release(cookie);
        Release(texture);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
