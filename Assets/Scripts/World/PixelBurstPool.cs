using UnityEngine;

// 2026-12-05 — etapa 4 do polimento visual (docs/superpowers/specs/2026-12-05-etapa4-particulas-rastros-design.md):
// pool global de partículas de 1–2 px (poeira nos pés, faíscas no acerto, rastro de projétil). Sprites de 1 px
// criados por código, posição presa ao pixel, alfa em degraus (PixelFxRules). Teto fixo de MaxParticles: cheio,
// recicla a mais velha. Pausa (GameplayGate fechado) congela tudo. Criado sob demanda, sem cena/prefab.
public class PixelBurstPool : MonoBehaviour
{
    public const int MaxParticles = 512; // 2026-12-08: rastro de perigo exagerado (2 px + faíscas) em horda de atiradores
    public const int FrontOrder = 1001; // faísca/rastro: por cima de tudo, pequenos e curtos
    public const int GroundOrder = -50; // poeira: acima da sombra (-100), abaixo das criaturas (0)
    private const float PixelsPerUnit = 8f;

    private static PixelBurstPool instance;

    private SpriteRenderer[] renderers;
    private Vector2[] pos, vel;
    private float[] age, life, gravity, baseAlpha;
    private Texture2D texture;
    private Sprite sprite;
    private Material litMaterial, unlitMaterial;
    private int active;

    public static int ActiveCount => instance != null ? instance.active : 0;

    private static PixelBurstPool Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("Pixel_Burst_Pool");
                instance = go.AddComponent<PixelBurstPool>();
                instance.Build();
            }
            return instance;
        }
    }

    public static void Emit(Vector2 position, Vector2 velocity, float gravityPerSecond, float lifeSeconds, Color color, int sizePx, bool front)
    {
        if (lifeSeconds <= 0f) return;
        Instance.Spawn(position, velocity, gravityPerSecond, lifeSeconds, color, sizePx, front);
    }

    // `count` partículas saindo de `position` em volta de `dir` (spreadDegrees = abertura total; 360 = círculo).
    public static void Burst(Vector2 position, int count, Vector2 dir, float spreadDegrees, float speed, float gravityPerSecond,
        float lifeSeconds, Color color, bool front, int sizePx = 1)
    {
        float baseAngle = dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 90f;
        for (int i = 0; i < count; i++)
        {
            float a = (baseAngle + Random.Range(-0.5f, 0.5f) * spreadDegrees) * Mathf.Deg2Rad;
            float s = speed * Random.Range(0.6f, 1.2f);
            float l = lifeSeconds * Random.Range(0.8f, 1.2f);
            Emit(position, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, gravityPerSecond, l, color, sizePx, front);
        }
    }

    private void Build()
    {
        texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (unlit != null) unlitMaterial = new Material(unlit);
        var lit = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
        if (lit != null) litMaterial = new Material(lit);

        renderers = new SpriteRenderer[MaxParticles];
        pos = new Vector2[MaxParticles];
        vel = new Vector2[MaxParticles];
        age = new float[MaxParticles];
        life = new float[MaxParticles];
        gravity = new float[MaxParticles];
        baseAlpha = new float[MaxParticles];
        for (int i = 0; i < MaxParticles; i++)
        {
            var go = new GameObject("P" + i);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Foreground";
            sr.enabled = false;
            renderers[i] = sr;
            age[i] = 1f;
            life[i] = 0f; // livre
        }
    }

    private void Spawn(Vector2 p, Vector2 v, float g, float l, Color color, int sizePx, bool front)
    {
        int i = PixelFxRules.PickSlot(age, life);
        if (age[i] < life[i]) active--; // reciclou uma viva
        pos[i] = p;
        vel[i] = v;
        gravity[i] = g;
        age[i] = 0f;
        life[i] = l;
        baseAlpha[i] = color.a;
        var sr = renderers[i];
        sr.color = color;
        sr.sortingOrder = front ? FrontOrder : GroundOrder;
        var mat = front ? unlitMaterial : litMaterial;
        if (mat != null && sr.sharedMaterial != mat) sr.sharedMaterial = mat;
        float px = Mathf.Clamp(sizePx, 1, 2);
        sr.transform.localScale = new Vector3(px, px, 1f);
        Place(i);
        sr.enabled = true;
        active++;
    }

    private void Update()
    {
        if (active == 0 || !GameplayGate.IsActive) return; // pausa congela
        Advance(Time.deltaTime);
    }

    // Público pro eval.
    public static void AdvanceForTest(float dt) { if (instance != null) instance.Advance(dt); }

    private void Advance(float dt)
    {
        for (int i = 0; i < MaxParticles; i++)
        {
            if (age[i] >= life[i]) continue;
            age[i] += dt;
            if (age[i] >= life[i])
            {
                renderers[i].enabled = false;
                active--;
                continue;
            }
            vel[i].y -= gravity[i] * dt;
            pos[i] += vel[i] * dt;
            var c = renderers[i].color;
            c.a = baseAlpha[i] * PixelFxRules.AlphaStep(age[i] / life[i]);
            renderers[i].color = c;
            Place(i);
        }
    }

    private void Place(int i)
    {
        Vector2 snapped = CloudShadowRules.SnapToPixel(pos[i], PixelsPerUnit);
        renderers[i].transform.position = new Vector3(snapped.x, snapped.y, 0f);
    }

    // Textura/sprite/materiais criados em código não são assets — se não destruir, vazam.
    private void OnDestroy()
    {
        if (instance == this) instance = null;
        Release(sprite);
        Release(texture);
        Release(litMaterial);
        Release(unlitMaterial);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
