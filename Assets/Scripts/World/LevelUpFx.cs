using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 5 do polimento visual (docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md):
// level-up = anel de pixels saindo do herói (onda de choque) + coluna de luz suave sobre ele com faíscas subindo.
// O level-up abre a tela de cartas (pausa): o efeito nasce congelado por trás e termina quando o jogo volta.
// Vários níveis de uma vez reiniciam o efeito (1 coluna só). Fica no herói (adicionado pelo HeroActionFx).
public class LevelUpFx : MonoBehaviour
{
    public const float Duration = 0.8f;
    public const int RingCount = 32;
    public const float RingSpeed = 9f;
    public const int CookieWidth = 16, CookieHeight = 64;
    private const float PixelsPerUnit = 8f;
    private static readonly Color RingColor = new(1f, 1f, 0.85f);
    private static readonly Color SparkColor = new(1f, 0.85f, 0.35f);

    private Light2D column;
    private Texture2D texture;
    private Sprite cookie;
    private float remaining;
    private float sparkTimer;

    public bool IsPlaying => remaining > 0f;
    public Light2D Column => column;

    private void OnEnable() => GameEvents.OnHeroLeveledUp += HandleLevelUp;
    private void OnDisable()
    {
        GameEvents.OnHeroLeveledUp -= HandleLevelUp;
        remaining = 0f;
        if (column != null) column.enabled = false;
    }

    private void HandleLevelUp(int level) => Play();

    public void Play()
    {
        EnsureColumn();
        Vector2 feet = transform.position;
        for (int i = 0; i < RingCount; i++)
        {
            float a = i * (2f * Mathf.PI / RingCount);
            PixelBurstPool.Emit(feet, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * RingSpeed, 0f, 0.35f, RingColor, 1, front: true);
        }
        remaining = Duration; // reinicia se já estava tocando
        sparkTimer = 0f;
        column.enabled = true;
        Apply();
    }

    private void Update()
    {
        if (remaining <= 0f || !GameplayGate.IsActive) return;
        Tick(Time.deltaTime);
    }

    // Público pro eval.
    public void Tick(float dt)
    {
        remaining -= dt;
        sparkTimer += dt;
        while (sparkTimer >= 0.1f)
        {
            sparkTimer -= 0.1f;
            for (int i = 0; i < 6; i++)
            {
                var p = (Vector2)transform.position + new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0f, 0.5f));
                PixelBurstPool.Emit(p, new Vector2(0f, Random.Range(3f, 5f)), 0f, 0.4f, SparkColor, 1, front: true);
            }
        }
        if (remaining <= 0f) { remaining = 0f; column.enabled = false; return; }
        Apply();
    }

    private void Apply() => column.intensity = 0.8f * LightRayRules.Strength(1f - remaining / Duration);

    private void EnsureColumn()
    {
        if (column != null) return;
        texture = new Texture2D(CookieWidth, CookieHeight, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[CookieWidth * CookieHeight];
        for (int y = 0; y < CookieHeight; y++)
            for (int x = 0; x < CookieWidth; x++)
            {
                // Coluna vertical em 3 degraus (centro cheio), afinando no topo.
                float d = Mathf.Abs(x + 0.5f - CookieWidth * 0.5f) / (CookieWidth * 0.5f);
                int level = d < 0.33f ? 3 : d < 0.66f ? 2 : d < 1f ? 1 : 0;
                if (y > CookieHeight * 0.75f) level = Mathf.Max(0, level - 1);
                px[y * CookieWidth + x] = new Color(1f, 1f, 1f, level / 3f);
            }
        texture.SetPixels(px);
        texture.Apply();
        cookie = Sprite.Create(texture, new Rect(0, 0, CookieWidth, CookieHeight), new Vector2(0.5f, 0f), PixelsPerUnit);
        var go = new GameObject("LevelUp_Column");
        go.transform.SetParent(transform, false);
        column = go.AddComponent<Light2D>();
        column.lightType = Light2D.LightType.Sprite;
        column.lightCookieSprite = cookie;
        column.blendStyleIndex = 0; // Multiply: clareia o herói e o chão em volta, sem borrão por cima
        column.color = new Color(1f, 0.95f, 0.7f);
        column.intensity = 0f;
        column.enabled = false;
    }

    private void OnDestroy()
    {
        Release(cookie);
        Release(texture);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
