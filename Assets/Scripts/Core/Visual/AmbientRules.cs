using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual (docs/superpowers/specs/2026-12-05-etapa6-ambiente-vivo-design.md):
// regras do ambiente vivo. SwayOffsetPx é espelhado no shader MonsterLLC/Sprite-Lit-Sway (mudar os dois juntos).
public static class AmbientRules
{
    public const float PixelsPerUnit = 8f;
    public const float WindSpeed = 1.6f;
    public const float WindPx = 1f;
    public const float MaxPushPx = 2f;
    public const float PushRiseSeconds = 0.1f;
    public const float PushRelaxSeconds = 0.4f;
    public const float FleeDistance = 4f;
    public const float RipplePeriod = 0.7f;
    public const float RippleFrameSeconds = 0.15f;

    // Topo do sprite desloca em pixels inteiros; base parada.
    public static int SwayOffsetPx(float height01, float time, float phase, float pushPx)
    {
        float raw = (Mathf.Sin(time * WindSpeed + phase) * WindPx + pushPx) * Mathf.Clamp01(height01);
        return Mathf.FloorToInt(raw + 0.5f);
    }

    // Empurrão: chega no alvo em 0,1 s, volta a zero em 0,4 s.
    public static float PushToward(float push, float target, float dt)
    {
        target = Mathf.Clamp(target, -MaxPushPx, MaxPushPx);
        bool relaxing = Mathf.Abs(target) < Mathf.Abs(push) || Mathf.Approximately(target, 0f);
        float rate = MaxPushPx / (relaxing ? PushRelaxSeconds : PushRiseSeconds);
        return Mathf.MoveTowards(push, target, rate * dt);
    }

    public static float CellRoll(Vector2Int cell, int seed, int channel) =>
        WorldHash.Hash2DFloat(cell.x, cell.y, channel: 990 + channel, seed: seed);

    public static Vector2 CellPoint(Vector2Int cell, float cellSize, int seed, int channel)
    {
        float fx = 0.15f + 0.7f * WorldHash.Hash2DFloat(cell.x, cell.y, channel: 1990 + channel, seed: seed);
        float fy = 0.15f + 0.7f * WorldHash.Hash2DFloat(cell.x, cell.y, channel: 2990 + channel, seed: seed);
        return new Vector2((cell.x + fx) * cellSize, (cell.y + fy) * cellSize);
    }

    // Anel da poça: 3 quadros de 0,15 s, depois intervalo, repetindo a cada 0,7 s.
    public static int RippleFrame(float time, float phase)
    {
        float t = Mathf.Repeat(time + phase, RipplePeriod);
        int f = Mathf.FloorToInt(t / RippleFrameSeconds);
        return f < 3 ? f : -1;
    }

    public static bool ShouldFlee(float distance) => distance < FleeDistance;

    // Pedrinha flutuando: ±2 px num ciclo de 3 s.
    public static int BobPx(float time, float phase) =>
        Mathf.RoundToInt(Mathf.Sin(2f * Mathf.PI * time / 3f + phase) * 2f);
}
