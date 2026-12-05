using UnityEngine;

// 2026-12-05 — etapa 1 do polimento visual (docs/superpowers/specs/2026-12-05-etapa1-sombras-elipse-design.md):
// elipse escura em pixel art nos pés de herói, pet e monstro. Tamanho em pixels do jogo (PPU 8), sempre par pra
// elipse ficar centrada na grade; voadores ganham sombra menor, mais clara e afastada do corpo.
public static class BlobShadowRules
{
    public const int PixelsPerUnit = 8;
    public const float GroundAlpha = 0.35f;
    public const float FlyingAlpha = 0.22f;
    public const float FlyingScale = 0.75f;
    public const float FlyingOffsetY = -0.5f;
    public const int SortingOrder = -100; // camada Foreground: abaixo de qualquer criatura (ordem >= 0)

    private const int MinWidth = 6, MaxWidth = 64, MinHeight = 2;
    private const float HeightRatio = 0.4f;

    // worldWidth = largura da caixa de acerto da criatura, em unidades.
    public static Vector2Int SizeFromWidth(float worldWidth, bool flying)
    {
        float width = flying ? worldWidth * FlyingScale : worldWidth;
        int w = Mathf.Clamp(Even(width * PixelsPerUnit), MinWidth, MaxWidth);
        int h = Mathf.Max(MinHeight, Even(w * HeightRatio));
        return new Vector2Int(w, h);
    }

    // Largura que vira sombra: a do DESENHO (pixels opacos do sprite) é a mais fiel — a caixa de acerto às vezes
    // não existe (Bear) ou é bem maior que o corpo (Mother_Slime). Caixa de acerto é o plano B; 1 unidade, o C.
    public static float ChooseWidth(float visualWidth, float hurtboxWidth) =>
        visualWidth > 0f ? visualWidth : hurtboxWidth > 0f ? hurtboxWidth : 1f;

    // Pixel (x, y) de uma textura w×h entra na elipse? Medido pelo centro do pixel.
    public static bool IsInsideEllipse(int x, int y, int w, int h)
    {
        if (w <= 0 || h <= 0) return false;
        float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
        float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
        return dx * dx + dy * dy <= 1f;
    }

    // Só segue o dono (some/esmaece) em Play E num objeto de cena carregada. Fora disso — Editor, ou o prefab
    // guardado no disco, cujo OnValidate também roda — fica no estado base, senão gravaria "desligada" no asset.
    public static bool FollowsOwner(bool isPlaying, bool inLoadedScene) => isPlaying && inLoadedScene;

    // A sombra some com o sprite dono e esmaece junto com a transparência dele (ex.: animação de morte).
    public static float FinalAlpha(bool ownerVisible, float ownerAlpha, float baseAlpha) =>
        ownerVisible ? Mathf.Clamp01(ownerAlpha) * baseAlpha : 0f;

    private static int Even(float v) => 2 * (int)System.Math.Round(v * 0.5f, System.MidpointRounding.AwayFromZero);
}
