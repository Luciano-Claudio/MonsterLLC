using UnityEngine;

// Teleporte do The Void (2026-12-09, pedido do usuário): o destino fica SEMPRE na chunk em que o herói já
// está — ela é o centro do streaming (5x5 carregadas em volta), então ficar nela não carrega nem desenha
// nenhuma chunk nova (sair dela recentrava o streaming e travava). Procura do centro da chunk para fora,
// em anéis, e aceita o 1º ponto a pelo menos MinDistance do herói (senão o teleporte nem se nota).
public static class VoidTeleportRules
{
    public const float MinDistance = 15f; // 🔢
    public const float RingStep = 4f;     // 🔢 distância entre anéis a partir do centro
    public const int Steps = 8;           // anéis 0..28 — cabe na meia chunk (32) com folga de borda

    public static Vector2 ChunkCenter(ChunkCoord chunk, int chunkSize) =>
        (Vector2)chunk.ToWorldOrigin(chunkSize) + Vector2.one * ChunkCoord.HalfSize(chunkSize);

    // step 0 = o próprio centro; angle01 em [0,1) — quem chama passa Random.value.
    public static Vector2 Candidate(ChunkCoord chunk, int chunkSize, int step, float angle01)
    {
        Vector2 center = ChunkCenter(chunk, chunkSize);
        if (step <= 0) return center;
        float a = angle01 * Mathf.PI * 2f;
        return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (step * RingStep);
    }

    public static bool Accept(Vector2 point, Vector2 hero, ChunkCoord heroChunk, int chunkSize) =>
        ChunkCoord.FromWorldPosition(point, chunkSize).Equals(heroChunk)
        && (point - hero).sqrMagnitude >= MinDistance * MinDistance;
}
