using UnityEngine;

// Ativação do Paladin (docs/superpowers/specs/2026-12-11-paladin-ativacao-design.md) — regras puras.
public static class PaladinRules
{
    public const string AegisId = "paladin_divine_aegis";
    public const string JudgmentId = "paladin_judgment";

    public const float BubbleCurrentFraction = 0.25f;  // 🔢 bolha = 1/4 da vida ATUAL (usuário)
    public const float BubbleMinMaxFraction = 0.05f;   // 🔢 nunca nasce vazia com o herói quase morto
    public const float BubbleCardPerLevel = 0.25f;     // 🔢 carta +Tamanho da bolha
    public const float BubbleInterval = 30f;           // 🔢 a cada 30 s (1ª depois de 30 s)
    public const float BatteryEnergyPercent = 20f;     // 🔢 Shield Battery: bolha quebrou → +20% da energia máxima
    public const float JudgmentStunSeconds = 1f;       // 🔢 Stun de todo acerto no Judgment

    // true = Divine Aegis, false = Judgment, null = outra spec (não muda nada).
    public static bool? AegisFor(string specId) => specId == AegisId ? true : specId == JudgmentId ? false : (bool?)null;

    public static float BubbleHealth(float currentHealth, float maxHealth, int cardLevel) =>
        Mathf.Max(currentHealth * BubbleCurrentFraction, maxHealth * BubbleMinMaxFraction)
        * (1f + BubbleCardPerLevel * Mathf.Max(0, cardLevel));

    // 1 + cartas "+1 Martelo" + loja "Martelos".
    public static int HammerCount(float cardHammers, int shopLevel) =>
        1 + Mathf.Max(0, Mathf.RoundToInt(cardHammers)) + Mathf.Max(0, shopLevel);

    // Espadas da Ultimate: nunca ímpar — 2, 4, 8.
    public static int BladeCount(int cardLevel) => cardLevel <= 0 ? 2 : cardLevel == 1 ? 4 : 8;

    public static float JudgmentStun(float cardSeconds) => JudgmentStunSeconds + Mathf.Max(0f, cardSeconds);
}
