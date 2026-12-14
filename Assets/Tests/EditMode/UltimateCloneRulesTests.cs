using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Ultimate por clone (2026-12-11, docs/superpowers/specs/2026-12-11-ultimate-por-clone-design.md): onde o clone nasce.
public class UltimateCloneRulesTests
{
    private static readonly List<Vector2> None = new();

    [Test]
    public void Player_spawns_beside_hero_toward_aim()
    {
        var p = UltimateCloneRules.SpawnPoint(Vector2.zero, Vector2.right, false, true, new List<Vector2> { new(3f, 0f), new(3f, 1f) }, 4f);
        Assert.AreEqual(0.8f, p.x, 1e-5f); Assert.AreEqual(0f, p.y, 1e-5f);
    }

    [Test]
    public void Auto_area_spawns_on_biggest_group()
    {
        var enemies = new List<Vector2> { new(1f, 0f), new(4f, 1f), new(4f, 1.5f), new(4.5f, 1f) };
        Assert.AreEqual(new Vector2(4f, 1f), UltimateCloneRules.SpawnPoint(Vector2.zero, Vector2.right, true, true, enemies, 2f));
    }

    [Test]
    public void Auto_area_ignores_group_beyond_max_distance()
    {
        var enemies = new List<Vector2> { new(1f, 0f), new(9f, 0f), new(9f, 0.5f), new(9.5f, 0f) };
        Assert.AreEqual(new Vector2(1f, 0f), UltimateCloneRules.SpawnPoint(Vector2.zero, Vector2.right, true, true, enemies, 2f));
    }

    [Test]
    public void Auto_area_without_enemies_falls_back_beside_hero()
    {
        var p = UltimateCloneRules.SpawnPoint(Vector2.zero, Vector2.right, true, true, None, 4f);
        Assert.AreEqual(0.8f, p.x, 1e-5f); Assert.AreEqual(0f, p.y, 1e-5f);
    }

    [Test]
    public void Aimed_ult_never_moves_to_group()
    {
        var enemies = new List<Vector2> { new(4f, 1f), new(4f, 1.5f) };
        var p = UltimateCloneRules.SpawnPoint(Vector2.zero, Vector2.right, true, false, enemies, 2f);
        Assert.AreEqual(0.8f, p.x, 1e-5f); Assert.AreEqual(0f, p.y, 1e-5f);
    }

    [Test]
    public void Zero_aim_uses_down()
    {
        var p = UltimateCloneRules.SpawnPoint(Vector2.zero, Vector2.zero, false, true, None, 4f);
        Assert.AreEqual(0f, p.x, 1e-5f); Assert.AreEqual(-0.8f, p.y, 1e-5f);
    }

    [Test]
    public void Nearest_index()
    {
        Assert.AreEqual(1, UltimateCloneRules.NearestIndex(new List<Vector2> { new(5f, 0f), new(1f, 1f), new(-3f, 0f) }, Vector2.zero));
        Assert.AreEqual(-1, UltimateCloneRules.NearestIndex(None, Vector2.zero));
    }

    // Rework do Rogue (2026-12-14): enquanto o clone espera as lâminas voltarem, a trava de tempo não conta.
    [Test]
    public void Action_timeout_waits_for_returning_blades()
    {
        Assert.IsTrue(UltimateCloneRules.ActionTimedOut(4f, 3f, false));
        Assert.IsFalse(UltimateCloneRules.ActionTimedOut(4f, 3f, true));
        Assert.IsFalse(UltimateCloneRules.ActionTimedOut(2f, 3f, false));
    }
}
