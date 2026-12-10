using NUnit.Framework;
using UnityEngine;

// Cartas impactantes, 1ª leva (docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md) — Massa Bruta:
// cada 5% de vida máxima acima da inicial vira +1% de dano (teto +100%).
public class BruteMassRulesTests
{
    [Test] public void Each_5_percent_extra_health_is_1_percent_damage() => Assert.AreEqual(0.4f, BruteMassRules.DamageBonus(100f, 300f), 1e-4f);

    [Test] public void No_extra_health_no_bonus()
    {
        Assert.AreEqual(0f, BruteMassRules.DamageBonus(100f, 100f));
        Assert.AreEqual(0f, BruteMassRules.DamageBonus(100f, 80f));
    }

    [Test] public void Bonus_caps_at_100_percent() => Assert.AreEqual(1f, BruteMassRules.DamageBonus(100f, 1000f));

    [Test] public void Zero_base_is_safe() => Assert.AreEqual(0f, BruteMassRules.DamageBonus(0f, 50f));

    [Test]
    public void Self_multiplier_applies_brute_mass()
    {
        var t = ScriptableObject.CreateInstance<RunSettings>();
        try { Assert.AreEqual(1.4f, HeroDamageRules.SelfMultiplier(new SelfInfo { bruteMass = 0.4f }, t), 1e-4f); }
        finally { Object.DestroyImmediate(t); }
    }
}
