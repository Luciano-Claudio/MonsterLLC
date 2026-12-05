using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md): manchas
// de luz grandes e fracas, fixas no mundo (LightPatchRules) — andar pelo mapa mostra contraste (clareiras mais
// claras, o resto um pouco mais escuro com a luz global do dia em 0,85). Só as células perto da câmera ganham
// luz, de um pool fixo (MaxLights). Cor por mapa. Criado em runtime pelo DayNightLightController.
public class LightPatches : MonoBehaviour
{
    public const int MaxLights = 16;

    [Tooltip("Tamanho da célula do mundo, em unidades. Cada célula tem no máximo 1 mancha.")]
    public float cellSize = 12f;
    [Range(0f, 1f)] public float chance = 0.45f;
    public float minRadius = 5f, maxRadius = 8f;
    public float minIntensity = 0.15f, maxIntensity = 0.3f;
    public Color color = Color.white;

    private static LightPatches instance;

    private readonly Dictionary<Vector2Int, Light2D> active = new();
    private readonly Stack<Light2D> free = new();
    private readonly List<Vector2Int> toRelease = new();
    private RectInt lastRect = new(int.MinValue, int.MinValue, 0, 0);
    private int seed;

    public static Color ColorFor(WeatherKind kind) => kind switch
    {
        WeatherKind.Arid => new Color(1f, 0.8f, 0.45f),     // Badlands: dourada
        WeatherKind.Rain => new Color(0.6f, 0.75f, 1f),     // Dreadwood: fria
        WeatherKind.Volcanic => new Color(1f, 0.45f, 0.3f), // Ashlands: avermelhada
        WeatherKind.VoidFog => new Color(0.65f, 0.4f, 1f),  // The Void: roxa
        _ => new Color(1f, 0.85f, 0.6f),                    // Heartlands: clareira quente
    };

    public static LightPatches Ensure(WeatherKind kind, int worldSeed)
    {
        if (instance == null)
        {
            var go = new GameObject("Light_Patches");
            instance = go.AddComponent<LightPatches>();
            for (int i = 0; i < MaxLights; i++) instance.free.Push(instance.CreateLight(i));
        }
        instance.Begin(ColorFor(kind), worldSeed);
        return instance;
    }

    public int ActiveCount => active.Count;

    private Light2D CreateLight(int i)
    {
        var child = new GameObject("Patch_" + i);
        child.transform.SetParent(transform, false);
        var l = child.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.blendStyleIndex = 0; // Multiply: soma com a luz global (clareia sem estourar)
        l.pointLightInnerRadius = 0f;
        l.falloffIntensity = 0.75f; // borda bem suave
        l.enabled = false;
        return l;
    }

    // Troca de mapa/run: apaga tudo e recomeça com a cor e a seed novas.
    public void Begin(Color patchColor, int worldSeed)
    {
        color = patchColor;
        seed = worldSeed;
        foreach (var l in active.Values) { l.enabled = false; free.Push(l); }
        active.Clear();
        lastRect = new RectInt(int.MinValue, int.MinValue, 0, 0);
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null) Refresh(cam.transform.position, new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize));
    }

    // Público pro eval: atualiza as manchas pra uma câmera em `center` vendo ±halfSize.
    public void Refresh(Vector2 center, Vector2 halfSize)
    {
        var rect = LightPatchRules.CellsAround(center, halfSize, cellSize, 1);
        if (rect.Equals(lastRect)) return;
        lastRect = rect;

        toRelease.Clear();
        foreach (var kv in active) if (!rect.Contains(kv.Key)) toRelease.Add(kv.Key);
        foreach (var c in toRelease) { var l = active[c]; l.enabled = false; free.Push(l); active.Remove(c); }

        for (int y = rect.yMin; y < rect.yMax; y++)
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                var cell = new Vector2Int(x, y);
                if (active.ContainsKey(cell) || free.Count == 0) continue;
                var p = LightPatchRules.PatchAt(x, y, seed, chance);
                if (!p.has) continue;
                var l = free.Pop();
                l.transform.position = new Vector3((x + p.offset01.x) * cellSize, (y + p.offset01.y) * cellSize, 0f);
                l.pointLightOuterRadius = Mathf.Lerp(minRadius, maxRadius, p.radius01);
                l.intensity = Mathf.Lerp(minIntensity, maxIntensity, p.intensity01);
                l.color = color;
                l.enabled = true;
                active[cell] = l;
            }
    }

    public Vector3 FirstActivePosition()
    {
        foreach (var l in active.Values) return l.transform.position;
        return Vector3.zero;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
