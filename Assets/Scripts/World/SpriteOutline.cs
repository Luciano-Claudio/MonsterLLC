using UnityEngine;

// 2026-12-05 — etapa 7 do polimento visual (docs/superpowers/specs/2026-12-05-etapa7-contorno-design.md):
// contorno de 1 px (shader MonsterLLC/Sprite-Lit-Outline) no herói/pet e aura pulsando em boss/mini boss.
// Troca o material só se o atual for o Sprite-Lit-Default (material especial fica como está) e guarda o original
// pra Remove (monstro do pool que deixa de ser boss). Cor por MaterialPropertyBlock; pulso para com a pausa.
public class SpriteOutline : MonoBehaviour
{
    public const string MaterialPath = "Visual/SpriteLitOutline";
    public const string DefaultShaderName = "Universal Render Pipeline/2D/Sprite-Lit-Default";
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static Material outlineMaterial;

    private SpriteRenderer target;
    private Material original;
    private MaterialPropertyBlock block;
    private float time;

    public OutlineKind Kind { get; private set; }
    private Color? customColor; // projétil de monstro: cor da própria paleta (DangerPaletteRules) em vez da do tipo
    public bool Active => target != null && target.sharedMaterial == OutlineMaterial && OutlineMaterial != null;

    public static Material OutlineMaterial
    {
        get
        {
            if (outlineMaterial == null) outlineMaterial = Resources.Load<Material>(MaterialPath);
            return outlineMaterial;
        }
    }

    // Liga (ou troca o tipo do) contorno no renderer. Nulo se o material atual não for o padrão.
    public static SpriteOutline Apply(SpriteRenderer renderer, OutlineKind kind, Color? color = null)
    {
        if (renderer == null || OutlineMaterial == null) return null;
        var o = renderer.GetComponent<SpriteOutline>();
        if (o == null)
        {
            var mat = renderer.sharedMaterial;
            if (mat == null || mat.shader == null || mat.shader.name != DefaultShaderName) return null; // material especial
            o = renderer.gameObject.AddComponent<SpriteOutline>();
            o.target = renderer;
            o.original = mat;
            o.block = new MaterialPropertyBlock();
        }
        o.Kind = kind;
        o.customColor = color;
        o.time = 0f;
        o.target.sharedMaterial = OutlineMaterial;
        o.SetColor(o.BaseColor);
        o.enabled = OutlineRules.Pulses(kind);
        return o;
    }

    public static void Remove(SpriteRenderer renderer)
    {
        if (renderer == null) return;
        var o = renderer.GetComponent<SpriteOutline>();
        if (o == null) return;
        o.SetColor(Color.clear);
        if (o.original != null) renderer.sharedMaterial = o.original;
        o.enabled = false;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return; // pausa congela o pulso
        Tick(Time.deltaTime);
    }

    // Público pro eval.
    public void Tick(float dt)
    {
        time += dt;
        var c = BaseColor;
        c.a *= OutlineRules.PulseAlpha(time);
        SetColor(c);
    }

    private Color BaseColor => customColor ?? OutlineRules.ColorFor(Kind);

    public Color CurrentColor
    {
        get
        {
            if (target == null) return Color.clear;
            target.GetPropertyBlock(block);
            return block.GetColor(OutlineColorId);
        }
    }

    private void SetColor(Color c)
    {
        if (target == null) return;
        target.GetPropertyBlock(block);
        block.SetColor(OutlineColorId, c);
        target.SetPropertyBlock(block);
    }
}
