using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 7 do polimento visual: aura em boss/mini boss (contorno no herói/pet removido a pedido do usuário).
public class OutlineRulesTests
{
    [Test]
    public void Colors_per_kind()
    {
        Assert.AreEqual(new Color(1f, 0.25f, 0.2f, 1f), OutlineRules.ColorFor(OutlineKind.Boss));
        Assert.AreEqual(new Color(1f, 0.75f, 0.25f, 1f), OutlineRules.ColorFor(OutlineKind.MiniBoss));
    }

    [Test]
    public void Bosses_pulse()
    {
        Assert.IsTrue(OutlineRules.Pulses(OutlineKind.Boss));
        Assert.IsTrue(OutlineRules.Pulses(OutlineKind.MiniBoss));
    }

    [Test]
    public void Pulse_goes_from_04_to_1_once_per_second()
    {
        float min = 9f, max = -9f;
        for (float t = 0f; t < 1f; t += 0.01f) { float a = OutlineRules.PulseAlpha(t); min = Mathf.Min(min, a); max = Mathf.Max(max, a); }
        Assert.AreEqual(0.4f, min, 0.01f);
        Assert.AreEqual(1f, max, 0.01f);
        Assert.AreEqual(OutlineRules.PulseAlpha(0.3f), OutlineRules.PulseAlpha(1.3f), 1e-4f, "1 Hz");
    }

    // Pacote alpha 0.2 (Task 8): projétil/área de perigo de monstro com contorno magenta piscando.
    [Test]
    public void Perigo_magenta_e_pisca()
    {
        Assert.AreEqual(new Color(1f, 0.2f, 1f, 1f), OutlineRules.ColorFor(OutlineKind.Danger));
        Assert.IsTrue(OutlineRules.Pulses(OutlineKind.Danger));
    }
}
