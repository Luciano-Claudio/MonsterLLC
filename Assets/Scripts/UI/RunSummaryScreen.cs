using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// D9.5 — resumo do fim da run, montado pelo usuário na _TestScene (Canvas desativado, Sort Order
// abaixo do da transição pra o CircleWipe revelar). O RunSummaryUI chama Show no fim da run.
// 2026-12-04: dois painéis do usuário, os dois começam desativados — GameOver_Painel (morreu) e
// Victory_Painel (venceu); cada um com "Survival Time" (mm:ss) e "Total" (gold coletado NA run).
// Liga o Canvas (root) e SÓ o painel do resultado. O botão vai pro menu sem transição (RunExit).
// 2026-12-10 (feedback alpha 0.3): resumo completo em 6 abas (Resumo, Dano, Defesa, Cura, Vida, Build).
// A estrutura (abas, rolagem, modelos de linha) é montada por Tools/UI/Montar resumo da run
// (RunSummaryPanelBuilder); aqui só preenchemos com RunSummaryTabs.
public class RunSummaryScreen : MonoBehaviour
{
    [System.Serializable]
    public class ResultPanel
    {
        [Tooltip("O painel inteiro (começa desativado).")]
        public GameObject panel;
        [Tooltip("Survival_Time/Time — tempo sobrevivido (mm:ss).")]
        public TMP_Text timeText;
        [Tooltip("Total/Total_Value — gold coletado na run (\"XG\").")]
        public TMP_Text goldText;
        [Tooltip("Back_To_Menu.")]
        public Button backButton;

        [Header("Abas (RunSummaryPanelBuilder)")]
        public Button[] tabButtons = new Button[0];
        public TMP_Text[] tabLabels = new TMP_Text[0];
        public RectTransform content;
        public ScrollRect scroll;
        public GameObject headerTemplate;
        public GameObject rowTemplate;
        public GameObject noteTemplate;
    }

    private static readonly Color TabOn = new(1f, 0.82f, 0.4f);
    private static readonly Color TabOff = new(1f, 1f, 1f, 0.6f);

    [Tooltip("Objeto que liga/desliga a tela inteira (o Canvas do resumo).")]
    [SerializeField] private GameObject root;
    [SerializeField] private ResultPanel gameOver = new();
    [SerializeField] private ResultPanel victory = new();

    private RunSummaryContext context;
    private readonly List<GameObject> spawned = new();

    public void Show(bool won, float secondsSurvived, int bossesKilled, int totalBosses)
    {
        context = new RunSummaryContext
        {
            won = won,
            seconds = secondsSurvived,
            bossesKilled = bossesKilled,
            totalBosses = totalBosses,
            hero = HeroController.Instance,
            run = MainMenuUI.CurrentRun,
        };
        var p = won ? victory : gameOver;
        Fill(p, secondsSurvived);
        if (gameOver.panel != null) gameOver.panel.SetActive(!won);
        if (victory.panel != null) victory.panel.SetActive(won);
        (root != null ? root : gameObject).SetActive(true);
        WireTabs(p);
        SelectTab(p, 0);
    }

    private static void Fill(ResultPanel p, float secondsSurvived)
    {
        if (p.timeText != null) p.timeText.text = RunSummaryRules.FormatTime(secondsSurvived);
        if (p.goldText != null) p.goldText.text = RunSummaryRules.GoldText(RunGold.Amount);
        if (p.backButton != null)
        {
            p.backButton.onClick.RemoveListener(RunExit.ToMainMenu);
            p.backButton.onClick.AddListener(RunExit.ToMainMenu);
        }
    }

    private void WireTabs(ResultPanel p)
    {
        for (int i = 0; i < p.tabButtons.Length; i++)
        {
            int tab = i;
            var button = p.tabButtons[i];
            if (button == null) continue;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectTab(p, tab));
            if (i < p.tabLabels.Length && p.tabLabels[i] != null) p.tabLabels[i].text = Loc.Ui(RunSummaryTabs.TabName(i));
        }
    }

    private void SelectTab(ResultPanel p, int tab)
    {
        for (int i = 0; i < p.tabLabels.Length; i++)
            if (p.tabLabels[i] != null) p.tabLabels[i].color = i == tab ? TabOn : TabOff;
        if (p.content == null || context == null) return;

        foreach (var go in spawned) if (go != null) Destroy(go);
        spawned.Clear();
        foreach (var e in RunSummaryTabs.Build(tab, context)) spawned.Add(Spawn(p, e));
        LayoutRebuilder.ForceRebuildLayoutImmediate(p.content);
        if (p.scroll != null) p.scroll.verticalNormalizedPosition = 1f;
    }

    private static GameObject Spawn(ResultPanel p, RunSummaryEntry e)
    {
        var template = e.kind == RunSummaryEntry.Kind.Header ? p.headerTemplate
            : e.kind == RunSummaryEntry.Kind.Note ? p.noteTemplate : p.rowTemplate;
        if (template == null) return null;
        var go = Instantiate(template, p.content);
        go.SetActive(true);
        var t = go.transform;
        if (e.kind != RunSummaryEntry.Kind.Row)
        {
            var text = go.GetComponent<TMP_Text>();
            if (text != null) text.text = e.name;
            return go;
        }
        SetText(t, "Name", e.name);
        SetText(t, "Value", e.value);
        var percent = t.Find("Percent");
        if (percent != null)
        {
            percent.gameObject.SetActive(e.percent >= 0);
            SetText(t, "Percent", e.percent + "%");
        }
        var bar = t.Find("Bar");
        if (bar != null)
        {
            bar.gameObject.SetActive(e.bar >= 0f);
            var fill = bar.Find("Fill") as RectTransform;
            if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01(e.bar), 1f);
        }
        return go;
    }

    private static void SetText(Transform parent, string child, string value)
    {
        var t = parent.Find(child);
        var text = t != null ? t.GetComponent<TMP_Text>() : null;
        if (text != null) text.text = value ?? "";
    }
}
