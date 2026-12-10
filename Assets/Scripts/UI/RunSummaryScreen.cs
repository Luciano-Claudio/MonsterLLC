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
        EnsureWheelTarget(p.scroll);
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
        AddCardVisuals(go, e);
        return go;
    }

    // Roda do mouse (feedback 2026-12-10): o Viewport não tinha gráfico nenhum, então a roda só pegava em cima das
    // barras. Um Image transparente no Viewport faz a área inteira receber a rolagem.
    private static void EnsureWheelTarget(ScrollRect scroll)
    {
        if (scroll == null) return;
        var target = scroll.viewport != null ? scroll.viewport.gameObject : scroll.gameObject;
        if (target.GetComponent<Graphic>() != null) return;
        var img = target.AddComponent<Image>();
        img.color = Color.clear;
        img.raycastTarget = true;
    }

    // Linha de carta/melhoria da loja: ícone à esquerda do nome (com o nível no canto, igual ao BUILD) e popup de
    // hover na linha inteira (Image transparente na raiz recebe o mouse; a roda sobe pro ScrollRect).
    private const float IconSize = 44f, IconGap = 12f;
    private static void AddCardVisuals(GameObject row, RunSummaryEntry e)
    {
        var card = e.cardId != null ? RunSummaryLabels.Card(e.cardId) : null;
        if (card == null && e.shop == null) return;
        var sprite = card != null ? card.icon : e.shop.icon;
        var t = row.transform;
        var name = t.Find("Name") as RectTransform;
        if (sprite != null)
        {
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var rt = icon.GetComponent<RectTransform>();
            rt.SetParent(t, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(IconSize, IconSize);
            rt.anchoredPosition = Vector2.zero;
            var img = icon.GetComponent<Image>();
            img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
            var nameText = name != null ? name.GetComponent<TMP_Text>() : null;
            if (card != null && nameText != null)
            {
                var badge = CardLevelBadge.Ensure(rt, nameText.font);
                CardLevelBadge.Set(badge, e.level);
            }
            if (name != null) name.offsetMin = new Vector2(name.offsetMin.x + IconSize + IconGap, name.offsetMin.y);
        }
        if (row.GetComponent<Graphic>() == null)
        {
            var hit = row.AddComponent<Image>();
            hit.color = Color.clear;
        }
        row.AddComponent<RunSummaryHoverUI>().Setup(card, card != null ? null : e.shop, e.level);
    }

    private static void SetText(Transform parent, string child, string value)
    {
        var t = parent.Find(child);
        var text = t != null ? t.GetComponent<TMP_Text>() : null;
        if (text != null) text.text = value ?? "";
    }
}
