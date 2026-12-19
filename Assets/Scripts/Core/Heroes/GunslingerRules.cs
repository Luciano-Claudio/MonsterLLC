using System.Collections.Generic;
using UnityEngine;

// Ativação do Gunslinger (2026-12-11, docs/superpowers/specs/2026-12-11-gunslinger-ativacao-design.md).
// Deadeye = rifle (bala que atravessa, crítico); Hellfire = escopeta de fogo (leque de balinhas, Fogo, pocinha).
public static class GunslingerRules
{
    public const string DeadeyeId = "gunslinger_deadeye";
    public const string HellfireId = "gunslinger_hellfire";

    public const int DeadeyeBasePierce = 3;         // 🔢 monstros atravessados por bala
    public const int FanPellets = 5;                // 🔢 balinhas por leque
    public const int HellfireUltDirections = 8;     // 🔢 leques por volta na Ultimate
    public const float DeadeyeCritBonus = 0.10f;    // 🔢 +10% de chance de crítico
    public const float ChargedShotMultiplier = 3f;  // 🔢 tiro carregado do Shift
    public const float FanTotalMultiplier = 1.5f;   // usuário: o leque inteiro = 1,5x uma bala do Deadeye
    public const float FanSpreadDegrees = 40f;      // 🔢
    public const float HellfireCooldownFactor = 1.5f;
    public const float HellfireRangeFactor = 0.5f;
    public const float FireSeconds = 3f;            // 🔢 Fogo de cada balinha
    public const float FireDpsFraction = 0.5f;      // 🔢 50% do dano do acerto por segundo
    public const float PatchSeconds = 2f;           // 🔢 pocinha de fogo

    public static bool? DeadeyeFor(string specId) =>
        specId == DeadeyeId ? true : specId == HellfireId ? false : (bool?)null;

    public static float PelletDamage(float bulletDamage) => bulletDamage * FanTotalMultiplier / FanPellets;

    public static float FanAngle(int index, int count, float spread) =>
        count <= 1 ? 0f : -spread * 0.5f + spread * index / (count - 1);

    // +1 projétil (cartas e loja) = +1 bala no Deadeye, +1 leque inteiro no Hellfire (usuário, opção B).
    public static int Volleys(float cardProjectiles, int shopLevel) => 1 + Mathf.RoundToInt(cardProjectiles) + Mathf.Max(0, shopLevel);
    // Shift (2026-12-19): o 1º tiro da próxima rajada do primário é o do Shift — a rajada ganha 1 tiro.
    public static int ShotsWithShift(int volleys, bool shift) => volleys + (shift ? 1 : 0);

    public static int UltimateShots(int cardLevel) => cardLevel <= 0 ? 5 : cardLevel == 1 ? 8 : 12;

    public static int DeadeyePierce(float cardPierce) => DeadeyeBasePierce + Mathf.RoundToInt(cardPierce);

    public static float Range(bool deadeye, float baseRange) => deadeye ? baseRange : baseRange * HellfireRangeFactor;

    // Ultimate do Deadeye: o alvo vem de um raio maior que o alcance do rifle — a bala sempre vai até ele (+1 de folga).
    public static float UltimateBulletRange(float bulletRange, float targetDistance) => Mathf.Max(bulletRange, targetDistance + 1f);

    public static float Cooldown(bool deadeye, float baseCooldown) => deadeye ? baseCooldown : baseCooldown * HellfireCooldownFactor;

    public static float FireDps(float hitDamage) => hitDamage * FireDpsFraction;

    // Filhas (Prisma/Ricochete) nunca deixam pocinha — senão o número de objetos explode com muitas cartas.
    public static bool SpawnsPatch(bool deadeye, bool isChild) => !deadeye && !isChild;

    public const float AimAssistHalfAngle = 30f; // 🔢 cone da mira assistida do Deadeye (para cada lado)
    // O monstro dentro do alcance com o menor ângulo até a mira (empate: o mais perto); −1 = nenhum no cone.
    public static int AimAssistTarget(Vector2 origin, Vector2 aim, IReadOnlyList<Vector2> enemies, float range, float halfAngle)
    {
        if (aim.sqrMagnitude <= 0f) return -1;
        int best = -1;
        float bestAngle = halfAngle, bestDist = float.MaxValue, rangeSqr = range * range;
        for (int i = 0; i < enemies.Count; i++)
        {
            Vector2 to = enemies[i] - origin;
            float dist = to.sqrMagnitude;
            if (dist > rangeSqr || dist <= 0f) continue;
            float angle = Vector2.Angle(aim, to);
            if (angle > halfAngle) continue;
            if (best < 0 || angle < bestAngle - 0.01f || (Mathf.Abs(angle - bestAngle) <= 0.01f && dist < bestDist)) { best = i; bestAngle = angle; bestDist = dist; }
        }
        return best;
    }

    // Rajada do Deadeye, do 2º tiro em diante: insiste no alvo atual enquanto ele não estiver condenado (as balas já
    // disparadas bastam para matá-lo); senão, o não condenado mais perto, em qualquer direção; só sobrando condenados,
    // atira neles. −1 = ninguém no alcance.
    public static int NextBurstTarget(Vector2 origin, IReadOnlyList<Vector2> enemies, IReadOnlyList<bool> doomed, int current, float range)
    {
        if (current >= 0 && !doomed[current]) return current;
        int best = -1, bestDoomed = -1;
        float bestDist = float.MaxValue, bestDoomedDist = float.MaxValue, rangeSqr = range * range;
        for (int i = 0; i < enemies.Count; i++)
        {
            float dist = (enemies[i] - origin).sqrMagnitude;
            if (dist > rangeSqr) continue;
            if (doomed[i]) { if (dist < bestDoomedDist) { bestDoomedDist = dist; bestDoomed = i; } }
            else if (dist < bestDist) { bestDist = dist; best = i; }
        }
        return best >= 0 ? best : bestDoomed;
    }

    // Auto Play do Deadeye: o inimigo cuja linha herói→inimigo tem mais inimigos perto dela (aproveita a perfuração).
    public static int BestLineTarget(Vector2 hero, IReadOnlyList<Vector2> enemies, float range, float width)
    {
        int best = -1, bestCount = -1;
        float bestDist = float.MaxValue, rangeSqr = range * range;
        for (int i = 0; i < enemies.Count; i++)
        {
            Vector2 to = enemies[i] - hero;
            float dist = to.sqrMagnitude;
            if (dist > rangeSqr || dist <= 0f) continue;
            Vector2 dir = to.normalized;
            int count = 0;
            for (int j = 0; j < enemies.Count; j++)
            {
                Vector2 e = enemies[j] - hero;
                float along = Vector2.Dot(e, dir);
                if (along < 0f || along > range) continue;
                if (Mathf.Abs(dir.x * e.y - dir.y * e.x) <= width) count++;
            }
            if (count > bestCount || (count == bestCount && dist < bestDist)) { best = i; bestCount = count; bestDist = dist; }
        }
        return best;
    }
}
