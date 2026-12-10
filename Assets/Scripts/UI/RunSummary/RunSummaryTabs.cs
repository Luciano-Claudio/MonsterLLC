using System.Collections.Generic;

// Resumo final da run (feedback alpha 0.3): o conteúdo das 6 abas (Resumo, Dano, Defesa, Cura, Vida, Build) como
// uma lista de linhas — RunSummaryScreen só desenha. Tudo vem de RunStats (preenchido durante a run).
public struct RunSummaryEntry
{
    public enum Kind { Header, Row, Note }
    public Kind kind;
    public string name, value;
    public int percent; // -1 = sem %
    public float bar;   // -1 = sem barra
    // Feedback 2026-12-10: linha de carta/melhoria da loja ganha ícone e popup de hover (RunSummaryScreen).
    public string cardId;     // null = não é carta
    public int level;         // nível da carta (o que chegou na run) ou da melhoria
    public PermanentUpgradeDefinition shop; // null = não é melhoria da loja

    public static RunSummaryEntry Header(string text) => new() { kind = Kind.Header, name = text, percent = -1, bar = -1f };
    public static RunSummaryEntry Note(string text) => new() { kind = Kind.Note, name = text, percent = -1, bar = -1f };
    public static RunSummaryEntry Row(string name, string value) => new() { kind = Kind.Row, name = name, value = value, percent = -1, bar = -1f };
}

public class RunSummaryContext
{
    public bool won;
    public float seconds;
    public int bossesKilled, totalBosses;
    public HeroController hero; // pode ser null (herói já destruído) — os dados vêm de RunSummaryHero (foto do fim da run)
    public RunState run;        // pode ser null (Play direto na _TestScene)
}

public static class RunSummaryTabs
{
    public const int Count = 6;
    public const string Empty = "—";

    public static LocString TabName(int tab) => tab switch
    {
        0 => UiStrings.SummaryTabSummary,
        1 => UiStrings.SummaryTabDamage,
        2 => UiStrings.SummaryTabDefense,
        3 => UiStrings.SummaryTabHealing,
        4 => UiStrings.SummaryTabHealth,
        _ => UiStrings.SummaryTabBuild,
    };

    public static List<RunSummaryEntry> Build(int tab, RunSummaryContext ctx)
    {
        var list = new List<RunSummaryEntry>();
        switch (tab)
        {
            case 0: Summary(list, ctx); break;
            case 1: Damage(list, ctx); break;
            case 2: Defense(list, ctx); break;
            case 3: Healing(list, ctx); break;
            case 4: Health(list, ctx); break;
            default: BuildTab(list, ctx); break;
        }
        return list;
    }

    private static string T(LocString s) => Loc.Ui(s);
    private static string N(double v) => LargeNumberFormatter.Format(v);
    private static string Name(string id, RunSummaryContext ctx) => RunSummaryLabels.Label(id, RunSummaryHero.Get(ctx.hero));

    private static double Total(IReadOnlyDictionary<string, SourceTotals> map)
    {
        double sum = 0;
        foreach (var kv in map) sum += kv.Value.Amount;
        return sum;
    }

    private static Dictionary<string, double> Amounts(IReadOnlyDictionary<string, SourceTotals> map)
    {
        var d = new Dictionary<string, double>();
        foreach (var kv in map) d[kv.Key] = kv.Value.Amount;
        return d;
    }

    // Uma linha por fonte (nome traduzido | valor | % | barra); sem nada = "—".
    private static void Sources(List<RunSummaryEntry> list, IReadOnlyDictionary<string, double> values, RunSummaryContext ctx)
    {
        var shares = RunSummaryRules.Shares(values);
        if (shares.Count == 0) { list.Add(RunSummaryEntry.Note(Empty)); return; }
        foreach (var s in shares)
            list.Add(WithCard(new RunSummaryEntry { kind = RunSummaryEntry.Kind.Row, name = Name(s.Id, ctx), value = N(s.Value), percent = s.Percent, bar = s.Bar }, s.Id));
    }

    // Fonte que é carta: guarda o id e o nível que ela chegou na run (ícone + popup).
    private static RunSummaryEntry WithCard(RunSummaryEntry e, string sourceId)
    {
        e.cardId = RunSummaryRules.CardIdOf(sourceId);
        if (e.cardId != null) e.level = RunSummaryRules.PickedLevel(RunStats.CardPicks, e.cardId);
        return e;
    }

