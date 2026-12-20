using UnityEngine;

// Textos das cartas. A descrição da carta tem {0} (valor) e {1} (vida do item por nível):
// - tela de cartas: {0} = ganho do PRÓXIMO nível (NextLevelValue) — regra de sempre do CardSlotUI;
// - popup de hover do HUD (2026-12-04): {0}/{1} = o TOTAL que a carta dá AGORA, no nível atual (Owned).
public static class CardText
{
    // "+25%" do próximo nível: dano multiplica (1,25 -> 25%); o resto soma (0,15 -> 15%). No 1º nível,
    // o valor base entra junto (Blast Charm: 5% + 5% = 10%).
    public static string NextLevelValue(CardDefinition d, int currentLevel, float[] frostByLevel, float cinderFactor)
    {
        if (d.stat == CardStat.FlameDuration) return $"{d.valuePerLevel:0}"; // Lasting Flames: +1 animação
        if (d.stat == CardStat.FireDuration) return $"{d.valuePerLevel:0}"; // Cleric Penance: +1 s de Fogo
        if (IsPlainNumber(d)) return Plain(d.valuePerLevel); // Blood Mage: segundos / +Elementais
        if (d.stat == CardStat.Frostbite) return Percent(FrostbiteRules.Chance(currentLevel + 1, frostByLevel)); // chance do próximo nível (tabela)
        if (d.stat == CardStat.CinderHalo) return Percent(cinderFactor); // queimadura das chamas
        if (d.stat == CardStat.MeteorCall) return $"{MeteorRules.ItemCount(currentLevel + 1)}"; // meteoros do próximo nível
        if (d.stat == CardStat.Avatar) return $"{AvatarRules.Duration(currentLevel + 1):0}"; // segundos do próximo nível
        if (d.stat == CardStat.AbyssPull) return $"{AbyssRules.Interval(currentLevel + 1):0}"; // segundos do próximo nível
        if (d.stat == CardStat.FlameTrail) return Percent(FlameTrailRules.Dps(currentLevel + 1));
        if (d.stat == CardStat.AutoUltimate) return $"{UltimateCardRules.AutoInterval(currentLevel + 1):0}"; // segundos do próximo nível
        if (d.stat == CardStat.UltimateShatter) return Percent(UltimateCardRules.ShatterPercent(currentLevel + 1));
        if (d.stat == CardStat.AwakenedWeapon) return "1"; // +1 arma por nível
        if (d.stat == CardStat.CloneCall) return $"{CompanionRules.CloneCooldown(currentLevel + 1):0}"; // espera do próximo nível
        if (d.stat == CardStat.ProjectileCount) return $"{d.valuePerLevel + (currentLevel == 0 ? d.baseValue : 0f):0}";
        if (d.stat == CardStat.KillHeal) return Percent(HealRules.ReaperPercent(currentLevel + 1)); // cura na hora (2026-12-11)
        if (IsRegenTable(d.stat)) return Percent(HealRules.RegenPercent(currentLevel + 1)); // %/s do próximo nível (tabela)
        if (d.stat == CardStat.ShiftHeal) return Percent(HealRules.ChalicePercent(currentLevel + 1));
        return Percent(d.Multiplicative ? d.valuePerLevel - 1f : d.valuePerLevel + (currentLevel == 0 ? d.baseValue : 0f));
    }

