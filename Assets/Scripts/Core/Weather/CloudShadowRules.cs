using System.Collections.Generic;
using UnityEngine;

// 2026-12-05 — sombras de nuvem do Heartlands (docs/superpowers/specs/2026-12-05-weather-nuvens-heartlands-design.md).
// Regras puras: onde tem nuvem (mesmo ruído das manchas de terreno), quais células a câmera vê no espaço do
// tilemap que anda com o vento, e quais faixas pintar/apagar quando essa área muda.
public static class CloudShadowRules
{
    // Mesma regra do TerrainMask.ShouldPaintOverlay.
    public static bool IsCloud(int x, int y, float seedX, float seedY, float scale, float coverage) =>
        TerrainMask.ShouldPaintOverlay(x, y, seedX, seedY, scale, coverage);

    // Células (espaço do tilemap, cellSize 1) que cobrem a área [camMin, camMax] do mundo com o tilemap
    // deslocado por gridOffset, mais `margin` células de cada lado. Floor também nos negativos.
    public static RectInt VisibleCells(Vector2 camMin, Vector2 camMax, Vector2 gridOffset, int margin)
    {
        int xMin = Mathf.FloorToInt(camMin.x - gridOffset.x) - margin;
        int yMin = Mathf.FloorToInt(camMin.y - gridOffset.y) - margin;
        int xMax = Mathf.FloorToInt(camMax.x - gridOffset.x) + margin; // inclusivo
        int yMax = Mathf.FloorToInt(camMax.y - gridOffset.y) + margin;
        return new RectInt(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
    }

    // Anda pixel a pixel (PPU 8 = 1/8 de unidade) — casa com o Pixel Perfect.
    public static Vector2 SnapToPixel(Vector2 p, float ppu = 8f) =>
        new Vector2(Mathf.Round(p.x * ppu) / ppu, Mathf.Round(p.y * ppu) / ppu);

    // Faixas sem sobreposição: toClear = old − now, toPaint = now − old.
    public static void Diff(RectInt old, RectInt now, List<RectInt> toClear, List<RectInt> toPaint)
    {
        toClear.Clear();
        toPaint.Clear();
        Subtract(old, now, toClear);
        Subtract(now, old, toPaint);
    }

    // a − b em até 4 retângulos: faixas inteiras de baixo/cima, e laterais só na altura da interseção.
    private static void Subtract(RectInt a, RectInt b, List<RectInt> output)
    {
        if (a.width <= 0 || a.height <= 0) return;
        int ixMin = Mathf.Max(a.xMin, b.xMin), ixMax = Mathf.Min(a.xMax, b.xMax);
        int iyMin = Mathf.Max(a.yMin, b.yMin), iyMax = Mathf.Min(a.yMax, b.yMax);
        if (ixMin >= ixMax || iyMin >= iyMax) { output.Add(a); return; }

        if (iyMin > a.yMin) output.Add(new RectInt(a.xMin, a.yMin, a.width, iyMin - a.yMin));
        if (iyMax < a.yMax) output.Add(new RectInt(a.xMin, iyMax, a.width, a.yMax - iyMax));
        if (ixMin > a.xMin) output.Add(new RectInt(a.xMin, iyMin, ixMin - a.xMin, iyMax - iyMin));
        if (ixMax < a.xMax) output.Add(new RectInt(ixMax, iyMin, a.xMax - ixMax, iyMax - iyMin));
    }
}
