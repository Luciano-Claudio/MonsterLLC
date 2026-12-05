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
}
