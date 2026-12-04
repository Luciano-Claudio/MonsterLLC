using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 2026-12-04 — tema de UI: cada pasta de UI_On_Game é um tema; a troca é pela chave "arquivo/fatia".
public class UIThemeCatalogTests
{
    private readonly List<Object> created = new();
    private UIThemeCatalog catalog;

    private Sprite MakeSprite(string file, string slice)
    {
        var tex = new Texture2D(4, 4) { name = file };
        var s = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.zero);
        s.name = slice;
        created.Add(tex); created.Add(s);
        return s;
    }

    private UIThemeCatalog.Theme Theme(string name, params Sprite[] sprites) =>
        new UIThemeCatalog.Theme { name = name, sprites = new List<Sprite>(sprites) };

    [SetUp]
    public void Build()
    {
        catalog = ScriptableObject.CreateInstance<UIThemeCatalog>();
        created.Add(catalog);
    }

    [TearDown]
    public void Clean()
    {
        foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
        created.Clear();
    }

    [Test]
    public void Key_is_file_and_slice()
    {
        Assert.AreEqual("UI_Buttons_Painel/UI_Buttons_Painel_30", UIThemeCatalog.KeyFor(MakeSprite("UI_Buttons_Painel", "UI_Buttons_Painel_30")));
        Assert.IsNull(UIThemeCatalog.KeyFor(null));
    }

    [Test]
    public void Resolve_unknown_falls_back_to_Classic()
    {
        catalog.themes = new List<UIThemeCatalog.Theme> { Theme("Classic"), Theme("Gold") };
        Assert.AreEqual("Gold", catalog.Resolve("Gold"));
        Assert.AreEqual("Classic", catalog.Resolve("Ruby"), "pasta apagada volta pro padrão");
        Assert.AreEqual("Classic", catalog.Resolve(""));
        Assert.AreEqual("Classic", catalog.Resolve(null));
    }

    [Test]
    public void Swap_finds_same_slice_in_other_theme_from_any_theme()
    {
        var classic = MakeSprite("Time_Bar", "Time_Bar_1");
        var gold = MakeSprite("Time_Bar", "Time_Bar_1");
        var silver = MakeSprite("Time_Bar", "Time_Bar_1");
        catalog.themes = new List<UIThemeCatalog.Theme> { Theme("Classic", classic), Theme("Gold", gold), Theme("Silver", silver) };
        Assert.AreSame(gold, catalog.Swap(classic, "Gold"));
        Assert.AreSame(silver, catalog.Swap(gold, "Silver"), "Gold → Silver direto, sem passar pelo Classic");
        Assert.AreSame(classic, catalog.Swap(silver, "Classic"));
    }

    [Test]
    public void Swap_keeps_sprite_when_slice_missing()
    {
        var classic = MakeSprite("Time_Bar", "Time_Bar_1");
        catalog.themes = new List<UIThemeCatalog.Theme> { Theme("Classic", classic), Theme("Gold") };
        Assert.AreSame(classic, catalog.Swap(classic, "Gold"));
    }

    [Test]
    public void Non_theme_sprite_is_left_alone()
    {
        var classic = MakeSprite("Time_Bar", "Time_Bar_1");
        var heroIcon = MakeSprite("Icons", "Icons_91");
        catalog.themes = new List<UIThemeCatalog.Theme> { Theme("Classic", classic), Theme("Gold", MakeSprite("Time_Bar", "Time_Bar_1")) };
        Assert.IsFalse(catalog.IsThemed(heroIcon));
        Assert.AreSame(heroIcon, catalog.Swap(heroIcon, "Gold"));
        Assert.IsNull(catalog.Swap(null, "Gold"));
    }

    [Test]
    public void Theme_names_follow_catalog_order()
    {
        catalog.themes = new List<UIThemeCatalog.Theme> { Theme("Classic"), Theme("Crystal"), Theme("Gold") };
        CollectionAssert.AreEqual(new[] { "Classic", "Crystal", "Gold" }, catalog.ThemeNames);
        Assert.IsTrue(catalog.Has("Crystal"));
        Assert.IsFalse(catalog.Has("Ruby"));
    }
}
