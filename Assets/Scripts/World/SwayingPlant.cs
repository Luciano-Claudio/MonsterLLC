using System.Collections.Generic;
using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual (docs/superpowers/specs/2026-12-05-etapa6-ambiente-vivo-design.md):
// planta que balança com o vento (shader MonsterLLC/Sprite-Lit-Sway) e dobra quando herói/monstro passa
// (PlantPushSystem). Adicionada no spawn do prop (EnvironmentPropSO.sways). Base, altura, fase e empurrão vão por
// MaterialPropertyBlock — o shader calcula em espaço de mundo, então funciona com ou sem batch de sprites.
// Streaming esconde/reativa o prop: registro no OnEnable/OnDisable.
public class SwayingPlant : MonoBehaviour
{
    public const string MaterialPath = "Ambient/SpriteLitSway";
    private static readonly int BaseYId = Shader.PropertyToID("_SwayBaseY");
    private static readonly int HeightId = Shader.PropertyToID("_SwayHeight");
    private static readonly int PhaseId = Shader.PropertyToID("_SwayPhase");
    private static readonly int PushId = Shader.PropertyToID("_SwayPush");

    public static readonly List<SwayingPlant> All = new();
    private static Material swayMaterial;

    private SpriteRenderer[] renderers;
    private MaterialPropertyBlock block;
    private float phase;
    private float lastSentPush = float.NaN;

    public float Push { get; internal set; }
    public Bounds Bounds { get; private set; }

    public static SwayingPlant Attach(GameObject instance)
    {
        if (instance == null) return null;
        var p = instance.GetComponent<SwayingPlant>();
        if (p == null) p = instance.AddComponent<SwayingPlant>();
        return p;
    }

    public static Material SwayMaterial
    {
        get
        {
            if (swayMaterial == null) swayMaterial = Resources.Load<Material>(MaterialPath);
            return swayMaterial;
        }
    }

    private void Setup()
    {
        if (renderers != null) return;
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        block = new MaterialPropertyBlock();
        var mat = SwayMaterial;
        if (mat != null) foreach (var r in renderers) r.sharedMaterial = mat;
        Vector2 p = transform.position;
        phase = Mathf.Repeat(p.x * 0.7f + p.y * 0.3f, Mathf.PI * 2f);
    }

    private void OnEnable()
    {
        Setup();
        RefreshBounds();
        lastSentPush = float.NaN;
        Push = 0f;
        Send();
        All.Add(this);
        PlantPushSystem.Ensure();
    }

    private void OnDisable() => All.Remove(this);

    private void RefreshBounds()
    {
        bool any = false;
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var r in renderers)
        {
            if (r == null || r.sprite == null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        Bounds = b;
    }

    // Manda base/altura/fase/empurrão pro shader; só quando o empurrão mudou.
    internal void Send()
    {
        if (renderers == null || Mathf.Approximately(lastSentPush, Push)) return;
        lastSentPush = Push;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetFloat(BaseYId, Bounds.min.y);
            block.SetFloat(HeightId, Mathf.Max(0.01f, Bounds.size.y));
            block.SetFloat(PhaseId, phase);
            block.SetFloat(PushId, Push);
            r.SetPropertyBlock(block);
        }
    }
}
