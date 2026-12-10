using UnityEngine;

// Seta de borda de tela (Loja/Baú) — feedback alpha 0.3 (2026-12-10): "tem duas setas e não sei qual é a mais
// perto pra ir primeiro". A seta cresce quanto mais perto o alvo (distância em unidades de mundo até o herói).
public static class WorldPointerRules
{
    public const float NearDistance = 15f; // 🔢 até aqui: tamanho máximo (logo fora da tela)
    public const float FarDistance = 120f; // 🔢 (baú/vendor costumam nascer a 60–120) daqui pra frente: tamanho mínimo
    public const float NearScale = 1.3f;
    public const float FarScale = 0.7f;

    public static float Scale(float distance) =>
        Mathf.Lerp(NearScale, FarScale, Mathf.InverseLerp(NearDistance, FarDistance, distance));
}
