using System.Collections.Generic;
using UnityEngine;

// UI fase 4 (2026-12-18): o popup de um chip do HUD — de onde vem o valor, uma linha por fonte (carta com nível,
// loja, base, especialização, perks do mundo, efeitos ligados agora). Lê os mesmos números que o combate usa.
public static class HudStatSources
{
    public static List<(string name, string value)> Lines(HudStat stat, HeroController hero)
    {
        var lines = new List<(string, string)>();
        var cards = HeroController.Cards;
        if (hero == null || cards == null) return lines;
        var t = RunSettings.Current;
        float map = MapRun.Modifiers.healMultiplier;
        switch (stat)
        {
            case HudStat.Damage:
                foreach (var (id, ability, factor) in cards.DamageFactors)
                    if (ability == CardAbility.None || ability == CardAbility.Primary) lines.Add((CardName(id), HeroStatSheet.Signed(factor - 1f)));
                Shop(lines, PermanentBonuses.DamageFactor);
                break;
            case HudStat.CritChance:
                lines.Add((Loc.Ui(UiStrings.SourceBase), HeroStatSheet.Pct(t != null ? t.baseCritChancePercent / 100f : 0.05f)));
                Cards(lines, CardAbility.None, CardStat.CritChance, v => "+" + HeroStatSheet.Pct(v));
                if (hero.CritChanceBonus > 0f) lines.Add((Loc.Ui(UiStrings.SourceSpec), "+" + HeroStatSheet.Pct(hero.CritChanceBonus)));
                break;
            case HudStat.CritDamage:
                lines.Add((Loc.Ui(UiStrings.SourceBase), "200%"));
                Cards(lines, CardAbility.None, CardStat.CritDamage, v => "+" + HeroStatSheet.Pct(v));
                break;
            case HudStat.Armor:
                if (HeroController.DamageReductionPercent > 0f) lines.Add((Loc.Ui(UiStrings.SourceWorld), HeroStatSheet.Pct(HeroController.DamageReductionPercent / 100f)));
                foreach (var (s, value) in ActiveEffects.Merge(HeroStateCardEffects.ExtraReductionParts))
                {
                    var card = CardSources.CardFor(s);
                    string name = card != null ? CardName(card.id) : s.ToString();
                    lines.Add((string.Format(Loc.Ui(UiStrings.SourceActive), name), HeroStatSheet.Pct(value)));
                }
                if (PermanentBonuses.ArmorAdd > 0f) lines.Add((Loc.Ui(UiStrings.SourceShop), HeroStatSheet.Pct(PermanentBonuses.ArmorAdd)));
                Cards(lines, CardAbility.None, CardStat.DamageTaken, HeroStatSheet.Pct);
                break;
            case HudStat.Shield:
                lines.Add((Loc.Ui(UiStrings.SourceShield), LargeNumberFormatter.Format(hero.ShieldAmount)));
                break;
            case HudStat.Cooldown:
                Cards(lines, CardAbility.Primary, CardStat.Cooldown, v => "-" + HeroStatSheet.Pct(v));
                Cards(lines, CardAbility.None, CardStat.Cooldown, v => "-" + HeroStatSheet.Pct(v));
                Shop(lines, PermanentBonuses.CooldownFactor);
                break;
            case HudStat.MoveSpeed:
                Cards(lines, CardAbility.None, CardStat.MoveSpeed, v => HeroStatSheet.Signed(v));
                Shop(lines, PermanentBonuses.MoveSpeedFactor);
                World(lines, HeroController.MoveSpeedMultiplier);
                if (!Mathf.Approximately(hero.HeroAbilitySpeedFactor, 1f))
                    lines.Add((string.Format(Loc.Ui(UiStrings.SourceActive), Loc.Ui(UiStrings.SourceHero)), HeroStatSheet.Signed(hero.HeroAbilitySpeedFactor - 1f)));
                if (t != null)
                {
                    if (CardRunState.SpeedBuffRemaining > 0f) Active(lines, CardStat.GoldenMomentum, t.goldenMomentumBonus);
                    if (CardRunState.AdrenalineRemaining > 0f) Active(lines, CardStat.AdrenalineRush, t.adrenalineBonus);
                    if (cards.Sum(CardAbility.None, CardStat.CriticalFever) > 0f && CardRunState.FeverStacks > 0) Active(lines, CardStat.CriticalFever, CardRunState.FeverStacks * t.feverPerStack);
                    if (CardRunState.BloodFrenzyRemaining > 0f) Active(lines, CardStat.BloodFrenzy, t.bloodFrenzyBonus);
                }
                break;
            case HudStat.Area:
                Cards(lines, CardAbility.Primary, CardStat.Area, v => HeroStatSheet.Signed(v));
                Cards(lines, CardAbility.None, CardStat.Area, v => HeroStatSheet.Signed(v));
                Shop(lines, PermanentBonuses.FlameAreaFactor);
                break;
            case HudStat.Regen:
                PerLevel(lines, CardStat.Regen, map);
                if (PermanentBonuses.RegenLevel > 0) lines.Add((Loc.Ui(UiStrings.SourceShop), HeroStatSheet.PerSecond(HealRules.ShopRegenPercent(PermanentBonuses.RegenLevel))));
                if (HeroController.HpRegenPercentPerSecond > 0f) lines.Add((Loc.Ui(UiStrings.SourceWorld), HeroStatSheet.PerSecond(HeroController.HpRegenPercentPerSecond / 100f)));
                break;
            case HudStat.Lifesteal:
                PerLevel(lines, CardStat.Lifesteal, map);
                break;
            case HudStat.Magnet:
                Cards(lines, CardAbility.None, CardStat.Magnet, v => HeroStatSheet.Signed(v));
                Shop(lines, PermanentBonuses.MagnetFactor);
                World(lines, HeroController.PickupRadiusMultiplier);
                break;
            case HudStat.Xp:
                Cards(lines, CardAbility.None, CardStat.XpGain, v => HeroStatSheet.Signed(v));
                Shop(lines, PermanentBonuses.XpFactor);
                if (cards.Sum(CardAbility.None, CardStat.DangerousBargain) > 0f && t != null)
                {
                    var bargain = CardSources.CardFor(CardStat.DangerousBargain);
                    lines.Add((bargain != null ? CardName(bargain.id) : "?", HeroStatSheet.Signed(t.dangerousXpBonus)));
                }
                break;
            case HudStat.Gold:
                Shop(lines, PermanentBonuses.GoldFactor);
                break;
        }
        if (lines.Count == 0) lines.Add((Loc.Ui(UiStrings.SourceNone), ""));
        return lines;
    }

