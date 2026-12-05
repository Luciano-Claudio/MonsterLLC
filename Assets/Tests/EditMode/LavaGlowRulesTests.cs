using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual: lava do Ashlands com luz alaranjada pulsando devagar, 1 luz por
// bloco de células (com teto), achada pelo nome do tile.
public class LavaGlowRulesTests
{
    [Test]
    public void Pulse_stays_between_sixty_and_hundred_percent_and_repeats_every_three_seconds()
    {
        for (float t = 0f; t < 9f; t += 0.21f)
        {
            float p = LavaGlowRules.Pulse(t, 0.7f);
            Assert.That(p, Is.InRange(0.6f, 1f));
            Assert.AreEqual(p, LavaGlowRules.Pulse(t + 3f, 0.7f), 1e-3f);
        }
    }

    [Test]
    public void Block_of_a_cell_uses_floor_for_negatives()
    {
        Assert.AreEqual(new Vector2Int(0, 0), LavaGlowRules.BlockOf(new Vector2Int(5, 0), 6));
        Assert.AreEqual(new Vector2Int(1, 0), LavaGlowRules.BlockOf(new Vector2Int(6, 0), 6));
        Assert.AreEqual(new Vector2Int(-1, -1), LavaGlowRules.BlockOf(new Vector2Int(-1, -6), 6));
        Assert.AreEqual(new Vector2Int(-2, 0), LavaGlowRules.BlockOf(new Vector2Int(-7, 0), 6));
    }

    [Test]
    public void Lava_tiles_are_found_by_name()
    {
        Assert.IsTrue(LavaGlowRules.IsLavaTile("Lava-CrackRock"));
        Assert.IsTrue(LavaGlowRules.IsLavaTile("Ash-Lava"));
        Assert.IsFalse(LavaGlowRules.IsLavaTile("Ashes"));
        Assert.IsFalse(LavaGlowRules.IsLavaTile(null));
    }
}
