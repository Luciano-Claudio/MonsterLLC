using System.Collections.Generic;

// Totais de uma fonte (dano causado, cura ou dano evitado).
public class SourceTotals
{
    public double Amount;
    public int Hits;
    public int Crits;
    public float Biggest;
}

// Resumo final da run (feedback alpha 0.3): acumula tudo por fonte (StatSource) durante a run.
// Zerado no início da run (CardRunStateReset); lido pela tela do resumo no fim.
public static class RunStats
{
    private static readonly Dictionary<string, SourceTotals> dealt = new();
    private static readonly Dictionary<string, SourceTotals> healed = new();
    private static readonly Dictionary<string, SourceTotals> avoided = new();
    private static readonly Dictionary<string, SourceTotals> takenBy = new();

    public static IReadOnlyDictionary<string, SourceTotals> Dealt => dealt;
    public static IReadOnlyDictionary<string, SourceTotals> Healed => healed;
    public static IReadOnlyDictionary<string, SourceTotals> Avoided => avoided;
    public static IReadOnlyDictionary<string, SourceTotals> TakenBy => takenBy;

    public static float BiggestHit { get; private set; }
    public static string BiggestHitSource { get; private set; }
    public static double TakenTotal { get; private set; }
    public static int HitsTaken { get; private set; }
    public static float BiggestTaken { get; private set; }
    public static double HealWasted { get; private set; }
    public static int Kills { get; private set; }
    public static int MiniBosses { get; private set; }
    public static int Bosses { get; private set; }

    // Quem mais machucou (maior dano total recebido); null se nada.
    public static string TopAttacker
    {
        get
        {
            string best = null; double max = 0;
            foreach (var kv in takenBy)
                if (kv.Value.Amount > max || (kv.Value.Amount == max && best != null && string.CompareOrdinal(kv.Key, best) < 0))
                { max = kv.Value.Amount; best = kv.Key; }
            return best;
        }
    }

    public static void Reset()
    {
        dealt.Clear(); healed.Clear(); avoided.Clear(); takenBy.Clear();
        BiggestHit = 0f; BiggestHitSource = null;
        TakenTotal = 0; HitsTaken = 0; BiggestTaken = 0f; HealWasted = 0;
        Kills = 0; MiniBosses = 0; Bosses = 0;
        Level = 0; Chests = 0; Vendors = 0; Rerolls = 0; Escapes = 0;
        cardPicks.Clear();
    }

    // Contadores da run (aba Resumo/Build).
    public static int Level { get; private set; }
    public static int Chests { get; private set; }
    public static int Vendors { get; private set; }
    public static int Rerolls { get; private set; }
    public static int Escapes { get; private set; } // Last Ember / Ressurreição / Segunda Chance salvaram da morte
    public static void SetLevel(int level) { if (level > Level) Level = level; }
    public static void AddChest() => Chests++;
    public static void AddVendor() => Vendors++;
    public static void AddReroll() => Rerolls++;
    public static void AddEscape() => Escapes++;

    // Cartas escolhidas na ordem: minuto em que entrou (1ª vez) e nível final.
    public struct CardPick { public string Id; public int Level; public int Minute; }
    private static readonly List<CardPick> cardPicks = new();
    public static IReadOnlyList<CardPick> CardPicks => cardPicks;
    public static void AddCardPick(string id, int levelAfter, float runSeconds)
    {
        if (string.IsNullOrEmpty(id)) return;
        for (int i = 0; i < cardPicks.Count; i++)
            if (cardPicks[i].Id == id) { var p = cardPicks[i]; p.Level = levelAfter; cardPicks[i] = p; return; }
        cardPicks.Add(new CardPick { Id = id, Level = levelAfter, Minute = (int)(runSeconds / 60f) });
    }

    public static void AddDealt(string source, float amount, bool crit)
    {
        if (amount <= 0f || source == StatSource.Environment) return;
        string id = source ?? StatSource.Other;
        var t = Add(dealt, id, amount);
        if (crit) t.Crits++;
        if (amount > BiggestHit) { BiggestHit = amount; BiggestHitSource = id; }
    }

    public static void AddHeal(string source, float effective, float wasted)
    {
        if (wasted > 0f) HealWasted += wasted;
        if (effective > 0f) Add(healed, source ?? StatSource.Other, effective);
    }

    public static void AddAvoided(string source, float amount)
    {
        if (amount > 0f) Add(avoided, source ?? StatSource.Other, amount);
    }

    public static void AddTaken(string attacker, float amount)
    {
        if (amount <= 0f) return;
        Add(takenBy, attacker ?? StatSource.Other, amount);
        TakenTotal += amount;
        HitsTaken++;
        if (amount > BiggestTaken) BiggestTaken = amount;
    }

    public static void AddMiniBossKill() => MiniBosses++;

    public static void AddKill(bool miniBoss, bool boss)
    {
        Kills++;
        if (miniBoss) MiniBosses++;
        if (boss) Bosses++;
    }

    private static SourceTotals Add(Dictionary<string, SourceTotals> map, string id, float amount)
    {
        if (!map.TryGetValue(id, out var t)) map[id] = t = new SourceTotals();
        t.Amount += amount;
        t.Hits++;
        if (amount > t.Biggest) t.Biggest = amount;
        return t;
    }
}
