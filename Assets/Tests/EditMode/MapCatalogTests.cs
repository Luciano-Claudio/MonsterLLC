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
    public void Badlands_doubles_health_and_adds_half_damage_and_speed()
    {
        var m = MapCatalog.ModifiersOf("Badlands");
        Assert.AreEqual(2f, m.monsterHealth); Assert.AreEqual(1.5f, m.monsterDamage); Assert.AreEqual(1.25f, m.monsterSpeed);
        Assert.AreEqual(1f, m.healMultiplier); Assert.AreEqual(0f, m.lootLifetime); Assert.IsFalse(m.alwaysNight);
    }

    [Test]
    public void Dreadwood_halves_healing_and_speeds_monsters()
    {
        var m = MapCatalog.ModifiersOf("Dreadwood");
        Assert.AreEqual(0.5f, m.healMultiplier); Assert.AreEqual(1.25f, m.monsterSpeed); Assert.AreEqual(2.5f, m.monsterHealth);
        Assert.AreEqual(2f, m.monsterDamage); Assert.IsFalse(m.alwaysNight);
    }

    [Test]
    public void Ashlands_drops_sky_cards_and_is_harder()
    {
        var m = MapCatalog.ModifiersOf("Ashlands");
        Assert.IsTrue(m.skyCards);
        Assert.AreEqual(3f, m.monsterHealth); Assert.AreEqual(2.5f, m.monsterDamage); Assert.AreEqual(1.25f, m.monsterSpeed);
        Assert.AreEqual(1f, m.healMultiplier);
        Assert.IsFalse(m.alwaysNight);
        Assert.IsFalse(MapCatalog.ModifiersOf("Heartlands").skyCards);
        Assert.IsFalse(MapCatalog.ModifiersOf("TheVoid").skyCards);
    }

    [Test]
    public void Ashlands_popup_has_one_bonus_and_one_debuff()
    {
        Assert.AreEqual(UiStrings.MapBonusSkyCards, MapCatalog.BonusLines("Ashlands")[0].text);
        Assert.AreEqual(1, MapCatalog.BonusLines("Ashlands").Count);
        var d = MapCatalog.DebuffLines("Ashlands");
        Assert.AreEqual(3, d.Count);
        Assert.AreEqual(UiStrings.MapDebuffHpDamage, d[0].text); CollectionAssert.AreEqual(new[] { "+200%", "+150%" }, d[0].values);
        Assert.AreEqual(UiStrings.MapDebuffSpeed, d[1].text);
        Assert.AreEqual(UiStrings.MapDebuffSkyCardMonster, d[2].text);
    }

    [Test]
    public void The_Void_has_random_events_and_always_night()
    {
        var m = MapCatalog.ModifiersOf("TheVoid");
        Assert.IsTrue(m.alwaysNight); Assert.IsTrue(m.randomEvents);
        Assert.AreEqual(3.5f, m.monsterHealth); Assert.AreEqual(3f, m.monsterDamage); Assert.AreEqual(1f, m.healMultiplier);
        Assert.AreEqual(1.25f, m.monsterSpeed); Assert.AreEqual(0f, m.lootLifetime); Assert.IsFalse(m.skyCards);
        Assert.IsFalse(MapCatalog.ModifiersOf("Ashlands").randomEvents);
        Assert.IsFalse(MapCatalog.ModifiersOf("Heartlands").randomEvents);
    }

    [Test]
    public void The_Void_popup_lists_events()
    {
        var bonus = MapCatalog.BonusLines("TheVoid");
        Assert.AreEqual(1, bonus.Count); Assert.AreEqual(UiStrings.MapBonusVoidEvents, bonus[0].text);
        var debuffs = MapCatalog.DebuffLines("TheVoid");
        Assert.AreEqual(4, debuffs.Count);
        CollectionAssert.AreEqual(new[] { "+250%", "+200%" }, debuffs[0].values);
        Assert.AreEqual(UiStrings.MapDebuffNight, debuffs[2].text);
        Assert.AreEqual(UiStrings.MapDebuffVoidEvents, debuffs[3].text);
    }

    [Test]
    public void Start_offer_per_map()
    {
        Assert.AreEqual(MapStartOffer.MegaUpgrades, MapCatalog.StartOfferOf("Badlands"));
        Assert.AreEqual(MapStartOffer.Stats, MapCatalog.StartOfferOf("Dreadwood"));
        Assert.AreEqual(MapStartOffer.None, MapCatalog.StartOfferOf("Heartlands"));
        Assert.AreEqual(MapStartOffer.None, MapCatalog.StartOfferOf(null));
    }

    [Test]
    public void Random_picks_each_of_the_5_maps()
    {
        Assert.AreEqual("Heartlands", MapCatalog.PickRandom(0f));
        Assert.AreEqual("TheVoid", MapCatalog.PickRandom(0.999f));
        Assert.AreEqual("Dreadwood", MapCatalog.PickRandom(0.5f));
        Assert.IsTrue(MapCatalog.IsRandom("Random"));
        Assert.IsFalse(MapCatalog.IsRandom("Badlands"));
    }

    [Test]
    public void Random_gold_is_50_percent_more_rounded_up()
    {
        Assert.AreEqual(15, MapCatalog.GoldFor(10, true));
        Assert.AreEqual(2, MapCatalog.GoldFor(1, true));
        Assert.AreEqual(0, MapCatalog.GoldFor(0, true));
        Assert.AreEqual(10, MapCatalog.GoldFor(10, false));
    }

    [Test]
    public void Popup_lists_bonus_and_price()
    {
        Assert.AreEqual(1, MapCatalog.BonusLines("Badlands").Count); Assert.AreEqual(2, MapCatalog.DebuffLines("Badlands").Count);
        Assert.AreEqual(1, MapCatalog.BonusLines("Dreadwood").Count); Assert.AreEqual(3, MapCatalog.DebuffLines("Dreadwood").Count);
        Assert.AreEqual(0, MapCatalog.BonusLines("Heartlands").Count); Assert.AreEqual(0, MapCatalog.DebuffLines("Heartlands").Count);
        Assert.AreEqual(4, MapCatalog.DebuffLines("TheVoid").Count); // vida/dano + velocidade + sempre noite + eventos
        Assert.AreEqual("Plays a random map. You earn +50% gold", MapCatalog.RandomText());
    }

    [Test]
    public void Resolving_run_map()
    {
        Assert.AreEqual("Badlands", MapCatalog.ResolveRunMap("Badlands", 0.9f, out bool r1)); Assert.IsFalse(r1, "mapa escolhido nunca é Random");
        Assert.AreEqual("Heartlands", MapCatalog.ResolveRunMap("Random", 0f, out bool r2)); Assert.IsTrue(r2);
        Assert.AreEqual("Heartlands", MapCatalog.ResolveRunMap(null, 0.5f, out bool r3)); Assert.IsFalse(r3);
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

    // 2026-12-23 — feedback: dificuldade sobe mapa a mapa (Heartlands fica igual).
    [Test]
    public void Maps_get_harder_in_order()
    {
        for (int i = 1; i < MapCatalog.Maps.Length; i++)
        {
            var a = MapCatalog.ModifiersOf(MapCatalog.Maps[i - 1]); var b = MapCatalog.ModifiersOf(MapCatalog.Maps[i]);
            Assert.Greater(b.monsterHealth, a.monsterHealth, MapCatalog.Maps[i]);
            Assert.Greater(b.monsterDamage, a.monsterDamage, MapCatalog.Maps[i]);
        }
    }
}
