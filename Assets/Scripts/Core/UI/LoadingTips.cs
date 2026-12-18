// UI fase 2 (2026-12-18): a dica do loading troca a cada 5 s, sorteada, nunca a mesma 2× seguidas.
public static class LoadingTips
{
    public const float SecondsPerTip = 5f;

    // random01 em [0,1). Sorteia entre os count-1 índices diferentes de current (current fora da faixa = qualquer um).
    public static int Next(int current, int count, float random01)
    {
        if (count <= 1) return 0;
        bool valid = current >= 0 && current < count;
        int choices = valid ? count - 1 : count;
        int pick = System.Math.Min((int)(random01 * choices), choices - 1);
        if (pick < 0) pick = 0;
        return valid && pick >= current ? pick + 1 : pick;
    }
}
