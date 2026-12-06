using NUnit.Framework;

// Clique em cima da UI (toggle do Auto Play, botões da HUD...) não pode virar ataque do herói.
public class UiClickGuardTests
{
    [Test] public void Mouse_click_on_ui_is_blocked() => Assert.IsTrue(UiClickGuard.BlocksGameplay(pressedWithPointer: true, pointerOverUi: true));
    [Test] public void Mouse_click_on_world_attacks() => Assert.IsFalse(UiClickGuard.BlocksGameplay(pressedWithPointer: true, pointerOverUi: false));
    [Test] public void Gamepad_or_key_is_never_blocked_by_the_cursor() => Assert.IsFalse(UiClickGuard.BlocksGameplay(pressedWithPointer: false, pointerOverUi: true));
    [Test] public void Toggle_label_reads_on_and_off()
    {
        Assert.AreEqual("On", AutoPlayRules.ToggleLabel(true));
        Assert.AreEqual("Off", AutoPlayRules.ToggleLabel(false));
    }

    // Painel invisível do tamanho da tela (ex.: UI_On_Game com Image alpha 0) não conta como UI.
    [Test] public void Invisible_panel_is_not_ui() => Assert.IsFalse(UiClickGuard.CountsAsUi(isInteractive: false, alpha: 0f));
    [Test] public void Visible_panel_is_ui() => Assert.IsTrue(UiClickGuard.CountsAsUi(isInteractive: false, alpha: 1f));
    [Test] public void Interactive_element_is_ui_even_if_transparent() => Assert.IsTrue(UiClickGuard.CountsAsUi(isInteractive: true, alpha: 0f));
}
