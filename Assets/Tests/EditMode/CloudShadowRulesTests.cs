using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — sombras de nuvem do Heartlands (Weather_Effects).
public class CloudShadowRulesTests
{
    [Test]
    public void IsCloud_matches_terrain_mask_rule()
    {
        for (int x = -20; x < 20; x += 3)
            for (int y = -20; y < 20; y += 3)
                Assert.AreEqual(TerrainMask.ShouldPaintOverlay(x, y, 123.4f, 567.8f, 0.06f, 0.35f),
                    CloudShadowRules.IsCloud(x, y, 123.4f, 567.8f, 0.06f, 0.35f));
    }

    [Test]
    public void Coverage_zero_never_one_always()
    {
        Assert.IsFalse(CloudShadowRules.IsCloud(5, 7, 1f, 2f, 0.06f, 0f));
        Assert.IsTrue(CloudShadowRules.IsCloud(5, 7, 1f, 2f, 0.06f, 1.01f));
    }

    [Test]
    public void VisibleCells_subtracts_grid_offset_and_adds_margin()
    {
        var r = CloudShadowRules.VisibleCells(new Vector2(0f, 0f), new Vector2(10f, 5f), new Vector2(2.5f, 0f), 3);
        Assert.AreEqual(-6, r.xMin);
        Assert.AreEqual(-3, r.yMin);
        Assert.AreEqual(10, r.xMax - 1); // xMax do RectInt é exclusivo
        Assert.AreEqual(8, r.yMax - 1);
    }

    [Test]
    public void VisibleCells_floors_negative()
    {
        var r = CloudShadowRules.VisibleCells(new Vector2(-0.5f, -0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 0);
        Assert.AreEqual(new Vector2Int(-1, -1), r.min);
        Assert.AreEqual(new Vector2Int(1, 1), r.max);
    }

    [Test]
    public void SnapToPixel_rounds_to_eighths()
    {
        var p = CloudShadowRules.SnapToPixel(new Vector2(0.06f, 0.07f));
        Assert.AreEqual(0f, p.x, 1e-6f);
        Assert.AreEqual(0.125f, p.y, 1e-6f);
    }

    [Test]
    public void Disjoint_rects_paint_all_and_clear_all()
    {
        var clear = new List<RectInt>(); var paint = new List<RectInt>();
        var old = new RectInt(0, 0, 4, 4); var now = new RectInt(100, 100, 4, 4);
        CloudShadowRules.Diff(old, now, clear, paint);
        CollectionAssert.AreEqual(new[] { old }, clear);
        CollectionAssert.AreEqual(new[] { now }, paint);
    }

    [Test]
    public void Same_rect_changes_nothing()
    {
        var clear = new List<RectInt>(); var paint = new List<RectInt>();
        var r = new RectInt(0, 0, 4, 4);
        CloudShadowRules.Diff(r, r, clear, paint);
        Assert.AreEqual(0, clear.Count);
        Assert.AreEqual(0, paint.Count);
    }

    [Test]
    public void Shift_by_one_column_touches_one_strip_each()
    {
        var clear = new List<RectInt>(); var paint = new List<RectInt>();
        CloudShadowRules.Diff(new RectInt(0, 0, 4, 4), new RectInt(1, 0, 4, 4), clear, paint);
        Assert.AreEqual(Cells(clear), new HashSet<Vector2Int> { new(0, 0), new(0, 1), new(0, 2), new(0, 3) });
        Assert.AreEqual(Cells(paint), new HashSet<Vector2Int> { new(4, 0), new(4, 1), new(4, 2), new(4, 3) });
    }

    [Test]
    public void Diagonal_shift_covers_exactly_the_difference()
    {
        var clear = new List<RectInt>(); var paint = new List<RectInt>();
        var old = new RectInt(0, 0, 5, 5); var now = new RectInt(2, -1, 5, 5);
        CloudShadowRules.Diff(old, now, clear, paint);
        var expectedClear = new HashSet<Vector2Int>(); var expectedPaint = new HashSet<Vector2Int>();
        foreach (var c in old.allPositionsWithin) if (!now.Contains(c)) expectedClear.Add(c);
        foreach (var c in now.allPositionsWithin) if (!old.Contains(c)) expectedPaint.Add(c);
        Assert.IsTrue(expectedClear.SetEquals(Cells(clear)));
        Assert.IsTrue(expectedPaint.SetEquals(Cells(paint)));
        Assert.AreEqual(expectedPaint.Count, CountWithDuplicates(paint)); // faixas não se sobrepõem
    }

    private static HashSet<Vector2Int> Cells(List<RectInt> rects)
    {
        var set = new HashSet<Vector2Int>();
        foreach (var r in rects) foreach (var c in r.allPositionsWithin) set.Add(c);
        return set;
    }

    private static int CountWithDuplicates(List<RectInt> rects)
    {
        int n = 0;
        foreach (var r in rects) n += r.width * r.height;
        return n;
    }
}
