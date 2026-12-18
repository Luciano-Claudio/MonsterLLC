using UnityEngine;

// 2026-12-08 — Matilha (docs/superpowers/specs/2026-12-08-pets-ia-cartas-design.md): ao pegar, +1 pet na hora; depois
// +1 a cada IntervalSeconds; nunca passa de MaxPets contando os outros pets (base + Segunda Fênix). Dano cheio.
public static class PackRules
{
    public const float IntervalSeconds = 240f;
    public const int MaxPets = 8;     // semana da build (2026-12-18): 4 da carta "Mais Pets" + 4 da Matilha
    public const int MaxPackPets = 4; // 🔢 a Matilha sozinha dá no máximo +4

    public static int ExtraPets(bool hasPack, float secondsSincePicked, int otherPets, int maxPets = MaxPets)
    {
        if (!hasPack) return 0;
        int earned = 1 + Mathf.FloorToInt(Mathf.Max(0f, secondsSincePicked) / IntervalSeconds);
        return Mathf.Min(Mathf.Min(earned, MaxPackPets), Mathf.Max(0, maxPets - otherPets));
    }
}
