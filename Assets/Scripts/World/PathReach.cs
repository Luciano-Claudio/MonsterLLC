using Pathfinding;
using UnityEngine;

// Existe caminho a pé entre dois pontos? Pergunta ao A* se os nós caminháveis mais próximos estão na mesma
// região conectada (PathUtilities.IsPathPossible — barato, não calcula rota). null = sem grafo/nó (não sabe).
public static class PathReach
{
    public static bool? Possible(Vector2 from, Vector2 to)
    {
        var graph = ChunkTerrainGenerator.OpenWorldGraph;
        if (graph == null || AstarPath.active == null) return null;
        var constraint = NearestNodeConstraint.Walkable;
        constraint.graphMask = GraphMask.FromGraph(graph);
        var a = AstarPath.active.GetNearest(from, constraint).node;
        var b = AstarPath.active.GetNearest(to, constraint).node;
        if (a == null || b == null) return null;
        return PathUtilities.IsPathPossible(a, b);
    }
}
