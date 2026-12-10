// Resumo final da run: qual carta do jogador é dona de um efeito (os efeitos de carta são lidos pelo
// CardStat, não pelo id). Primeira carta possuída com o stat (no campo stat ou nos bônus); senão Outros.
public static class CardSources
{
    public static string For(CardStat stat)
    {
        var cards = HeroCards.Instance;
        if (cards == null) return StatSource.Other;
        string id = Find(cards.OwnedItems, stat) ?? Find(cards.OwnedUpgrades, stat) ?? Find(cards.OwnedStats, stat);
        return id != null ? StatSource.Card(id) : StatSource.Other;
    }

    private static string Find(System.Collections.Generic.IReadOnlyList<CardDefinition> list, CardStat stat)
    {
        if (list == null) return null;
        foreach (var c in list)
        {
            if (c == null) continue;
            if (c.stat == stat) return c.id;
            if (c.bonuses != null) foreach (var b in c.bonuses) if (b.stat == stat) return c.id;
        }
        return null;
    }
}
