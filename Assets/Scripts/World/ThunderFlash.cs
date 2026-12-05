using UnityEngine;

// 2026-12-05 — trovão do Dreadwood: de tempos em tempos (espera aleatória), um clarão que cobre a tela tocando os
// quadros da Thunder.png (cada quadro é uma cor chapada: roxo escuro → branco forte → branco fraco → cinza → roxo).
// Por cima de tudo do mundo, abaixo da UI. Criado em runtime pelo WeatherEffects.
[System.Serializable]
public class ThunderConfig
{
    public Sprite[] frames;
    public float fps = 12f;
    [Tooltip("Segundos entre um trovão e outro (sorteado entre min e max).")]
    public float minInterval = 12f;
    public float maxInterval = 30f;
    public string sortingLayer = "Foreground";
    public int sortingOrder = 1010;
}

public class ThunderFlash : MonoBehaviour
{
    private ThunderConfig config;
    private SpriteRenderer flash;
    private float elapsed; // < 0 = esperando o próximo trovão
    private System.Random rng;

    public static ThunderFlash Create(Transform parent, ThunderConfig config, int seed)
    {
        var go = new GameObject("Thunder");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<ThunderFlash>();
        t.config = config;
        t.rng = new System.Random(seed);
        t.flash = go.AddComponent<SpriteRenderer>();
        t.flash.sortingLayerName = config.sortingLayer;
        t.flash.sortingOrder = config.sortingOrder;
        t.flash.enabled = false;
        t.ScheduleNext();
        return t;
    }

    private void ScheduleNext() =>
        elapsed = -WeatherAnimRules.NextDelay((float)rng.NextDouble(), config.minInterval, config.maxInterval);

    public bool IsFlashing => flash.enabled;

    // Pra testar/forçar (ex.: eval): começa o clarão agora.
    public void StrikeNow() => elapsed = 0f;

    public void Tick(Camera cam, float dt)
    {
        if (cam == null || config.frames == null || config.frames.Length == 0) return;
        elapsed += dt;
        int frame = WeatherAnimRules.FrameAt(elapsed, config.fps, config.frames.Length);
        if (frame < 0)
        {
            if (elapsed >= 0f) ScheduleNext(); // acabou o clarão
            flash.enabled = false;
            return;
        }
        var sprite = config.frames[frame];
        flash.enabled = true;
        flash.sprite = sprite;
        // Quadro é cor chapada: basta esticar até cobrir a câmera (com folga).
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 size = sprite.bounds.size;
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        transform.localScale = new Vector3((halfW * 2f + 2f) / size.x, (halfH * 2f + 2f) / size.y, 1f);
    }
}