    // Total no nível atual — mesma conta do CardBonuses (soma: base + valor×nível; dano: valor^nível).
    public static string CurrentValue(CardDefinition d, int level, float[] frostByLevel, float cinderFactor)
    {
        level = Mathf.Max(1, level);
        if (d.stat == CardStat.FlameDuration) return $"{d.valuePerLevel * level:0}";
        if (d.stat == CardStat.FireDuration) return $"{d.valuePerLevel * level:0}";
        if (IsPlainNumber(d)) return Plain(d.valuePerLevel * level);
        if (d.stat == CardStat.Frostbite) return Percent(FrostbiteRules.Chance(level, frostByLevel));
        if (d.stat == CardStat.CinderHalo) return Percent(cinderFactor);
        if (d.stat == CardStat.MeteorCall) return $"{MeteorRules.ItemCount(level)}";
        if (d.stat == CardStat.Avatar) return $"{AvatarRules.Duration(level):0}";
        if (d.stat == CardStat.AbyssPull) return $"{AbyssRules.Interval(level):0}";
        if (d.stat == CardStat.FlameTrail) return Percent(FlameTrailRules.Dps(level));
        if (d.stat == CardStat.AutoUltimate) return $"{UltimateCardRules.AutoInterval(level):0}";
        if (d.stat == CardStat.UltimateShatter) return Percent(UltimateCardRules.ShatterPercent(level));
        if (d.stat == CardStat.AwakenedWeapon) return $"{CompanionRules.WeaponCount(level)}";
        if (d.stat == CardStat.CloneCall) return $"{CompanionRules.CloneCooldown(level):0}";
        if (d.stat == CardStat.ProjectileCount) return $"{d.baseValue + d.valuePerLevel * level:0}";
        if (d.stat == CardStat.KillHeal) return Percent(HealRules.ReaperPercent(level));
        if (IsRegenTable(d.stat)) return Percent(HealRules.RegenPercent(level));
        if (d.stat == CardStat.ShiftHeal) return Percent(HealRules.ChalicePercent(level));
        if (d.Multiplicative) return Percent(Mathf.Pow(d.valuePerLevel, level) - 1f);
        // Balanceamento ×10 (spec 5): recarga/redução valem sobre o que sobra; vida multiplica sobre o total.
        if (d.stat == CardStat.Cooldown || d.stat == CardStat.DamageTaken || d.stat == CardStat.PetCooldown)
            return Percent(1f - (1f - d.baseValue) * Mathf.Pow(Mathf.Max(0f, 1f - d.valuePerLevel), level));
        if (d.stat == CardStat.MaxHealth) return Percent((1f + d.baseValue) * Mathf.Pow(1f + d.valuePerLevel, level) - 1f);
        return Percent(d.baseValue + d.valuePerLevel * level);
    }

    // UI fase 3 (2026-12-18): tela de cartas. Carta nova = ganho do 1º nível; carta já tida = "atual → novo" em dourado
    // (valor que não muda por nível, ex.: queimadura do Halo de Brasas, fica só o número).
    public static string OfferValue(CardDefinition d, int currentLevel, float[] frostByLevel, float cinderFactor)
    {
        if (currentLevel <= 0) return NextLevelValue(d, currentLevel, frostByLevel, cinderFactor);
        string now = CurrentValue(d, currentLevel, frostByLevel, cinderFactor);
        string next = CurrentValue(d, currentLevel + 1, frostByLevel, cinderFactor);
        return now == next ? now : $"<color=#FFD966>{now} → {next}</color>";
    }

    // descriptionTemplate: a descrição já traduzida (Loc.CardDescription); null = a do asset (inglês).
    public static string Owned(CardDefinition d, int level, float[] frostByLevel, float cinderFactor, string descriptionTemplate = null) =>
        string.Format(descriptionTemplate ?? d.description ?? "", CurrentValue(d, level, frostByLevel, cinderFactor), Percent(Mathf.Pow(1f + d.healthPerLevel, Mathf.Max(1, level)) - 1f));

    public static string LevelText(int level, int maxLevel, System.Func<LocString, string> tr = null) => string.Format(UiStrings.CardLevelOf.In(tr), level, maxLevel);

    // Balanceamento ×10 (spec 9): curas com tabela por nível 0,5/0,8/1,2/1,6/2 %/s.
    // UltimateDuration é dividido: no Assassin soma segundos (2 = +2 s); no Paladin é fração (0,1 = +10%).
    private static bool IsPlainNumber(CardDefinition d) =>
        d.stat == CardStat.UltimateDuration ? d.valuePerLevel >= 1f : IsPlainNumber(d.stat);

    private static bool IsPlainNumber(CardStat s) =>
        s == CardStat.BleedDuration || s == CardStat.SummonDuration || s == CardStat.SummonCount || s == CardStat.UltRings
        || s == CardStat.BleedStacks || s == CardStat.WolfCount // Ranger: pilhas / lobos
        || s == CardStat.EmberCap || s == CardStat.PhoenixCount || s == CardStat.FlockCount // Mage: brasas / Fênix
        || s == CardStat.FungusTargets // Druid: inimigos por fungo
        || s == CardStat.ShurikenTargets || s == CardStat.GiantBombShards || s == CardStat.RollBombPairs // Rogue: alvos / estilhaços / pares
        || s == CardStat.FireJumps // Cleric: pulos do fogo
        || s == CardStat.ShadowDuration || s == CardStat.ShadowCount // Assassin: segundos / sombras
        || s == CardStat.Pierce || s == CardStat.PatchDuration // Assassin e Gunslinger: inimigos atravessados / segundos do fogo
        || s == CardStat.StunDuration // Paladin: segundos (0,5 por nível)
        || s == CardStat.PetCount; // carta "Mais Pets"

    private static bool IsRegenTable(CardStat s) =>
        s == CardStat.Regen || s == CardStat.Lifesteal || s == CardStat.VitalBond;

    private static string Plain(float value) =>
        value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

    private static string Percent(float fraction) =>
        (fraction * 100f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
}
