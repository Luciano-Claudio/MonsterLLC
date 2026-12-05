using NUnit.Framework;
using UnityEngine;

// 2026-12-05 — etapa 4 do polimento visual: partículas de 1–2 px por código (poeira, faíscas, rastros), com
// alfa em degraus (pixel art), pool com teto e limite de faísca por monstro.
public class PixelFxRulesTests
{
    [Test]
    public void Alpha_fades_in_three_steps()
    {
        Assert.AreEqual(1f, PixelFxRules.AlphaStep(0f), 1e-4f);
        Assert.AreEqual(2f / 3f, PixelFxRules.AlphaStep(0.5f), 1e-4f);
        Assert.AreEqual(1f / 3f, PixelFxRules.AlphaStep(0.9f), 1e-4f);
        Assert.AreEqual(0f, PixelFxRules.AlphaStep(1f));
        Assert.AreEqual(0f, PixelFxRules.AlphaStep(-0.1f));
    }

    [Test]
    public void Pick_slot_prefers_a_dead_one_then_the_oldest()
    {
        Assert.AreEqual(1, PixelFxRules.PickSlot(new[] { 0.1f, 0.5f, 0.2f }, new[] { 0.3f, 0.3f, 0.3f }));
        Assert.AreEqual(2, PixelFxRules.PickSlot(new[] { 0.1f, 0.05f, 0.25f }, new[] { 0.3f, 0.3f, 0.3f }));
    }

    [Test]
    public void Can_emit_only_after_the_interval()
    {
        Assert.IsFalse(PixelFxRules.CanEmit(1.05f, 1f, 0.1f));
        Assert.IsTrue(PixelFxRules.CanEmit(1.1f, 1f, 0.1f));
    }

    [Test]
    public void Dust_color_changes_per_map()
    {
        var kinds = new[] { WeatherKind.CloudShadows, WeatherKind.Arid, WeatherKind.Rain, WeatherKind.Volcanic, WeatherKind.VoidFog };
        for (int i = 0; i < kinds.Length; i++)
            for (int j = i + 1; j < kinds.Length; j++)
                Assert.AreNotEqual(PixelFxRules.DustColor(kinds[i]), PixelFxRules.DustColor(kinds[j]));
    }
}
