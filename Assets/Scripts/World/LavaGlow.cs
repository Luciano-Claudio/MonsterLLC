using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md): a lava
// do Ashlands brilha. Blocos de blockSize×blockSize células em volta da câmera; bloco com lava (amostra das
// células nos tilemaps do ChunkTerrainGenerator, só leitura) ganha 1 luz laranja Additive fraca pulsando devagar.
// Pool fixo (MaxLights). Reconfere de tempos em tempos porque os chunks entram por streaming.
public class LavaGlow : MonoBehaviour
{
    public const int MaxLights = 12;

    public int blockSize = 6;
    public float radius = 5f;
    public float intensity = 0.2f;
    public Color color = new(1f, 0.45f, 0.15f);
    [Tooltip("Segundos entre reconferências (chunks novos chegam por streaming).")]
    public float recheckInterval = 1f;

    private static LavaGlow instance;

    private readonly Dictionary<Vector2Int, (Light2D light, float phase)> active = new();
    private readonly Stack<Light2D> free = new();
    private readonly List<Vector2Int> toRelease = new();
    private readonly List<Tilemap> tilemaps = new();
    private RectInt lastRect;
    private float nextCheck;

    public int ActiveCount => active.Count;

    // Liga só no mapa vulcânico (onde existe lava); nos outros, apaga e fica parado.
    public static LavaGlow Ensure(WeatherKind kind)
    {
        if (instance == null)
        {
            var go = new GameObject("Lava_Glow");
            instance = go.AddComponent<LavaGlow>();
            for (int i = 0; i < MaxLights; i++) instance.free.Push(instance.CreateLight(i));
        }
        instance.Begin(kind == WeatherKind.Volcanic);
        return instance;
    }

    private Light2D CreateLight(int i)
    {
        var child = new GameObject("Lava_" + i);
        child.transform.SetParent(transform, false);
        var l = child.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.blendStyleIndex = LightFlashPool.AdditiveBlendStyle;
        l.pointLightInnerRadius = 0f;
        l.falloffIntensity = 0.7f;
        l.enabled = false;
        return l;
    }

    public void Begin(bool on)
    {
        foreach (var a in active.Values) { a.light.enabled = false; free.Push(a.light); }
        active.Clear();
        tilemaps.Clear();
        enabled = on;
        if (!on) return;
        var gen = FindAnyObjectByType<ChunkTerrainGenerator>();
        if (gen != null) UseTilemaps(gen.tierBaseTilemaps, gen.patchesTilemap, gen.nestedTilemap);
        nextCheck = 0f;
    }

    // Público pro eval: tilemaps onde procurar lava.
    public void UseTilemaps(Tilemap[] bases, params Tilemap[] others)
    {
        tilemaps.Clear();
        if (bases != null) foreach (var t in bases) if (t != null) tilemaps.Add(t);
        foreach (var t in others) if (t != null) tilemaps.Add(t);
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam != null) Refresh(cam.transform.position, new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize), Time.time);
        float now = Time.time;
        foreach (var a in active.Values) a.light.intensity = intensity * LavaGlowRules.Pulse(now, a.phase);
        if (GameplayGate.IsActive) TickHeat(Time.deltaTime);
    }

    // Etapa 6 (ambiente vivo): ar tremendo de calor — linhas onduladas de 4 pixels claros, quase transparentes,
    // subindo dos blocos de lava ativos. Usa o PixelBurstPool (teto de 256), sem luz e sem distorção de tela.
    public const float HeatInterval = 0.25f;
    public const float HeatChance = 0.35f;
    public static readonly Color HeatColor = new(1f, 0.75f, 0.45f, 0.3f);
    private float heatTimer;

    // Público pro eval.
    public int TickHeat(float dt)
    {
        heatTimer += dt;
        if (heatTimer < HeatInterval) return 0;
        heatTimer -= HeatInterval;
        int lines = 0;
        foreach (var a in active.Values)
        {
            if (Random.value >= HeatChance) continue;
            Vector2 p = (Vector2)a.light.transform.position + new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 1f));
            float ph = Random.value * 6.28f;
            for (int i = 0; i < 4; i++)
                PixelBurstPool.Emit(p + new Vector2(Mathf.Round(Mathf.Sin(i * 1.3f + ph)) / 8f, i / 8f), new Vector2(0f, 0.8f), 0f, 0.8f, HeatColor, 1, front: false);
            lines++;
        }
        return lines;
    }

    public void Refresh(Vector2 center, Vector2 halfSize, float now)
    {
        if (tilemaps.Count == 0) return;
        var grid = tilemaps[0];
        var minCell = (Vector2Int)grid.WorldToCell(center - halfSize);
        var maxCell = (Vector2Int)grid.WorldToCell(center + halfSize);
        var bMin = LavaGlowRules.BlockOf(minCell, blockSize) - Vector2Int.one;
        var bMax = LavaGlowRules.BlockOf(maxCell, blockSize) + Vector2Int.one;
        var rect = new RectInt(bMin.x, bMin.y, bMax.x - bMin.x + 1, bMax.y - bMin.y + 1);
        if (rect.Equals(lastRect) && now < nextCheck) return;
        lastRect = rect;
        nextCheck = now + recheckInterval;

        toRelease.Clear();
        foreach (var kv in active) if (!rect.Contains(kv.Key)) toRelease.Add(kv.Key);
        foreach (var b in toRelease) { var a = active[b]; a.light.enabled = false; free.Push(a.light); active.Remove(b); }

        for (int by = rect.yMin; by < rect.yMax; by++)
            for (int bx = rect.xMin; bx < rect.xMax; bx++)
            {
                var block = new Vector2Int(bx, by);
                if (active.ContainsKey(block) || free.Count == 0) continue;
                if (!TryLavaCenter(block, out Vector3 world)) continue;
                var l = free.Pop();
                l.transform.position = world;
                l.pointLightOuterRadius = radius;
                l.color = color;
                l.enabled = true;
                active[block] = (l, (bx * 7 + by * 13) * 0.37f);
            }
    }

    // Amostra as células do bloco de 2 em 2; centro médio das que têm lava.
    private bool TryLavaCenter(Vector2Int block, out Vector3 world)
    {
        world = default;
        Vector3 sum = Vector3.zero;
        int hits = 0;
        int x0 = block.x * blockSize, y0 = block.y * blockSize;
        for (int y = y0; y < y0 + blockSize; y += 2)
            for (int x = x0; x < x0 + blockSize; x += 2)
            {
                var cell = new Vector3Int(x, y, 0);
                foreach (var t in tilemaps)
                {
                    var tile = t.GetTile(cell);
                    if (tile == null || !LavaGlowRules.IsLavaTile(tile.name)) continue;
                    sum += t.GetCellCenterWorld(cell);
                    hits++;
                    break;
                }
            }
        if (hits == 0) return false;
        world = sum / hits;
        world.z = 0f;
        return true;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
