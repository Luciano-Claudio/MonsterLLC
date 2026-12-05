using NUnit.Framework;

// 2026-12-04 — ícone da tecla no HUD de Skills e no Icon_E acompanha a tecla escolhida na aba Controls.
public class KeyIconRulesTests
{
    [Test]
    public void Mouse_buttons_use_their_own_sprite_without_text()
    {
        Assert.AreEqual(KeyIconKind.MouseLeft, KeyIconRules.Resolve("<Mouse>/leftButton", "Left Button").kind);
        var right = KeyIconRules.Resolve("<Mouse>/rightButton", "Right Button");
        Assert.AreEqual(KeyIconKind.MouseRight, right.kind);
        Assert.IsNull(right.text);
    }

    [Test]
    public void Letters_and_digits_use_the_small_key()
    {
        var e = KeyIconRules.Resolve("<Keyboard>/e", "E");
        Assert.AreEqual(KeyIconKind.SmallKey, e.kind);
        Assert.AreEqual("E", e.text);
        var q = KeyIconRules.Resolve("<Keyboard>/q", "q");
        Assert.AreEqual("Q", q.text);
        var one = KeyIconRules.Resolve("<Keyboard>/digit1", "1");
        Assert.AreEqual(KeyIconKind.SmallKey, one.kind);
        Assert.AreEqual("1", one.text);
    }

    [Test]
    public void Long_keys_use_the_big_key_with_short_names()
    {
        var shift = KeyIconRules.Resolve("<Keyboard>/leftShift", "Left Shift");
        Assert.AreEqual(KeyIconKind.BigKey, shift.kind);
        Assert.AreEqual("Shift", shift.text);
        Assert.AreEqual("Ctrl", KeyIconRules.Resolve("<Keyboard>/rightCtrl", "Right Control").text);
        Assert.AreEqual("Space", KeyIconRules.Resolve("<Keyboard>/space", "Space").text);
        Assert.AreEqual(KeyIconKind.BigKey, KeyIconRules.Resolve("<Keyboard>/tab", "Tab").kind);
    }

    [Test]
    public void Unknown_keys_fall_back_to_the_readable_name()
    {
        Assert.AreEqual(KeyIconKind.SmallKey, KeyIconRules.Resolve("<Keyboard>/f5", "F5").kind);
        Assert.AreEqual(KeyIconKind.BigKey, KeyIconRules.Resolve("<Keyboard>/f10", "F10").kind);
        Assert.AreEqual(KeyIconKind.BigKey, KeyIconRules.Resolve("<Mouse>/middleButton", "Middle Button").kind);
    }
}
