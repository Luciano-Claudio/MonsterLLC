using System.Collections.Generic;
using UnityEngine;

// Ativação do Blood Mage (2026-12-12, docs/superpowers/specs/2026-12-12-blood-mage-ativacao-design.md).
// Sacrifício = o disparo custa vida e deixa sangrando; o Shift suga a tela inteira e cura muito de quem sangra.
// Invocador = 1 Elemental fixo; o Shift suga 1 monstro e cria 1 Elemental temporário; a Ultimate invoca vários.
public static class BloodMageRules
{
    public const string SacrificeId = "bloodmage_sacrifice";
    public const string SummonerId = "bloodmage_summoner";

    public const float CostFraction = 0.05f;           // 🔢 da vida máxima por disparo (não por projétil)
    public const float BlockFloor = 0.10f;             // 🔢 não dispara se a vida ficaria abaixo disso
    // Passada de DoT (2026-12-14): golpe do Sacrifício = 40%, sangramento = 100% do golpe (novo) por segundo.
    public const float SacrificeHitShare = 0.4f;       // 🔢
    public const float BleedFraction = 1f;             // 🔢 do dano do acerto por segundo (antes 20%)
    public const float UltBleedFraction = 0.20f;       // 🔢 a onda da Ultimate não perdeu golpe, então segue em 20%
    public static float HitShare(bool sacrifice) => sacrifice ? SacrificeHitShare : 1f;
    public const float BleedSeconds = 4f;              // 🔢
    public const float DrainMultiplier = 1f;           // 🔢 × dano do ataque em cada monstro sugado
    public const float HealPlain = 0.01f;              // 🔢 cura de quem NÃO sangra ("muito pouco", usuário)
    public const float HealBleeding = 1f;              // 🔢 cura de quem sangra ("muito mais")
    public const float SummonerHeal = 2f;              // 🔢 o Invocador suga 1 só, mas cura mais
    public const int MaxOrbs = 20;                     // 🔢 a cura total se reparte nelas
    public const float SacrificeShiftCooldown = 4f;    // 🔢 metade da de hoje (8 s)
    public const float TempDamageShare = 0.5f;         // temporário = metade do dano de um pet fixo (usuário)
    public const float TempSizeFactor = 0.5f;          // temporário = metade do tamanho do pet fixo (usuário)
    public const float ShiftTempSeconds = 20f;         // 🔢
    public const float UltTempSeconds = 10f;           // 🔢
    public const int UltTemps = 5;                     // 🔢 invocados pela Ultimate
    public const int MaxTemps = PetRules.MaxMiniPets;  // vivos ao mesmo tempo: 8 como todo mini pet (2026-12-18; era 10)
    public const float UltTempRing = 1.5f;             // 🔢 raio em volta do herói
    public const int MaxProjectiles = 10;              // 1 + carta (4) + loja Sangue (5) — nada se perde (usuário, 2026-12-12); leque de 15° como o martelo do Paladin

    public static bool? SacrificeFor(string specId) =>
        specId == SacrificeId ? true : specId == SummonerId ? false : (bool?)null;

    public static float Cost(float maxHealth, float costReduction) =>
        maxHealth * CostFraction * Mathf.Max(0f, 1f - costReduction);

    // Nunca morre pelo próprio ataque: paga só se a vida depois ainda fica no piso.
    public static bool CanPay(float health, float maxHealth, float cost) =>
        health - cost >= maxHealth * BlockFloor - 1e-4f;

    public static float HealPerTarget(float drained, bool bleeding, float bonus) =>
        drained * (bleeding ? HealBleeding * (1f + bonus) : HealPlain);

    public static float[] SplitHeal(float totalHeal, int targets)
    {
        int n = Mathf.Min(Mathf.Max(0, targets), MaxOrbs);
        var parts = new float[n];
        for (int i = 0; i < n; i++) parts[i] = totalHeal / n;
        return parts;
    }

    public static int TemporariesToRemove(int alive, int adding, int max) => Mathf.Max(0, alive + adding - max);

    public static int Projectiles(float cardCount, int shopLevel) =>
        Mathf.Clamp(1 + Mathf.RoundToInt(cardCount) + shopLevel, 1, MaxProjectiles);

    // Ultimate em grupos (usuário, 2026-12-12): 1 anel + 1 por nível da carta "Mais Espinhos".
    public static int UltRings(float cardLevels) => 1 + Mathf.Max(0, Mathf.RoundToInt(cardLevels));

    // Monstro em cujos pés nasce o próximo anel: o que tem mais vizinhos (raio do anel) ainda FORA da área dos anéis
    // já lançados nesta Ultimate. Sem ninguém fora dessa área, pode repetir o lugar (o maior grupo de todos). -1 = sem monstro.
    public static int RingTarget(IReadOnlyList<Vector2> positions, IReadOnlyList<Vector2> used, float radius)
    {
        float r2 = radius * radius;
        bool Covered(Vector2 p) { for (int u = 0; u < used.Count; u++) if ((used[u] - p).sqrMagnitude <= r2) return true; return false; }
        bool anyFree = false;
        for (int i = 0; i < positions.Count && !anyFree; i++) if (!Covered(positions[i])) anyFree = true;
        int best = -1, bestCount = -1;
        for (int i = 0; i < positions.Count; i++)
        {
            if (anyFree && Covered(positions[i])) continue;
            int count = 0;
            for (int j = 0; j < positions.Count; j++)
                if ((positions[j] - positions[i]).sqrMagnitude <= r2 && (!anyFree || !Covered(positions[j]))) count++;
            if (count > bestCount) { best = i; bestCount = count; }
        }
        return best;
    }

    public static Vector2[] RingPoints(Vector2 center, int count, float radius)
    {
        var points = new Vector2[Mathf.Max(0, count)];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.PI * 2f / points.Length;
            points[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        return points;
    }
}
