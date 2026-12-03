using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Aba Sound das configurações (pedido do usuário 2026-12-03) — Settings/Sound/{Master,Music,SFX}/{Slider,Value} e
// Settings/Sound/Reset_Default, mesma estrutura no Main_Menu e na _TestScene. Adicionado sozinho pelo SettingsTabsUI;
// acha tudo por nome. Mexer no SFX toca um clique de amostra (o limitador de vozes segura o arrastar).
public class SoundSettingsUI : MonoBehaviour
{
    private Slider[] sliders;
    private TMP_Text[] labels;
    private static readonly string[] Rows = { "Master", "Music", "SFX" };
    private bool refreshing;

    private void Awake()
    {
        sliders = new Slider[Rows.Length];
        labels = new TMP_Text[Rows.Length];
        for (int i = 0; i < Rows.Length; i++)
        {
            var row = transform.Find(Rows[i]);
            if (row == null) continue;
            var s = row.Find("Slider");
            var v = row.Find("Value");
            sliders[i] = s != null ? s.GetComponent<Slider>() : null;
            labels[i] = v != null ? v.GetComponent<TMP_Text>() : null;
            if (sliders[i] == null) continue;
            sliders[i].minValue = 0f;
            sliders[i].maxValue = 1f;
            sliders[i].wholeNumbers = false;
            var channel = (VolumeChannel)i;
            sliders[i].onValueChanged.AddListener(value => OnChanged(channel, value));
        }
        var reset = transform.Find("Reset_Default");
        var button = reset != null ? reset.GetComponent<Button>() : null;
        if (button != null) button.onClick.AddListener(ResetDefaults);
    }

    private void OnEnable() => Refresh();

    private void OnChanged(VolumeChannel channel, float value)
    {
        if (refreshing) return;
        AudioVolumeSettings.Set(channel, value);
        SetLabel((int)channel, value);
        if (channel == VolumeChannel.Sfx || channel == VolumeChannel.Master) Sfx.Play(SoundId.UiClick); // amostra
    }

    private void ResetDefaults()
    {
        AudioVolumeSettings.ResetDefaults();
        Refresh();
    }

    private void Refresh()
    {
        if (sliders == null) return;
        refreshing = true;
        for (int i = 0; i < sliders.Length; i++)
        {
            float v = AudioVolumeSettings.Get((VolumeChannel)i);
            if (sliders[i] != null) sliders[i].SetValueWithoutNotify(v);
            SetLabel(i, v);
        }
        refreshing = false;
    }

    private void SetLabel(int i, float v)
    {
        if (labels[i] != null) labels[i].text = AudioVolumeRules.Label(v);
    }
}
