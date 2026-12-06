using System.Collections.Generic;
using UnityEngine;

// Linhas pretas entre os tiles na build WebGL (2026-12-06): pela precisão da GPU no WebGL, a borda de cada
// tile às vezes lê 1 pixel além do próprio retângulo — e nas folhas de tiles esse vizinho costuma ser o vão
// transparente entre os tiles, mostrando o fundo preto da câmera. Pinta o anel de 1 px TRANSPARENTE em volta
// de cada tile com a cor da borda mais próxima. Nunca mexe em pixel dentro de algum tile nem em pixel já
// colorido, então o que aparece na tela (o retângulo de cada sprite) fica idêntico.
public static class TileGutterExtrude
{
    // pixels: linha a linha de baixo pra cima (igual Texture2D.GetPixels32); rects no mesmo espaço.
    // Devolve quantos pixels mudaram (0 = folha já estava extrudada).
    public static int Extrude(Color32[] pixels, int width, int height, IReadOnlyList<RectInt> rects)
    {
        var inTile = new bool[pixels.Length];
        for (int r = 0; r < rects.Count; r++)
        {
            var rc = rects[r];
            for (int y = Mathf.Max(0, rc.yMin); y < Mathf.Min(height, rc.yMax); y++)
                for (int x = Mathf.Max(0, rc.xMin); x < Mathf.Min(width, rc.xMax); x++)
                    inTile[y * width + x] = true;
        }

        int changed = 0;
        for (int r = 0; r < rects.Count; r++)
        {
            var rc = rects[r];
            for (int y = rc.yMin - 1; y <= rc.yMax; y++)
            {
                for (int x = rc.xMin - 1; x <= rc.xMax; x++)
                {
                    if (x >= rc.xMin && x < rc.xMax && y >= rc.yMin && y < rc.yMax) continue; // dentro do tile
                    if (x < 0 || y < 0 || x >= width || y >= height) continue;
                    int i = y * width + x;
                    if (inTile[i] || pixels[i].a != 0) continue; // outro tile ou já colorido: nunca mexe
                    // Borda mais próxima do próprio tile (clamp pra dentro do retângulo).
                    int sx = Mathf.Clamp(x, rc.xMin, rc.xMax - 1);
                    int sy = Mathf.Clamp(y, rc.yMin, rc.yMax - 1);
                    var src = pixels[sy * width + sx];
                    if (src.a == 0) continue; // borda transparente (vegetação): nada pra espalhar
                    pixels[i] = src;
                    changed++;
                }
            }
        }
        return changed;
    }
}
