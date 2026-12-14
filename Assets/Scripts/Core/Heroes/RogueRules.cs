using System.Collections.Generic;
using UnityEngine;

// Ativação do Rogue (2026-12-10, usuário — spec docs/superpowers/specs/2026-12-10-rogue-ativacao-design.md):
// - Bloodletter (DOT) = o Rogue de hoje (pulso no primário, bomba na Ultimate) + Poison em todo ataque, energia 4×.
// - Bombardier (Projétil) troca: bomba no primário (leque que cresce, sem teto) e pulso grande na Ultimate, energia 1×.
public static class RogueRules
{
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public const float UltPulseDamageMultiplier = 3f; // 🔢 pulso como Ultimate: dano por tick
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public const float UltPulseDuration = 6f;         // 🔢 o primário dura 3 s
    public const float BombPrimaryDamageMultiplier = 1f; // bomba como primário: dano de primário
    public const float BombPrimaryRadius = 1.5f;      // 🔢 a bomba da Ultimate tem 2,5
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public const float PoisonPercentOfHit = 50f;      // mesmo veneno da vinha do Druid
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public const float PoisonSeconds = 3f;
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

    // Pulso como Ultimate (Bombardier): 2× fixo (cartas e loja não mexem). Como primário: +10% por nível do "Explosivos".
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public static float PulseAreaFactor(bool asUltimate, int permanentLevel) =>
        asUltimate ? 2f : 1f + 0.1f * Mathf.Max(0, permanentLevel);

    // 2026-12-11 (usuário): pulso "extremamente mais rápido" — 10 ticks por segundo, cada um com metade do
    // dano do tick antigo (que era 1 por segundo). Dano por segundo do pulso = 5× o de antes.
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public const float PulseTickInterval = 0.1f;
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public const float PulseTickDamageFraction = 0.5f;
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public static float PulseTickDamage(float oldTickDamage) => oldTickDamage * PulseTickDamageFraction;
    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public static float PulseDps(float oldTickDamage) => PulseTickDamage(oldTickDamage) / PulseTickInterval;

    // 2026-12-11 (usuário): bomba e explosão maiores (sprite e raio juntos) — Bombardier 2×, Bloodletter 4×.
    public static float BombSizeFactor(bool bombardier) => bombardier ? 2f : 4f;

    [System.Obsolete("pulso/veneno saem no rework (Task 4)")] public static float PoisonDps(float hitDamage) => hitDamage > 0f ? hitDamage * PoisonPercentOfHit / 100f : 0f;

    // ===== Rework 2026-12-14 (docs/superpowers/specs/2026-12-14-rogue-rework-especializacoes-design.md) =====
    // Dançarino de Lâminas (id rogue_bloodletter): bumerangue no primário, shurikens teleguiadas (pelo clone) na Ultimate.
    public const float BoomerangRange = 8f;          // 🔢
    public const float BoomerangSpeed = 10f;         // 🔢
    public const float BoomerangLifetime = 4f;       // 🔢 rede de segurança
    public const float BoomerangHitMultiplier = 1f;  // 🔢 cada golpe (ida e volta) = 100% do primário
    public const float BoomerangCatchRadius = 0.5f;  // chegou no dono = pegou

    // Loja "Explosivos": +10% de tamanho do bumerangue por nível.
    public static float BoomerangSizeFactor(int explosivesLevel) => 1f + 0.1f * Mathf.Max(0, explosivesLevel);
    public static int BoomerangCount(float cardProjectiles) => 1 + Mathf.RoundToInt(Mathf.Max(0f, cardProjectiles));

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

    public static void RingAngles(int count, List<float> results)
    {
        results.Clear();
        count = Mathf.Max(1, count);
        for (int i = 0; i < count; i++) results.Add(i * 360f / count);
    }

    // Bombardeiro: Cambalhota solta pares de mini bombas dos lados da trajetória.
    public const int RollBombBasePairs = 3;                                              // 🔢
    public const float RollBombSideOffset = 1.5f, RollBombFuse = 0.5f, RollBombRadius = 1.5f; // 🔢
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
