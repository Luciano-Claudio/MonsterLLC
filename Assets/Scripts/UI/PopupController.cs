using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Popup/tooltip genérico de hover (GDD Deadline 8.1, Seção 6). 2 variações, nunca as 2 juntas:
// Popup_Box (simples — Inventory/Hero Select/Mapa) e Popup_Box_With_Header (Perks, ligado a
// partir do R9 — PerkButtonUI). 1 instância de cada por Canvas (Main_Menu e a cena de gameplay
// têm a sua própria) — qualquer IPointerEnterHandler da cena chama PopupController.Instance.
//
// Segue o mouse, ACIMA dele por padrão (nunca centrado/diagonal) — pivot do popup é o centro,
// então o X acompanha o cursor e o Y fica deslocado pra cima por meia altura do popup + um
// respiro (verticalGapAboveCursor). Perto da borda SUPERIOR da tela (sem espaço pro popup
// inteiro caber acima), inverte e nasce ABAIXO do cursor em vez de acima (ver Update()) — sempre
// com clamp pra nunca vazar da tela, nos dois casos. Mouse.current, não Input.mousePosition
// legado, mesmo critério do resto do projeto (Input System package).
// Fade (CanvasGroup.alpha) + scale juntos, sem Animator, mesmo estilo já usado no Resumo do Dia
// (ResumePainelUI.GrowNumber).
public class PopupController : MonoBehaviour
{
    public static PopupController Instance { get; private set; }

    [SerializeField] private RectTransform popupBoxPrefab;
    [SerializeField] private RectTransform popupBoxWithHeaderPrefab;
    [Tooltip("Distância vertical entre o topo do cursor e a base do popup.")]
    [SerializeField] private float verticalGapAboveCursor = 20f;
    [SerializeField] private float animDuration = 0.12f;

    // Popup_Box (simples)
    private RectTransform simpleInstance;
    private CanvasGroup simpleCanvasGroup;
    private TMP_Text simpleTitleLabel;
    private TMP_Text simpleDescriptionLabel;
    private GameObject simpleValuePrefixGO; // "Text" — rótulo estático "Value:", criado pelo usuário
    private TMP_Text simpleValueLabel; // "Value" — número dinâmico (ex. "50g"), ao lado do rótulo

    // Popup_Box_With_Header (Perks, R9)
    private RectTransform headerInstance;
    private CanvasGroup headerCanvasGroup;
    private TMP_Text headerTitleLabel;
    private TMP_Text headerLevelLabel;
    private TMP_Text headerDescriptionLabel;
    private TMP_Text headerNextLevelLabel;
    private TMP_Text headerValueLabel;

    // Qual dos 2 está visível agora — nunca os 2 ao mesmo tempo.
    private RectTransform activeInstance;
    private CanvasGroup activeCanvasGroup;
    private GameObject currentSource;
    private Coroutine animRoutine;
    // Some já em andamento: o Update (rede de segurança, currentSource nulo) chamava Hide() todo quadro e
    // reiniciava o fade, que nunca chegava ao fim — o popup ficava ativo, quase transparente, pra sempre.
    private bool hiding;
    private bool modal; // caixa fixa no centro da tela (aba Controls: "aperte uma tecla") — não segue o mouse

    private void Awake()
    {
        Instance = this;
        var canvas = GetComponentInParent<Canvas>();

        if (popupBoxPrefab != null)
        {
            simpleInstance = Instantiate(popupBoxPrefab, canvas.transform);
            simpleInstance.name = "Popup_Box_Instance";
            simpleCanvasGroup = EnsureCanvasGroup(simpleInstance);

            simpleTitleLabel = simpleInstance.Find("Title_Text")?.GetComponent<TMP_Text>();
            simpleDescriptionLabel = simpleInstance.Find("Description_Text")?.GetComponent<TMP_Text>();
            simpleValuePrefixGO = simpleInstance.Find("Text")?.gameObject; // opcional
            simpleValueLabel = simpleInstance.Find("Value")?.GetComponent<TMP_Text>(); // opcional

            simpleInstance.gameObject.SetActive(false);
        }

        if (popupBoxWithHeaderPrefab != null)
        {
            headerInstance = Instantiate(popupBoxWithHeaderPrefab, canvas.transform);
            headerInstance.name = "Popup_Box_With_Header_Instance";
            headerCanvasGroup = EnsureCanvasGroup(headerInstance);

            headerTitleLabel = headerInstance.Find("Title_Text")?.GetComponent<TMP_Text>();
            headerLevelLabel = headerInstance.Find("Level_Text")?.GetComponent<TMP_Text>();
            headerDescriptionLabel = headerInstance.Find("Description_Text")?.GetComponent<TMP_Text>();
            headerNextLevelLabel = headerInstance.Find("Next_Level_Text")?.GetComponent<TMP_Text>();
            headerValueLabel = headerInstance.Find("Value")?.GetComponent<TMP_Text>();

            headerInstance.gameObject.SetActive(false);
        }
    }

