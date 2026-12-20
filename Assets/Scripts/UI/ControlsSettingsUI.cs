using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// 2026-12-04 — aba Settings > Controls (Main_Menu e _TestScene). Adicionado sozinho pelo SettingsTabsUI.
// Cada linha da tabela (nome do GameObject, ver ControlRules.Rows) tem a célula "Input1" (teclado/mouse) e
// "Input1 (1)" (controle). Clicar numa célula abre a caixa "aperte uma tecla" no centro da tela; a tecla
// apertada vira a nova daquela ação (Esc cancela). Tecla já usada por outra ação no mesmo dispositivo: as duas
// trocam. Salva pelo PlayerControlsFactory (vale na hora pra todas as cópias de controles do jogo).
public class ControlsSettingsUI : MonoBehaviour
{
    private class Cell
    {
        public ControlRow row;
        public string group;
        public Button button;
        public TMP_Text label;
    }

    private readonly List<Cell> cells = new();
    private PlayerControls edit; // cópia própria, sempre desligada (rebind exige ação desligada)
    private InputActionRebindingExtensions.RebindingOperation operation;
    private Coroutine captureRoutine;
    private EventSystem pausedEventSystem;
    private bool built;

    private void Build()
    {
        if (built) return;
        built = true;

        edit = new PlayerControls();
        PlayerControlsFactory.Apply(edit.asset);

        Transform content = FindDeep(transform, ControlRules.Rows[0].row)?.parent;
        if (content == null) { Debug.LogWarning("[ControlsSettingsUI] Linhas da tabela não encontradas.", this); return; }

        foreach (var row in ControlRules.Rows)
        {
            var rowT = content.Find(row.row);
            if (rowT == null) { Debug.LogWarning($"[ControlsSettingsUI] Linha '{row.row}' não existe na tabela.", this); continue; }
            AddCell(rowT, row, ControlRules.KeyboardColumn, ControlRules.KeyboardGroup);
            AddCell(rowT, row, ControlRules.GamepadColumn, ControlRules.GamepadGroup);
        }

        var reset = content.Find("Reset_Default")?.GetComponent<Button>();
        if (reset != null) reset.onClick.AddListener(() => { if (!RebindCapture.IsBlocking) PlayerControlsFactory.ResetDefaults(); });
    }

    private void AddCell(Transform rowT, ControlRow row, string column, string group)
    {
        var t = rowT.Find(column);
        if (t == null) return;
        var cell = new Cell { row = row, group = group, button = t.GetComponent<Button>(), label = t.GetComponentInChildren<TMP_Text>(true) };
        bool clickable = group == ControlRules.KeyboardGroup || row.gamepadRebindable;
        if (cell.button != null)
        {
            cell.button.interactable = clickable; // movimento no controle é o analógico — não vira botão
            if (clickable) cell.button.onClick.AddListener(() => StartCapture(cell));
        }
        cells.Add(cell);
    }

    private void OnEnable()
    {
        Build();
        PlayerControlsFactory.Changed += OnBindingsChanged;
        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        RefreshWhenLocaleReady();
    }

    // O seletor de idioma fica nesta mesma janela: os nomes dos botões acompanham a troca.
    private void HandleLocaleChanged(UnityEngine.Localization.Locale _) => RefreshWhenLocaleReady();

    private void RefreshWhenLocaleReady()
    {
        Refresh();
        var init = UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation;
        if (!init.IsDone) init.Completed += _ => { if (this != null && isActiveAndEnabled) Refresh(); };
    }

    private void OnDisable()
    {
        PlayerControlsFactory.Changed -= OnBindingsChanged;
        UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        CancelCapture();
    }

    private void OnDestroy()
    {
        edit?.Dispose();
        edit = null;
    }

    private void OnBindingsChanged()
    {
        if (edit != null) PlayerControlsFactory.Apply(edit.asset);
        Refresh();
    }

    private void Refresh()
    {
        if (edit == null) return;
        foreach (var c in cells)
            if (c.label != null) c.label.text = Label(edit.asset, c.row, c.group);
    }

    // ---------- regras (públicas pra eval) ----------

    public static int BindingIndex(InputAction action, ControlRow row, string group)
    {
        var bindings = action.bindings;
        for (int i = 0; i < bindings.Count; i++)
        {
            var b = bindings[i];
            if (b.isComposite) continue;
            if (row.part != null && group == ControlRules.KeyboardGroup)
            {
                if (b.isPartOfComposite && b.name == row.part) return i;
                continue;
            }
            if (!b.isPartOfComposite && b.groups != null && b.groups.Contains(group)) return i;
        }
        return -1;
    }

    public static string Label(InputActionAsset asset, ControlRow row, string group)
    {
        var action = asset.FindAction(row.action);
        int i = action != null ? BindingIndex(action, row, group) : -1;
        if (i < 0) return "-";
        string path = action.bindings[i].effectivePath;
        return ControlRules.KeyLabel(path, Loc.Ui) ?? Readable(path);
    }

