using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Balanceamento ×10 (2026-12-10): dano e vida base dos prefabs dos heróis (spec, seção 5 + decisões do usuário).
public class HeroBaseStatsTests
{
    [TestCase("Barbarian/Barbarian", 40f, 600f)]
    [TestCase("Ranger/Ranger", 30f, 300f)]
    [TestCase("Mage/Mage", 40f, 240f)]
    [TestCase("Rogue/Rogue", 40f, 280f)]
    [TestCase("Druid/Druid", 40f, 360f)]
    // Inativos: só ×10.
    [TestCase("Assassin/Assassin", 50f, 280f)]
    [TestCase("Blood_Mage/BloodMage", 40f, 260f)]
    [TestCase("Cleric/Cleric", 30f, 320f)]
    [TestCase("Gunslinger/Gunslinger", 40f, 300f)]
    [TestCase("Paladin/Paladin", 30f, 500f)]
    public void Hero_prefab_has_x10_base_stats(string path, float damage, float maxHealth)
    {
        var hero = HeroObject(path);
        Assert.AreEqual(damage, hero.FindProperty("stats.damage").floatValue, 0.001f, "dano");
        Assert.AreEqual(maxHealth, hero.FindProperty("stats.maxHealth").floatValue, 0.001f, "vida máxima");
        Assert.AreEqual(maxHealth, hero.FindProperty("stats.health").floatValue, 0.001f, "vida inicial");
    }

    // O hover da tela de herói (HeroDisplayTable) mostra o dano e a vida do prefab — nada de número à parte.
    [TestCase("Barbarian", "Barbarian/Barbarian")]
    [TestCase("Ranger", "Ranger/Ranger")]
    [TestCase("Mage", "Mage/Mage")]
    [TestCase("Rogue", "Rogue/Rogue")]
    [TestCase("Druid", "Druid/Druid")]
    [TestCase("Assassin", "Assassin/Assassin")]
    [TestCase("BloodMage", "Blood_Mage/BloodMage")]
    [TestCase("Cleric", "Cleric/Cleric")]
    [TestCase("Gunslinger", "Gunslinger/Gunslinger")]
    [TestCase("Paladin", "Paladin/Paladin")]
    public void Hero_screen_shows_prefab_stats(string key, string path)
    {
        var table = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/HeroDisplayTable.asset"));
        var heroes = table.FindProperty("heroes");
        var hero = HeroObject(path);
        for (int i = 0; i < heroes.arraySize; i++)
        {
            var e = heroes.GetArrayElementAtIndex(i);
            if (e.FindPropertyRelative("heroKey").stringValue != key) continue;
            Assert.AreEqual(hero.FindProperty("stats.maxHealth").floatValue, e.FindPropertyRelative("baseHp").intValue, 0.001f, "vida");
            Assert.AreEqual(hero.FindProperty("stats.damage").floatValue, e.FindPropertyRelative("baseDamage").floatValue, 0.001f, "dano");
            return;
        }
        Assert.Fail("sem entrada " + key);
    }

    [Test]
    public void Druid_starts_with_two_vines()
    {
        Assert.AreEqual(2, HeroObject("Druid/Druid").FindProperty("vineCount").intValue);
    }

    // O HeroController mora no Assembly-CSharp (fora do alcance deste asmdef): acha o componente pelo campo.
    private static SerializedObject HeroObject(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Heros/{path}.prefab");
        Assert.IsNotNull(prefab, path);
        foreach (var mb in prefab.GetComponents<MonoBehaviour>())
        {
            var so = new SerializedObject(mb);
            if (so.FindProperty("stats.maxHealth") != null) return so;
        }
        Assert.Fail("sem HeroController em " + path);
        return null;
    }
}
