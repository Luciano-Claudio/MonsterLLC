using UnityEngine;

// Contorno/rastro do projétil de monstro na cor da paleta do próprio sprite (em vez do magenta fixo).
// Agrupa os pixels opacos por matiz (12 faixas de 30°), cada pixel pesando saturação × brilho² (cor viva e clara
// manda); a faixa mais pesada dá a média = cor de destaque. Sprite quase sem cor (flecha, teia) usa a média geral.
public static class DangerPaletteRules
{
    private const int Bins = 12;
    private const float MinAlpha = 0.5f;
    private const float LowSaturation = 0.2f;
    public const float TrailAlpha = 0.6f;

    public static Color Accent(Color32[] pixels)
    {
        var sum = new Vector3[Bins];
        var weight = new float[Bins];
        Vector3 all = Vector3.zero;
        int count = 0;
        float satSum = 0f;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (c.a < MinAlpha) continue;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var rgb = new Vector3(c.r, c.g, c.b);
            all += rgb;
            count++;
            satSum += s;
            float w = s * v * v;
            int bin = Mathf.Min(Bins - 1, (int)(h * Bins));
            sum[bin] += rgb * w;
            weight[bin] += w;
        }
        if (count == 0) return OutlineRules.ColorFor(OutlineKind.Danger);
        if (satSum / count < LowSaturation) { all /= count; return new Color(all.x, all.y, all.z, 1f); }
        int best = 0;
        for (int b = 1; b < Bins; b++) if (weight[b] > weight[best]) best = b;
        var a = sum[best] / weight[best];
        return new Color(a.x, a.y, a.z, 1f);
    }

    // Mesmo matiz e saturação, brilho no máximo (o contorno precisa aparecer no meio da horda).
    public static Color OutlineColor(Color accent)
    {
        Color.RGBToHSV(accent, out float h, out float s, out _);
        var c = Color.HSVToRGB(h, s, 1f);
        c.a = 1f;
        return c;
    }

    public static Color TrailColor(Color accent)
    {
        var c = OutlineColor(accent);
        c.a = TrailAlpha;
        return c;
    }
}
