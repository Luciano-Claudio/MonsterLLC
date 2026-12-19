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

    // UI fase 3 (2026-12-18): modo ao vivo — o botão Build da pausa abre esta janela com os números da run até agora
    // e uma aba Status na frente (LiveSummaryTabs). Usa o painel de vitória; título e botão voltam ao normal no HideLive.
    private bool live;
    private System.Action onLiveClose;
    private Button statusTab;
    private TMP_Text statusLabel, liveTitle, liveBackLabel;
    private string savedTitle, savedBackLabel;
    public bool IsLive => live;

    public void ShowLive(System.Action onClose)
    {
        var timer = DayTimer.Instance;
        context = new RunSummaryContext
        {
            won = false,
            seconds = timer != null ? timer.RunElapsed : 0f,
            bossesKilled = WorldBossSpawnManager.Instance != null ? WorldBossSpawnManager.Instance.BossesKilled : 0,
            totalBosses = timer != null && timer.Schedule != null ? timer.Schedule.SlotCount : 25,
            hero = HeroController.Instance,
            run = MainMenuUI.CurrentRun,
        };
        live = true;
        onLiveClose = onClose;
        var p = victory;
        Fill(p, context.seconds);
        EnterLiveLook(p);
        if (gameOver.panel != null) gameOver.panel.SetActive(false);
        if (p.panel != null) p.panel.SetActive(true);
        (root != null ? root : gameObject).SetActive(true);
        WireTabs(p);
        SelectTab(p, 0);
        // Controle: o botão Build que estava em foco sumiu junto com a pausa — o foco vai pra aba Status.
        if (statusTab != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(statusTab.gameObject);
    }

    public void HideLive()
    {
        if (!live) return;
        live = false;
        LeaveLiveLook(victory);
        if (victory.panel != null) victory.panel.SetActive(false);
        (root != null ? root : gameObject).SetActive(false);
        onLiveClose = null;
    }

    private void CloseLive() { var close = onLiveClose; HideLive(); close?.Invoke(); }

    // Título "Build", botão "Voltar" (fecha em vez de ir pro menu) e a aba Status clonada da 1ª aba, na frente.
    private void EnterLiveLook(ResultPanel p)
    {
        var background = p.panel != null ? p.panel.transform.Find("Background") : null;
        liveTitle = background != null ? background.Find("Text (TMP)")?.GetComponent<TMP_Text>() : null;
        if (liveTitle != null) { savedTitle = liveTitle.text; liveTitle.text = Loc.Ui(UiStrings.PauseBuild); }
        if (p.backButton != null)
        {
            p.backButton.onClick.RemoveListener(RunExit.ToMainMenu);
            p.backButton.onClick.AddListener(CloseLive);
            liveBackLabel = p.backButton.GetComponentInChildren<TMP_Text>(true);
            if (liveBackLabel != null) { savedBackLabel = liveBackLabel.text; liveBackLabel.text = Loc.Ui(UiStrings.PauseBack); }
        }
        if (statusTab == null && p.tabButtons.Length > 0 && p.tabButtons[0] != null)
        {
            var clone = Instantiate(p.tabButtons[0].gameObject, p.tabButtons[0].transform.parent);
            clone.name = "Tab_Status";
            clone.transform.SetSiblingIndex(p.tabButtons[0].transform.GetSiblingIndex());
            statusTab = clone.GetComponent<Button>();
            statusLabel = clone.GetComponentInChildren<TMP_Text>(true);
        }
        if (statusTab != null) statusTab.gameObject.SetActive(true);
    }

    private void LeaveLiveLook(ResultPanel p)
    {
        if (liveTitle != null && savedTitle != null) liveTitle.text = savedTitle;
        if (p.backButton != null)
        {
            p.backButton.onClick.RemoveListener(CloseLive);
            p.backButton.onClick.RemoveListener(RunExit.ToMainMenu);
            p.backButton.onClick.AddListener(RunExit.ToMainMenu);
        }
        if (liveBackLabel != null && savedBackLabel != null) liveBackLabel.text = savedBackLabel;
        if (statusTab != null) statusTab.gameObject.SetActive(false);
    }

    // Botões/rótulos das abas como aparecem agora: ao vivo, Status + as do resumo.
    private Button[] Buttons(ResultPanel p)
    {
        if (!live || statusTab == null) return p.tabButtons;
        var all = new Button[p.tabButtons.Length + 1];
        all[0] = statusTab;
        System.Array.Copy(p.tabButtons, 0, all, 1, p.tabButtons.Length);
        return all;
    }

    private TMP_Text[] Labels(ResultPanel p)
    {
        if (!live || statusTab == null) return p.tabLabels;
        var all = new TMP_Text[p.tabLabels.Length + 1];
        all[0] = statusLabel;
        System.Array.Copy(p.tabLabels, 0, all, 1, p.tabLabels.Length);
        return all;
    }

    private LocString TabName(int tab) => live && statusTab != null ? LiveSummaryTabs.Name(tab, RunSummaryTabs.TabName) : RunSummaryTabs.TabName(tab);

    private List<RunSummaryEntry> Entries(int tab)
    {
        if (!live || statusTab == null) return RunSummaryTabs.Build(tab, context);
        if (!LiveSummaryTabs.IsStatus(tab)) return RunSummaryTabs.Build(LiveSummaryTabs.SummaryTab(tab), context);
        var list = new List<RunSummaryEntry>();
        foreach (var (name, value) in LiveSummaryTabs.StatusRows(HeroStatSnapshot.Of(context.hero), Loc.Ui))
            list.Add(RunSummaryEntry.Row(name, value));
        if (list.Count == 0) list.Add(RunSummaryEntry.Note(RunSummaryTabs.Empty));
        return list;
    }

    public void Show(bool won, float secondsSurvived, int bossesKilled, int totalBosses)
    {
        if (live) HideLive(); // fim da run com o Build aberto: volta o painel ao normal antes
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
        var buttons = Buttons(p);
        var labels = Labels(p);
        for (int i = 0; i < buttons.Length; i++)
        {
            int tab = i;
            var button = buttons[i];
            if (button == null) continue;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectTab(p, tab));
            if (i < labels.Length && labels[i] != null) labels[i].text = Loc.Ui(TabName(i));
        }
    }

    private void SelectTab(ResultPanel p, int tab)
    {
        var labels = Labels(p);
        for (int i = 0; i < labels.Length; i++)
            if (labels[i] != null) labels[i].color = i == tab ? TabOn : TabOff;
        if (p.content == null || context == null) return;

        foreach (var go in spawned) if (go != null) Destroy(go);
        spawned.Clear();
        foreach (var e in Entries(tab)) spawned.Add(Spawn(p, e));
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
