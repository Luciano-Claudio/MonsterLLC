using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual (ambiente vivo): balanço da vegetação, pontos fixos por célula, poças,
// bandos e pedrinhas.
public class AmbientRulesTests
{
    [Test]
    public void Sway_is_zero_at_the_base_and_whole_pixels()
    {
        for (float t = 0f; t < 6f; t += 0.37f)
        {
            Assert.AreEqual(0, AmbientRules.SwayOffsetPx(0f, t, 1.3f, 2f), "base não mexe");
            int top = AmbientRules.SwayOffsetPx(1f, t, 1.3f, 0f);
            Assert.That(top, Is.InRange(-1, 1), "vento de no máximo 1 px");
        }
        Assert.AreEqual(2, AmbientRules.SwayOffsetPx(1f, 0f, 0f, 2f), "empurrão de 2 px no topo (sin 0 = 0)");
        Assert.AreEqual(1, AmbientRules.SwayOffsetPx(0.5f, 0f, 0f, 2f), "metade da altura = metade");
    }

    [Test]
    public void Push_rises_fast_and_relaxes_slowly()
    {
        float p = AmbientRules.PushToward(0f, 2f, 0.05f);
        Assert.AreEqual(1f, p, 1e-4f, "0,1 s para chegar ao alvo");
        p = AmbientRules.PushToward(2f, 0f, 0.2f);
        Assert.AreEqual(1f, p, 1e-4f, "0,4 s para voltar a zero");
        Assert.AreEqual(0f, AmbientRules.PushToward(0.1f, 0f, 1f), 1e-4f);
        Assert.AreEqual(-2f, AmbientRules.PushToward(-1.9f, -5f, 1f), 1e-4f, "limitado a MaxPushPx");
    }

    [Test]
    public void Cell_points_are_deterministic_and_inside_the_cell()
    {
        var cell = new Vector2Int(-3, 7);
        Assert.AreEqual(AmbientRules.CellRoll(cell, 42, 1), AmbientRules.CellRoll(cell, 42, 1));
        Assert.AreNotEqual(AmbientRules.CellRoll(cell, 42, 1), AmbientRules.CellRoll(cell, 42, 2), "canal muda o sorteio");
        var p = AmbientRules.CellPoint(cell, 6f, 42, 1);
        Assert.AreEqual(p, AmbientRules.CellPoint(cell, 6f, 42, 1));
        Assert.That(p.x, Is.InRange(-18f, -12f));
        Assert.That(p.y, Is.InRange(42f, 48f));
    }

    [Test]
    public void Ripple_has_three_frames_then_a_gap()
    {
        Assert.AreEqual(0, AmbientRules.RippleFrame(0.01f, 0f));
        Assert.AreEqual(1, AmbientRules.RippleFrame(0.2f, 0f));
        Assert.AreEqual(2, AmbientRules.RippleFrame(0.35f, 0f));
        Assert.AreEqual(-1, AmbientRules.RippleFrame(0.6f, 0f), "intervalo sem anel");
        Assert.AreEqual(0, AmbientRules.RippleFrame(0.71f, 0f), "repete a cada 0,7 s");
    }

    [Test]
    public void Flock_flees_when_hero_is_close()
    {
        Assert.IsTrue(AmbientRules.ShouldFlee(3.9f));
        Assert.IsFalse(AmbientRules.ShouldFlee(4f));
    }

    [Test]
    public void Pebble_bob_is_two_pixels()
    {
        int min = 9, max = -9;
        for (float t = 0f; t < 3f; t += 0.05f) { int b = AmbientRules.BobPx(t, 0f); min = Mathf.Min(min, b); max = Mathf.Max(max, b); }
        Assert.AreEqual(-2, min);
        Assert.AreEqual(2, max);
    }
}
