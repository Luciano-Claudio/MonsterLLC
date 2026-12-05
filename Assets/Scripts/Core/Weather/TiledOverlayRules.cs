using UnityEngine;

// 2026-12-05 — tempestade de areia do Badlands (docs/superpowers/specs/2026-12-05-weather-sandstorm-badlands-design.md).
// Regras puras das camadas tiled que cobrem a câmera: tamanho, posição alinhada à fase do padrão no mundo e
// "dar a volta" das rajadas na área da câmera.
public static class TiledOverlayRules
{
    // Tamanho (unidades) que cobre a câmera com 1 ladrilho de folga de cada lado. Nº de ladrilhos sempre PAR:
    // assim o canto e o centro do retângulo caem na mesma fase do padrão, comece o Tiled de onde começar.
    public static Vector2 CoverSize(float halfWidth, float halfHeight, float tile) =>
        new Vector2(EvenTiles(halfWidth * 2f, tile) * tile, EvenTiles(halfHeight * 2f, tile) * tile);

    private static int EvenTiles(float length, float tile)
    {
        int n = Mathf.CeilToInt(length / tile - 0.0001f) + 2;
        return n % 2 == 0 ? n : n + 1;
    }

    // Centro do retângulo tiled: o mais perto possível da câmera, mas sempre a um múltiplo inteiro de ladrilho
    // a partir de `scroll` (a posição do padrão no mundo) — o padrão fica preso ao mundo e anda com o vento.
    public static Vector2 AnchorCenter(Vector2 cam, Vector2 scroll, float tile) =>
        new Vector2(scroll.x + Mathf.Round((cam.x - scroll.x) / tile) * tile,
                    scroll.y + Mathf.Round((cam.y - scroll.y) / tile) * tile);

    // Traz `p` de volta pra dentro de [center − half, center + half) em cada eixo (sai por um lado, entra pelo outro).
    public static Vector2 WrapAround(Vector2 p, Vector2 center, Vector2 half) =>
        new Vector2(center.x - half.x + Mathf.Repeat(p.x - (center.x - half.x), half.x * 2f),
                    center.y - half.y + Mathf.Repeat(p.y - (center.y - half.y), half.y * 2f));
}
