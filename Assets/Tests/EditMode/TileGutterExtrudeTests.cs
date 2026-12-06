using NUnit.Framework;
using UnityEngine;

// Linhas pretas entre os tiles na build WebGL (2026-12-06): a borda de cada tile lia 1 pixel além do
// retângulo dele, caindo no vão transparente da folha. A correção pinta esse vão com a cor da borda.
public class TileGutterExtrudeTests
{
    private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    private static readonly Color32 Red = new Color32(255, 0, 0, 255);
    private static readonly Color32 Blue = new Color32(0, 0, 255, 255);

    private static Color32[] Blank(int w, int h)
    {
        var p = new Color32[w * h];
        for (int i = 0; i < p.Length; i++) p[i] = Clear;
        return p;
    }

    [Test]
    public void Transparent_gutter_gets_the_tile_border_color()
    {
        // Folha 4x4, tile 2x2 vermelho em (1,1).
        var px = Blank(4, 4);
        for (int x = 1; x <= 2; x++) for (int y = 1; y <= 2; y++) px[y * 4 + x] = Red;
        int changed = TileGutterExtrude.Extrude(px, 4, 4, new[] { new RectInt(1, 1, 2, 2) });
        Assert.AreEqual(12, changed, "anel inteiro de 1 px em volta (4 lados + 4 cantos)");
        Assert.AreEqual(Red, px[1 * 4 + 0], "esquerda");
        Assert.AreEqual(Red, px[1 * 4 + 3], "direita");
        Assert.AreEqual(Red, px[0 * 4 + 1], "baixo");
        Assert.AreEqual(Red, px[3 * 4 + 2], "cima");
        Assert.AreEqual(Red, px[0], "canto");
    }

    [Test]
    public void Pixels_inside_other_tiles_are_never_touched()
    {
        // Dois tiles 1x1 colados: nenhum pode pintar o outro.
        var px = Blank(2, 1);
        px[0] = Red; px[1] = Blue;
        int changed = TileGutterExtrude.Extrude(px, 2, 1, new[] { new RectInt(0, 0, 1, 1), new RectInt(1, 0, 1, 1) });
        Assert.AreEqual(0, changed);
        Assert.AreEqual(Red, px[0]);
        Assert.AreEqual(Blue, px[1]);
    }

    [Test]
    public void Opaque_non_tile_pixels_are_kept()
    {
        var px = Blank(3, 1);
        px[1] = Red; px[2] = Blue; // (2,0) não é tile mas já tem cor: fica como está
        TileGutterExtrude.Extrude(px, 3, 1, new[] { new RectInt(1, 0, 1, 1) });
        Assert.AreEqual(Blue, px[2]);
        Assert.AreEqual(Red, px[0]);
    }

    [Test]
    public void Transparent_tile_border_pixels_are_not_spread()
    {
        // Borda do tile transparente (ex.: vegetação) não "vaza" cor nenhuma.
        var px = Blank(3, 1);
        int changed = TileGutterExtrude.Extrude(px, 3, 1, new[] { new RectInt(1, 0, 1, 1) });
        Assert.AreEqual(0, changed);
    }

    [Test]
    public void Running_twice_changes_nothing_more()
    {
        var px = Blank(4, 4);
        px[1 * 4 + 1] = Red;
        var rects = new[] { new RectInt(1, 1, 1, 1) };
        TileGutterExtrude.Extrude(px, 4, 4, rects);
        Assert.AreEqual(0, TileGutterExtrude.Extrude(px, 4, 4, rects));
    }
}
