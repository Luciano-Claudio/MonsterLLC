using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Toggles do Auto Play no painel de Skills (durante a partida): um por habilidade (Ataque, Ult, Shift —
// campo option). O HeroController lê a cada frame, então vale na hora; sempre começa ligado ao abrir o jogo.
[RequireComponent(typeof(Toggle))]
public class AutoPlayToggle : MonoBehaviour
{
    [SerializeField] private DisplayOption option = DisplayOption.AutoAttack;
    [SerializeField] private TMP_Text label; // "On"/"Off" — vazio = procura o filho "Label"
    // false = o Label mostra o nome fixo da habilidade ("Ataque"/"Ult"/"Shift") e o estado fica só no check.
    [SerializeField] private bool showOnOff = true;
    private Toggle toggle;

    private void Awake()
    {
        toggle = GetComponent<Toggle>();
        if (label == null) label = transform.Find("Label")?.GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        Refresh();
        toggle.onValueChanged.AddListener(OnChanged);
        DisplaySettings.Changed += Refresh;
    }

    private void OnDisable()
    {
        toggle.onValueChanged.RemoveListener(OnChanged);
        DisplaySettings.Changed -= Refresh;
    }

    private void OnChanged(bool on)
    {
        DisplaySettings.Set(option, on ? 1f : 0f);
        SetLabel(on);
    }

    private void Refresh()
    {
        bool on = DisplaySettings.GetInt(option) == 1;
        toggle.SetIsOnWithoutNotify(on);
        SetLabel(on);
    }

    private void SetLabel(bool on)
    {
        if (showOnOff && label != null) label.text = AutoPlayRules.ToggleLabel(on, Loc.Ui);
    }
}
