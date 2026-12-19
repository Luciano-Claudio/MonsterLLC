using System.Collections.Generic;
using System.Globalization;

// UI fase 3 (2026-12-18 — docs/superpowers/specs/2026-12-18-ui-fase3-info-run-design.md): a aba Status da pausa.
// Os valores chegam prontos, lidos das MESMAS contas do combate (HeroController/HeroDamage — ver HeroStatValues.From
// em Assets/Scripts/UI); aqui só a ordem das linhas e o jeito de escrever cada número.
public struct HeroStatValues
{
    public float maxHealth;      // vida máxima (absoluta)
    public float damage;         // multiplicador do dano do ataque (1 = sem bônus)
    public float critChance;     // 0–1
    public float critMultiplier; // 2 = dano dobrado
    public float damageTaken;    // fator do dano recebido (0,7 = bloqueia 30%)
    public float regenPerSecond; // fração da vida máxima por segundo
    public float speed, area, cooldown, magnet, xp, gold; // multiplicadores (1 = sem bônus)
    public int projectiles;      // projéteis a mais
    public float lifesteal;      // fração da vida por segundo, depois de acertar
}

public static class HeroStatSheet
{
    public static List<(LocString label, string value)> Rows(HeroStatValues v) => new()
    {
        (UiStrings.StatMaxHealth, LargeNumberFormatter.Format(v.maxHealth)),
        (UiStrings.StatDamage, Signed(v.damage - 1f)),
        (UiStrings.StatCritChance, Pct(v.critChance)),
        (UiStrings.StatCritDamage, Pct(v.critMultiplier)),
        (UiStrings.StatReduction, Pct(1f - v.damageTaken)),
        (UiStrings.StatRegen, PerSecond(v.regenPerSecond)),
        (UiStrings.StatSpeed, Signed(v.speed - 1f)),
        (UiStrings.StatArea, Signed(v.area - 1f)),
        (UiStrings.StatCooldown, Signed(v.cooldown - 1f)),
        (UiStrings.StatProjectiles, v.projectiles > 0 ? "+" + v.projectiles : v.projectiles.ToString(CultureInfo.InvariantCulture)),
        (UiStrings.StatMagnet, Signed(v.magnet - 1f)),
        (UiStrings.StatXp, Signed(v.xp - 1f)),
        (UiStrings.StatGold, Signed(v.gold - 1f)),
        (UiStrings.StatLifesteal, PerSecond(v.lifesteal)),
    };

    // Golpe recebido: cada redução vale sobre o que sobra (HeroDamageRules.ReductionFactor) × cartas de dano recebido.
    public static float DamageTakenFactor(IReadOnlyList<float> parts, float cardRemainder) =>
        HeroDamageRules.ReductionFactor(parts) * cardRemainder;

    // Regeneração contínua (% da vida máxima por segundo): loja + cartas (× cura do mapa) + perks + do próprio herói.
    public static float RegenPercent(int shopLevel, int cardLevel, float mapHeal, float perkPercent, float heroRegen) =>
        HealRules.ShopRegenPercent(shopLevel) + HealRules.RegenPercent(cardLevel) * mapHeal + perkPercent / 100f + heroRegen;

    private static string Number(float percent) => percent.ToString("0.#", CultureInfo.InvariantCulture);
    private static string Pct(float fraction) => Number(fraction * 100f) + "%";
    private static string PerSecond(float fraction) => fraction <= 0f ? "0%" : Pct(fraction) + "/s";

    private static string Signed(float fraction)
    {
        float p = fraction * 100f;
        if (p > -0.05f && p < 0.05f) return "0%";
        return (p > 0f ? "+" : "") + Number(p) + "%";
    }
}
