using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// UI fase 4 (2026-12-18): popup do chip de Dano no HUD — de qual carta vem cada pedaço. Dano multiplica, então cada
// carta guarda o próprio fator (igual à vida, HealthFactors).
public class CardBonusesDamageFactorsTests
{
    private readonly List<Object> created = new();

    private CardDefinition Card(string id, CardAbility ability, CardStat stat, float value)
    {
        var c = ScriptableObject.CreateInstance<CardDefinition>();
        c.id = id; c.ability = ability; c.stat = stat; c.valuePerLevel = value; c.maxLevel = 5;
        created.Add(c);
        return c;
    }

    [TearDown]
    public void Clean()
    {
        foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
        created.Clear();
    }

    [Test]
    public void Damage_card_records_its_factor()
    {
        var b = new CardBonuses();
        b.Recompute(new List<CardDefinition> { Card("brute", CardAbility.Primary, CardStat.Damage, 1.25f) }, new Dictionary<string, int> { { "brute", 2 } });
        Assert.AreEqual(1, b.DamageFactors.Count);
        Assert.AreEqual("brute", b.DamageFactors[0].cardId);
        Assert.AreEqual(CardAbility.Primary, b.DamageFactors[0].ability);
        Assert.AreEqual(1.5625f, b.DamageFactors[0].factor, 1e-4f);
    }

    [Test]
    public void Mega_card_damage_bonus_is_recorded()
    {
        var mega = Card("mega", CardAbility.None, CardStat.Thorns, 0f);
        mega.bonuses = new[] { new CardBonus { ability = CardAbility.None, stat = CardStat.Damage, value = 1.1f } };
        var b = new CardBonuses();
        b.Recompute(new List<CardDefinition> { mega }, new Dictionary<string, int> { { "mega", 1 } });
        Assert.AreEqual(1, b.DamageFactors.Count);
        Assert.AreEqual(1.1f, b.DamageFactors[0].factor, 1e-4f);
    }

    [Test]
    public void Reset_clears_factors()
    {
        var b = new CardBonuses();
        b.Recompute(new List<CardDefinition> { Card("brute", CardAbility.Primary, CardStat.Damage, 1.25f) }, new Dictionary<string, int> { { "brute", 1 } });
        b.Reset();
        Assert.AreEqual(0, b.DamageFactors.Count);
    }
}
