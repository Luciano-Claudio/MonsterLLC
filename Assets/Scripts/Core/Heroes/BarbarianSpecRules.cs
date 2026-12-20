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

    public static float SlowFraction(float cardSlow, bool bossOrMini)
    {
        float s = Mathf.Min(MaxSlow, BaseSlow + Mathf.Max(0f, cardSlow));
        return bossOrMini ? s * BossSlowFactor : s;
    }

    public static float StoneSkinPercent(float cardSum) => Mathf.Max(0f, cardSum) * 100f;

    // bond = Elo Primal (soma da carta): dano cheio, metade em tamanho e velocidade — mesma conta dos outros pets.
    public static float BladeDamage(float cardSum, float bond = 0f) => (1f + Mathf.Max(0f, cardSum)) * (1f + Mathf.Max(0f, bond));
    public static float BladeSize(float bond) => 1f + Mathf.Max(0f, bond) * 0.5f;
    public static float BladeSpeed(bool fury, float bond) => (fury ? FuryBladeSpeed : 1f) * (1f + Mathf.Max(0f, bond) * 0.5f);

    // Passiva: 1 passo a cada 10% da vida máxima EFETIVA perdida, até maxSteps.
    public static int PassiveSteps(float health, float maxHealth, int maxSteps) =>
        maxHealth <= 0f ? 0 : Mathf.Clamp(Mathf.FloorToInt((1f - health / maxHealth) * 10f + 0.0001f), 0, maxSteps);

    // Lâminas Despertas ranged (2026-12-18, usuário): o primário arremessa a espada (RicochetProjectile), teleguiada,
    // 100% do dano em cada monstro; começa acertando 1, + carta "Espada Ricocheteante" + loja (Força Bárbara). Não volta:
    // some depois do último acerto. Na Fúria voa 2x mais rápido.
    public const int SwordBaseHits = 1;          // 🔢
    public const float SwordBaseSpeed = 15f;     // 🔢 mesma do Escudo do Vingador
    public const float FurySwordSpeed = 2f;      // 🔢
    public const float SwordFallbackDistance = 6f; // 🔢 tela vazia: voa até aqui na mira e some
    public static int SwordHits(float cardSum, int shopLevel) => SwordBaseHits + Mathf.Max(0, Mathf.RoundToInt(cardSum)) + Mathf.Max(0, shopLevel);
    public static float SwordSpeed(bool fury) => SwordBaseSpeed * (fury ? FurySwordSpeed : 1f);

    // Tempestade de Espadas (Ultimate do Lâminas, 2026-12-18, usuário): o clone arremessa um leque de espadas teleguiadas
    // (as mesmas do primário) e as espadas flutuantes se lançam junto e depois voltam. Thunder Storm = +espadas;
    // Espada Ricocheteante e Força Bárbara = +acertos em cada.
    public const int StormBaseSwords = 5; // 🔢
    public const int StormBaseHits = 3;   // 🔢
    public static int StormSwords(float ultCardSum) => StormBaseSwords + Mathf.Max(0, Mathf.RoundToInt(ultCardSum));
    public static int StormHits(float ricochetCardSum, int shopLevel) => StormBaseHits + Mathf.Max(0, Mathf.RoundToInt(ricochetCardSum)) + Mathf.Max(0, shopLevel);
}
