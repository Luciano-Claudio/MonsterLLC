using UnityEngine;

// Cartas de Ultimate, 2ª leva (2026-12-10, usuário):
// - Automática (item, todos): a Ultimate sai sozinha a cada X s, de graça (a de energia continua igual).
// - Leque (Ranger/Mage): +1 projétil da Ultimate por nível, aberto em leque.
// - Estilhaçada (Barbarian/Ranger/Mage): o projétil da Ultimate, ao acertar, solta 3 estilhaços menores.
public static class UltimateCardRules
{
    public const float MageFanSpacing = 15f;   // 🔢 graus entre as bolas de fogo
    public const float RangerFanSpacing = 10f; // 🔢 graus entre as facas de cada direção
    public const float ShardScale = 0.5f;      // 🔢 estilhaço = metade do tamanho
    public static readonly float[] ShardAngles = { -30f, 0f, 30f };

    private static readonly float[] ShatterByLevel = { 0.25f, 0.30f, 0.35f, 0.40f, 0.50f };

    // 40 / 35 / 30 / 25 / 20 s.
    public static float AutoInterval(int level) => level <= 0 ? 0f : 45f - 5f * Mathf.Min(level, 5);

    public static bool AutoDue(float elapsed, int level) => level > 0 && elapsed >= AutoInterval(level);

    // Ângulos (graus) de `count` projéteis, `spacingDegrees` entre vizinhos, centrados na mira.
    public static float[] FanOffsets(int count, float spacingDegrees)
    {
        count = Mathf.Max(1, count);
        var offsets = new float[count];
        for (int i = 0; i < count; i++) offsets[i] = (i - (count - 1) * 0.5f) * spacingDegrees;
        return offsets;
    }

    // Fração do dano do acerto que cada estilhaço leva.
    public static float ShatterPercent(int level) => level <= 0 ? 0f : ShatterByLevel[Mathf.Min(level, 5) - 1];
}
