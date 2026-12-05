using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md): lava
// pulsando com luz. O mundo é dividido em blocos de células; bloco com lava ganha 1 luz (teto no componente).
public static class LavaGlowRules
{
    public const float Period = 3f;

    // Fator 0,6..1 que sobe e desce devagar (período 3 s); phase separa um bloco do outro.
    public static float Pulse(float time, float phase) =>
        0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * time / Period + phase);

    public static Vector2Int BlockOf(Vector2Int cell, int blockSize) =>
        new(Mathf.FloorToInt(cell.x / (float)blockSize), Mathf.FloorToInt(cell.y / (float)blockSize));

    // Tiles de lava: Ash-Lava, Lava-CrackObsidian, Lava-CrackRock, Lava-Obsidian, Lava-Rock.
    public static bool IsLavaTile(string tileName) =>
        !string.IsNullOrEmpty(tileName) && tileName.IndexOf("Lava", System.StringComparison.OrdinalIgnoreCase) >= 0;
}
