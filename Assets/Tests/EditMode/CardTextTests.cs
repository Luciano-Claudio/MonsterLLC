using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 2026-12-04 — popup de hover dos itens/atributos no HUD: o texto mostra o que a carta faz AGORA (total no
// nível atual). A tela de cartas continua mostrando o ganho do PRÓXIMO nível (mesma regra de antes).
public class CardTextTests
{
    private static readonly float[] Frost = { 0.05f, 0.08f, 0.12f, 0.16f, 0.20f };
    private const float Cinder = 0.25f;
    private readonly List<Object> created = new();

    private CardDefinition Card(CardStat stat, float perLevel, float baseValue = 0f, CardKind kind = CardKind.Item, string description = "+{0} X", float health = 0f)
    {
        var c = ScriptableObject.CreateInstance<CardDefinition>();
        c.stat = stat; c.valuePerLevel = perLevel; c.baseValue = baseValue; c.kind = kind; c.description = description; c.healthPerLevel = health;
        created.Add(c);
        return c;
    }

    [TearDown]
    public void Clean()
    {
        foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
        created.Clear();
    }

    [Test] public void Additive_total_includes_base() => Assert.AreEqual("20%", CardText.CurrentValue(Card(CardStat.BlastChance, 0.05f, 0.05f), 3, Frost, Cinder));
    [Test] public void Multiplicative_total_compounds() => Assert.AreEqual("56.3%", CardText.CurrentValue(Card(CardStat.Damage, 1.25f), 2, Frost, Cinder));
    [Test] public void AutoUltimate_text_is_interval() => Assert.AreEqual("35", CardText.CurrentValue(Card(CardStat.AutoUltimate, 1f), 2, Frost, Cinder));
    [Test] public void AutoUltimate_next_level_is_interval() => Assert.AreEqual("35", CardText.NextLevelValue(Card(CardStat.AutoUltimate, 1f), 1, Frost, Cinder));
    [Test] public void Shatter_text_is_percent() => Assert.AreEqual("30%", CardText.CurrentValue(Card(CardStat.UltimateShatter, 1f), 2, Frost, Cinder));
    [Test] public void Shatter_next_level_is_percent() => Assert.AreEqual("30%", CardText.NextLevelValue(Card(CardStat.UltimateShatter, 1f), 1, Frost, Cinder));
    // Balanceamento ×10 (2026-12-10): a carta de vinha do Druid vale 2 vinhas por nível (DruidRules.CardVinesPerLevel).
    private CardDefinition DruidVineCard()
    {
        var c = Card(CardStat.ProjectileCount, 1f);
        c.heroId = "Druid"; c.ability = CardAbility.Primary;
        return c;
    }
    [Test] public void Druid_vine_card_next_level_shows_two() => Assert.AreEqual("2", CardText.NextLevelValue(DruidVineCard(), 1, Frost, Cinder));
    [Test] public void Druid_vine_card_total_counts_two_per_level() => Assert.AreEqual("6", CardText.CurrentValue(DruidVineCard(), 3, Frost, Cinder));
    [Test] public void Ranger_arrow_card_still_one_per_level()
    {
        var c = Card(CardStat.ProjectileCount, 1f); c.heroId = "Ranger"; c.ability = CardAbility.Primary;
        Assert.AreEqual("3", CardText.CurrentValue(c, 3, Frost, Cinder));
    }
    [Test] public void Projectile_count_total() => Assert.AreEqual("3", CardText.CurrentValue(Card(CardStat.ProjectileCount, 1f, 1f), 2, Frost, Cinder));
    [Test] public void Flame_duration_total() => Assert.AreEqual("2", CardText.CurrentValue(Card(CardStat.FlameDuration, 1f), 2, Frost, Cinder));
    [Test] public void Frostbite_total_uses_table() => Assert.AreEqual("12%", CardText.CurrentValue(Card(CardStat.Frostbite, 0f), 3, Frost, Cinder));
    [Test] public void Meteor_call_total_is_meteor_count() => Assert.AreEqual("4", CardText.CurrentValue(Card(CardStat.MeteorCall, 1f), 3, Frost, Cinder));
    [Test] public void Avatar_text_is_duration() => Assert.AreEqual("6", CardText.CurrentValue(Card(CardStat.Avatar, 1f), 1, Frost, Cinder));
    [Test] public void Avatar_next_level_is_duration() => Assert.AreEqual("7", CardText.NextLevelValue(Card(CardStat.Avatar, 1f), 1, Frost, Cinder));
    [Test] public void Flame_trail_text_is_dps_percent() => Assert.AreEqual("15%", CardText.CurrentValue(Card(CardStat.FlameTrail, 1f), 2, Frost, Cinder));
    [Test] public void Abyss_text_is_interval() => Assert.AreEqual("8", CardText.CurrentValue(Card(CardStat.AbyssPull, 1f), 2, Frost, Cinder));
    [Test] public void Abyss_next_level_is_interval() => Assert.AreEqual("8", CardText.NextLevelValue(Card(CardStat.AbyssPull, 1f), 1, Frost, Cinder));
    [Test] public void Awakened_weapon_text_is_weapon_count() => Assert.AreEqual("2", CardText.CurrentValue(Card(CardStat.AwakenedWeapon, 1f, kind: CardKind.Upgrade), 2, Frost, Cinder));
    [Test] public void Awakened_weapon_next_level_is_plus_one() => Assert.AreEqual("1", CardText.NextLevelValue(Card(CardStat.AwakenedWeapon, 1f, kind: CardKind.Upgrade), 1, Frost, Cinder));
    [Test] public void Clone_text_is_cooldown() => Assert.AreEqual("40", CardText.CurrentValue(Card(CardStat.CloneCall, 1f), 1, Frost, Cinder));
    [Test] public void Clone_next_level_is_cooldown() => Assert.AreEqual("39", CardText.NextLevelValue(Card(CardStat.CloneCall, 1f), 1, Frost, Cinder));
    [Test] public void Meteor_call_next_level_is_meteor_count() => Assert.AreEqual("2", CardText.NextLevelValue(Card(CardStat.MeteorCall, 1f), 0, Frost, Cinder));
    [Test] public void Cooldown_total_is_over_the_remainder() => Assert.AreEqual("27.1%", CardText.CurrentValue(Card(CardStat.Cooldown, 0.1f, kind: CardKind.Upgrade), 3, Frost, Cinder));

    [Test]
    public void Next_level_value_is_unchanged()
    {
        Assert.AreEqual("10%", CardText.NextLevelValue(Card(CardStat.BlastChance, 0.05f, 0.05f), 0, Frost, Cinder), "1º nível soma a base");
        Assert.AreEqual("5%", CardText.NextLevelValue(Card(CardStat.BlastChance, 0.05f, 0.05f), 2, Frost, Cinder));
        Assert.AreEqual("25%", CardText.NextLevelValue(Card(CardStat.Damage, 1.25f), 3, Frost, Cinder));
        Assert.AreEqual("16%", CardText.NextLevelValue(Card(CardStat.Frostbite, 0f), 3, Frost, Cinder));
    }

    [Test]
    public void Owned_description_fills_total_value_and_total_health()
    {
        var c = Card(CardStat.Thorns, 0.1f, description: "+{0} Thorns, +{1} Health", health: 0.05f);
        Assert.AreEqual("+30% Thorns, +15.8% Health", CardText.Owned(c, 3, Frost, Cinder)); // 1,05³ (vida multiplica)
    }

    [Test] public void Level_text() => Assert.AreEqual("Lv 3/5", CardText.LevelText(3, 5));
}
