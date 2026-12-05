using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md): manchas
// de luz fixas no mundo (clareiras quentes no Heartlands, frias no Dreadwood...). O mundo é dividido em células;
// cada célula tem ou não uma mancha, com posição/raio/força sorteados pelo hash da célula + seed do mundo —
// determinístico: a mancha nunca muda de lugar nem "pisca" quando sai e volta pra tela.
public struct LightPatch
{
    public bool has;
    public Vector2 offset01;   // posição dentro da célula (0..1)
    public float radius01;     // 0 = raio mínimo, 1 = máximo
    public float intensity01;  // 0 = força mínima, 1 = máxima
}

public static class LightPatchRules
{
    private const int Channel = 960;

    public static LightPatch PatchAt(int cx, int cy, int seed, float chance)
    {
        bool has = WorldHash.Hash2DFloat(cx, cy, Channel, seed) < chance;
        if (!has) return default;
        return new LightPatch
        {
            has = true,
            offset01 = new Vector2(
                Mathf.Clamp01(WorldHash.Hash2DFloat(cx, cy, Channel + 1, seed)),
                Mathf.Clamp01(WorldHash.Hash2DFloat(cx, cy, Channel + 2, seed))),
            radius01 = Mathf.Clamp01(WorldHash.Hash2DFloat(cx, cy, Channel + 3, seed)),
            intensity01 = Mathf.Clamp01(WorldHash.Hash2DFloat(cx, cy, Channel + 4, seed)),
        };
    }

    // Células (de cellSize unidades) que cobrem center ± halfSize, mais `margin` de cada lado. Floor nos negativos.
    public static RectInt CellsAround(Vector2 center, Vector2 halfSize, float cellSize, int margin)
    {
        int xMin = Mathf.FloorToInt((center.x - halfSize.x) / cellSize) - margin;
        int yMin = Mathf.FloorToInt((center.y - halfSize.y) / cellSize) - margin;
        int xMax = Mathf.FloorToInt((center.x + halfSize.x) / cellSize) + margin; // inclusivo
        int yMax = Mathf.FloorToInt((center.y + halfSize.y) / cellSize) + margin;
        return new RectInt(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
    }
}
