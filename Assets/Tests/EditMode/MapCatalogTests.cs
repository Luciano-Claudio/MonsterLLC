using NUnit.Framework;

// 2026-12-05 — cada card do Map_Painel gera o bioma do seu mapa.
public class MapCatalogTests
{
    [Test]
    public void Each_map_uses_its_biome()
    {
        Assert.AreEqual(0, MapCatalog.TierGroupOf("Heartlands"));
        Assert.AreEqual(1, MapCatalog.TierGroupOf("Badlands"));
        Assert.AreEqual(2, MapCatalog.TierGroupOf("Dreadwood"));
        Assert.AreEqual(3, MapCatalog.TierGroupOf("Ashlands"));
        Assert.AreEqual(4, MapCatalog.TierGroupOf("TheVoid"));
    }

    [Test]
    public void Unknown_or_old_map_falls_back_to_heartlands()
    {
        Assert.AreEqual(0, MapCatalog.TierGroupOf("Tower"));
        Assert.AreEqual(0, MapCatalog.TierGroupOf(null));
    }

    [Test]
    public void Card_names_become_map_keys()
    {
        Assert.AreEqual("TheVoid", MapCatalog.KeyFromCardName("The_Void_Card"));
        Assert.AreEqual("Ashlands", MapCatalog.KeyFromCardName("Ashlands_Card (1)"));
        Assert.AreEqual("Heartlands", MapCatalog.KeyFromCardName("Heartlands_Card"));
    }

    [Test]
    public void Heartlands_has_no_debuffs()
    {
        var m = MapCatalog.ModifiersOf("Heartlands");
        Assert.AreEqual(1f, m.monsterHealth); Assert.AreEqual(1f, m.monsterDamage); Assert.AreEqual(1f, m.monsterSpeed);
        Assert.AreEqual(1f, m.healMultiplier); Assert.AreEqual(0f, m.lootLifetime); Assert.IsFalse(m.alwaysNight);
    }

    [Test]
    public void Badlands_makes_monsters_stronger_and_faster()
    {
        var m = MapCatalog.ModifiersOf("Badlands");
        Assert.AreEqual(1.5f, m.monsterHealth); Assert.AreEqual(1.5f, m.monsterDamage); Assert.AreEqual(1.25f, m.monsterSpeed);
        Assert.AreEqual(1f, m.healMultiplier); Assert.AreEqual(0f, m.lootLifetime); Assert.IsFalse(m.alwaysNight);
    }

    [Test]
    public void Dreadwood_also_halves_healing()
    {
        var m = MapCatalog.ModifiersOf("Dreadwood");
        Assert.AreEqual(1.5f, m.monsterHealth); Assert.AreEqual(0.5f, m.healMultiplier); Assert.AreEqual(0f, m.lootLifetime);
    }

    [Test]
    public void Ashlands_also_makes_loot_vanish_after_10s()
    {
        var m = MapCatalog.ModifiersOf("Ashlands");
        Assert.AreEqual(0.5f, m.healMultiplier); Assert.AreEqual(10f, m.lootLifetime); Assert.IsFalse(m.alwaysNight);
    }

    [Test]
    public void The_Void_has_everything_and_is_always_night()
    {
        var m = MapCatalog.ModifiersOf("TheVoid");
        Assert.AreEqual(1.5f, m.monsterDamage); Assert.AreEqual(1.25f, m.monsterSpeed); Assert.AreEqual(0.5f, m.healMultiplier);
        Assert.AreEqual(10f, m.lootLifetime); Assert.IsTrue(m.alwaysNight);
    }

    [Test]
    public void Popup_text_lists_each_map_debuffs()
    {
        Assert.AreEqual("No debuffs. A normal run.", MapCatalog.DebuffText("Heartlands"));
        Assert.AreEqual("Debuffs:\n- Monsters have +50% HP and damage\n- Monsters are 25% faster", MapCatalog.DebuffText("Badlands"));
        StringAssert.Contains("Healing from cards and Meat is reduced by 50%", MapCatalog.DebuffText("Dreadwood"));
        StringAssert.DoesNotContain("vanishes", MapCatalog.DebuffText("Dreadwood"));
        StringAssert.Contains("Dropped loot vanishes after 10s if not collected", MapCatalog.DebuffText("Ashlands"));
        StringAssert.DoesNotContain("night", MapCatalog.DebuffText("Ashlands"));
        StringAssert.EndsWith("- It is always night", MapCatalog.DebuffText("TheVoid"));
    }

    [Test]
    public void Display_name_splits_words()
    {
        Assert.AreEqual("The Void", MapCatalog.DisplayName("TheVoid"));
        Assert.AreEqual("Ashlands", MapCatalog.DisplayName("Ashlands"));
    }

    [Test]
    public void Each_map_has_its_weather()
    {
        Assert.AreEqual(WeatherKind.CloudShadows, MapCatalog.WeatherOf("Heartlands"));
        Assert.AreEqual(WeatherKind.CloudShadows, MapCatalog.WeatherOf(null));
        Assert.AreEqual(WeatherKind.Arid, MapCatalog.WeatherOf("Badlands"));
        Assert.AreEqual(WeatherKind.Rain, MapCatalog.WeatherOf("Dreadwood"));
        Assert.AreEqual(WeatherKind.Volcanic, MapCatalog.WeatherOf("Ashlands"));
        Assert.AreEqual(WeatherKind.VoidFog, MapCatalog.WeatherOf("TheVoid"));
    }
}
