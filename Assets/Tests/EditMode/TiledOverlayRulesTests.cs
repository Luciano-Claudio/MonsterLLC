using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — tempestade de areia do Badlands (camadas tiled que cobrem a câmera e andam com o vento).
public class TiledOverlayRulesTests
{
    [Test]
    public void Cover_size_is_an_even_number_of_tiles_with_margin()
    {
        // câmera 640x360 px no PPU 8 = 80x45 unidades... meia largura 40, meia altura 22.5; ladrilho 4 u
        var size = TiledOverlayRules.CoverSize(40f, 22.5f, 4f);
        Assert.AreEqual(88f, size.x); // 20 ladrilhos + 2 de folga = 22 (par)
        Assert.AreEqual(56f, size.y); // 11.25 -> 12 + 2 = 14 (par)
    }

    [Test]
    public void Anchor_keeps_pattern_phase_and_stays_near_camera()
    {
        var scroll = new Vector2(1.375f, -2.5f);
        foreach (var cam in new[] { new Vector2(0f, 0f), new Vector2(13.3f, -7.9f), new Vector2(-101.2f, 55.55f) })
        {
            var c = TiledOverlayRules.AnchorCenter(cam, scroll, 4f);
            Assert.AreEqual(0f, Mathf.Repeat(c.x - scroll.x + 0.0001f, 4f), 0.001f); // múltiplo do ladrilho a partir da fase
            Assert.AreEqual(0f, Mathf.Repeat(c.y - scroll.y + 0.0001f, 4f), 0.001f);
            Assert.LessOrEqual(Mathf.Abs(c.x - cam.x), 2.0001f);
            Assert.LessOrEqual(Mathf.Abs(c.y - cam.y), 2.0001f);
        }
    }

    [Test]
    public void Wrap_brings_gust_back_inside_camera_area()
    {
        var p = TiledOverlayRules.WrapAround(new Vector2(-70f, 3f), new Vector2(0f, 0f), new Vector2(50f, 40f));
        Assert.AreEqual(30f, p.x, 0.001f); // saiu pela esquerda (−70) volta pela direita
        Assert.AreEqual(3f, p.y, 0.001f);
        var q = TiledOverlayRules.WrapAround(new Vector2(10f, 95f), new Vector2(0f, 10f), new Vector2(50f, 40f));
        Assert.AreEqual(15f, q.y, 0.001f);
    }
}
