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

    // Textos que o usuário escreveu na tabela pra cada botão do controle.
    private static readonly Dictionary<string, string> GamepadLabels = new()
    {
        { "buttonSouth", "Bottom Action, Sony Cross, Xbox A, Nintendo B" },
        { "buttonNorth", "Top Action, Sony Triangle, Xbox Y, Nintendo X" },
        { "buttonEast", "Right Action, Sony Circle, Xbox B, Nintendo A" },
        { "buttonWest", "Left Action, Sony Square, Xbox X, Nintendo Y" },
        { "start", "Start, Xbox Menu, Nintendo +" },
        { "select", "Back, Sony Select, Xbox Back, Nintendo -" },
        { "leftShoulder", "Left Shoulder, Sony L1, Xbox LB" },
        { "rightShoulder", "Right Shoulder, Sony R1, Xbox RB" },
        { "leftTrigger", "Left Trigger, Sony L2, Xbox LT" },
        { "rightTrigger", "Right Trigger, Sony R2, Xbox RT" },
        { "leftStickPress", "Left Stick Press, Sony L3, Xbox LS" },
        { "rightStickPress", "Right Stick Press, Sony R3, Xbox RS" },
        { "dpad/up", "D-Pad Up" },
        { "dpad/down", "D-Pad Down" },
        { "dpad/left", "D-Pad Left" },
        { "dpad/right", "D-Pad Right" },
        { "leftStick", "Left Stick" },
        { "rightStick", "Right Stick" },
    };

    // "<Gamepad>/buttonSouth" -> texto da tabela; caminho que não é de controle -> null.
    public static string GamepadLabel(string path)
    {
        if (string.IsNullOrEmpty(path) || !path.StartsWith("<Gamepad>/")) return null;
        return GamepadLabels.TryGetValue(path.Substring("<Gamepad>/".Length), out var label) ? label : null;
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
