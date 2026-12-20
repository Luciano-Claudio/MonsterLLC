using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — texto FIXO de cena traduzido pela tabela
// "UI Text". Posto em massa por Tools/Localization/Wire Scene Texts.
// Por que não o LocalizeStringEvent do pacote: muitos textos de cena são só "exemplo" que o código sobrescreve
// (nome do herói no card, valores, popups) e o código acha objetos por nomes genéricos ("Text", "Label"), então
// não dá pra separar os dois tipos com segurança. Este componente só troca o texto se ele ainda for o inglês
// original (ou a última tradução que ele mesmo pôs) — se o código já escreveu outra coisa, não mexe.
[RequireComponent(typeof(TMP_Text))]
public class LocalizedStaticText : MonoBehaviour
{
    [SerializeField] private string key;
    [SerializeField, TextArea] private string english;

    private TMP_Text text;
    private string lastApplied;

    public string Key => key;
    public string English => english;

    public void Setup(string key, string english)
    {
        this.key = key;
        this.english = english;
        if (Application.isPlaying && isActiveAndEnabled) ApplyWhenReady(); // posto pelo código com o jogo rodando
    }

    private void Awake() => text = GetComponent<TMP_Text>();

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;
        ApplyWhenReady();
    }

    private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;

    // Trocar de idioma reinicia a inicialização (pré-carrega as tabelas do idioma novo): espera terminar.
    private void HandleLocaleChanged(Locale _) => ApplyWhenReady();

    private void ApplyWhenReady()
    {
        var init = LocalizationSettings.InitializationOperation;
        if (init.IsDone) Apply();
        else init.Completed += _ => { if (this != null && isActiveAndEnabled) Apply(); };
    }

    private void Apply()
    {
        if (text == null) return;
        string current = text.text;
        if (current != english && current != lastApplied) return; // o código já escreveu outra coisa
        lastApplied = Loc.Ui(key, english);
        text.text = lastApplied;
    }
}
