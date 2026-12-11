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

    // Barra em SpriteRenderer (lag, 2026-12-11): quantos pixels da sprite ficam visíveis a partir da esquerda.
    // Arredonda pra cima: qualquer vida > 0 mostra ao menos 1 pixel de preenchimento.
    public static int VisiblePixels(float fill, int contentLeftPx, int contentWidthPx) =>
        contentLeftPx + Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(fill) * contentWidthPx - 0.0001f), 0, contentWidthPx);

    // Centro da ponta (em pixels, relativo ao centro da barra): a borda esquerda dela cai na borda do preenchimento.
    public static float HeadCenterPx(int visiblePx, int barWidthPx, int headWidthPx) =>
        -barWidthPx * 0.5f + visiblePx + headWidthPx * 0.5f;

    // Barra filha do herói: quando ele cresce (cartas), divide a escala do prefab pra barra manter o tamanho.
    public static Vector3 UndoGrowth(Vector3 prefabScale, float grow) => grow > 0f ? prefabScale / grow : prefabScale;

    // 2026-12-11 (usuário): boss, herói ou monstro morreu = a barra fica inativa (some de vez).
    public static bool StaysActive(float currentHealth) => !HealthSystem.IsDead(currentHealth);

    public static float Snap(float value, float origin, float step) =>
        step > 0f ? origin + Mathf.Round((value - origin) / step) * step : value;
}