    private static CanvasGroup EnsureCanvasGroup(RectTransform rect)
    {
        var canvasGroup = rect.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false; // tooltip nunca rouba hover/clique de quem está embaixo
        return canvasGroup;
    }

    private void Update()
    {
        if (activeInstance == null || !activeInstance.gameObject.activeSelf) return;
        if (modal) { activeInstance.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); return; }

        // Rede de segurança (achado real do usuário): clicar num botão que desativa o próprio
        // painel na hora (ex.: trocar de tela) nunca dispara OnPointerExit nele — o Unity só
        // detecta "saiu do elemento" comparando o raycast de frame em frame, não quando o
        // elemento é desativado no meio do clique. Sem isto, o popup ficava preso pra sempre.
        if (currentSource == null || !currentSource.activeInHierarchy)
        {
            Hide();
            return;
        }

        if (Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        float halfWidth = activeInstance.sizeDelta.x * 0.5f;
        float halfHeight = activeInstance.sizeDelta.y * 0.5f;

        // Achado real do usuário: perto da borda SUPERIOR da tela, o popup (sempre acima do
        // cursor) ficava difícil de ler — ou o clamp abaixo empurrava ele pra baixo, cobrindo o
        // próprio cursor/conteúdo que o jogador está tentando ver. Se não cabe o popup inteiro
        // acima do cursor (topo dele estouraria a tela), inverte e nasce ABAIXO do cursor em vez
        // de acima — só nesse caso; o normal (longe da borda) continua idêntico a antes.
        bool notEnoughSpaceAbove = mousePos.y + halfHeight * 2f + verticalGapAboveCursor > Screen.height;
        Vector2 targetPos = notEnoughSpaceAbove
            ? mousePos - new Vector2(0f, halfHeight + verticalGapAboveCursor)
            : mousePos + new Vector2(0f, halfHeight + verticalGapAboveCursor);
        targetPos.x = Mathf.Clamp(targetPos.x, halfWidth, Screen.width - halfWidth);
        targetPos.y = Mathf.Clamp(targetPos.y, halfHeight, Screen.height - halfHeight);
        activeInstance.position = targetPos;
    }

