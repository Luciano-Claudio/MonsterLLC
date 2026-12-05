using UnityEngine;

// 2026-12-05 — chuva do Dreadwood (respingos e trovão): animações que tocam 1 vez e somem, com espera aleatória.
public static class WeatherAnimRules
{
    // Quadro da animação `elapsed` segundos depois de começar; -1 = ainda não começou (elapsed < 0), já acabou, ou inválida.
    public static int FrameAt(float elapsed, float fps, int frameCount)
    {
        if (frameCount <= 0 || fps <= 0f || elapsed < 0f) return -1;
        int frame = Mathf.FloorToInt(elapsed * fps + 1e-4f);
        return frame < frameCount ? frame : -1;
    }

    // Aparece e some suave ao longo da vida (t01 0..1): 0 → 1 no meio → 0. Fora de 0..1 = 0 (riscos de vento).
    public static float FadeEnvelope(float t01) =>
        t01 <= 0f || t01 >= 1f ? 0f : Mathf.Sin(t01 * Mathf.PI);

    // Espera até o próximo evento: `t01` (0..1, sorteado) vira um valor entre min e max.
    public static float NextDelay(float t01, float min, float max) =>
        max <= min ? min : Mathf.Lerp(min, max, Mathf.Clamp01(t01));
}
