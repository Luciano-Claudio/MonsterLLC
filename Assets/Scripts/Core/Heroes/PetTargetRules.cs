using System.Collections.Generic;
using UnityEngine;

// 2026-12-08 (docs/superpowers/specs/2026-12-08-pets-ia-cartas-design.md) — feedback da alpha: o pet "some", "se perde",
// "não foca, anda mais do que ataca". Antes ele travava num alvo até o GameObject ser destruído (e monstro deixado pra
// trás é teletransportado pra frente do herói — o pet atravessava o mapa atrás dele).
// Alvo, só entre monstros VIVOS no raio do DONO: 1) boss/mini boss (o mais perto do pet); 2) o de menos vida a até
// NearPetRadius do pet; 3) o mais perto do pet. O alvo atual fica enquanto válido, a não ser que apareça um de
// prioridade maior (boss) — senão o pet trocaria de alvo o tempo todo.
public struct PetTargetCandidate
{
    public Vector2 position;
    public float health;
    public bool isBossOrMini;
    public bool alive;
    public bool claimed; // outro pet já está indo nele (2026-12-09: com 2+ pets, espalhar os alvos)
    public bool marked;  // Beastmaster (2026-12-14): a flecha marcou — vai nele antes de tudo, até do boss
}

public enum PetLeash { Free, Return, Teleport }

public static class PetTargetRules
{
    public const float NearPetRadius = 3f;
    public const float ReturnDistance = 7f;
    public const float TeleportDistance = 14f;
    public const float ReturnSpeedMultiplier = 1.5f;
    public const float RetargetInterval = 0.25f;
    public const float SeparationRadius = 1f; // 🔢 pets mais perto que isso se afastam (2026-12-09)
    public const float SeparationSpeed = 3f; // 🔢 unidades/s com o empurrão cheio

    public static int Pick(IReadOnlyList<PetTargetCandidate> c, Vector2 petPos, Vector2 ownerPos, float chaseRadius, int currentIndex)
    {
        // 2026-12-09: com 2+ pets, comum que outro pet já pegou só serve se não houver outro (boss todos podem pegar).
        int boss = -1, weakNear = -1, nearest = -1, weakNearAny = -1, nearestAny = -1;
        float bossDist = float.MaxValue, weakHealth = float.MaxValue, nearestDist = float.MaxValue;
        float weakHealthAny = float.MaxValue, nearestDistAny = float.MaxValue;
        float radiusSq = chaseRadius * chaseRadius, nearSq = NearPetRadius * NearPetRadius;
        for (int i = 0; i < c.Count; i++)
        {
            if (!Valid(c[i], ownerPos, radiusSq)) continue;
            float d = (c[i].position - petPos).sqrMagnitude;
            if (c[i].isBossOrMini && d < bossDist) { bossDist = d; boss = i; }
            if (d <= nearSq && c[i].health < weakHealthAny) { weakHealthAny = c[i].health; weakNearAny = i; }
            if (d < nearestDistAny) { nearestDistAny = d; nearestAny = i; }
            if (c[i].claimed) continue;
            if (d <= nearSq && c[i].health < weakHealth) { weakHealth = c[i].health; weakNear = i; }
            if (d < nearestDist) { nearestDist = d; nearest = i; }
        }

        // Rework do Ranger (2026-12-14): marcado vivo no raio ganha de tudo (todos os pets podem ir nele).
        for (int i = 0; i < c.Count; i++) if (c[i].marked && Valid(c[i], ownerPos, radiusSq)) return i;

        bool currentValid = currentIndex >= 0 && currentIndex < c.Count && Valid(c[currentIndex], ownerPos, radiusSq);
        bool currentFree = currentValid && (!c[currentIndex].claimed || c[currentIndex].isBossOrMini || nearest < 0);
        if (currentFree && (c[currentIndex].isBossOrMini || boss < 0)) return currentIndex;
        if (boss >= 0) return boss;
        if (weakNear >= 0) return weakNear;
        if (nearest >= 0) return nearest;
        return weakNearAny >= 0 ? weakNearAny : nearestAny;
    }

    // Empurrão pra longe dos outros pets a menos de SeparationRadius (mais forte quanto mais perto). No mesmo ponto
    // exato, cada pet vai pra um lado pelo índice (ângulo áureo) — senão os dois ficariam presos juntos.
    public static Vector2 Separation(Vector2 self, IReadOnlyList<Vector2> others, int index)
    {
        Vector2 push = Vector2.zero;
        for (int i = 0; i < others.Count; i++)
        {
            Vector2 away = self - others[i];
            float d = away.magnitude;
            if (d >= SeparationRadius) continue;
            Vector2 dir = d > 1e-4f ? away / d : new Vector2(Mathf.Cos(index * 2.39996f), Mathf.Sin(index * 2.39996f));
            push += dir * (1f - d / SeparationRadius);
        }
        return push;
    }

    // ===== Caça na tela inteira (usuário, 2026-12-12: "os monstros esperam os bichos chegarem perto", "vão todos
    // juntos nos mesmos"). Os pets (não os clones) escolhem alvo entre os monstros da TELA VISÍVEL, sem raio em volta
    // do herói; só voltam se saírem da tela e reaparecem ao lado dele se ficarem muito longe.
    public const float ScreenChase = 1e6f; // "raio" de Pick que aceita qualquer candidato já filtrado pela tela
    public const float ScreenTeleportMargin = 8f; // além da diagonal da tela: reaparece ao lado do herói

    public static PetLeash ScreenLeash(Vector2 petOffsetFromView, float distToOwner)
    {
        if (distToOwner > AutoPlayRules.ScanRadius + ScreenTeleportMargin) return PetLeash.Teleport;
        return AutoPlayRules.OnScreen(petOffsetFromView) ? PetLeash.Free : PetLeash.Return;
    }

    // Dois pets no mesmo monstro: fica o mais perto dele (empate: o de id menor); o outro procura outro alvo livre.
    // Estável — sem isso os dois viam o alvo "reservado" pelo outro e trocavam juntos.
    public static bool YieldsTo(float myDistSq, float otherDistSq, int myId, int otherId) =>
        otherDistSq < myDistSq || (Mathf.Approximately(otherDistSq, myDistSq) && otherId < myId);

    private static bool Valid(PetTargetCandidate t, Vector2 ownerPos, float radiusSq) =>
        t.alive && (t.position - ownerPos).sqrMagnitude <= radiusSq;

    public static PetLeash Leash(float distToOwner) =>
        distToOwner > TeleportDistance ? PetLeash.Teleport : distToOwner > ReturnDistance ? PetLeash.Return : PetLeash.Free;

    // Nunca mais lento que o herói (com carta de velocidade o herói deixava o pet pra trás); voltando, 1,5×.
    public static float Speed(float petSpeed, float heroSpeed, PetLeash leash) =>
        Mathf.Max(petSpeed, heroSpeed) * (leash == PetLeash.Return ? ReturnSpeedMultiplier : 1f);
}