    private static string Readable(string path)
    {
        if (string.IsNullOrEmpty(path)) return "-";
        string text = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        return path.StartsWith("<Mouse>") ? "Mouse " + text : text;
    }

    // Grava newPath na linha; se outra linha do mesmo dispositivo já usava newPath, ela fica com a tecla antiga.
    public static void AssignWithSwap(InputActionAsset asset, ControlRow row, string group, string newPath)
    {
        var action = asset.FindAction(row.action);
        int index = BindingIndex(action, row, group);
        if (index < 0) return;
        string oldPath = action.bindings[index].effectivePath;
        if (oldPath == newPath) return;

        foreach (var other in ControlRules.Rows)
        {
            if (other == row) continue;
            var otherAction = asset.FindAction(other.action);
            int otherIndex = otherAction != null ? BindingIndex(otherAction, other, group) : -1;
            if (otherIndex < 0) continue;
            if (otherAction.bindings[otherIndex].effectivePath == newPath)
                otherAction.ApplyBindingOverride(otherIndex, oldPath);
        }
        action.ApplyBindingOverride(index, newPath);
    }

    // ---------- captura ----------

    private void StartCapture(Cell cell)
    {
        if (RebindCapture.IsBlocking || edit == null) return;
        captureRoutine = StartCoroutine(Capture(cell));
    }

    private IEnumerator Capture(Cell cell)
    {
        RebindCapture.Begin();
        // Sem UI durante a captura: Enter/A não reabrem a caixa, setas não navegam, clique não aperta botão atrás.
        pausedEventSystem = EventSystem.current;
        if (pausedEventSystem != null) pausedEventSystem.enabled = false;

        string actionName = Loc.Ui("settings.controls." + cell.row.row.ToLowerInvariant(), cell.row.row.Replace('_', ' '));
        bool keyboard = cell.group == ControlRules.KeyboardGroup;
        PopupController.Instance?.ShowModal(actionName.ToUpperInvariant(),
            Loc.Ui(keyboard ? UiStrings.ControlsPressKey : UiStrings.ControlsPressButton));

        yield return WaitAllReleased(); // o clique/A que abriu a caixa não pode virar a tecla nova

        var action = edit.asset.FindAction(cell.row.action);
        int index = BindingIndex(action, cell.row, cell.group);
        bool finished = false;

        var op = action.PerformInteractiveRebinding(index)
            .WithCancelingThrough("<Keyboard>/escape")
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithControlsExcluding("<Mouse>/scroll/*")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithControlsExcluding("<Gamepad>/leftStick")
            .WithControlsExcluding("<Gamepad>/leftStick/*")
            .WithControlsExcluding("<Gamepad>/rightStick")
            .WithControlsExcluding("<Gamepad>/rightStick/*")
            .OnMatchWaitForAnother(0.05f);
        // Setinhas são fixas no movimento (ControlRules.LockedKeys): apertar uma durante a captura é ignorado.
        foreach (var locked in ControlRules.LockedKeys) op.WithControlsExcluding(locked);
        if (keyboard) op.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
        else op.WithControlsHavingToMatchPath("<Gamepad>");

        string chosen = null;
        op.OnApplyBinding((o, path) => chosen = path); // a troca (com swap) é feita por nós, não pelo rebind
        op.OnComplete(_ => finished = true);
        op.OnCancel(_ => finished = true);
        operation = op;
        op.Start();

        while (!finished) yield return null;
        op.Dispose();
        operation = null;

        if (chosen != null)
        {
            AssignWithSwap(edit.asset, cell.row, cell.group, chosen);
            PlayerControlsFactory.Save(edit.asset); // dispara Changed -> Refresh
        }
        PopupController.Instance?.Hide();

        yield return WaitAllReleased(); // soltar o Esc/botão escolhido antes de devolver a UI
        FinishCapture();
    }

    private void CancelCapture()
    {
        if (captureRoutine != null) StopCoroutine(captureRoutine);
        captureRoutine = null;
        if (operation != null) { operation.Cancel(); operation.Dispose(); operation = null; }
        if (RebindCapture.Active) { PopupController.Instance?.Hide(); FinishCapture(); }
    }

    private void FinishCapture()
    {
        if (pausedEventSystem != null) pausedEventSystem.enabled = true;
        pausedEventSystem = null;
        captureRoutine = null;
        RebindCapture.End();
    }

    private static IEnumerator WaitAllReleased()
    {
        yield return null;
        while (AnyHeld()) yield return null;
    }

    private static bool AnyHeld()
    {
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed)) return true;
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.isPressed) return true;
        foreach (var pad in Gamepad.all)
            foreach (var control in pad.allControls)
                if (control is ButtonControl b && !b.synthetic && b.isPressed) return true;
        return false;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
