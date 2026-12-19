using System.Collections.Generic;
using UnityEngine;

// Regras do Rogue. Rework 2026-12-14 (docs/superpowers/specs/2026-12-14-rogue-rework-especializacoes-design.md): o pulso
// e o veneno saíram. Dançarino de Lâminas (id rogue_bloodletter) = bumerangue + shurikens; Bombardeiro = só bombas.
public static class RogueRules
{
    public const float BombPrimaryDamageMultiplier = 1f; // bomba como primário: dano de primário
    public const float BombPrimaryRadius = 1.5f;      // 🔢
    private const float FanStepDegrees = 15f;         // mesma conta dos martelos do Paladin
    public const float AutoBombMinDistance = 1f;      // 🔢 não detona colada no próprio Rogue

    // Auto Play do Bombardier (2026-12-10, usuário: "erra MUITA bomba"): a bomba detona no ponto previsto
    // do alvo — passar raspando ainda pega na explosão — e nunca além do alcance normal.
    public static float AutoBombDistance(float targetDistance, float maxDistance) =>
        Mathf.Clamp(targetDistance, Mathf.Min(AutoBombMinDistance, maxDistance), maxDistance);

    public static bool? BombardierFor(string specId) =>
        specId == "rogue_bombardier" ? true : specId == "rogue_bloodletter" ? false : (bool?)null;

    public static float EnergyMultiplier(bool bombardier) => bombardier ? 1f : 4f;

    public static int BombCount(float cardProjectiles, int permanentLevel) =>
        1 + Mathf.Max(0, Mathf.RoundToInt(cardProjectiles)) + Mathf.Max(0, permanentLevel);

    // 0°, depois pares ±15°, ±30°...; quantidade par ganha um ângulo extra do lado da mira (aimY >= 0 = para cima).
    public static void FanAngles(int count, float aimY, List<float> results)
    {
        results.Clear();
        results.Add(0f);
        count = Mathf.Max(1, count);
        int fullPairs = (count - 1) / 2;
        for (int tier = 1; tier <= fullPairs; tier++)
        {
            results.Add(tier * FanStepDegrees);
            results.Add(-tier * FanStepDegrees);
        }
        if (count % 2 == 0)
        {
            float extra = (fullPairs + 1) * FanStepDegrees;
            results.Add(aimY >= 0f ? extra : -extra);
        }
    }

    // 2026-12-11 (usuário): bomba e explosão maiores (sprite e raio juntos). Bombardeiro 2×; o 4× é a bomba gigante.
    public static float BombSizeFactor(bool bombardier) => bombardier ? 2f : GiantBombSize;

    // ===== Rework 2026-12-14 (docs/superpowers/specs/2026-12-14-rogue-rework-especializacoes-design.md) =====
    // Dançarino de Lâminas (id rogue_bloodletter): bumerangue no primário, shurikens teleguiadas (pelo clone) na Ultimate.
    public const float BoomerangRange = 8f;          // 🔢
    public const float BoomerangSpeed = 15f;         // 🔢 era 10 (2026-12-15, usuário)
    public const float BoomerangLifetime = 4f;       // 🔢 rede de segurança
    public const float BoomerangHitMultiplier = 1f;  // 🔢 cada golpe (ida e volta) = 100% do primário
    public const float BoomerangCatchRadius = 0.5f;  // chegou no dono = pegou

    // 1 + cartas "+1 Bumerangue" + loja "Explosivos" (2026-12-15, usuário: mais bumerangues em vez de tamanho, como os
    // martelos do Paladin; o leque abre de 15° em 15° — FanAngles).
    public static int BoomerangCount(float cardProjectiles, int shopLevel) =>
        1 + Mathf.RoundToInt(Mathf.Max(0f, cardProjectiles)) + Mathf.Max(0, shopLevel);

    public enum BladeLeg { Out, Back }
    // Cada monstro leva no máximo 1 golpe na ida e 1 na volta.
    public static bool BladeCanHit(BladeLeg leg, bool hitOnOut, bool hitOnBack) => leg == BladeLeg.Out ? !hitOnOut : !hitOnBack;

    public const int ShurikenBaseCount = 8, ShurikenBaseTargets = 3;  // 🔢
    public const float ShurikenDamageMultiplier = 1.5f;              // 🔢 × dano da Ultimate
    public const float ShurikenSpeed = 12f, ShurikenSeekRadius = 12f, ShurikenLifetime = 3.5f; // 🔢

