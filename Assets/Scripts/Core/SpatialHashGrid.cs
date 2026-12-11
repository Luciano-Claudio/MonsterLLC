using System.Collections.Generic;
using UnityEngine;

// Grade espacial simples (lag, 2026-12-11): guarda pontos por célula e devolve os que estão dentro de um raio.
// Montada uma vez por frame (EnemyCrowdGrid) — substitui centenas de Physics2D.OverlapCircle por frame.
// Sem alocação depois de aquecida: listas das células são reaproveitadas entre um Clear e outro.
public class SpatialHashGrid
{
    private readonly float cellSize;
    private readonly Dictionary<long, List<int>> cells = new();
    private readonly List<List<int>> used = new();
    private readonly Stack<List<int>> spare = new();
    private readonly List<Vector2> points = new();

    public SpatialHashGrid(float cellSize) { this.cellSize = Mathf.Max(0.01f, cellSize); }

    public Vector2 PointOf(int index) => points[index];

    public void Clear()
    {
        foreach (var l in used) { l.Clear(); spare.Push(l); }
        used.Clear();
        cells.Clear();
        points.Clear();
    }

    // index = posição na lista de quem chama (0, 1, 2...), na ordem em que foi adicionado.
    public void Add(int index, Vector2 p)
    {
        while (points.Count <= index) points.Add(default);
        points[index] = p;
        long key = Key(Cell(p.x), Cell(p.y));
        if (!cells.TryGetValue(key, out var list))
        {
            list = spare.Count > 0 ? spare.Pop() : new List<int>(8);
            cells[key] = list;
            used.Add(list);
        }
        list.Add(index);
    }

    public void Query(Vector2 center, float radius, List<int> results)
    {
        results.Clear();
        float r2 = radius * radius;
        int x0 = Cell(center.x - radius), x1 = Cell(center.x + radius);
        int y0 = Cell(center.y - radius), y1 = Cell(center.y + radius);
        for (int x = x0; x <= x1; x++)
        for (int y = y0; y <= y1; y++)
        {
            if (!cells.TryGetValue(Key(x, y), out var list)) continue;
            for (int i = 0; i < list.Count; i++)
                if ((points[list[i]] - center).sqrMagnitude <= r2) results.Add(list[i]);
        }
    }

    private int Cell(float v) => Mathf.FloorToInt(v / cellSize);
    private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
}
