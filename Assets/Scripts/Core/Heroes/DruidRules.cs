// Ativação do Druid (2026-12-09, docs/superpowers/plans/2026-12-09-druid-ativacao.md) — contas puras.
// Upgrade "Natureza" da loja (usuário): Floresta = +1 vinha por nível; Feral = +5% de tamanho do urso por nível;
// nunca os 2 — vale só o da especialização escolhida.
public static class DruidRules
{
    public const string SpecVerdantGrace = "druid_verdant_grace"; // Floresta (humano: vinhas, Coruja, Folhas)
    public const string SpecPrimalFury = "druid_primal_fury";     // Feral (urso: garra, Rugido, Cabeçada)
    public const float SizePerLevel = 0.05f; // 🔢

    // Vinhas por ataque: base + cartas (ProjectileCount, arredondado) + loja (só na Floresta).
    public static int VineCount(int baseCount, float cardProjectiles, int permanentLevel, bool feral) =>
        baseCount + UnityEngine.Mathf.RoundToInt(cardProjectiles) + (feral ? 0 : UnityEngine.Mathf.Max(0, permanentLevel));

    // Escala do urso: base × cartas de tamanho × loja (só no Feral). Os fatores multiplicam, nenhum sobrescreve.
    public static float ElkScale(float baseScale, float cardSizeFactor, int permanentLevel, bool feral) =>
        baseScale * cardSizeFactor * (feral ? 1f + SizePerLevel * UnityEngine.Mathf.Max(0, permanentLevel) : 1f);

    // Pedido do usuário (2026-12-09): golpe do Feral durante o Rugido (Shift) envenena — mesmo formato do Bloodlust do
    // Barbarian: % do dano do golpe por segundo, por FeralPoisonSeconds.
    // Escala base do corpo (antes das cartas de tamanho, que o HeroController multiplica por cima):
    // humano = 1; urso = escala do Alce + loja (só no Feral).
    public static float BodyScale(bool elkForm, float elkBase, int permanentLevel, bool feral) =>
        elkForm ? ElkScale(elkBase, 1f, permanentLevel, feral) : 1f;

    // Carta de duração da Rachadura (Feral, pedido do usuário 2026-12-09): +10%/nível.
    public static float GroundCrackSeconds(float baseSeconds, float cardFactor) => baseSeconds * cardFactor;

    // 2026-12-11 (usuário): o Rugido cura 3% da vida máxima por inimigo atordoado, até 5 (máx. 15% por Rugido).
    public const float RoarHealPercentPerEnemy = 0.03f; // 🔢
    public const int RoarHealMaxEnemies = 5;            // 🔢
    public static float RoarHeal(float maxHealth, int stunned) =>
        maxHealth * RoarHealPercentPerEnemy * UnityEngine.Mathf.Clamp(stunned, 0, RoarHealMaxEnemies);

    // 2026-12-10 (usuário): todo golpe do Feral (garra e cabeçada) envenena — antes era só no Rugido.
    public const float FeralPoisonPercentOfHit = 50f; // 🔢
    public const float FeralPoisonSeconds = 3f;       // 🔢
    public static float FeralPoisonDps(float hitDamage) => hitDamage > 0f ? hitDamage * FeralPoisonPercentOfHit / 100f : 0f;

    // 2026-12-10 (usuário): a vinha do Druid Floresta envenena (e a Floresta ganhou a tag Dot) — mesmo formato do Rugido.
    public const float VinePoisonPercentOfHit = 50f; // 🔢
    public const float VinePoisonSeconds = 3f;       // 🔢
    public static float VinePoisonDps(float hitDamage) => hitDamage > 0f ? hitDamage * VinePoisonPercentOfHit / 100f : 0f;

    // Forma pela especialização: null = não é do Druid (mantém a atual).
    public static bool? FeralFor(string specId) =>
        specId == SpecPrimalFury ? true : specId == SpecVerdantGrace ? false : (bool?)null;
}
