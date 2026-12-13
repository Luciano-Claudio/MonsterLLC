using Pathfinding;
using UnityEngine;

// Existe caminho a pé entre dois pontos? Pergunta ao A* se os nós caminháveis mais próximos estão na mesma
// região conectada (PathUtilities.IsPathPossible — barato, não calcula rota). null = sem grafo/nó (não sabe).
public static class PathReach
{
    public static bool? Possible(Vector2 from, Vector2 to)
    {
        if (!TryConstraint(out var constraint)) return null;
        var a = AstarPath.active.GetNearest(from, constraint).node;
        var b = AstarPath.active.GetNearest(to, constraint).node;
        if (a == null || b == null) return null;
        return PathUtilities.IsPathPossible(a, b);
    }

    // Teleporte (bolsões, 2026-12-13): o ponto de pouso está no mundo aberto? Sim se a até maxSnap dele existe um nó
    // andável ligado a pé ao herói, ou a algum de 8 pontos em volta dele (a ringRadius) — o 2º caso deixa sair de um
    // bolsão onde o próprio herói tenha ficado. "Algum nó perto", não "o mais perto": num canto entre pedra e lava o
    // nó mais perto pode ser um nó solto (o A* não liga a diagonal ali) e o herói sai andando dali normalmente.
    // Nenhum nó andável perto = chão sem saída (ilha pequena demais pro A*). null = sem grafo/nó (não sabe).
    public static bool? OpenWorld(Vector2 hero, Vector2 landing, float maxSnap, float ringRadius)
    {
        if (!TryConstraint(out var constraint)) return null;
        var near = constraint;
        near.maxDistance = maxSnap;
        if (AstarPath.active.GetNearest(landing, near).node == null) return false;
        var a = AstarPath.active.GetNearest(hero, constraint).node;
        if (a == null) return null;
        if (HasNodeOfArea(landing, a.Area, near)) return true;
        for (int i = 0; i < 8; i++)
        {
            float ang = i * Mathf.PI / 4f;
            var ring = AstarPath.active.GetNearest(hero + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * ringRadius, constraint).node;
            if (ring != null && ring.Area != a.Area && HasNodeOfArea(landing, ring.Area, near)) return true;
        }
        return false;
    }

    private static bool HasNodeOfArea(Vector2 point, uint area, NearestNodeConstraint near)
    {
        near.area = (int)area;
        return AstarPath.active.GetNearest(point, near).node != null;
    }

    private static bool TryConstraint(out NearestNodeConstraint constraint)
    {
        constraint = NearestNodeConstraint.Walkable;
        var graph = ChunkTerrainGenerator.OpenWorldGraph;
        if (graph == null || AstarPath.active == null) return false;
        constraint.graphMask = GraphMask.FromGraph(graph);
        return true;
    }
}
