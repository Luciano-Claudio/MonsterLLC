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
}
