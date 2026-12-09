using NUnit.Framework;
using UnityEngine;

// Teleporte do The Void (2026-12-09, pedido do usuário): destino SEMPRE na chunk já carregada do herói
// (o centro do streaming — nenhuma chunk nova), o mais perto possível do centro dela.
public class VoidTeleportRulesTests
{
    private const int Size = 64;

    [Test]
    public void First_candidate_is_the_chunk_center()
    {
        var c = new ChunkCoord(2, -1);
        Assert.AreEqual(VoidTeleportRules.ChunkCenter(c, Size), VoidTeleportRules.Candidate(c, Size, 0, 0.3f));
        Assert.AreEqual(new Vector2(128f, -64f), VoidTeleportRules.ChunkCenter(c, Size));
    }

    [Test]
    public void Candidates_grow_from_center_and_stay_inside_the_chunk()
    {
        var c = new ChunkCoord(0, 0);
        float last = -1f;
        for (int step = 0; step < VoidTeleportRules.Steps; step++)
        {
            float d = (VoidTeleportRules.Candidate(c, Size, step, 0.1f) - VoidTeleportRules.ChunkCenter(c, Size)).magnitude;
            Assert.Greater(d, last);
            last = d;
            for (float a = 0f; a < 1f; a += 0.125f)
                Assert.AreEqual(c, ChunkCoord.FromWorldPosition(VoidTeleportRules.Candidate(c, Size, step, a), Size));
        }
    }

    [Test]
    public void Accepts_only_same_chunk_and_far_enough_from_hero()
    {
        var c = new ChunkCoord(0, 0);
        Vector2 hero = new(20f, 0f);
        Assert.IsTrue(VoidTeleportRules.Accept(new Vector2(0f, 0f), hero, c, Size), "centro a 20 do herói");
        Assert.IsFalse(VoidTeleportRules.Accept(new Vector2(10f, 0f), hero, c, Size), "perto demais (10)");
        Assert.IsFalse(VoidTeleportRules.Accept(new Vector2(-40f, 0f), hero, c, Size), "fora da chunk (carregaria outra)");
    }

    [Test]
    public void Min_distance_is_15() => Assert.AreEqual(15f, VoidTeleportRules.MinDistance);
}
