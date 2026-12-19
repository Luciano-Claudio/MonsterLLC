using UnityEngine;
using UnityEngine.UI;

// Toggle "Tutorial" da tela de mapas (docs/superpowers/specs/2026-12-18-tutorial-design.md): liga/desliga o
// tutorial das próximas runs e o jogo lembra (TutorialPrefs). Vem ligado na primeira vez.
[RequireComponent(typeof(Toggle))]
public class TutorialToggleUI : MonoBehaviour
{
    private Toggle toggle;

    private void Awake() => toggle = GetComponent<Toggle>();

    private void OnEnable()
    {
        toggle.SetIsOnWithoutNotify(TutorialPrefs.Enabled);
        toggle.onValueChanged.AddListener(OnChanged);
    }

    private void OnDisable() => toggle.onValueChanged.RemoveListener(OnChanged);

    private static void OnChanged(bool on) => TutorialPrefs.Enabled = on;
}
