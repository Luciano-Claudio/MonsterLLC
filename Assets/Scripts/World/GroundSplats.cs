using UnityEngine;

// 2026-12-05 — etapa 5 do polimento visual (docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md):
// mancha no chão quando o monstro morre (gosma, pó, cascalho, cinza ou sangue — JuiceRules.SplatColorFor), que
// some em degraus em ~4 s. 8 formatos gerados uma vez por código; pool fixo de MaxSplats (recicla a mais velha).
// Morte fora da câmera não gasta mancha. Abaixo das criaturas e acima da sombra.
public class GroundSplats : MonoBehaviour
{
    public const int MaxSplats = 48;
    public const int Shapes = 8;
    public const int SizePx = 6; // 2026-12-05: era 12 — usuário pediu poças com metade do tamanho (6/12/18 px pela escala 1–3)
    public const float Life = 4f;
    public const float Alpha = 0.8f;
    public const int SortingOrder = -2; // 2026-12-05: era -90 — usuário pediu Foreground ordem -2 (acima da poeira -50, abaixo das criaturas 0)
    private const float PixelsPerUnit = 8f;

    private static GroundSplats instance;

    private SpriteRenderer[] renderers;
    private float[] age;
    private Color[] colors;
    private Texture2D[] textures;
    private Sprite[] sprites;
    private Material litMaterial;
    private int nextShape;

    public static int ActiveCount
    {
        get
        {
            if (instance == null) return 0;
            int n = 0;
            for (int i = 0; i < MaxSplats; i++) if (instance.age[i] < Life) n++;
            return n;
        }
    }

    // worldWidth = largura do monstro: bosses ganham mancha 2x/3x (escala inteira, sem borrar o pixel).
    public static void Spawn(Vector2 position, string monsterName, float worldWidth, bool requireVisible = true)
    {
        if (requireVisible && !IsOnScreen(position)) return;
        if (instance == null) instance = new GameObject("Ground_Splats").AddComponent<GroundSplats>();
        instance.Place(position, JuiceRules.SplatColorFor(monsterName), Mathf.Clamp(Mathf.RoundToInt(worldWidth / 2.5f), 1, 3));
    }

    private static bool IsOnScreen(Vector2 p)
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return true;
        float h = cam.orthographicSize + 1f, w = cam.orthographicSize * cam.aspect + 1f;
        Vector2 c = cam.transform.position;
        return Mathf.Abs(p.x - c.x) <= w && Mathf.Abs(p.y - c.y) <= h;
    }

    private void Awake() => Build();

    private void Build()
    {
        if (renderers != null) return;
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        if (shader != null) litMaterial = new Material(shader);
        textures = new Texture2D[Shapes];
        sprites = new Sprite[Shapes];
        for (int s = 0; s < Shapes; s++)
        {
            var t = new Texture2D(SizePx, SizePx, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[SizePx * SizePx];
            for (int y = 0; y < SizePx; y++)
                for (int x = 0; x < SizePx; x++)
                    px[y * SizePx + x] = JuiceRules.SplatPixel(s, x, y, SizePx) ? Color.white : Color.clear;
            t.SetPixels(px);
            t.Apply();
            textures[s] = t;
            sprites[s] = Sprite.Create(t, new Rect(0, 0, SizePx, SizePx), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }
        renderers = new SpriteRenderer[MaxSplats];
        age = new float[MaxSplats];
        colors = new Color[MaxSplats];
        for (int i = 0; i < MaxSplats; i++)
        {
            var go = new GameObject("Splat_" + i);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = SortingOrder;
            if (litMaterial != null) sr.sharedMaterial = litMaterial;
            sr.enabled = false;
            renderers[i] = sr;
            age[i] = Life;
        }
    }

    private void Place(Vector2 position, Color color, int scale)
    {
        int slot = 0;
        for (int i = 0; i < MaxSplats; i++)
        {
            if (age[i] >= Life) { slot = i; break; }
            if (age[i] > age[slot]) slot = i;
        }
        var sr = renderers[slot];
        sr.sprite = sprites[nextShape];
        nextShape = (nextShape + 1) % Shapes;
        sr.flipX = Random.value < 0.5f;
        color.a = Alpha;
        colors[slot] = color;
        sr.color = color;
        Vector2 snapped = CloudShadowRules.SnapToPixel(position, PixelsPerUnit);
        sr.transform.SetPositionAndRotation(new Vector3(snapped.x, snapped.y, 0f), Quaternion.identity);
        sr.transform.localScale = new Vector3(scale, scale, 1f);
        sr.enabled = true;
        age[slot] = 0f;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        Advance(Time.deltaTime);
    }

    public static void AdvanceForTest(float dt) { if (instance != null) instance.Advance(dt); }

    private void Advance(float dt)
    {
        for (int i = 0; i < MaxSplats; i++)
        {
            if (age[i] >= Life) continue;
            age[i] += dt;
            if (age[i] >= Life) { renderers[i].enabled = false; continue; }
            // Fica cheia a maior parte da vida e some em degraus no fim.
            float t = Mathf.InverseLerp(Life * 0.6f, Life, age[i]);
            var c = colors[i];
            c.a = Alpha * (t <= 0f ? 1f : PixelFxRules.AlphaStep(t));
            renderers[i].color = c;
        }
    }

    // Texturas/sprites/material criados em código não são assets — se não destruir, vazam.
    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (sprites != null) foreach (var s in sprites) Release(s);
        if (textures != null) foreach (var t in textures) Release(t);
        Release(litMaterial);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
