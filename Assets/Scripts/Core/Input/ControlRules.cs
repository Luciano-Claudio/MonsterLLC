using System.Collections.Generic;
using UnityEngine;

// 2026-12-04 — aba Settings > Controls. Cada linha da tabela (nome do GameObject) é uma ação do PlayerControls;
// as linhas de movimento são as partes do composto WASD. Coluna "Input1" = teclado/mouse, "Input1 (1)" = controle.
// Open_Inventory e Pick_Up_Magnet saíram do jogo (não existem mais).
public class ControlRow
{
    public string row;
    public string action;
    public string part;              // parte do composto (up/down/left/right) ou null
    public bool gamepadRebindable;   // movimento no controle é o analógico — não vira botão
}

public static class ControlRules
{
    public const string KeyboardGroup = "Keyboard&Mouse";
    public const string GamepadGroup = "Gamepad";
    public const string KeyboardColumn = "Input1";
    public const string GamepadColumn = "Input1 (1)";

    public static readonly IReadOnlyList<ControlRow> Rows = new List<ControlRow>
    {
        new ControlRow { row = "Primary_Attack", action = "Attack", gamepadRebindable = true },
        new ControlRow { row = "Ultimate", action = "Ultimate", gamepadRebindable = true },
        new ControlRow { row = "Survival_Skill", action = "SecondaryAbility", gamepadRebindable = true },
        new ControlRow { row = "Move_UP", action = "Move", part = "up" },
        new ControlRow { row = "Move_DOWN", action = "Move", part = "down" },
        new ControlRow { row = "Move_LEFT", action = "Move", part = "left" },
        new ControlRow { row = "Move_RIGHT", action = "Move", part = "right" },
        new ControlRow { row = "Interact", action = "Interact", gamepadRebindable = true },
        new ControlRow { row = "Menu", action = "Pause", gamepadRebindable = true },
    };

    // Setinhas (2026-12-11, pedido do usuário): fixas no movimento (composite "Arrows" do Move, junto com o WASD).
    // Não aparecem na aba Controls, não podem ser escolhidas para nenhuma ação e override salvo com elas é descartado.
    public static readonly IReadOnlyList<string> LockedKeys = new List<string>
    {
        "<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow",
    };

    public static bool IsLockedKey(string path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        foreach (var k in LockedKeys) if (string.Equals(k, path, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static ControlRow Find(string row)
    {
        foreach (var r in Rows) if (r.row == row) return r;
        return null;
    }

    // Nome de cada botão na aba Controls, traduzido. Controle: curto, Xbox / PlayStation.
    private static readonly Dictionary<string, LocString> Labels = new()
    {
        { "<Gamepad>/buttonSouth", UiStrings.KeyCross },
        { "<Gamepad>/buttonNorth", UiStrings.KeyTriangle },
        { "<Gamepad>/buttonEast", UiStrings.KeyCircle },
        { "<Gamepad>/buttonWest", UiStrings.KeySquare },
        { "<Gamepad>/dpad/up", UiStrings.KeyDpadUp },
        { "<Gamepad>/dpad/down", UiStrings.KeyDpadDown },
        { "<Gamepad>/dpad/left", UiStrings.KeyDpadLeft },
        { "<Gamepad>/dpad/right", UiStrings.KeyDpadRight },
        { "<Gamepad>/leftStick", UiStrings.KeyLeftStick },
        { "<Gamepad>/rightStick", UiStrings.KeyRightStick },
        { "<Mouse>/leftButton", UiStrings.KeyLeftClick },
        { "<Mouse>/rightButton", UiStrings.KeyRightClick },
        { "<Mouse>/middleButton", UiStrings.KeyMiddleClick },
        { "<Keyboard>/space", UiStrings.KeySpace },
        { "<Keyboard>/leftShift", UiStrings.KeyLeftShift },
        { "<Keyboard>/rightShift", UiStrings.KeyRightShift },
        { "<Keyboard>/leftCtrl", UiStrings.KeyLeftCtrl },
        { "<Keyboard>/rightCtrl", UiStrings.KeyRightCtrl },
        { "<Keyboard>/leftAlt", UiStrings.KeyLeftAlt },
        { "<Keyboard>/rightAlt", UiStrings.KeyRightAlt },
    };

    // Siglas iguais em todos os idiomas.
    private static readonly Dictionary<string, string> PlainLabels = new()
    {
        { "<Gamepad>/start", "Menu / Options" },
        { "<Gamepad>/select", "View / Share" },
        { "<Gamepad>/leftShoulder", "LB / L1" },
        { "<Gamepad>/rightShoulder", "RB / R1" },
        { "<Gamepad>/leftTrigger", "LT / L2" },
        { "<Gamepad>/rightTrigger", "RT / R2" },
        { "<Gamepad>/leftStickPress", "LS / L3" },
        { "<Gamepad>/rightStickPress", "RS / R3" },
        { "<Mouse>/backButton", "Mouse 4" },
        { "<Mouse>/forwardButton", "Mouse 5" },
        { "<Keyboard>/escape", "Esc" },
    };

    // "<Gamepad>/buttonSouth" -> "A / Cruz"; tecla sem nome próprio aqui (letras, F1...) -> null.
    public static string KeyLabel(string path, System.Func<LocString, string> tr = null)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (Labels.TryGetValue(path, out var label)) return label.In(tr);
        return PlainLabels.TryGetValue(path, out var plain) ? plain : null;
    }
}

// Mira no controle (twin-stick): analógico direito manda; solto, segue o movimento; tudo parado, mantém a última.
public static class TwinStickAim
{
    public static Vector2 Resolve(Vector2 stick, Vector2 move, float deadzone, Vector2 last)
    {
        if (stick.magnitude > deadzone) return stick.normalized;
        if (move.magnitude > deadzone) return move.normalized;
        return last.sqrMagnitude > 0f ? last.normalized : Vector2.down;
    }
}
