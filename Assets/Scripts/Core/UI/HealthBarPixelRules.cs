using UnityEngine;

// Barra de vida pixel-exata: 1 pixel da arte = k pixels de tela, em qualquer resolução.
// k vem da escala de design (0,04 a 1080p = 1:1); barras de boss maiores viram múltiplos inteiros.
public static class HealthBarPixelRules
{
    public const float ReferenceWorldPerPixel = 45f / 1080f;

    public static float WorldPerScreenPixel(float orthoSize, int pixelHeight) =>
        pixelHeight > 0 ? 2f * orthoSize / pixelHeight : ReferenceWorldPerPixel;

    public static int PixelMultiplier(float designWorldScale) =>
        Mathf.Max(1, Mathf.RoundToInt(designWorldScale / ReferenceWorldPerPixel));

    public static float Snap(float value, float origin, float step) =>
        step > 0f ? origin + Mathf.Round((value - origin) / step) * step : value;
}
