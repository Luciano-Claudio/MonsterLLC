using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Lag (2026-12-11): vizinhança dos monstros sai da física e vai para uma grade montada 1x por frame.
public class SpatialHashGridTests
{
    private static List<int> Query(SpatialHashGrid g, Vector2 c, float r)
    {
        var list = new List<int>();
        g.Query(c, r, list);
        list.Sort();
        return list;
    }

    [Test]
    public void Finds_points_inside_radius_across_cells()
    {
        var g = new SpatialHashGrid(2.5f);
        g.Add(0, new Vector2(0f, 0f));
        g.Add(1, new Vector2(2.4f, 0f));   // outra célula, dentro do raio
        g.Add(2, new Vector2(-1.5f, -1.5f)); // coordenada negativa
        g.Add(3, new Vector2(3f, 0f));     // fora do raio
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, Query(g, Vector2.zero, 2.5f));
    }

    [Test]
    public void Clear_empties_the_grid()
    {
        var g = new SpatialHashGrid(2.5f);
        g.Add(0, Vector2.zero);
        g.Clear();
        Assert.IsEmpty(Query(g, Vector2.zero, 10f));
    }

    [Test]
    public void Big_radius_covers_many_cells()
    {
        var g = new SpatialHashGrid(1f);
        for (int i = 0; i < 10; i++) g.Add(i, new Vector2(i, -i));
        Assert.AreEqual(10, Query(g, new Vector2(4.5f, -4.5f), 7f).Count);
        Assert.AreEqual(1, Query(g, new Vector2(9f, -9f), 0.5f).Count);
    }
}
