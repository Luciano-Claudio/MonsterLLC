using System.Collections.Generic;
using UnityEngine;

// UI fase 3 (2026-12-18): barra de efeitos ativos sob a vida (ActiveEffectsBarUI). Recebe os efeitos condicionais
// ligados agora (hoje: HeroStateCardEffects.ExtraReductionParts — Multidão, Última Resistência, Cicatrizes,
// Fortaleza) e devolve um por carta, na ordem em que apareceram, sem os zerados.
public static class ActiveEffects
{
    public static List<(CardStat stat, float value)> Merge(IReadOnlyList<(CardStat stat, float value)> parts)
    {
        var merged = new List<(CardStat stat, float value)>();
        if (parts == null) return merged;
        foreach (var (stat, value) in parts)
        {
            int i = merged.FindIndex(m => m.stat == stat);
            if (i >= 0) merged[i] = (stat, merged[i].value + value);
            else merged.Add((stat, value));
        }
        merged.RemoveAll(m => m.value <= 0f);
        return merged;
    }

    // Porcentagem inteira, meio para cima (0,125 → 13%).
    public static string Text(float value) => Mathf.FloorToInt(value * 100f + 0.5f) + "%";
}
