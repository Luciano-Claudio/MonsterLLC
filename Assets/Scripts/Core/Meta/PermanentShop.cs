using System.Collections.Generic;

// Loja permanente — compra 1 nível por vez com o gold permanente, vende tudo (devolve 100%, inclusive as
// melhorias desligadas) e liga/desliga uma melhoria sem vender. Loja geral (2026-12-18): os níveis são da CONTA
// (valem para todos os heróis) e moram no profile.json (PermanentGold).
public static class PermanentShop
{
    public static int Level(string id) => PermanentGold.FindLevel(id)?.level ?? 0;

    public static bool IsActive(string id) => !(PermanentGold.FindLevel(id)?.disabled ?? false);

    // Nível que vale na run (0 se desligada no Toggle).
    public static int EffectiveLevel(string id) => IsActive(id) ? Level(id) : 0;

    // Preço do próximo nível; -1 se já está no máximo (ou sem preço configurado).
    public static int NextPrice(PermanentUpgradeDefinition d, int level)
    {
        if (d == null || level >= d.maxLevel || d.prices == null || level >= d.prices.Length) return -1;
        return d.prices[level];
    }

    public static long TotalSpent(PermanentUpgradeDefinition d, int level)
    {
        long sum = 0;
        if (d?.prices == null) return 0;
        for (int i = 0; i < level && i < d.prices.Length; i++) sum += d.prices[i];
        return sum;
    }

    public static bool CanBuy(PermanentUpgradeDefinition d)
    {
        int price = NextPrice(d, Level(d?.id));
        return price >= 0 && PermanentGold.Amount >= price;
    }

    public static bool Buy(PermanentUpgradeDefinition d)
    {
        if (d == null) return false;
        int price = NextPrice(d, Level(d.id));
        if (price < 0 || !PermanentGold.TrySpend(price)) return false;
        PermanentGold.GetOrAddLevel(d.id).level++;
        PermanentGold.SaveProfile();
        GameEvents.PermanentUpgradesChanged();
        return true;
    }

    public static long RefundAll(IReadOnlyList<PermanentUpgradeDefinition> defs)
    {
        if (defs == null) return 0;
        long total = 0;
        foreach (var d in defs)
        {
            if (d == null) continue;
            var entry = PermanentGold.FindLevel(d.id);
            if (entry == null) continue;
            total += TotalSpent(d, entry.level);
            entry.level = 0;
            entry.disabled = false;
        }
        PermanentGold.Add(total); // Add já salva (e salva os níveis zerados junto)
        if (total == 0) PermanentGold.SaveProfile();
        GameEvents.PermanentUpgradesChanged();
        return total;
    }

    public static void SetActive(string id, bool active)
    {
        if (string.IsNullOrEmpty(id)) return;
        PermanentGold.GetOrAddLevel(id).disabled = !active;
        PermanentGold.SaveProfile();
        GameEvents.PermanentUpgradesChanged();
    }
}