    // Caixa no centro da tela, sem seguir o mouse (no controle não existe cursor). Some com Hide().
    public void ShowModal(string title, string description)
    {
        if (simpleInstance == null) return;
        ShowSimple(gameObject, title, description);
        modal = true;
        simpleInstance.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    public void ShowSimple(GameObject source, string title, string description, string valueText = null)
    {
        if (simpleInstance == null) return;
        modal = false;

        simpleTitleLabel.text = title;
        simpleDescriptionLabel.text = description;

        bool hasValue = valueText != null && simpleValueLabel != null;
        if (simpleValueLabel != null) simpleValueLabel.gameObject.SetActive(hasValue);
        if (simpleValuePrefixGO != null) simpleValuePrefixGO.SetActive(hasValue);
        if (hasValue) simpleValueLabel.text = valueText;

        Activate(simpleInstance, simpleCanvasGroup, source);
    }

    // Popup de Perk (Seção 6: "X/5, nome do perk, e a comparação real do efeito") — usado por
    // PerkButtonUI. levelText/nextLevelText/valueText ficam null-tolerantes porque esses campos
    // são opcionais no prefab.
    public void ShowPerk(GameObject source, string title, string levelText, string description, string nextLevelText, string valueText)
    {
        if (headerInstance == null) return;
        modal = false;

        headerTitleLabel.text = title;
        if (headerLevelLabel != null) { headerLevelLabel.gameObject.SetActive(true); headerLevelLabel.text = levelText; } // ShowItem/ShowCard podem ter escondido
        headerDescriptionLabel.text = description;
        if (headerNextLevelLabel != null) { headerNextLevelLabel.gameObject.SetActive(true); headerNextLevelLabel.text = nextLevelText; }

        if (headerValueLabel != null)
        {
            bool hasValue = valueText != null;
            headerValueLabel.gameObject.SetActive(hasValue);
            if (hasValue) headerValueLabel.text = valueText;
        }

        Activate(headerInstance, headerCanvasGroup, source);
    }

    // Popup de item (ex.: linha de loot do Resumo do Dia) — mesmo conteúdo do ShowSimple
    // (nome + descrição + preço), mas no visual Popup_Box_With_Header (pedido do usuário).
    // Level_Text/Next_Level_Text não se aplicam a item, então ficam escondidos.
    public void ShowItem(GameObject source, string title, string description, string valueText)
    {
        if (headerInstance == null) return;
        modal = false;

        headerTitleLabel.text = title;
        headerDescriptionLabel.text = description;
        headerLevelLabel?.gameObject.SetActive(false);
        headerNextLevelLabel?.gameObject.SetActive(false);

        if (headerValueLabel != null)
        {
            bool hasValue = valueText != null;
            headerValueLabel.gameObject.SetActive(hasValue);
            if (hasValue) headerValueLabel.text = valueText;
        }

        Activate(headerInstance, headerCanvasGroup, source);
    }

    // Item/atributo que o herói já tem (barras do HUD, 2026-12-04): nome, o que faz agora e "Lv 3/5".
    // Visual Popup_Box_With_Header. O nível vai no espaço do Value, ABAIXO da linha (pedido do usuário: o
    // Level_Text fica entre o título e a descrição e era coberto por descrições longas); sem "próximo nível".
    public void ShowCard(GameObject source, string title, string levelText, string description)
    {
        if (headerInstance == null) return;
        modal = false;

        headerTitleLabel.text = title;
        headerDescriptionLabel.text = description;
        headerLevelLabel?.gameObject.SetActive(false);
        headerNextLevelLabel?.gameObject.SetActive(false);
        if (headerValueLabel != null)
        {
            headerValueLabel.gameObject.SetActive(true);
            headerValueLabel.text = levelText;
        }

        Activate(headerInstance, headerCanvasGroup, source);
    }

    private void Activate(RectTransform instance, CanvasGroup canvasGroup, GameObject source)
    {
        currentSource = source;

        // Se o OUTRO popup estava visível (ex.: mouse saiu de um perk e entrou direto num item
        // de inventário), esconde ele na hora, sem animação — só 1 popup por vez.
        if (activeInstance != null && activeInstance != instance && activeInstance.gameObject.activeSelf)
        {
            activeInstance.gameObject.SetActive(false);
            activeCanvasGroup.alpha = 0f;
        }

        if (animRoutine != null) StopCoroutine(animRoutine);
        if (!instance.gameObject.activeSelf)
        {
            canvasGroup.alpha = 0f;
            instance.localScale = new Vector3(0.8f, 0.8f, 1f);
        }
        instance.gameObject.SetActive(true);

        activeInstance = instance;
        activeCanvasGroup = canvasGroup;
        hiding = false;
        animRoutine = StartCoroutine(AnimateTo(canvasGroup, instance, 1f, 1f, deactivateAtEnd: false));
    }

    // Tela que desenha acima do Canvas do popup (resumo da run, order 30000) — sem isto o popup abria por trás dela.
    // Canvas aninhado com override no popup aberto, 1 acima da tela. Chamar DEPOIS de abrir (o Unity ignora
    // overrideSorting em Canvas desativado). Só sobe, nunca desce.
    public void DrawAbove(Canvas screen)
    {
        if (screen == null) return;
        int order = screen.rootCanvas.sortingOrder + 1;
        foreach (var rt in new[] { simpleInstance, headerInstance })
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) continue;
            var c = rt.GetComponent<Canvas>();
            if (c == null) c = rt.gameObject.AddComponent<Canvas>();
            if (c.overrideSorting && c.sortingOrder >= order) continue;
            c.overrideSorting = true;
            c.sortingOrder = order;
        }
    }

    // Fecha na hora, sem animação — pra quem chama no OnDisable (troca de cena: o Canvas já está desligando e
    // não pode começar coroutine).
    public void HideImmediate()
    {
        modal = false;
        currentSource = null;
        if (animRoutine != null) { StopCoroutine(animRoutine); animRoutine = null; }
        hiding = false;
        if (activeInstance != null) activeInstance.gameObject.SetActive(false);
    }

    public void Hide()
    {
        modal = false;
        currentSource = null;
        if (activeInstance == null || !activeInstance.gameObject.activeSelf || hiding) return;
        if (animRoutine != null) StopCoroutine(animRoutine);
        hiding = true;
        animRoutine = StartCoroutine(AnimateTo(activeCanvasGroup, activeInstance, 0f, 0.8f, deactivateAtEnd: true));
    }

    private IEnumerator AnimateTo(CanvasGroup canvasGroup, RectTransform rect, float targetAlpha, float targetScale, bool deactivateAtEnd)
    {
        float startAlpha = canvasGroup.alpha;
        float startScale = rect.localScale.x;
        float t = 0f;
        while (t < animDuration)
        {
            t += Time.unscaledDeltaTime; // anima também com o jogo pausado (tela de cartas, pausa)
            float p = Mathf.Clamp01(t / animDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, p);
            float scale = Mathf.Lerp(startScale, targetScale, p);
            rect.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }
        canvasGroup.alpha = targetAlpha;
        rect.localScale = new Vector3(targetScale, targetScale, 1f);
        if (deactivateAtEnd) { rect.gameObject.SetActive(false); hiding = false; }
    }

    // Monta "<valor antigo riscado> -> <valor novo>" (ex.: preço de item subindo por um perk) —
    // usa a tag nativa de riscado do TMP (<s>), já que Rich Text já vem ligado nesses prefabs.
    public static string FormatValueChange(long oldValue, long newValue) =>
        $"<s>{LargeNumberFormatter.Format(oldValue)}</s> → {LargeNumberFormatter.Format(newValue)}";
}
