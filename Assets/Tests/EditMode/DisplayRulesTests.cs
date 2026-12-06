using NUnit.Framework;

// 2026-12-04 — aba Display das configurações. Zoom: o Pixel Perfect só aceita altura/(2·PPU·k), k inteiro;
// o slider anda pelos tamanhos reais entre 9,5 e 17 (padrão 12 → o degrau mais perto).
public class DisplayRulesTests
{
    private const int Ppu = 8;

    // Opção B (2026-12-04): degraus pixel perfect entre 9,5 e 17 — 4 em 1080p em vez de 2.
    [Test] public void Steps_1080p_are_four() => AssertSteps(DisplayRules.ZoomSteps(1080, Ppu), 67.5f / 7f, 11.25f, 13.5f, 16.875f);
    [Test] public void Steps_1440p_are_four() => AssertSteps(DisplayRules.ZoomSteps(1440, Ppu), 10f, 11.25f, 90f / 7f, 15f);
    [Test] public void Steps_720p_are_two() => AssertSteps(DisplayRules.ZoomSteps(720, Ppu), 11.25f, 15f);
    [Test] public void Steps_tiny_screen_without_step_in_range_has_one() => AssertSteps(DisplayRules.ZoomSteps(100, Ppu), 6.25f);
    [Test] public void Steps_invalid_input_is_default() => AssertSteps(DisplayRules.ZoomSteps(0, Ppu), DisplayRules.ZoomDefault);

    [Test] public void Zoom_1080p_default_is_11_25() => Assert.AreEqual(11.25f, DisplayRules.PixelPerfectZoom(12f, 1080, Ppu), 1e-4f);
    [Test] public void Zoom_1080p_reaches_the_new_ends()
    {
        Assert.AreEqual(67.5f / 7f, DisplayRules.PixelPerfectZoom(9.5f, 1080, Ppu), 1e-4f);
        Assert.AreEqual(16.875f, DisplayRules.PixelPerfectZoom(17f, 1080, Ppu), 1e-4f);
    }
    [Test] public void Zoom_1080p_picks_closest_step() => Assert.AreEqual(13.5f, DisplayRules.PixelPerfectZoom(12.5f, 1080, Ppu), 1e-4f);
    [Test] public void Nearest_step_index()
    {
        var steps = DisplayRules.ZoomSteps(1080, Ppu);
        Assert.AreEqual(1, DisplayRules.NearestStep(steps, 12f));
        Assert.AreEqual(3, DisplayRules.NearestStep(steps, 99f));
        Assert.AreEqual(0, DisplayRules.NearestStep(steps, 0f));
    }

    private static void AssertSteps(float[] actual, params float[] expected)
    {
        Assert.AreEqual(expected.Length, actual.Length, "quantidade de degraus: " + string.Join(", ", actual));
        for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], actual[i], 1e-4f);
    }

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

    // 2026-12-06 — auto-ataque (feedback da alpha: "ficar clicando pra atacar"): ligado por padrão, opção ON/OFF.
    [Test] public void Auto_attack_is_on_by_default() => Assert.AreEqual(1f, DisplayRules.AutoAttackDefault);
    [Test] public void Auto_attack_clamps_to_on_off()
    {
        Assert.AreEqual(1f, DisplaySettings.Clamp(DisplayOption.AutoAttack, 0.7f));
        Assert.AreEqual(0f, DisplaySettings.Clamp(DisplayOption.AutoAttack, 0.2f));
        Assert.AreEqual(1f, DisplaySettings.Clamp(DisplayOption.AutoAttack, float.NaN), "valor inválido = padrão (ligado)");
    }
    [Test] public void Attacks_when_held_or_auto()
    {
        Assert.IsTrue(DisplayRules.WantsPrimaryAttack(held: false, auto: true));
        Assert.IsTrue(DisplayRules.WantsPrimaryAttack(held: true, auto: false));
        Assert.IsFalse(DisplayRules.WantsPrimaryAttack(held: false, auto: false));
    }
}
