using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 2026-12-04 — controle (gamepad) nos menus. O EventSystem já navega com analógico/direcional e confirma com A,
// mas só se algum botão estiver SELECIONADO — e com mouse nada fica selecionado. Este runner: quando o jogador mexe
// no controle numa tela de menu (main menu, pausa, cartas, fim de run) sem seleção válida, seleciona o 1º botão
// ativo e interagível do canvas mais alto. Durante o jogo (herói vivo e jogo rodando) não mexe em nada: A é ataque.
// B = voltar fica nos próprios menus (BackPressedThisFrame).
public static class GamepadMenuSupport
{
    private class Runner : MonoBehaviour
    {
        private void Update() => Tick();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        var go = new GameObject("[GamepadMenuSupport]") { hideFlags = HideFlags.HideAndDontSave };
        Object.DontDestroyOnLoad(go);
        go.AddComponent<Runner>();
    }

    // B (botão da direita) apertado agora — ignorado enquanto a aba Controls espera uma tecla.
    public static bool BackPressedThisFrame =>
        Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame && !RebindCapture.IsBlocking;

    private static bool InMenu => HeroController.Instance == null || !GameplayGate.IsActive;

    private static void Tick()
    {
        var pad = Gamepad.current;
        var events = EventSystem.current;
        if (pad == null || events == null || !events.isActiveAndEnabled || RebindCapture.IsBlocking || !InMenu) return;

        bool used = pad.leftStick.ReadValue().magnitude > 0.5f || pad.dpad.ReadValue().sqrMagnitude > 0.25f
                    || pad.buttonSouth.wasPressedThisFrame;
        if (!used) return;

        var current = events.currentSelectedGameObject;
        if (current != null && current.activeInHierarchy)
        {
            var sel = current.GetComponent<Selectable>();
            if (sel == null || sel.IsInteractable()) return;
        }

        var best = FirstSelectable();
        if (best != null) events.SetSelectedGameObject(best.gameObject);
    }

    // Canvas de maior sortingOrder primeiro; dentro dele, o botão mais acima (e mais à esquerda).
    public static Selectable FirstSelectable()
    {
        Selectable best = null;
        int bestOrder = int.MinValue;
        Vector3 bestPos = default;
        foreach (var s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.IsActive() || !s.IsInteractable() || s.navigation.mode == Navigation.Mode.None) continue;
            var canvas = s.GetComponentInParent<Canvas>();
            int order = canvas != null ? canvas.rootCanvas.sortingOrder : 0;
            Vector3 pos = s.transform.position;
            bool better = best == null || order > bestOrder
                          || (order == bestOrder && (pos.y > bestPos.y + 1f || (Mathf.Abs(pos.y - bestPos.y) <= 1f && pos.x < bestPos.x)));
            if (!better) continue;
            best = s; bestOrder = order; bestPos = pos;
        }
        return best;
    }
}
