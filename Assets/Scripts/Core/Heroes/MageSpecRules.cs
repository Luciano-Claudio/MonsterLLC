using System.Collections.Generic;
using UnityEngine;

// Rework do Mage (2026-12-14, docs/superpowers/specs/2026-12-14-mage-rework-especializacoes-design.md):
// Immolation "a queima estoura" (golpe 40%, queima forte, Combustão no fim do teleporte, Brasas orbitando) ×
// Phoenix Pact "a Fênix é o dano" (Fênix 250%, Renascer no teleporte, Revoada). Números 🔢 propostos; recalibrados
// no balanceamento.
public static class MageSpecRules
{
    public const string ImmolationId = "mage_immolation", PactId = "mage_phoenix_pact";

    // Golpe da chama por spec e a queima nova da Immolation.
    public const float ImmolationHitShare = 0.4f;    // 🔢 golpe = 40% do de antes
    public const float PactHitShare = 0.5f;          // 🔢
    public const float BurnPerSecond = 1f;           // 🔢 100% do dano do Mage por segundo (antes 50%)
    public const float BurnSeconds = 4f;             // 🔢 (antes 3 s)

    // Combustão (Shift da Immolation) e Brasas.
    public const float CombustionRadius = 4f;        // 🔢
    public const float SpreadRadius = 1.5f;          // 🔢
    public const float EmberSeconds = 5f;            // 🔢
    private const float BaseCombustion = 1.5f;       // 🔢
    private const int BaseEmberCap = 8;              // 🔢

    // Phoenix Pact.
    public const float PhoenixShare = 2.5f;          // 🔢 Fênix bate 250% do dano do Mage
    public const float RebirthRing = 1.5f;           // 🔢 raio do círculo onde as Fênix renascem
    public const float RebirthRadius = 2f;           // 🔢 raio da explosão de cada Fênix
    public const float RebirthShare = 3f;            // 🔢 explosão = 300% do dano da Fênix
    public const float FlockSeconds = 10f;           // 🔢
    private const int BasePhoenixes = 1, BaseFlock = 2; // 🔢

    // Tamanho do VFX da explosão da bola de fogo.
    public const float SmallBlastScale = 0.5f, MediumBlastScale = 1f; // 🔢

    public static float HitShare(bool immolation, bool pact) => immolation ? ImmolationHitShare : pact ? PactHitShare : 1f;

    // Combustão Voraz: +0,5 por nível.
    public static float CombustionMultiplier(float cardSum) => BaseCombustion + cardSum;
    public static float CombustionDamage(float remaining, float multiplier) => Mathf.Max(0f, remaining) * multiplier;

    // Brasas Vivas: +4 por nível (o valor da carta já é o número de brasas).
    public static int EmberCap(float cardSum) => BaseEmberCap + Mathf.RoundToInt(cardSum);
    // Ninho de Fênix / Revoada Maior: +1 por nível.
    public static int Phoenixes(float cardSum) => BasePhoenixes + Mathf.RoundToInt(cardSum);
    public static int Flock(float cardSum) => BaseFlock + Mathf.RoundToInt(cardSum);

    // Ponto `index` de `count` num círculo de `radius` em volta de `center`, começando em cima, anti-horário.
    public static Vector2 RingPoint(Vector2 center, int index, int count, float radius)
    {
        float a = Mathf.PI * 0.5f + index * Mathf.PI * 2f / Mathf.Max(1, count);
        return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
    }

    // Brasa nova (vence em now + EmberSeconds); no teto, renova a mais velha (menor vencimento).
    public static void AddEmber(List<float> expiries, float now, int cap)
    {
        float until = now + EmberSeconds;
        if (cap <= 0) return;
        if (expiries.Count < cap) { expiries.Add(until); return; }
        int oldest = 0;
        for (int i = 1; i < expiries.Count; i++) if (expiries[i] < expiries[oldest]) oldest = i;
        expiries[oldest] = until;
    }
}
