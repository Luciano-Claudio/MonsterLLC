using NUnit.Framework;
using UnityEngine;

// Contorno/rastro do projétil de monstro na cor da própria paleta (o fogo do Goblin Raider estava magenta, "alma").
public class DangerPaletteRulesTests
{
    private static Color32[] Fill(params (Color32 c, int n)[] parts)
    {
        var list = new System.Collections.Generic.List<Color32>();
        foreach (var p in parts) for (int i = 0; i < p.n; i++) list.Add(p.c);
        return list.ToArray();
    }

    private static float Hue(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h * 360f; }

    [Test]
    public void Fogo_vira_laranja_e_nao_magenta()
    {
        var px = Fill((new Color32(90, 30, 20, 255), 30), (new Color32(255, 150, 30, 255), 20), (new Color32(255, 230, 90, 255), 10));
        float h = Hue(DangerPaletteRules.Accent(px));
        Assert.That(h, Is.InRange(15f, 50f), "laranja/amarelo");
    }

    [Test]
    public void Pixel_transparente_nao_conta()
    {
        var px = Fill((new Color32(255, 0, 255, 0), 100), (new Color32(60, 200, 60, 255), 5));
        float h = Hue(DangerPaletteRules.Accent(px));
        Assert.That(h, Is.InRange(100f, 140f), "verde");
    }

    [Test]
    public void Flecha_cinza_fica_clara_e_sem_cor_forte()
    {
        var px = Fill((new Color32(110, 100, 95, 255), 40), (new Color32(170, 170, 170, 255), 20));
        var o = DangerPaletteRules.OutlineColor(DangerPaletteRules.Accent(px));
        Color.RGBToHSV(o, out _, out float s, out float v);
        Assert.Less(s, 0.3f);
        Assert.AreEqual(1f, v, 0.01f);
    }

    [Test]
    public void Sprite_vazio_cai_no_magenta_de_perigo()
    {
        Assert.AreEqual(OutlineRules.ColorFor(OutlineKind.Danger), DangerPaletteRules.Accent(new Color32[0]));
    }

    [Test]
    public void Contorno_clareia_e_rastro_fica_translucido()
    {
        var accent = new Color(0.5f, 0.1f, 0f, 1f);
        var o = DangerPaletteRules.OutlineColor(accent);
        Color.RGBToHSV(o, out float h, out _, out float v);
        Assert.AreEqual(1f, v, 0.01f);
        Assert.AreEqual(Hue(accent), h * 360f, 1f, "mesmo matiz");
        Assert.AreEqual(1f, o.a);
        Assert.AreEqual(0.6f, DangerPaletteRules.TrailColor(accent).a, 1e-4f);
        Assert.AreEqual(o.r, DangerPaletteRules.TrailColor(accent).r, 1e-4f);
    }
}
