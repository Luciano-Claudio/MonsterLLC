using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Toggle do Auto Play no painel de Skills (durante a partida). Liga/desliga DisplayOption.AutoPlay,
// que o HeroController lê a cada frame — vale na hora e fica salvo entre partidas.
[RequireComponent(typeof(Toggle))]
public class AutoPlayToggle : MonoBehaviour
{
    [SerializeField] private TMP_Text label; // "On"/"Off" — vazio = procura o filho "Label"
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
        DisplaySettings.Set(DisplayOption.AutoPlay, on ? 1f : 0f);
        SetLabel(on);
    }

    private void Refresh()
    {
        bool on = DisplaySettings.GetInt(DisplayOption.AutoPlay) == 1;
        toggle.SetIsOnWithoutNotify(on);
        SetLabel(on);
    }

    private void SetLabel(bool on)
    {
        if (label != null) label.text = AutoPlayRules.ToggleLabel(on);
    }
}
