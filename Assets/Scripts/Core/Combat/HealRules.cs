using UnityEngine;

// Regra do usuário (2026-11-30): toda cura de verdade (com texto) é um número INTEIRO, arredondado pra cima, e nunca
// menos que 1. A tolerância evita que ruído de float (2,00001) vire 3.
//
// Balanceamento ×10 (docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md, seção 9): as curas voltam a ser
// % da vida máxima por segundo. Cartas de gatilho (Reaper's Feast = matar, Crimson Pact = acertar, Vital Bond = pet
// acertar) viram "ativa a regeneração por 3 s": matar/acertar mais rápido só RENOVA a janela, nunca multiplica a cura
// (pedido do usuário: 1 golpe matando 10 monstros não pode deixar ninguém imortal). Teto: a soma das curas contínuas
// para em 8% da vida máxima por segundo. Fora do teto: Wellspring Chalice (1x a cada 10 s), Warrior's Feast e carne.
public static class HealRules
{
    private static readonly float[] RegenTable = { 0f, 0.005f, 0.008f, 0.012f, 0.016f, 0.02f };   // 🔢 %/s por nível (1–5)
    private static readonly float[] ShopRegenTable = { 0f, 0.005f, 0.008f, 0.012f };              // 🔢 %/s, loja nv 1–3
    private static readonly float[] ChaliceTable = { 0f, 0.05f, 0.08f, 0.12f, 0.16f, 0.20f };     // 🔢 % por Shift
    public const float TriggerWindow = 3f;            // 🔢 s de regeneração após matar/acertar
    public const float ContinuousCapPerSecond = 0.08f; // 🔢
    public const float MeatPercent = 0.10f;            // 🔢 carne no chão
    // Reaper's Feast (2026-12-11, usuário): cura NA HORA ao matar, no máximo 1x por segundo (fora do teto contínuo).
    private static readonly float[] ReaperTable = { 0f, 0.02f, 0.03f, 0.04f, 0.05f, 0.06f };      // 🔢 % por abate
    public const float ReaperCooldown = 1f;            // 🔢 s
    public static float ReaperPercent(int level) => At(ReaperTable, level);
    public static bool ReaperReady(float cooldownRemaining) => cooldownRemaining <= 0f;

    public static float Whole(float amount) => amount > 0f ? Mathf.Max(1f, Mathf.Ceil(amount - 0.001f)) : 0f;

    private static float At(float[] table, int level) => table[Mathf.Clamp(level, 0, table.Length - 1)];

    // Everliving Heart, e também a taxa por nível de Reaper's Feast / Crimson Pact / Vital Bond enquanto ativos.
    public static float RegenPercent(int level) => At(RegenTable, level);
    public static float ShopRegenPercent(int level) => At(ShopRegenTable, level);
    public static float ChalicePercent(int level) => At(ChaliceTable, level);
    public static float MeatHeal(float maxHealth) => maxHealth * MeatPercent;

    // Janela de regeneração: disparou = volta pra 3 s (renova, não acumula); senão desconta o tempo.
    public static float Window(float remaining, bool triggered, float dt) =>
        triggered ? TriggerWindow : Mathf.Max(0f, remaining - dt);

    // Fração da vida máxima curada por segundo, já com o teto. otherPercent = curas contínuas de perk (fração/s).
    public static float ContinuousPercentPerSecond(int everliving, int shop, int reaperLevel, bool reaperOn,
        int crimsonLevel, bool crimsonOn, int vitalLevel, bool vitalOn, float otherPercent)
    {
        float sum = RegenPercent(everliving) + ShopRegenPercent(shop)
            + (reaperOn ? RegenPercent(reaperLevel) : 0f)
            + (crimsonOn ? RegenPercent(crimsonLevel) : 0f)
            + (vitalOn ? RegenPercent(vitalLevel) : 0f)
            + Mathf.Max(0f, otherPercent);
        return Mathf.Min(sum, ContinuousCapPerSecond);
    }
}
