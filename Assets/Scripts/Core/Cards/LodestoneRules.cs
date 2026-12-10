using System.Collections.Generic;
using UnityEngine;

// Magnetita (item, tags Projétil ou Prefab — 2026-12-10, usuário): flechas, facas e vinhas puxam os
// monstros perto como um ímã, sem animação. Cada monstro só é puxado pelo ímã MAIS PERTO dele; quando
// encosta, aquele ímã solta ele. A força deixa o monstro fugir se quiser. Boss e mini boss nunca
// (AbyssRules.ShouldPull).
public static class LodestoneRules
{
    public const float ContactDistance = 0.5f; // 🔢 "encostou" no ímã
    public const float BaseSpeed = 1.5f; // 🔢 unidades/s no nível 1 (monstro comum anda ~2)

    // Raio 2 → 4 (+0,5 por nível).
    public static float Radius(int level) => level <= 0 ? 0f : 1.5f + 0.5f * Mathf.Min(level, 5);

    // Força +20% por nível: 1,5 / 1,8 / 2,1 / 2,4 / 2,7.
    public static float PullSpeed(int level) => level <= 0 ? 0f : BaseSpeed * (1f + 0.2f * (Mathf.Min(level, 5) - 1));

    // Índice do ímã mais perto dentro do raio, pulando os que já soltaram este monstro. -1 = nenhum.
    public static int Nearest(Vector2 enemy, IReadOnlyList<Vector2> magnets, IReadOnlyList<bool> released, float radius)
    {
        int best = -1;
        float bestSqr = radius * radius;
        for (int i = 0; i < magnets.Count; i++)
        {
            if (released[i]) continue;
            float d = (magnets[i] - enemy).sqrMagnitude;
            if (d <= bestSqr) { bestSqr = d; best = i; }
        }
        return best;
    }

    // Um passo do puxão: anda até `speed * dt` na direção do ímã, sem passar da distância de contato.
    public static Vector2 Step(Vector2 enemy, Vector2 magnet, float speed, float dt)
    {
        Vector2 offset = magnet - enemy;
        float distance = offset.magnitude;
        float room = distance - ContactDistance;
        if (room <= 0f) return enemy;
        return enemy + offset / distance * Mathf.Min(room, speed * dt);
    }

    public static bool Touching(Vector2 enemy, Vector2 magnet) => (magnet - enemy).sqrMagnitude <= ContactDistance * ContactDistance + 1e-4f;
}
