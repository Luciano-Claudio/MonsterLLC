using UnityEngine;

// Massa Bruta (atributo, Tank — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md): a vida enorme
// do Feral/Barbarian vira ataque. Cada 5% de vida máxima ACIMA da vida inicial do herói = +1% de dano, teto +100%.
public static class BruteMassRules
{
    public const float DamagePerExtraHealth = 0.2f; // 5% de vida → 1% de dano
    public const float Cap = 1f;

    public static float DamageBonus(float baseMaxHealth, float effectiveMaxHealth) =>
        baseMaxHealth > 0f ? Mathf.Clamp((effectiveMaxHealth / baseMaxHealth - 1f) * DamagePerExtraHealth, 0f, Cap) : 0f;
}
