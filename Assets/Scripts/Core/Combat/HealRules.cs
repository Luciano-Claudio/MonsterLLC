using UnityEngine;

// Regra do usuário (2026-11-30): toda cura é um número INTEIRO, arredondado pra cima, e nunca menos que 1 —
// cura de % da vida máxima dava valores quebrados e o texto flutuante mostrava "+0". O jogo já é difícil,
// então arredondar pra cima não desequilibra. A tolerância evita que ruído de float (2,00001) vire 3.
// Curas de carta/loja são FIXAS por nível (a % no texto da carta é só "fake", pro jogador): Everliving Heart
// = nível por tick, Regeneração da loja = 1/3/5 por tick, Reaper's Feast = nível por kill, Crimson Pact = nível
// por acerto inteiro. Wellspring Chalice e Warrior's Feast continuam em % da vida (arredondada pelo Whole).
// Nerf no TEMPO (pedido do usuário 2026-11-30): Everliving + loja a cada 10 s, Reaper's a cada 10 kills, Crimson
// a cada 10 golpes — o valor de cada cura não mudou.
public static class HealRules
{
    private static readonly int[] ShopRegenTable = { 0, 1, 3, 5 }; // 🔢 por tick (a cada FlatRegenInterval), níveis 0-3
    public const float FlatRegenInterval = 10f; // 🔢 Everliving Heart + Regeneração da loja
    public const int KillHealEvery = 10;        // 🔢 Reaper's Feast
    public const int LifestealHitsEvery = 10;   // 🔢 Crimson Pact (tick da chama do Mage = 1/3 de golpe)

    // Soma add no contador e devolve quantos lotes de "every" completaram (tirando-os do contador).
    public static int Batches(ref float counter, float add, int every)
    {
        counter += add;
        int n = Mathf.FloorToInt(counter / every + 0.0001f);
        if (n > 0) counter = Mathf.Max(0f, counter - n * every);
        return n;
    }

    public static float Whole(float amount) => amount > 0f ? Mathf.Max(1f, Mathf.Ceil(amount - 0.001f)) : 0f;

    public static int ShopRegenPerTick(int level) => ShopRegenTable[Mathf.Clamp(level, 0, ShopRegenTable.Length - 1)];

    // Everliving Heart (1 por nível) + Regeneração da loja, curados juntos no mesmo tick.
    public static int RegenPerTick(int cardLevel, int shopLevel) => Mathf.Max(0, cardLevel) + ShopRegenPerTick(shopLevel);
}
