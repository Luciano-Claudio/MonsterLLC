using System;
using System.Globalization;
using UnityEngine;

// Loja geral (2026-12-18): o painel da loja mostra o efeito em número, "agora → próximo" (regra 3 da reforma de UI:
// toda escolha mostra o número real).
public static class PermanentShopText
{
    // Efeito total no nível `level`. Percentual (valor < 1) = "+40%"; redução (Cooldown, Custo da Ultimate) = "-40%";
    // inteiro = "+3"; Regeneração usa a tabela da loja (%/s); nível 0 = "—".
    public static string Effect(PermanentUpgradeDefinition d, int level)
    {
        if (d == null || level <= 0) return "—";
        if (d.stat == PermanentStat.Regen) return "+" + Number(HealRules.ShopRegenPercent(level) * 100f) + "%/s";
        if (d.stat == PermanentStat.Signature || d.valuePerLevel >= 1f) return "+" + Number(d.valuePerLevel * level);
        string sign = d.stat == PermanentStat.Cooldown || d.stat == PermanentStat.UltimateCost ? "-" : "+";
        return sign + Number(d.valuePerLevel * level * 100f) + "%";
    }

    public static string NowNext(PermanentUpgradeDefinition d, int level, Func<LocString, string> loc)
    {
        string now = string.Format(loc(UiStrings.ShopNow), Effect(d, level));
        if (d == null || level >= d.maxLevel) return now;
        return now + "   " + string.Format(loc(UiStrings.ShopNext), Effect(d, level + 1));
    }

    private static string Number(float v) => (Mathf.Round(v * 10f) / 10f).ToString("0.#", CultureInfo.InvariantCulture);
}