    private static void Summary(List<RunSummaryEntry> list, RunSummaryContext ctx)
    {
        string heroKey = ctx.run != null ? ctx.run.hero : null;
        string hero = heroKey != null ? Loc.Ui(LocText.KeyFor("txt", heroKey), heroKey) : Empty;
        var spec = RunSummaryHero.Get(ctx.hero)?.spec;
        list.Add(RunSummaryEntry.Header(spec != null ? hero + " — " + Loc.SpecName(spec) : hero));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryMap), ctx.run != null ? MapCatalog.DisplayName(ctx.run.map) : Empty));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryLevel), System.Math.Max(1, RunStats.Level).ToString()));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryTimeLabel), RunSummaryRules.FormatTime(ctx.seconds)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryGold), RunSummaryRules.GoldText(RunGold.Amount)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryKills), N(RunStats.Kills)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryMiniBosses), N(RunStats.MiniBosses)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryBossesKilled), ctx.bossesKilled + " / " + ctx.totalBosses));

        double dealt = Total(RunStats.Dealt);
        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryCarry)));
        var top = RunSummaryRules.Shares(Amounts(RunStats.Dealt));
        if (top.Count == 0) list.Add(RunSummaryEntry.Note(Empty));
        for (int i = 0; i < top.Count && i < 3; i++)
            list.Add(WithCard(new RunSummaryEntry { kind = RunSummaryEntry.Kind.Row, name = Name(top[i].Id, ctx), value = N(top[i].Value), percent = top[i].Percent, bar = top[i].Bar }, top[i].Id));

        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryTabSummary)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryTotalDamage), N(dealt)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryDps), N(RunSummaryRules.PerSecond(dealt, ctx.seconds))));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryDamageTaken), N(RunStats.TakenTotal)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryAvoided), N(Total(RunStats.Avoided))));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryHealed), N(Total(RunStats.Healed))));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryEscapes), N(RunStats.Escapes)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryChests), N(RunStats.Chests)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryVendors), N(RunStats.Vendors)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryRerolls), N(RunStats.Rerolls)));
    }

    private static void Damage(List<RunSummaryEntry> list, RunSummaryContext ctx)
    {
        double dealt = Total(RunStats.Dealt);
        int crits = 0, hits = 0;
        foreach (var kv in RunStats.Dealt) { crits += kv.Value.Crits; hits += kv.Value.Hits; }
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryTotalDamage), N(dealt)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryDps), N(RunSummaryRules.PerSecond(dealt, ctx.seconds))));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryBiggestHit), RunStats.BiggestHit > 0f
            ? N(RunStats.BiggestHit) + " (" + Name(RunStats.BiggestHitSource, ctx) + ")" : Empty));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryCrits), hits > 0 ? N(crits) + " (" + (crits * 100 / hits) + "%)" : Empty));
        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryBySource)));
        Sources(list, Amounts(RunStats.Dealt), ctx);
    }

    private static void Defense(List<RunSummaryEntry> list, RunSummaryContext ctx)
    {
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryDamageTaken), N(RunStats.TakenTotal)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryHitsTaken), N(RunStats.HitsTaken)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryBiggestTaken), RunStats.BiggestTaken > 0f ? N(RunStats.BiggestTaken) : Empty));
        string topAttacker = RunStats.TopAttacker;
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryTopAttacker), topAttacker != null ? Name(topAttacker, ctx) : Empty));
        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryAvoided) + ": " + N(Total(RunStats.Avoided))));
        Sources(list, Amounts(RunStats.Avoided), ctx);
        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryTopAttacker)));
        Sources(list, Amounts(RunStats.TakenBy), ctx);
    }

    private static void Healing(List<RunSummaryEntry> list, RunSummaryContext ctx)
    {
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryHealed), N(Total(RunStats.Healed))));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryWasted), N(RunStats.HealWasted)));
        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryBySource)));
        Sources(list, Amounts(RunStats.Healed), ctx);
    }

    private static void Health(List<RunSummaryEntry> list, RunSummaryContext ctx)
    {
        var hero = RunSummaryHero.Get(ctx.hero);
        if (hero == null) { list.Add(RunSummaryEntry.Note(Empty)); return; }
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryBaseHealth), N(hero.baseHealth)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryFinalHealth), N(hero.finalHealth)));
        var parts = hero.healthParts;
        var values = new Dictionary<string, double>();
        foreach (var (src, amount) in parts) values[src] = (values.TryGetValue(src, out var v) ? v : 0) + amount;
        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryBySource)));
        Sources(list, values, ctx);
    }

    private static void BuildTab(List<RunSummaryEntry> list, RunSummaryContext ctx)
    {
        var spec = RunSummaryHero.Get(ctx.hero)?.spec;
        if (spec != null) list.Add(RunSummaryEntry.Header(Loc.SpecName(spec)));
        list.Add(RunSummaryEntry.Row(T(UiStrings.SummaryCardsPicked), N(RunStats.CardPicks.Count)));
        foreach (var kind in new[] { CardKind.Item, CardKind.Upgrade, CardKind.Stat })
        {
            list.Add(RunSummaryEntry.Header(T(kind == CardKind.Item ? UiStrings.SummaryItems : kind == CardKind.Upgrade ? UiStrings.SummaryUpgrades : UiStrings.SummaryStats)));
            int before = list.Count;
            foreach (var pick in RunStats.CardPicks)
            {
                var card = RunSummaryLabels.Card(pick.Id);
                if (card == null || card.kind != kind) continue;
                var row = RunSummaryEntry.Row(Loc.CardTitle(card), string.Format(T(UiStrings.SummaryCardLine), pick.Level, pick.Minute));
                row.cardId = pick.Id; row.level = System.Math.Max(1, pick.Level);
                list.Add(row);
            }
            if (list.Count == before) list.Add(RunSummaryEntry.Note(Empty));
        }

        list.Add(RunSummaryEntry.Header(T(UiStrings.SummaryShopUpgrades)));
        int shopBefore = list.Count;
        var catalog = PermanentUpgradeCatalog.Load();
        string heroKey = ctx.run != null ? ctx.run.hero : null;
        if (catalog != null && heroKey != null)
            foreach (var h in catalog.heroes)
            {
                if (h == null || h.heroKey != heroKey) continue;
                foreach (var u in h.upgrades)
                {
                    int level = u != null ? PermanentShop.EffectiveLevel(heroKey, u.id) : 0;
                    if (level <= 0) continue;
                    var row = RunSummaryEntry.Row(Loc.ShopTitle(u), string.Format(T(UiStrings.CardLevelOf), level, u.maxLevel));
                    row.shop = u; row.level = level;
                    list.Add(row);
                }
            }
        if (list.Count == shopBefore) list.Add(RunSummaryEntry.Note(Empty));
    }
}
