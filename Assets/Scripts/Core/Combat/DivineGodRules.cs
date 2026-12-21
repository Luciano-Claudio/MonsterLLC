using System.Collections.Generic;
using UnityEngine;

// Divine God (2026-12-21): escolha do ataque por fase de vida e desenho dos padrões de raios. Puro — DivineGodRulesTests.
// Fase 1 (acima de 70%): raios/explosão e Passo Divino. Fase 2: + Cruz e Círculo. Fase 3 (abaixo de 25%, Juízo Final):
// recarga pela metade e o Passo Divino emenda numa Cruz ou num Círculo. A Guarda Celestial entra 1 vez, nos 50%.
public enum DivineAttack { None, Basic, Step, Cross, Circle }

public static class DivineGodRules
{
    public const float PatternsBelow = 0.7f, GuardAt = 0.5f, FinalBelow = 0.25f; // 🔢
    public const float FinalCooldownFactor = 0.5f; // 🔢
    public const float RaySpacing = 5f;    // 🔢 raio 3 de cada raio: linha sem buraco
    public const int RaysPerArm = 4;       // 🔢
    public const float RingRadius = 8f;    // 🔢
    public const int RingSlots = 8;        // 🔢 1 deles fica vazio: a abertura

    public static int Phase(float healthFraction) =>
        healthFraction < FinalBelow ? 3 : healthFraction < PatternsBelow ? 2 : 1;

    // Nunca repete o ataque anterior.
    public static DivineAttack Next(DivineAttack last, int phase, float random01)
    {
        int count = phase >= 2 ? 4 : 2; // Basic, Step, Cross, Circle (ordem do enum)
        int options = last != DivineAttack.None && (int)last <= count ? count - 1 : count;
        int pick = 1 + Mathf.Min(options - 1, Mathf.FloorToInt(Mathf.Clamp01(random01) * options));
        if (options < count && pick >= (int)last) pick++;
        return (DivineAttack)pick;
    }

    // Vida que um golpe pode tirar antes da Guarda: nenhum golpe pula os 50%.
    public static float CapBeforeGuard(float amount, float health, float maxHealth) =>
        Mathf.Clamp(amount, 0f, Mathf.Max(0f, health - maxHealth * GuardAt));

    // 4 linhas saindo do boss, de dentro pra fora: 4 pontos por passo. diagonal = nas diagonais.
    public static void CrossOffsets(bool diagonal, List<Vector2> into)
    {
        into.Clear();
        for (int ray = 1; ray <= RaysPerArm; ray++)
            for (int arm = 0; arm < 4; arm++)
                into.Add(Direction(arm * 90f + (diagonal ? 45f : 0f)) * (RaySpacing * ray));
    }

    // Anel em volta do herói, sem o raio da abertura.
    public static void RingOffsets(int gap, List<Vector2> into)
    {
        into.Clear();
        for (int i = 0; i < RingSlots; i++)
            if (i != gap) into.Add(Direction(i * 360f / RingSlots) * RingRadius);
    }

    private static Vector2 Direction(float degrees) =>
        new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
}
