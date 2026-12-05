using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 2026-12-04 — ícone de tecla que acompanha a aba Controls. Fica nos ícones do HUD de Skills
// (Primary_Attack/Left_Button_Mouse, Shift/Shift_Button, Ultimate/Right_Button_Mouse) e no Icon_E do
// InteractPromptCanvas. Mostra a tecla de teclado/mouse da ação: mouse esquerdo/direito = sprite do mouse
// (texto desligado); tecla curta = tecla pequena com texto; Shift/Ctrl/Space... = tecla grande com texto.
[RequireComponent(typeof(Image))]
public class KeyBindingIcon : MonoBehaviour
{
    [Tooltip("Ação do PlayerControls: Attack, Ultimate, SecondaryAbility ou Interact.")]
    [SerializeField] private string action = "Attack";

    [Header("Sprites")]
    [SerializeField] private Sprite smallKey;   // Keyboard_Key_1
    [SerializeField] private Sprite bigKey;     // Keyboard_Key_0
    [SerializeField] private Sprite mouseLeft;  // Mouse_0
    [SerializeField] private Sprite mouseRight; // Mouse_1

    [Header("Escala (pedido do usuário: mouse 0.3, tecla 0.4; no Icon_E do InteractPromptCanvas, ÷10)")]
    [SerializeField] private float mouseScale = 0.3f;
    [SerializeField] private float keyScale = 0.4f;

    // Uma cópia só (nunca ligada) pra ler as teclas; a fábrica atualiza ela quando o jogador troca uma tecla.
    private static PlayerControls reader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { reader?.Dispose(); reader = null; }

    private Image image;
    private TMP_Text label;

    private void Awake()
    {
        image = GetComponent<Image>();
        label = GetComponentInChildren<TMP_Text>(true);
    }

    private void OnEnable()
    {
        PlayerControlsFactory.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => PlayerControlsFactory.Changed -= Refresh;

    public void Refresh()
    {
        reader ??= PlayerControlsFactory.Create();
        string path = CurrentPath(reader.asset, action);
        string readable = string.IsNullOrEmpty(path) ? null
            : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        var icon = KeyIconRules.Resolve(path, readable);

        Sprite sprite = icon.kind switch
        {
            KeyIconKind.MouseLeft => mouseLeft,
            KeyIconKind.MouseRight => mouseRight,
            KeyIconKind.SmallKey => smallKey,
            _ => bigKey,
        };
        if (image != null && sprite != null) image.sprite = sprite;
        bool mouse = icon.kind == KeyIconKind.MouseLeft || icon.kind == KeyIconKind.MouseRight;
        float scale = mouse ? mouseScale : keyScale;
        transform.localScale = new Vector3(scale, scale, scale);

        if (label != null)
        {
            bool showText = icon.text != null;
            label.gameObject.SetActive(showText);
            if (showText) label.text = icon.text;
        }
    }

    // Binding de teclado/mouse (grupo Keyboard&Mouse) da ação, já com a troca do jogador.
    public static string CurrentPath(InputActionAsset asset, string actionName)
    {
        var inputAction = asset.FindAction(actionName);
        if (inputAction == null) return null;
        var row = new ControlRow { row = actionName, action = actionName };
        int index = ControlsSettingsUI.BindingIndex(inputAction, row, ControlRules.KeyboardGroup);
        return index >= 0 ? inputAction.bindings[index].effectivePath : null;
    }
}
