using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual: manchas de luz fixas no mundo (clareiras). Posição/força por hash da
// célula — determinístico, então a mancha não "pisca" nem muda de lugar quando sai e volta pra tela.
public class LightPatchRulesTests
{
    [Test]
    public void Same_cell_and_seed_gives_the_same_patch()
    {
        var a = LightPatchRules.PatchAt(3, -7, 1234, 0.5f);
        var b = LightPatchRules.PatchAt(3, -7, 1234, 0.5f);
        Assert.AreEqual(a.has, b.has);
        Assert.AreEqual(a.offset01, b.offset01);
        Assert.AreEqual(a.radius01, b.radius01);
        Assert.AreEqual(a.intensity01, b.intensity01);
    }

    [Test]
    public void Different_seed_changes_the_pattern()
    {
        int differences = 0;
        for (int i = 0; i < 50; i++)
            if (LightPatchRules.PatchAt(i, i * 3, 1, 0.5f).has != LightPatchRules.PatchAt(i, i * 3, 2, 0.5f).has) differences++;
        Assert.GreaterOrEqual(differences, 1);
    }

    [Test]
    public void Chance_zero_and_one()
    {
        for (int i = 0; i < 30; i++)
        {
            Assert.IsFalse(LightPatchRules.PatchAt(i, -i, 9, 0f).has);
            Assert.IsTrue(LightPatchRules.PatchAt(i, -i, 9, 1f).has);
        }
    }

    [Test]
    public void Values_are_normalized()
    {
        for (int i = 0; i < 30; i++)
        {
            var p = LightPatchRules.PatchAt(i, 2 * i, 5, 1f);
            Assert.That(p.offset01.x, Is.InRange(0f, 1f));
            Assert.That(p.offset01.y, Is.InRange(0f, 1f));
            Assert.That(p.radius01, Is.InRange(0f, 1f));
            Assert.That(p.intensity01, Is.InRange(0f, 1f));
        }
    }

    [Test]
    public void Cells_around_the_camera_floor_negatives()
    {
        // câmera em (-1, 5) vendo ±10 x ±6 → mundo x [-11, 9], y [-1, 11]; células de 12, margem 1
        var r = LightPatchRules.CellsAround(new Vector2(-1f, 5f), new Vector2(10f, 6f), 12f, 1);
        Assert.AreEqual(-2, r.xMin); // floor(-11/12) = -1, menos a margem
        Assert.AreEqual(2, r.xMax);  // floor(9/12) = 0, mais a margem = 1 inclusivo → xMax exclusivo 2
        Assert.AreEqual(-2, r.yMin); // floor(-1/12) = -1, menos a margem
        Assert.AreEqual(2, r.yMax);  // floor(11/12) = 0, mais a margem
    }
}
