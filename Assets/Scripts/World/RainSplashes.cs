using UnityEngine;

// 2026-12-05 — chuva do Dreadwood: gotas caindo no chão. Rain_Splash tem 3 linhas = 3 animações diferentes de gota
// (3, 3 e 4 quadros de 16x16). Cada respingo nasce num lugar aleatório da tela, toca 1 animação sorteada e espera um
// pouco antes de nascer de novo em outro lugar. Fica no chão (acima do terreno, abaixo de props/heróis/monstros).
// Criado em runtime pelo WeatherEffects.
[System.Serializable]
public class SplashAnimation
{
    public Sprite[] frames;
}

[System.Serializable]
public class RainSplashConfig
{
    [Tooltip("Uma entrada por linha da Rain_Splash (cada linha = 1 animação de gota caindo).")]
    public SplashAnimation[] animations = new SplashAnimation[0];
    [Tooltip("Quantos respingos podem estar tocando ao mesmo tempo.")]
    public int count = 80; // 30 pareceu pouco pro usuário (2026-12-05)
    public float fps = 12f;
    [Tooltip("Espera (s) entre um respingo acabar e nascer de novo em outro lugar.")]
    public float minDelay = 0.05f;
    public float maxDelay = 0.3f;
    [Tooltip("Sorting layer/ordem do chão: terreno usa Default até 3; props/heróis ficam em Foreground.")]
    public string sortingLayer = "Default";
    public int sortingOrder = 10;
}

public class RainSplashes : MonoBehaviour
{
    private const float PixelsPerUnit = 8f;

    private RainSplashConfig config;
    private SpriteRenderer[] splashes;
    private float[] elapsed; // < 0 = esperando pra nascer
    private int[] variant;
    private System.Random rng;
    private Camera lastCam;

    public static RainSplashes Create(Transform parent, RainSplashConfig config, int seed)
    {
        var go = new GameObject("Rain_Splashes");
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<RainSplashes>();
        s.Build(config, seed);
        return s;
    }

    private void Build(RainSplashConfig cfg, int seed)
    {
        config = cfg;
        rng = new System.Random(seed);
        int n = Mathf.Max(0, cfg.count);
        splashes = new SpriteRenderer[n];
        elapsed = new float[n];
        variant = new int[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject($"Splash_{i}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = cfg.sortingLayer;
            sr.sortingOrder = cfg.sortingOrder;
            sr.enabled = false;
            splashes[i] = sr;
            elapsed[i] = -(float)rng.NextDouble() * cfg.maxDelay * 2f; // começam espalhados no tempo
        }
    }

    public void Tick(Camera cam, float dt)
    {
        if (cam == null || config.animations == null || config.animations.Length == 0) return;
        for (int i = 0; i < splashes.Length; i++)
        {
            bool waiting = elapsed[i] < 0f;
            elapsed[i] += dt;
            if (waiting && elapsed[i] >= 0f) Respawn(i, cam);

            var frames = config.animations[variant[i]].frames;
            int frame = WeatherAnimRules.FrameAt(elapsed[i], config.fps, frames != null ? frames.Length : 0);
            var sr = splashes[i];
            if (frame < 0)
            {
                sr.enabled = false;
                if (!waiting) elapsed[i] = -WeatherAnimRules.NextDelay((float)rng.NextDouble(), config.minDelay, config.maxDelay);
                continue;
            }
            sr.enabled = true;
            sr.sprite = frames[frame];
        }
    }

    private void Respawn(int i, Camera cam)
    {
        variant[i] = rng.Next(config.animations.Length);
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        var p = c + new Vector2((float)(rng.NextDouble() * 2 - 1) * halfW, (float)(rng.NextDouble() * 2 - 1) * halfH);
        p = CloudShadowRules.SnapToPixel(p, PixelsPerUnit);
        splashes[i].transform.position = new Vector3(p.x, p.y, 0f);
    }
}
