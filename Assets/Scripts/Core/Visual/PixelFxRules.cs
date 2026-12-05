using UnityEngine;

// 2026-12-05 — etapa 4 do polimento visual (docs/superpowers/specs/2026-12-05-etapa4-particulas-rastros-design.md):
// regras das partículas de pixel (poeira, faíscas, rastros). Sem ParticleSystem/TrailRenderer, que borram a pixel art.
public static class PixelFxRules
{
    // Alfa em 3 degraus ao longo da vida (1 → 2/3 → 1/3 → some), nunca um fade liso.
    public static float AlphaStep(float t01)
    {
        if (t01 < 0f || t01 >= 1f) return 0f;
        return Mathf.Ceil((1f - t01) * 3f - 1e-4f) / 3f;
    }

    // Slot livre (vida acabou); pool cheio: recicla a partícula mais velha.
    public static int PickSlot(float[] age, float[] life)
    {
        int oldest = 0;
        for (int i = 0; i < age.Length; i++)
        {
            if (age[i] >= life[i]) return i;
            if (age[i] > age[oldest]) oldest = i;
        }
        return oldest;
    }

    public static bool CanEmit(float now, float last, float interval) => now - last >= interval - 1e-5f;

    public static Color DustColor(WeatherKind kind) => kind switch
    {
        WeatherKind.Arid => new Color(0.85f, 0.72f, 0.5f),     // Badlands: areia
        WeatherKind.Rain => new Color(0.32f, 0.27f, 0.2f),     // Dreadwood: lama
        WeatherKind.Volcanic => new Color(0.45f, 0.43f, 0.42f), // Ashlands: cinza
        WeatherKind.VoidFog => new Color(0.45f, 0.35f, 0.55f), // The Void: roxo apagado
        _ => new Color(0.55f, 0.42f, 0.28f),                   // Heartlands: terra
    };
}