    // Texto do popup: "Nome ........ valor" por linha, valor em dourado com contorno preto.
    public static string Text(List<(string name, string value)> lines)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var (name, value) in lines)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(name);
            if (!string.IsNullOrEmpty(value)) sb.Append("  ").Append(PopupRichText.Outlined(value));
        }
        return sb.ToString();
    }

    private static string CardName(string cardId)
    {
        var card = RunSummaryLabels.Card(cardId);
        if (card == null) return cardId;
        int level = HeroCards.Instance != null ? HeroCards.Instance.LevelOf(card) : 0;
        string title = Loc.CardTitle(card);
        return level > 0 ? title + " " + CardText.LevelText(level, card.maxLevel, Loc.Ui) : title;
    }

    private static void Cards(List<(string, string)> lines, CardAbility ability, CardStat stat, System.Func<float, string> format)
    {
        foreach (var (id, value) in HeroController.Cards.Contributions(ability, stat))
            if (value != 0f) lines.Add((CardName(id), format(value)));
    }

    // Curas por nível (tabela): uma linha por carta com o que ela dá no nível dela.
    private static void PerLevel(List<(string, string)> lines, CardStat stat, float map)
    {
        foreach (var (id, _) in HeroController.Cards.Contributions(CardAbility.None, stat))
        {
            var card = RunSummaryLabels.Card(id);
            int level = card != null && HeroCards.Instance != null ? HeroCards.Instance.LevelOf(card) : 0;
            if (level > 0) lines.Add((CardName(id), HeroStatSheet.PerSecond(HealRules.RegenPercent(level) * map)));
        }
    }

    // Buff de carta ligado agora: "Nome Lv 1/1 (ligado agora)  +20%".
    private static void Active(List<(string, string)> lines, CardStat stat, float bonus)
    {
        var card = CardSources.CardFor(stat);
        lines.Add((string.Format(Loc.Ui(UiStrings.SourceActive), card != null ? CardName(card.id) : stat.ToString()), HeroStatSheet.Signed(bonus)));
    }

    private static void Shop(List<(string, string)> lines, float factor)
    {
        if (!Mathf.Approximately(factor, 1f)) lines.Add((Loc.Ui(UiStrings.SourceShop), HeroStatSheet.Signed(factor - 1f)));
    }

    private static void World(List<(string, string)> lines, float factor)
    {
        if (!Mathf.Approximately(factor, 1f)) lines.Add((Loc.Ui(UiStrings.SourceWorld), HeroStatSheet.Signed(factor - 1f)));
    }
}
