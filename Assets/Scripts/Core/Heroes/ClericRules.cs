using UnityEngine;

// Ativação do Cleric (2026-12-11, usuário — spec docs/superpowers/specs/2026-12-11-cleric-ativacao-design.md):
// - Penance (DOT): projétil e Oração põem Fogo (50% do dano do acerto por segundo, 3 s). A Reza não.
// - Benediction (Cura): regeneração passiva de 1% da vida máxima por segundo (+ a carta "+Regeneração", mesma
//   tabela das curas por nível: 0,5/0,8/1,2/1,6/2 %/s — HealRules.RegenPercent).
// - Reza: 10% da vida máxima no total, em 4 ondas (2,5% cada). Item Fé: +1 projétil por nível.
public static class ClericRules
{
    public const float ShiftHealTotalPercent = 10f;   // 🔢 total das 4 ondas
    private const int ShiftHealWaves = 4;
    public const float FirePercentOfHit = 50f;        // mesmo número do veneno do Druid/Bloodletter
    public const float FireSeconds = 3f;
    public const float RegenPercentPerSecond = 1f;    // 🔢 Benediction

    public static bool? PenanceFor(string specId) => specId switch
    {
        "cleric_penance" => true,
        "cleric_benediction" => false,
        _ => null,
    };

    public static float HealWave(float maxHealth) => maxHealth * ShiftHealTotalPercent / 100f / ShiftHealWaves;

    public static float FireDps(float hitDamage) => hitDamage > 0f ? hitDamage * FirePercentOfHit / 100f : 0f;

    // Fração da vida máxima por segundo (mesma unidade de HealRules.ShopRegenPercent). Penance = 0.
    public static float RegenPercent(bool benediction, int cardLevel) =>
        benediction ? RegenPercentPerSecond / 100f + HealRules.RegenPercent(cardLevel) : 0f;

    public static int ProjectileCount(float cardProjectiles, int faithLevel) =>
        1 + Mathf.RoundToInt(cardProjectiles) + Mathf.Max(0, faithLevel);
}
