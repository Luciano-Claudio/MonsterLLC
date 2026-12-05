using UnityEngine;

// 2026-12-05 — etapa 3 do polimento visual (docs/superpowers/specs/2026-12-05-etapa3-noite-design.md): a
// escuridão vira um número único, publicado pelo DayNightLightController a cada quadro.
public static class NightLightRules
{
    // 0 com a luz global no nível do dia (ou acima), 1 no nível da noite (ou abaixo), linear no meio.
    public static float Darkness01(float globalIntensity, float dayIntensity, float nightIntensity)
    {
        if (dayIntensity <= nightIntensity) return 0f;
        return Mathf.Clamp01((dayIntensity - globalIntensity) / (dayIntensity - nightIntensity));
    }

    // Piscar do vagalume: quase sempre aceso fraco, com acendidas fortes curtas (Perlin elevado ao cubo).
    public static float FireflyBlink(float time, float seed)
    {
        float n = Mathf.Clamp01(Mathf.PerlinNoise(time * 1.3f + seed, seed * 0.71f + 0.37f));
        return Mathf.Clamp01(0.15f + 0.85f * n * n * n * 2.2f);
    }
}