    public static int ShurikenCount(float cardProjectiles) => ShurikenBaseCount + Mathf.RoundToInt(Mathf.Max(0f, cardProjectiles));
    public static int ShurikenTargets(float cardSum) => ShurikenBaseTargets + Mathf.RoundToInt(Mathf.Max(0f, cardSum));

    // rank: 2 = boss, 1 = mini boss, 0 = comum. Dentro do raio e não acertado por esta shuriken: menos reservas
    // (cada shuriken num monstro diferente), depois maior rank, depois mais perto. -1 = nenhum.
    public static int PickShurikenTarget(IReadOnlyList<float> distances, IReadOnlyList<int> rank,
        IReadOnlyList<bool> hitByThis, IReadOnlyList<int> claims, float radius)
    {
        int best = -1;
        for (int i = 0; i < distances.Count; i++)
        {
            if (distances[i] > radius || hitByThis[i]) continue;
            if (best < 0) { best = i; continue; }
            if (claims[i] != claims[best]) { if (claims[i] < claims[best]) best = i; continue; }
            if (rank[i] != rank[best]) { if (rank[i] > rank[best]) best = i; continue; }
            if (distances[i] < distances[best]) best = i;
        }
        return best;
    }

    // Bombardeiro: bomba gigante na Ultimate, que se estilhaça em anel.
    public const float GiantBombSize = 4f, GiantBombDamageMultiplier = 4f; // 🔢
    public const float GiantShardDamageShare = 0.25f;  // 🔢 cada bombinha = 100% do dano da Ultimate (1/4 da gigante)
    public const float GiantShardDistance = 3f;        // 🔢
    public const int GiantBombBaseShards = 6;          // 🔢
    public static int GiantBombShards(float cardSum) => GiantBombBaseShards + Mathf.RoundToInt(Mathf.Max(0f, cardSum));

    // Destino do Ricochete na bomba: o monstro mais perto FORA da explosão (até `range` além da borda); sem ninguém lá, o
    // mais longe dentro dela (para o salto aparecer). -1 = ninguém.
    public static int BombRicochetIndex(IReadOnlyList<float> distances, float blastRadius, float range)
    {
        int outside = -1, inside = -1;
        for (int i = 0; i < distances.Count; i++)
        {
            float d = distances[i];
            if (d > blastRadius + range) continue;
            if (d > blastRadius) { if (outside < 0 || d < distances[outside]) outside = i; }
            else if (inside < 0 || d > distances[inside]) inside = i;
        }
        return outside >= 0 ? outside : inside;
    }

    public static void RingAngles(int count, List<float> results)
    {
        results.Clear();
        count = Mathf.Max(1, count);
        for (int i = 0; i < count; i++) results.Add(i * 360f / count);
    }

    // Bombardeiro: Cambalhota solta pares de mini bombas dos lados da trajetória.
    public const int RollBombBasePairs = 3;                                              // 🔢
    public const float RollBombSideOffset = 1.5f, RollBombFuse = 0.5f, RollBombRadius = 1.5f; // 🔢
    // Cambalhota que ataca (2026-12-19): Bombardeiro solta 1 bomba maior onde cai (raio no mundo, dano × base).
    public const float RollLandingBombDamageMultiplier = 2f, RollLandingBombRadius = 2.5f, RollLandingBombSize = 2f; // 🔢
    public const float RollLandingBombFuse = 0.3f, RollLandingBombDistance = 0.5f;                                   // 🔢
    // Auto Play: alcance aproximado da Cambalhota (rollSpeed 12 × clipe ~0,35 s), para escolher o lado mais vazio.
    public const float RollAutoRange = 4f; // 🔢
    public static int RollBombPairs(float cardSum) => RollBombBasePairs + Mathf.RoundToInt(Mathf.Max(0f, cardSum));

    // Pares espalhados ao longo da Cambalhota: o par n sai na fração (n + 0,5) / pares da duração.
    public static bool RollBombDue(float elapsed, float duration, int pairs, int dropped) =>
        pairs > 0 && dropped < pairs && elapsed >= (dropped + 0.5f) / pairs * duration;

    // Empurrão da Cambalhota do Bombardeiro: perpendicular à trajetória, para o lado em que o monstro está (empate = esquerda).
    public static Vector2 RollSidePush(Vector2 rollDir, Vector2 toEnemy)
    {
        Vector2 left = new Vector2(-rollDir.y, rollDir.x).normalized;
        return Vector2.Dot(toEnemy, left) >= 0f ? left : -left;
    }
}
