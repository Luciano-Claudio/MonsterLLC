using UnityEngine;

// 2026-12-05 — etapa 3 do polimento visual (docs/superpowers/specs/2026-12-05-etapa3-noite-design.md): raios de
// luz de dia. O cookie da luz é uma faixa ao longo da diagonal da textura, em 3 degraus (pixel art), que afina
// nas pontas para não terminar num corte reto.
public static class LightRayRules
{
    public const float HalfWidth01 = 0.3f; // meia-largura da faixa, em fração da largura da textura

    public static float StripeAlpha(int x, int y, int w, int h)
    {
        if (w <= 0 || h <= 0) return 0f;
        // Distância (em px) do centro do pixel até a reta (0,0)→(w,h), e posição ao longo dela (0..1).
        float px = x + 0.5f, py = y + 0.5f;
        float len = Mathf.Sqrt(w * w + h * h);
        float dist = Mathf.Abs(px * h - py * w) / len;
        float along = (px * w + py * h) / (len * len);
        float half = w * HalfWidth01;
        int level = dist < half / 3f ? 3 : dist < half * 2f / 3f ? 2 : dist < half ? 1 : 0;
        int endCut = along < 0.1f || along > 0.9f ? 2 : along < 0.2f || along > 0.8f ? 1 : 0;
        return Mathf.Max(0, level - endCut) / 3f;
    }

    // Aparece e some devagar ao longo da vida do raio (0..1).
    public static float Strength(float t01) => WeatherAnimRules.FadeEnvelope(t01);
}
