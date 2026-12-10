using System.Collections.Generic;

// Rajada do Ranger (2026-12-10, usuário): sem nerfar o Ranger, o boss/mini boss deixa de derreter.
// - Todas as flechas de uma rajada (e as filhas: estilhaço/ricochete) dividem um Volley.
// - No MESMO boss/mini boss, só a 1ª flecha da rajada dá dano cheio; as outras dão ExtraHitFactor (25%).
//   Monstro comum: sempre cheio (limpar horda continua igual).
// - Teleguiado (Predator's Eye): cada flecha prefere o alvo mais perto que menos flechas da rajada escolheram.
public sealed class Volley
{
    private readonly Dictionary<int, int> hits = new();
    private readonly Dictionary<int, int> claims = new();

    // Conta o acerto e devolve qual acerto é este no alvo (1 = primeiro).
    public int RegisterHit(int targetId)
    {
        hits.TryGetValue(targetId, out int n);
        hits[targetId] = ++n;
        return n;
    }

    public int Claims(int targetId) => claims.TryGetValue(targetId, out int n) ? n : 0;
    public void Claim(int targetId) => claims[targetId] = Claims(targetId) + 1;

    public void Unclaim(int targetId)
    {
        int n = Claims(targetId) - 1;
        if (n > 0) claims[targetId] = n; else claims.Remove(targetId);
    }
}

public static class VolleyRules
{
    public const float ExtraHitFactor = 0.25f; // 🔢 (usuário: 25%)

    public static float HitFactor(int hitNumber, bool bossOrMiniBoss) => bossOrMiniBoss && hitNumber > 1 ? ExtraHitFactor : 1f;

    // Índice (na lista já ordenada por distância) do alvo com menos flechas da rajada; empate = o mais perto. -1 = vazia.
    public static int PickSpreadTarget(IReadOnlyList<int> targetIdsByDistance, Volley volley)
    {
        if (targetIdsByDistance == null || targetIdsByDistance.Count == 0) return -1;
        if (volley == null) return 0;
        int best = 0, bestClaims = int.MaxValue;
        for (int i = 0; i < targetIdsByDistance.Count; i++)
        {
            int c = volley.Claims(targetIdsByDistance[i]);
            if (c < bestClaims) { bestClaims = c; best = i; }
        }
        return best;
    }
}
