// Resumo final da run: liga StatSourceNames (Core) às traduções do jogo — Loc, nome da skill do herói e título da carta.
public static class RunSummaryLabels
{
    private static System.Collections.Generic.Dictionary<string, CardDefinition> cardsById;

    public static string Label(string id, HeroController hero) => Label(id, RunSummaryHero.Get(hero));

    public static string Label(string id, RunSummaryHero.Data hero) =>
        StatSourceNames.Label(id, Loc.Ui, slot => hero != null && slot >= 0 && slot < hero.skills.Length ? hero.skills[slot] : Loc.Ui(GenericSkill(slot)), CardTitle);

    public static string CardTitle(string cardId)
    {
        if (cardsById == null)
        {
            cardsById = new System.Collections.Generic.Dictionary<string, CardDefinition>();
            var catalog = CardCatalog.Load();
            if (catalog != null) foreach (var c in catalog.cards) if (c != null && !string.IsNullOrEmpty(c.id)) cardsById[c.id] = c;
        }
        return cardId != null && cardsById.TryGetValue(cardId, out var card) ? Loc.CardTitle(card) : null;
    }

    public static CardDefinition Card(string cardId)
    {
        CardTitle(null);
        return cardId != null && cardsById.TryGetValue(cardId, out var card) ? card : null;
    }

    private static LocString GenericSkill(int slot) =>
        slot == 0 ? UiStrings.SkillPrimaryName : slot == 1 ? UiStrings.SkillShiftName : UiStrings.SkillUltimateName;
}
