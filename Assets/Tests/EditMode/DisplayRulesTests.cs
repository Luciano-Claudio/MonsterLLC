using NUnit.Framework;

// 2026-12-04 — aba Display das configurações. Zoom: o Pixel Perfect só aceita altura/(2·PPU·k), k inteiro;
// o slider 10–15 (padrão 12) escolhe o tamanho real mais perto DENTRO do intervalo.
public class DisplayRulesTests
{
    private const int Ppu = 8;

    [Test] public void Zoom_1080p_default_is_11_25() => Assert.AreEqual(11.25f, DisplayRules.PixelPerfectZoom(12f, 1080, Ppu), 1e-4f);
    [Test] public void Zoom_1080p_min_stays_inside_range() => Assert.AreEqual(11.25f, DisplayRules.PixelPerfectZoom(10f, 1080, Ppu), 1e-4f, "9,64 ficaria abaixo de 10");
    [Test] public void Zoom_1080p_max_stays_inside_range() => Assert.AreEqual(13.5f, DisplayRules.PixelPerfectZoom(15f, 1080, Ppu), 1e-4f, "16,88 passaria de 15");
    [Test] public void Zoom_1080p_picks_closest_step() => Assert.AreEqual(13.5f, DisplayRules.PixelPerfectZoom(12.5f, 1080, Ppu), 1e-4f);
    [Test] public void Zoom_720p_reaches_15() => Assert.AreEqual(15f, DisplayRules.PixelPerfectZoom(15f, 720, Ppu), 1e-4f);
    [Test] public void Zoom_1440p_has_four_steps()
    {
        Assert.AreEqual(10f, DisplayRules.PixelPerfectZoom(10f, 1440, Ppu), 1e-4f);
        Assert.AreEqual(11.25f, DisplayRules.PixelPerfectZoom(12f, 1440, Ppu), 1e-4f);
        Assert.AreEqual(90f / 7f, DisplayRules.PixelPerfectZoom(13f, 1440, Ppu), 1e-4f);
        Assert.AreEqual(15f, DisplayRules.PixelPerfectZoom(15f, 1440, Ppu), 1e-4f);
    }
    [Test] public void Zoom_tiny_screen_without_step_in_range_uses_closest() => Assert.AreEqual(12.5f, DisplayRules.PixelPerfectZoom(12f, 200, Ppu), 1e-4f);
    [Test] public void Zoom_invalid_input_is_default() => Assert.AreEqual(DisplayRules.ZoomDefault, DisplayRules.PixelPerfectZoom(12f, 0, Ppu), 1e-4f);

    [Test]
    public void Color_default_is_neutral()
    {
        Assert.AreEqual(0f, DisplayRules.PostExposure(1f), 1e-4f);
        Assert.AreEqual(0f, DisplayRules.ContrastValue(1f), 1e-4f);
        Assert.AreEqual(0f, DisplayRules.SaturationValue(1f), 1e-4f);
        Assert.IsTrue(DisplayRules.IsColorNeutral(1f, 1f, 1f));
        Assert.IsFalse(DisplayRules.IsColorNeutral(1f, 1.2f, 1f));
    }

    [Test]
    public void Color_ranges_are_clamped()
    {
        Assert.AreEqual(-1f, DisplayRules.PostExposure(0.5f), 1e-4f, "metade do brilho = -1 EV");
        Assert.AreEqual(-1f, DisplayRules.PostExposure(0.1f), 1e-4f, "abaixo do mínimo 0,5");
        Assert.AreEqual(-50f, DisplayRules.ContrastValue(0.5f), 1e-4f);
        Assert.AreEqual(50f, DisplayRules.ContrastValue(9f), 1e-4f, "acima do máximo 1,5");
        Assert.AreEqual(-100f, DisplayRules.SaturationValue(0f), 1e-4f, "0 = preto e branco");
        Assert.AreEqual(100f, DisplayRules.SaturationValue(2f), 1e-4f);
    }

    [Test]
    public void Fps_options_and_labels()
    {
        CollectionAssert.AreEqual(new[] { 30, 60, 120, 144, 240, -1 }, DisplayRules.FpsOptions);
        Assert.AreEqual(60, DisplayRules.FpsOptions[DisplayRules.FpsDefaultIndex]);
        Assert.AreEqual(DisplayRules.FpsOptions.Length, DisplayRules.FpsLabels.Length);
        Assert.AreEqual(60, DisplayRules.TargetFrameRate(DisplayRules.FpsDefaultIndex));
        Assert.AreEqual(-1, DisplayRules.TargetFrameRate(5), "Ilimitado");
        Assert.AreEqual(60, DisplayRules.TargetFrameRate(99), "índice inválido = padrão");
    }

    [Test] public void Value_label_has_two_decimals() => Assert.AreEqual("11.25", DisplayRules.Label(11.25f));
}
