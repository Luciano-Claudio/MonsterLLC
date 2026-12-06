using UnityEngine;
using UnityEngine.UI;

// Toggle de auto-ataque no painel de Skills (durante a partida). Liga/desliga DisplayOption.AutoAttack,
// que o HeroController lê a cada frame — vale na hora e fica salvo entre partidas.
[RequireComponent(typeof(Toggle))]
public class AutoAttackToggle : MonoBehaviour
{
    private Toggle toggle;

    private void Awake() => toggle = GetComponent<Toggle>();

    private void OnEnable()
    {
        toggle.SetIsOnWithoutNotify(DisplaySettings.GetInt(DisplayOption.AutoAttack) == 1);
        toggle.onValueChanged.AddListener(OnChanged);
        DisplaySettings.Changed += Refresh;
    }

    private void OnDisable()
    {
        toggle.onValueChanged.RemoveListener(OnChanged);
        DisplaySettings.Changed -= Refresh;
    }

    private void OnChanged(bool on) => DisplaySettings.Set(DisplayOption.AutoAttack, on ? 1f : 0f);

    private void Refresh() => toggle.SetIsOnWithoutNotify(DisplaySettings.GetInt(DisplayOption.AutoAttack) == 1);
}
