using NUnit.Framework;

// Pedido do usuário (2026-12-10): barra de vida com 1 pixel da arte = N pixels de tela, em qualquer resolução.
public class HealthBarPixelRulesTests
{
    [Test]
    public void World_per_screen_pixel_from_camera()
    {
        Assert.AreEqual(45f / 1080f, HealthBarPixelRules.WorldPerScreenPixel(orthoSize: 22.5f, pixelHeight: 1080), 1e-6f);
        Assert.AreEqual(45f / 720f, HealthBarPixelRules.WorldPerScreenPixel(22.5f, 720), 1e-6f);
    }

    [Test]
    public void Common_bar_is_one_to_one()
    {
        Assert.AreEqual(1, HealthBarPixelRules.PixelMultiplier(designWorldScale: 0.04f));
    }

    [Test]
    public void Boss_bars_keep_nearest_whole_multiple()
    {
        Assert.AreEqual(1, HealthBarPixelRules.PixelMultiplier(0.05f));
        Assert.AreEqual(2, HealthBarPixelRules.PixelMultiplier(0.1f));
        Assert.AreEqual(5, HealthBarPixelRules.PixelMultiplier(0.2f));
        Assert.AreEqual(1, HealthBarPixelRules.PixelMultiplier(0.001f), "nunca menor que 1");
    }

    [Test]
    public void Snaps_to_screen_pixel_grid_relative_to_camera()
    {
        Assert.AreEqual(10.5f, HealthBarPixelRules.Snap(value: 10.6f, origin: 0.5f, step: 0.5f), 1e-5f);
        Assert.AreEqual(1f, HealthBarPixelRules.Snap(1.2f, 0f, 0.5f), 1e-5f);
    }

    // Lag (2026-12-11): barra comum virou SpriteRenderer — o preenchimento corta a sprite em pixels inteiros.
    [Test]
    public void Crop_keeps_margin_and_rounds_up_so_any_health_shows()
    {
        Assert.AreEqual(52, HealthBarPixelRules.VisiblePixels(1f, contentLeftPx: 12, contentWidthPx: 40));
        Assert.AreEqual(32, HealthBarPixelRules.VisiblePixels(0.5f, 12, 40));
        Assert.AreEqual(13, HealthBarPixelRules.VisiblePixels(0.001f, 12, 40));
        Assert.AreEqual(12, HealthBarPixelRules.VisiblePixels(0f, 12, 40));
        Assert.AreEqual(52, HealthBarPixelRules.VisiblePixels(3f, 12, 40));
    }

    [Test]
    public void Head_sits_on_the_fill_edge()
    {
        // barra de 64 px centrada: borda esquerda em -32; ponta de 16 px com o conteúdo colado à esquerda.
        Assert.AreEqual(28f, HealthBarPixelRules.HeadCenterPx(visiblePx: 52, barWidthPx: 64, headWidthPx: 16), 1e-5f);
        Assert.AreEqual(-12f, HealthBarPixelRules.HeadCenterPx(12, 64, 16), 1e-5f);
    }

    // 2026-12-11 (usuário): escala/posição do prefab mandam; só o herói que cresce (Colossus/Titan) divide a escala.
    [Test]
    public void Bar_keeps_prefab_scale_and_only_undoes_hero_growth()
    {
        var s = new UnityEngine.Vector3(0.05f, 0.05f, 0.05f);
        Assert.AreEqual(s, HealthBarPixelRules.UndoGrowth(s, 1f));
        Assert.AreEqual(0.025f, HealthBarPixelRules.UndoGrowth(s, 2f).x, 1e-6f);
        Assert.AreEqual(s, HealthBarPixelRules.UndoGrowth(s, 0f)); // escala inválida: não mexe
    }

    // Pedido do usuário (2026-12-11): boss, herói ou monstro morreu = a barra fica inativa (some de vez).
    [Test]
    public void Bar_stays_active_only_while_alive()
    {
        Assert.IsTrue(HealthBarPixelRules.StaysActive(1f));
        Assert.IsTrue(HealthBarPixelRules.StaysActive(0.01f));
        Assert.IsFalse(HealthBarPixelRules.StaysActive(0f));
        Assert.IsFalse(HealthBarPixelRules.StaysActive(-5f));
    }
}
