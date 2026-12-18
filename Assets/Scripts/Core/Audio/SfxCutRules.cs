using UnityEngine;

// 2026-12-18 (usuário): tiros do Gunslinger "demoram muito pra terminar" — arquivos de 1-1,6 s tocados inteiros.
// SoundEntry.maxDuration corta o clipe com um fade curto no fim (0 = toca inteiro).
public static class SfxCutRules
{
    public const float FadeSeconds = 0.06f; // 🔢 sem estalo no corte

    // Segundos reais que o som toca: o que sobra do clipe depois do offset, cortado em maxDuration, dividido pelo tom.
    public static float Duration(float clipLength, float offset, float maxDuration, float pitch)
    {
        float len = Mathf.Max(0f, clipLength - offset);
        if (maxDuration > 0f) len = Mathf.Min(len, maxDuration);
        return len / Mathf.Max(0.1f, pitch);
    }

    // Volume (0-1) com `remaining` segundos até o corte.
    public static float FadeMultiplier(float remaining) => Mathf.Clamp01(remaining / FadeSeconds);
}
