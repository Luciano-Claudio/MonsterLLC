using System.Collections.Generic;
using UnityEngine;

// Lag (2026-12-11): a vizinhança dos monstros (anti-aglomeração e coesão de bando) era 1 Physics2D.OverlapCircle
// por consulta — com 300 monstros, 14–19 ms por frame. Agora a posição de todos vai para uma grade UMA vez por
// frame (na primeira consulta do frame) e cada monstro só lê a grade.
public static class EnemyCrowdGrid
{
    public const float CellSize = 2.5f; // 🔢 = crowdCheckRadius (raio mais usado)

    private static readonly List<EnemyController> members = new();
    private static readonly List<EnemyController> snapshot = new();
    private static readonly SpatialHashGrid grid = new(CellSize);
    private static readonly List<int> hits = new(64);
    private static int builtFrame = -1;

    public static void Register(EnemyController e) { if (e != null && !members.Contains(e)) members.Add(e); }
    public static void Unregister(EnemyController e) => members.Remove(e);

    private static void EnsureBuilt()
    {
        int frame = Time.frameCount;
        if (frame == builtFrame) return;
        builtFrame = frame;
        grid.Clear();
        snapshot.Clear();
        for (int i = members.Count - 1; i >= 0; i--)
        {
            var e = members[i];
            if (e == null) { members.RemoveAt(i); continue; }
            if (e.IsDead) continue;
            grid.Add(snapshot.Count, e.transform.position);
            snapshot.Add(e);
        }
    }

    // Monstros vivos (fora o próprio) com o centro dentro do raio.
    public static int CountNeighbors(EnemyController self, Vector2 point, float radius)
    {
        EnsureBuilt();
        grid.Query(point, radius, hits);
        int count = 0;
        for (int i = 0; i < hits.Count; i++) if (snapshot[hits[i]] != self) count++;
        return count;
    }

    // Centro dos vizinhos da mesma espécie dentro do raio; false se não há nenhum.
    public static bool SpeciesCentroid(EnemyController self, float radius, out Vector2 centroid)
    {
        EnsureBuilt();
        int species = self.SpeciesId;
        grid.Query(self.transform.position, radius, hits);
        centroid = Vector2.zero;
        int n = 0;
        for (int i = 0; i < hits.Count; i++)
        {
            var other = snapshot[hits[i]];
            if (other == self || other.SpeciesId != species) continue;
            centroid += grid.PointOf(hits[i]);
            n++;
        }
        if (n == 0) return false;
        centroid /= n;
        return true;
    }

    // Domain reload OFF: nada sobra de um Play para o outro.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        members.Clear(); snapshot.Clear(); grid.Clear(); hits.Clear(); builtFrame = -1;
    }
}
