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
}

public enum PetLeash { Free, Return, Teleport }

public static class PetTargetRules
{
    public const float NearPetRadius = 3f;
    public const float ReturnDistance = 7f;
    public const float TeleportDistance = 14f;
    public const float ReturnSpeedMultiplier = 1.5f;
    public const float RetargetInterval = 0.25f;

    public static int Pick(IReadOnlyList<PetTargetCandidate> c, Vector2 petPos, Vector2 ownerPos, float chaseRadius, int currentIndex)
    {
        int boss = -1, weakNear = -1, nearest = -1;
        float bossDist = float.MaxValue, weakHealth = float.MaxValue, nearestDist = float.MaxValue;
        float radiusSq = chaseRadius * chaseRadius, nearSq = NearPetRadius * NearPetRadius;
        for (int i = 0; i < c.Count; i++)
        {
            if (!Valid(c[i], ownerPos, radiusSq)) continue;
            float d = (c[i].position - petPos).sqrMagnitude;
            if (c[i].isBossOrMini && d < bossDist) { bossDist = d; boss = i; }
            if (d <= nearSq && c[i].health < weakHealth) { weakHealth = c[i].health; weakNear = i; }
            if (d < nearestDist) { nearestDist = d; nearest = i; }
        }

        bool currentValid = currentIndex >= 0 && currentIndex < c.Count && Valid(c[currentIndex], ownerPos, radiusSq);
        if (currentValid && (c[currentIndex].isBossOrMini || boss < 0)) return currentIndex;
        if (boss >= 0) return boss;
        return weakNear >= 0 ? weakNear : nearest;
    }

    private static bool Valid(PetTargetCandidate t, Vector2 ownerPos, float radiusSq) =>
        t.alive && (t.position - ownerPos).sqrMagnitude <= radiusSq;

    public static PetLeash Leash(float distToOwner) =>
        distToOwner > TeleportDistance ? PetLeash.Teleport : distToOwner > ReturnDistance ? PetLeash.Return : PetLeash.Free;

    // Nunca mais lento que o herói (com carta de velocidade o herói deixava o pet pra trás); voltando, 1,5×.
    public static float Speed(float petSpeed, float heroSpeed, PetLeash leash) =>
        Mathf.Max(petSpeed, heroSpeed) * (leash == PetLeash.Return ? ReturnSpeedMultiplier : 1f);
}
