using UnityEngine;

// 2026-12-05 — etapa 5 do polimento visual (docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md):
// chegada de boss/mini boss = rachadura no chão (desenhada por código, some em 3 s) + fumaça (PixelBurstPool).
// Não atrasa o spawn (os horários dos bosses continuam iguais). A horda comum nasce fora da tela: sem aviso.
public class BossArrivalFx : MonoBehaviour
{
    public const int Width = 32, Height = 16;
    public const float Life = 3f;
    public const int MaxCracks = 4;
    private const float PixelsPerUnit = 8f;
    private static readonly Color CrackColor = new(0.08f, 0.06f, 0.05f, 0.85f);
    private static readonly Color SmokeColor = new(0.55f, 0.53f, 0.5f, 0.9f);

    private static BossArrivalFx instance;

    private SpriteRenderer[] cracks;
    private float[] age;
    private Texture2D texture;
    private Sprite sprite;
    private Material litMaterial;

    public static int ActiveCracks
    {
        get
        {
            if (instance == null) return 0;
            int n = 0;
            foreach (var a in instance.age) if (a < Life) n++;
            return n;
        }
    }

    public static void Play(Vector2 position)
    {
        if (instance == null) instance = new GameObject("Boss_Arrival_Fx").AddComponent<BossArrivalFx>();
        instance.Build();
        instance.Place(position);
        PixelBurstPool.Burst(position, 24, Vector2.up, 360f, 3f, -1f, 0.8f, SmokeColor, front: false, sizePx: 2);
    }

    // Rachadura: 3 riscos tortos saindo do centro, com galhos, em pixels (passeio aleatório determinístico).
    public static bool[] CrackMask(int seed)
    {
        var mask = new bool[Width * Height];
        var rng = new System.Random(seed);
        for (int arm = 0; arm < 3; arm++)
        {
            int x = Width / 2, y = Height / 2;
            int dir = arm == 0 ? -1 : arm == 1 ? 1 : (rng.Next(2) * 2 - 1);
            int steps = 9 + rng.Next(6);
            for (int s = 0; s < steps; s++)
            {
                if (x >= 0 && x < Width && y >= 0 && y < Height) mask[y * Width + x] = true;
                x += dir;
                int r = rng.Next(5);
                if (r == 0) y++; else if (r == 1) y--;
                if (s == 4 && rng.Next(2) == 0) // galho curto
                {
                    int bx = x, by = y;
                    for (int b = 0; b < 4; b++)
                    {
                        by += rng.Next(2) == 0 ? 1 : -1;
                        bx += dir;
                        if (bx >= 0 && bx < Width && by >= 0 && by < Height) mask[by * Width + bx] = true;
                    }
                }
            }
        }
        return mask;
    }

    private void Build()
    {
        if (cracks != null) return;
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        if (shader != null) litMaterial = new Material(shader);
        texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var mask = CrackMask(7);
        var px = new Color[Width * Height];
        for (int i = 0; i < px.Length; i++) px[i] = mask[i] ? Color.white : Color.clear;
        texture.SetPixels(px);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        cracks = new SpriteRenderer[MaxCracks];
        age = new float[MaxCracks];
        for (int i = 0; i < MaxCracks; i++)
        {
            var go = new GameObject("Crack_" + i);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = -95; // acima da sombra, abaixo da mancha/poeira
            if (litMaterial != null) sr.sharedMaterial = litMaterial;
            sr.enabled = false;
            cracks[i] = sr;
            age[i] = Life;
        }
    }

    private void Place(Vector2 position)
    {
        int slot = 0;
        for (int i = 0; i < MaxCracks; i++)
        {
            if (age[i] >= Life) { slot = i; break; }
            if (age[i] > age[slot]) slot = i;
        }
        var sr = cracks[slot];
        Vector2 snapped = CloudShadowRules.SnapToPixel(position, PixelsPerUnit);
        sr.transform.position = new Vector3(snapped.x, snapped.y, 0f);
        sr.flipX = Random.value < 0.5f;
        sr.color = CrackColor;
        sr.enabled = true;
        age[slot] = 0f;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive || cracks == null) return;
        Advance(Time.deltaTime);
    }

    public static void AdvanceForTest(float dt) { if (instance != null) instance.Advance(dt); }

    private void Advance(float dt)
    {
        for (int i = 0; i < MaxCracks; i++)
        {
            if (age[i] >= Life) continue;
            age[i] += dt;
            if (age[i] >= Life) { cracks[i].enabled = false; continue; }
            var c = CrackColor;
            float t = Mathf.InverseLerp(Life * 0.5f, Life, age[i]);
            c.a *= t <= 0f ? 1f : PixelFxRules.AlphaStep(t);
            cracks[i].color = c;
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        Release(sprite);
        Release(texture);
        Release(litMaterial);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
