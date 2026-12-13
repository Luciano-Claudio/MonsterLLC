using UnityEngine;

// Rework das especializações do Barbarian (usuário, 2026-12-12 — docs/superpowers/specs/2026-12-12-barbarian-rework-especializacoes-design.md).
// Terremoto = tank: a Rachadura deixa lento e o golpe atordoa; recebe menos dano e tem mais vida (o dano que causa não muda).
// Lâminas Despertas (id antigo barbarian_bloodlust) = DPS: espadas flutuantes (Arma Desperta), sem nenhum dano contínuo.
public static class BarbarianSpecRules
{
    public const string EarthquakeId = "barbarian_earthquake";
    public const string BladesId = "barbarian_bloodlust"; // id mantido (save); nome mostrado "Lâminas Despertas"

    public const float TankDamageReductionPercent = 30f; // 🔢
    public const float TankMaxHealthBonusPercent = 50f;  // 🔢
    public const float BaseSlow = 0.5f, MaxSlow = 0.8f;  // 🔢 fração de velocidade tirada de quem está na fenda
    public const float BossSlowFactor = 0.5f;            // boss/mini boss: metade da lentidão, nunca atordoados
    public const float StunSeconds = 0.5f;               // 🔢 golpe que abre a fenda, só monstro comum

    public const float BladeShare = 0.6f;                // 🔢 dano de cada espada = 60% do herói (era 40%)
    public const float FuryBladeSpeed = 1.5f;            // 🔢 espadas 50% mais rápidas na Fúria
    public const int MaxBlades = 5;                      // 1 de início + 4 da carta Arma Desperta

    public static float SlowFraction(float cardSlow, bool bossOrMini)
    {
        float s = Mathf.Min(MaxSlow, BaseSlow + Mathf.Max(0f, cardSlow));
        return bossOrMini ? s * BossSlowFactor : s;
    }

    public static float StoneSkinPercent(float cardSum) => Mathf.Max(0f, cardSum) * 100f;

    public static int BladeCount(bool blades, int cardLevel) => blades ? Mathf.Min(1 + Mathf.Max(0, cardLevel), MaxBlades) : 0;

    public static float BladeDamage(float cardSum) => 1f + Mathf.Max(0f, cardSum);
}
