// Resumo final da run: nome legível de uma fonte ("skill:1" → nome do Shift do herói, "card:x" → título da carta...).
// Regra pura no Core (testável): quem chama passa o tradutor, o nome da skill e o título da carta
// (RunSummaryLabels faz isso no jogo). Qualquer id desconhecido = "Outros" — nunca some valor.
public static class StatSourceNames
{
    public static string Label(string id, System.Func<LocString, string> ui, System.Func<int, string> skillTitle, System.Func<string, string> cardTitle)
    {
        string other = ui(UiStrings.SummaryOther);
        if (string.IsNullOrEmpty(id)) return other;
        switch (id)
        {
            case StatSource.Other: return other;
            case StatSource.Pet: return ui(UiStrings.SummaryPet);
            case StatSource.Clone: return ui(UiStrings.SummaryClone);
            case StatSource.Perk: return ui(UiStrings.SummaryPerks);
            case StatSource.Base: return ui(UiStrings.SummaryBase);
            case StatSource.Regen: return ui(UiStrings.SummaryRegen);
            case StatSource.Pickup: return ui(UiStrings.SummaryPickup);
            case StatSource.Environment: return ui(UiStrings.SummaryMeteors);
            case StatSource.Blink: return ui(UiStrings.SummaryBlink);
            case StatSource.OneShotGuard: return ui(UiStrings.SummaryOneShotGuard);
        }
        int colon = id.IndexOf(':');
        if (colon <= 0) return other;
        string kind = id.Substring(0, colon), arg = id.Substring(colon + 1);
        switch (kind)
        {
            case "skill":
                if (!int.TryParse(arg, out int slot) || skillTitle == null) return other;
                string skill = skillTitle(slot);
                if (string.IsNullOrEmpty(skill)) return other;
                string button = ui(slot == 0 ? UiStrings.SummarySlotPrimary : slot == 1 ? UiStrings.SummarySlotSurvival : UiStrings.SummarySlotUltimate);
                return skill == button ? skill : skill + " (" + button + ")";
            case "card":
                string title = cardTitle?.Invoke(arg);
                return string.IsNullOrEmpty(title) ? other : title;
            case "dot":
                return arg switch
                {
                    nameof(StatusEffectType.Fire) => ui(UiStrings.SummaryDotFire),
                    nameof(StatusEffectType.Bleeding) => ui(UiStrings.SummaryDotBleeding),
                    nameof(StatusEffectType.Poison) => ui(UiStrings.SummaryDotPoison),
                    nameof(StatusEffectType.Shock) => ui(UiStrings.SummaryDotShock),
                    nameof(StatusEffectType.Sickness) => ui(UiStrings.SummaryDotSickness),
                    nameof(StatusEffectType.Nature) => ui(UiStrings.SummaryDotNature),
                    _ => arg,
                };
            case "shop":
                return arg switch
                {
                    "armor" => ui(UiStrings.SummaryShopArmor),
                    "maxhealth" => ui(UiStrings.SummaryShopHealth),
                    "revival" => ui(UiStrings.SummaryShopRevival),
                    _ => ui(UiStrings.SummaryShop),
                };
            case "enemy":
                return EnemyName(arg);
        }
        return other;
    }

    // Nome do prefab legível: "Goblin_Sapper" → "Goblin Sapper" (monstros não têm tradução própria ainda).
    public static string EnemyName(string prefabName) =>
        string.IsNullOrEmpty(prefabName) ? "" : prefabName.Replace('_', ' ').Trim();
}
