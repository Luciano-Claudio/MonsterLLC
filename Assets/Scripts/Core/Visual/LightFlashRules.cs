using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual: clarão curto das explosões. Sobe até o pico em 15% da duração e
// apaga suave até o fim; o pool tem teto e recicla o clarão mais antigo quando todos estão acesos.
public static class LightFlashRules
{
    private const float Attack = 0.15f;

    public static float Envelope(float t01)
    {
        if (t01 <= 0f || t01 >= 1f) return 0f;
        if (t01 < Attack) return t01 / Attack;
        float d = 1f - (t01 - Attack) / (1f - Attack);
        return d * d; // apaga rápido no começo e some suave
    }

    // Cintilação de fogo: fator 0,9–1,1 que varia suave no tempo (ruído Perlin, frequência não inteira: em coordenada inteira o Perlin repete o valor); seed separa uma chama da outra.
    public static float Flicker(float time, float seed) =>
        0.9f + 0.2f * Mathf.Clamp01(Mathf.PerlinNoise(time * 5.3f, seed + 0.37f));

    // Primeiro slot livre (nunca usado ou já apagado); se todos acesos, o que começou há mais tempo.
    public static int PickSlot(float[] startTimes, float now, float duration)
    {
        int oldest = 0;
        for (int i = 0; i < startTimes.Length; i++)
        {
            if (now - startTimes[i] >= duration) return i;
            if (startTimes[i] < startTimes[oldest]) oldest = i;
        }
        return oldest;
    }
}
