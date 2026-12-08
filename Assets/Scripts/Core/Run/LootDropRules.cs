using UnityEngine;

// Tipos de loot do chão (XpGemPool).
public enum LootKind { Xp, Gold, GoldBag, StatItem, RerollDice, Meat, Magnet, Freeze } // só acrescentar no fim

// Loja permanente (docs/superpowers/specs/2026-11-26-loja-permanente-design.md) — chances dos loots novos.
// Stat Item (só boss): 10% + 10% por nível de Luck (até 50%). Reroll_Dice: 1% em monstro comum e 5% em
// mini boss/boss, e cada nível de Luck soma 25% da chance base (Luck 4 = o dobro).
public static class LootDropRules
{
    public static float StatItemChance(int luck, float baseChance = 0.10f, float perLuck = 0.10f) =>
        Mathf.Clamp01(baseChance + perLuck * Mathf.Max(0, luck));

    // Luck: +10% por nível de chance de 1 baú extra e (rolado à parte) de 1 vendedor extra na run.
    public static float ExtraRewardChance(int luck, float perLuck = 0.10f) => Mathf.Clamp01(perLuck * Mathf.Max(0, luck));
    public static bool RollsExtraReward(int luck, double roll) => (float)roll < ExtraRewardChance(luck); // em float: 0,40f > 0,40 em double

    // Meat (2026-12-05): cura ao coletar. 5% em monstro comum (era 1%, raro demais — amigos 2026-12-07) e 5% em
    // mini boss/boss (sem bônus de Luck).
    public static float MeatChance(bool bossOrMiniBoss, float commonChance = 0.05f, float bossChance = 0.05f) =>
        Mathf.Clamp01(bossOrMiniBoss ? bossChance : commonChance);

    public static float DiceChance(bool bossOrMiniBoss, int luck, float commonChance = 0.01f, float bossChance = 0.05f, float perLuck = 0.25f) =>
        Mathf.Clamp01((bossOrMiniBoss ? bossChance : commonChance) * (1f + perLuck * Mathf.Max(0, luck)));

    // Pacote alpha 0.2 (Task 7): itens raros de qualquer monstro. Ímã (0,05%) puxa todo loot do chão; Congelar
    // (0,01%) congela todos os monstros — 5 s, metade no boss. Comparação em float, como RollsExtraReward.
    public static bool RollsMagnet(double roll, float chance = 0.0005f) => (float)roll < chance;
    public static bool RollsFreeze(double roll, float chance = 0.0001f) => (float)roll < chance;
    public static float FreezeSeconds(bool isBoss, float seconds = 5f) => isBoss ? seconds * 0.5f : seconds;
}
