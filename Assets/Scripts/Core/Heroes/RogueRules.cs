using System.Collections.Generic;
using UnityEngine;

// Ativação do Rogue (2026-12-10, usuário — spec docs/superpowers/specs/2026-12-10-rogue-ativacao-design.md):
// - Bloodletter (DOT) = o Rogue de hoje (pulso no primário, bomba na Ultimate) + Poison em todo ataque, energia 4×.
// - Bombardier (Projétil) troca: bomba no primário (leque que cresce, sem teto) e pulso grande na Ultimate, energia 1×.
public static class RogueRules
{
    public const float UltPulseDamageMultiplier = 3f; // 🔢 pulso como Ultimate: dano por tick
    public const float UltPulseDuration = 6f;         // 🔢 o primário dura 3 s
    public const float BombPrimaryDamageMultiplier = 1f; // bomba como primário: dano de primário
    public const float BombPrimaryRadius = 1.5f;      // 🔢 a bomba da Ultimate tem 2,5
    public const float PoisonPercentOfHit = 50f;      // mesmo veneno da vinha do Druid
    public const float PoisonSeconds = 3f;
    private const float FanStepDegrees = 15f;         // mesma conta dos martelos do Paladin
    public const float AutoBombMinDistance = 1f;      // 🔢 não detona colada no próprio Rogue

    // Auto Play do Bombardier (2026-12-10, usuário: "erra MUITA bomba"): a bomba detona no ponto previsto
    // do alvo — passar raspando ainda pega na explosão — e nunca além do alcance normal.
    public static float AutoBombDistance(float targetDistance, float maxDistance) =>
        Mathf.Clamp(targetDistance, Mathf.Min(AutoBombMinDistance, maxDistance), maxDistance);

    public static bool? BombardierFor(string specId) =>
        specId == "rogue_bombardier" ? true : specId == "rogue_bloodletter" ? false : (bool?)null;

    public static float EnergyMultiplier(bool bombardier) => bombardier ? 1f : 4f;

    public static int BombCount(float cardProjectiles, int permanentLevel) =>
        1 + Mathf.Max(0, Mathf.RoundToInt(cardProjectiles)) + Mathf.Max(0, permanentLevel);

    // 0°, depois pares ±15°, ±30°...; quantidade par ganha um ângulo extra do lado da mira (aimY >= 0 = para cima).
    public static void FanAngles(int count, float aimY, List<float> results)
    {
        results.Clear();
        results.Add(0f);
        count = Mathf.Max(1, count);
        int fullPairs = (count - 1) / 2;
        for (int tier = 1; tier <= fullPairs; tier++)
        {
            results.Add(tier * FanStepDegrees);
            results.Add(-tier * FanStepDegrees);
        }
        if (count % 2 == 0)
        {
            float extra = (fullPairs + 1) * FanStepDegrees;
            results.Add(aimY >= 0f ? extra : -extra);
        }
    }

    // Pulso como Ultimate (Bombardier): 2× fixo (cartas e loja não mexem). Como primário: +10% por nível do "Explosivos".
    public static float PulseAreaFactor(bool asUltimate, int permanentLevel) =>
        asUltimate ? 2f : 1f + 0.1f * Mathf.Max(0, permanentLevel);

    // 2026-12-11 (usuário): pulso "extremamente mais rápido" — 10 ticks por segundo, cada um com metade do
    // dano do tick antigo (que era 1 por segundo). Dano por segundo do pulso = 5× o de antes.
    public const float PulseTickInterval = 0.1f;
    public const float PulseTickDamageFraction = 0.5f;
    public static float PulseTickDamage(float oldTickDamage) => oldTickDamage * PulseTickDamageFraction;
    public static float PulseDps(float oldTickDamage) => PulseTickDamage(oldTickDamage) / PulseTickInterval;

    // 2026-12-11 (usuário): bomba e explosão maiores (sprite e raio juntos) — Bombardier 2×, Bloodletter 4×.
    public static float BombSizeFactor(bool bombardier) => bombardier ? 2f : 4f;

    public static float PoisonDps(float hitDamage) => hitDamage > 0f ? hitDamage * PoisonPercentOfHit / 100f : 0f;
}
