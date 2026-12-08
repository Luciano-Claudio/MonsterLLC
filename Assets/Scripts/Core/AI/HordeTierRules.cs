using System.Collections.Generic;

// Adendo alpha 0.2 (docs/superpowers/specs/2026-12-08-horda-antes-do-boss-design.md): tier de cada monstro comum
// que nasce. Normalmente é a mistura do cronograma (RunSchedule.TierShares). Se algum boss vivo é de um tier que
// não está na mistura do momento (o boss passou do tempo dele), a horda se divide igualmente entre os tiers dos
// bosses vivos e os do cronograma — cada boss continua com os monstros do tier dele (ex.: Dark Channeler).
// Mini bosses não entram. Sem alocação (buffer fixo, só thread principal).
public static class HordeTierRules
{
    private static readonly int[] buffer = new int[16];

    public static int Roll(int n, int tierA, float shareA, int tierB, List<int> aliveBossTiers, float random01)
    {
        bool hasA = n == 1 || shareA > 0f;
        bool hasB = n == 2 && shareA < 1f;
        int scheduled = n == 1 || random01 < shareA ? tierA : tierB;
        if (aliveBossTiers == null || aliveBossTiers.Count == 0) return scheduled;

        bool allInSchedule = true;
        for (int i = 0; i < aliveBossTiers.Count; i++)
        {
            int t = aliveBossTiers[i];
            if (!((hasA && t == tierA) || (hasB && t == tierB))) { allInSchedule = false; break; }
        }
        if (allInSchedule) return scheduled;

        int count = 0;
        if (hasA) count = AddSorted(tierA, count);
        if (hasB) count = AddSorted(tierB, count);
        for (int i = 0; i < aliveBossTiers.Count; i++) if (aliveBossTiers[i] >= 1) count = AddSorted(aliveBossTiers[i], count);
        int pick = (int)(random01 * count);
        if (pick >= count) pick = count - 1;
        if (pick < 0) pick = 0;
        return buffer[pick];
    }

    // Insere sem repetir, em ordem crescente.
    private static int AddSorted(int tier, int count)
    {
        for (int i = 0; i < count; i++) if (buffer[i] == tier) return count;
        if (count >= buffer.Length) return count;
        int j = count;
        while (j > 0 && buffer[j - 1] > tier) { buffer[j] = buffer[j - 1]; j--; }
        buffer[j] = tier;
        return count + 1;
    }
}
