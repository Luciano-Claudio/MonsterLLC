using System.Collections.Generic;

// 2026-12-04 — ícone da tecla no HUD (Skills: Primary_Attack/Shift/Ultimate) e no aviso de interação (Icon_E).
// Botão esquerdo/direito do mouse têm sprite próprio (sem texto); o resto é uma tecla com texto:
// tecla pequena (Keyboard_Key_1) pra texto curto (letra, número, F1), tecla grande (Keyboard_Key_0) pra
// Shift, Ctrl, Space, Tab...
public enum KeyIconKind { MouseLeft, MouseRight, SmallKey, BigKey }

public struct KeyIcon
{
    public KeyIconKind kind;
    public string text; // null nos ícones de mouse
}

public static class KeyIconRules
{
    public const int SmallKeyMaxChars = 2;

    private static readonly Dictionary<string, string> Names = new()
    {
        { "leftShift", "Shift" }, { "rightShift", "Shift" },
        { "leftCtrl", "Ctrl" }, { "rightCtrl", "Ctrl" },
        { "leftAlt", "Alt" }, { "rightAlt", "Alt" },
        { "leftMeta", "Win" }, { "rightMeta", "Win" },
        { "space", "Space" }, { "tab", "Tab" }, { "enter", "Enter" }, { "numpadEnter", "Enter" },
        { "escape", "Esc" }, { "backspace", "Back" }, { "capsLock", "Caps" },
        { "delete", "Del" }, { "insert", "Ins" }, { "home", "Home" }, { "end", "End" },
        { "pageUp", "PgUp" }, { "pageDown", "PgDn" },
        { "upArrow", "Up" }, { "downArrow", "Down" }, { "leftArrow", "Left" }, { "rightArrow", "Right" },
        { "contextMenu", "Menu" },
    };

    // path = binding efetivo ("<Keyboard>/leftShift"); readable = nome legível do Input System, usado
    // quando a tecla não está na tabela (ex.: ";" ou "F5").
    public static KeyIcon Resolve(string path, string readable)
    {
        path ??= "";
        if (path == "<Mouse>/leftButton") return new KeyIcon { kind = KeyIconKind.MouseLeft };
        if (path == "<Mouse>/rightButton") return new KeyIcon { kind = KeyIconKind.MouseRight };
        if (path == "<Mouse>/middleButton") return Key("MMB");
        if (path == "<Mouse>/backButton") return Key("M4");
        if (path == "<Mouse>/forwardButton") return Key("M5");

        string control = path.StartsWith("<Keyboard>/") ? path.Substring("<Keyboard>/".Length) : null;
        if (control != null)
        {
            if (Names.TryGetValue(control, out var name)) return Key(name);
            if (control.StartsWith("digit")) return Key(control.Substring("digit".Length));
            if (control.StartsWith("numpad") && control.Length == "numpad".Length + 1) return Key("Num" + control.Substring("numpad".Length));
        }
        return Key(string.IsNullOrEmpty(readable) ? "?" : readable.ToUpperInvariant());
    }

    private static KeyIcon Key(string text) => new KeyIcon
    {
        kind = text.Length <= SmallKeyMaxChars ? KeyIconKind.SmallKey : KeyIconKind.BigKey,
        text = text,
    };
}
