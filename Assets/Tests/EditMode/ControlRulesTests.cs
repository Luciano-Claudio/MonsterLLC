using NUnit.Framework;
using UnityEngine;

// 2026-12-04 — aba Controls: cada linha da tabela é uma ação do PlayerControls; coluna Input2 = controle.
public class ControlRulesTests
{
    [Test]
    public void Rows_map_to_actions()
    {
        Assert.AreEqual("Attack", ControlRules.Find("Primary_Attack").action);
        Assert.AreEqual("SecondaryAbility", ControlRules.Find("Survival_Skill").action);
        Assert.AreEqual("Pause", ControlRules.Find("Menu").action);
        var up = ControlRules.Find("Move_UP");
        Assert.AreEqual("Move", up.action);
        Assert.AreEqual("up", up.part);
        Assert.IsFalse(up.gamepadRebindable, "analógico não vira botão");
        Assert.IsTrue(ControlRules.Find("Interact").gamepadRebindable);
    }

    [Test]
    public void Removed_rows_do_not_exist()
    {
        Assert.IsNull(ControlRules.Find("Open_Inventory"));
        Assert.IsNull(ControlRules.Find("Pick_Up_Magnet"));
        Assert.AreEqual(9, ControlRules.Rows.Count);
    }

    [Test]
    public void Key_labels_are_short_and_translatable()
    {
        Assert.AreEqual("A / Cross", ControlRules.KeyLabel("<Gamepad>/buttonSouth"));
        Assert.AreEqual("Menu / Options", ControlRules.KeyLabel("<Gamepad>/start"));
        Assert.AreEqual("Left Click", ControlRules.KeyLabel("<Mouse>/leftButton"));
        Assert.AreEqual("ui.key.cross", ControlRules.KeyLabel("<Gamepad>/buttonSouth", s => s.Key), "passa pelo tradutor");
        Assert.IsNull(ControlRules.KeyLabel("<Keyboard>/e"));
        Assert.IsNull(ControlRules.KeyLabel(null));
    }

    [Test]
    public void Aim_uses_right_stick_first()
    {
        var dir = TwinStickAim.Resolve(new Vector2(0f, 0.9f), new Vector2(1f, 0f), 0.25f, Vector2.left);
        Assert.AreEqual(Vector2.up, dir);
    }

    [Test]
    public void Aim_follows_movement_when_stick_is_idle()
    {
        var dir = TwinStickAim.Resolve(new Vector2(0.1f, 0f), new Vector2(0f, -1f), 0.25f, Vector2.left);
        Assert.AreEqual(Vector2.down, dir);
    }

    [Test]
    public void Aim_keeps_last_when_everything_is_idle()
    {
        var dir = TwinStickAim.Resolve(Vector2.zero, Vector2.zero, 0.25f, Vector2.left);
        Assert.AreEqual(Vector2.left, dir);
    }

    [Test]
    public void Aim_is_normalized()
    {
        var dir = TwinStickAim.Resolve(new Vector2(0.5f, 0.5f), Vector2.zero, 0.25f, Vector2.left);
        Assert.AreEqual(1f, dir.magnitude, 1e-4f);
    }

    // Setinhas (2026-12-11, pedido do usuário): sempre movem o herói, junto com o WASD; não podem ir para outra ação.
    [Test]
    public void Arrow_keys_are_locked()
    {
        Assert.IsTrue(ControlRules.IsLockedKey("<Keyboard>/upArrow"));
        Assert.IsTrue(ControlRules.IsLockedKey("<Keyboard>/leftArrow"));
        Assert.IsTrue(ControlRules.IsLockedKey("<Keyboard>/downArrow"));
        Assert.IsTrue(ControlRules.IsLockedKey("<Keyboard>/rightArrow"));
        Assert.IsFalse(ControlRules.IsLockedKey("<Keyboard>/w"));
        Assert.IsFalse(ControlRules.IsLockedKey("<Gamepad>/dpad/up"));
        Assert.IsFalse(ControlRules.IsLockedKey(null));
        Assert.AreEqual(4, ControlRules.LockedKeys.Count);
    }
}
