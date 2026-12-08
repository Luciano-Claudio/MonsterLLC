// Pacote alpha 0.2 (docs/superpowers/specs/2026-12-08-bosses-por-tier-barbarian-itens-design.md, seção 1):
// 10 bosses por partida, um por tier (1 a 10), sorteado entre os bosses daquele tier na lista do RunSettings.
// Tier com um só boss (Balrog, Divine God) não tem sorteio. Sem boss no tier = -1 (espaço vazio).
public static class BossDraw
{
    public const int TierCount = 10;

    // tiers = tier de cada item de RunSettings.bossOrder; randomBelow(n) devolve 0..n-1.
    // Devolve 10 índices de bossOrder (tier 1 no índice 0 ... tier 10 no índice 9).
    public static int[] PickPerTier(int[] tiers, System.Func<int, int> randomBelow)
    {
        var picks = new int[TierCount];
        for (int t = 1; t <= TierCount; t++)
        {
            int count = 0;
            if (tiers != null) for (int i = 0; i < tiers.Length; i++) if (tiers[i] == t) count++;
            if (count == 0) { picks[t - 1] = -1; continue; }

            int k = count == 1 ? 0 : UnityEngine.Mathf.Clamp(randomBelow(count), 0, count - 1);
            for (int i = 0; i < tiers.Length; i++)
            {
                if (tiers[i] != t) continue;
                if (k == 0) { picks[t - 1] = i; break; }
                k--;
            }
        }
        return picks;
    }
}
