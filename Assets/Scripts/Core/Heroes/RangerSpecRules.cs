using UnityEngine;

// Rework do Ranger (2026-12-14, docs/superpowers/specs/2026-12-14-ranger-rework-especializacoes-design.md):
// Crimson Arrow "acumula e explode" (pilhas de sangramento + Sangria que estoura e cura) × Beastmaster "comandante"
// (flecha marca, Rugido pelo assobio, Matilha de lobos). Números 🔢 propostos; recalibrados no balanceamento.
public static class RangerSpecRules
{
    public const string CrimsonId = "ranger_crimson_arrow", BeastmasterId = "ranger_beastmaster";

    // Crimson Arrow — passada de DoT: golpe mais fraco, sangramento forte e acumulável.
    public const float CrimsonHitShare = 0.4f;       // 🔢 golpe = 40% do de antes
    public const float BleedSeconds = 4f;            // 🔢
    public const float BleedPerSecondOfHit = 1f;     // 🔢 100% do golpe (novo) por segundo
    public const int CrimsonPierce = 2;              // 🔢 a flecha atravessa 2 monstros
    public const int BaseBleedStacks = 5;            // 🔢 pilhas sem carta
    public const int MaxOrbs = 20;                   // 🔢 teto de orbs por Sangria (= 20% de cura)
    public const float OrbHealFraction = 0.01f;      // 🔢 da vida máxima por orb
    public const float SangriaCooldown = 8f;         // 🔢

    // Beastmaster.
    public const float MarkSeconds = 5f;             // 🔢
    public const float MarkBonus = 0.5f;             // 🔢 +50% de dano do urso/lobos no marcado
    public const float RoarRadius = 5f;              // 🔢
    public const float RoarSeconds = 4f;             // 🔢
    public const float RoarCooldown = 10f;           // 🔢
    public const int BaseWolves = 3;                 // 🔢
    public const float WolfSeconds = 10f;            // 🔢
    public const float WolfShare = 0.5f;             // 🔢 do dano do urso

    // Hemorragia: +1 pilha por nível.
    public static int BleedStacks(float cardSum) => BaseBleedStacks + Mathf.RoundToInt(Mathf.Max(0f, cardSum));

    // Sangria Voraz: +1% por orb por nível.
    public static float OrbHeal(float cardSum) => OrbHealFraction + Mathf.Max(0f, cardSum);

    public static int Orbs(int detonated) => Mathf.Clamp(detonated, 0, MaxOrbs);

    // Matilha Maior: +1 lobo por nível.
    public static int Wolves(float cardSum) => BaseWolves + Mathf.RoundToInt(Mathf.Max(0f, cardSum));

    // Presa Marcada: +20% por nível em cima do +50% de base.
    public static float MarkMultiplier(float cardSum) => 1f + MarkBonus + Mathf.Max(0f, cardSum);

    // Dano que o sangramento ainda ia causar (Sangria estoura de uma vez).
    public static float DetonateDamage(float dps, float remaining) => dps * Mathf.Max(0f, remaining);
}
