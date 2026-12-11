using TMPro;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Cards_Popup — a mesma tela de 3 cartas para todos os casos: subir de nível (os 3 tipos), baú
// (upgrades/atributos) e vendedor (itens). O usuário monta o visual na cena; este script fica num
// objeto SEMPRE ATIVO acima do painel (UI_On_Game) e liga:
// - `root`: o painel (Cards_Popup), que aparece/some;
// - `slots`: as 3 cartas, da ESQUERDA para a DIREITA (= teclas 1, 2, 3);
// - `rerollButton`: troca as 3 cartas (1 vez por oferta);
// - `kindStyles`: fundo, rótulo e cor de cada tipo (Item / Upgrade / Stat).
// Quem abre/fecha/pausa é o HeroCards; esta tela só mostra e repassa cliques e teclas.
// Confirmação (pedido do usuário, 2026-11-25 — clique de ataque caía na tela e escolhia sem querer):
// clicar numa carta (ou 1/2/3) só abre o Panel_Confirm com a escolha no `confirmInfo`; a carta só é
// aplicada no Yes (ou Enter). No fecha e volta pra escolha. Reroll e oferta nova fecham o painel.
// 2026-12-10: com o ataque automático ligado não há confirmação — clicou, pegou (CardPickRules).
public class CardScreenUI : MonoBehaviour
{
    [Serializable]
    public class KindStyle
    {
        public CardKind kind;
        public Sprite background;
        public string label;
        public Color labelColor = Color.white;
    }

    [SerializeField] private GameObject root;
    // Loja permanente — o contador "Reroll_Quantity" (criado pelo usuário no Cards_Popup), achado pelo nome.
    private TMP_Text rerollQuantity;
    private bool rerollQuantitySearched;
    [SerializeField] private CardSlotUI[] slots = new CardSlotUI[3];
    [SerializeField] private Button rerollButton;
    [SerializeField] private KindStyle[] kindStyles = new KindStyle[0];

    [Header("Confirmação (Panel_Confirm)")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private TMP_Text confirmInfo;
    [SerializeField] private Button confirmYes;
    [SerializeField] private Button confirmNo;

    private HeroCards owner;
    private CardDefinition pendingCard;

    public bool IsConfirming => confirmPanel != null && confirmPanel.activeSelf;

    public static CardScreenUI Find() => FindAnyObjectByType<CardScreenUI>(FindObjectsInactive.Include);

    public bool IsVisible => root != null && root.activeInHierarchy;

    // O painel fica ligado na cena para edição; no jogo começa escondido.
    private void Awake()
    {
        if (root != null && root != gameObject && owner == null) root.SetActive(false);
        if (confirmPanel != null) confirmPanel.SetActive(false);
        if (confirmYes != null) { confirmYes.onClick.RemoveListener(ConfirmChoice); confirmYes.onClick.AddListener(ConfirmChoice); }
        if (confirmNo != null) { confirmNo.onClick.RemoveListener(CancelChoice); confirmNo.onClick.AddListener(CancelChoice); }
    }

    public KindStyle StyleOf(CardKind kind)
    {
        foreach (var s in kindStyles) if (s != null && s.kind == kind) return s;
        return null;
    }

    public void Show(HeroCards cards)
    {
        Sfx.Play(SoundId.CardsOpen); // sistema de som
        owner = cards;
        CloseConfirm();
        var offer = cards.CurrentOffer;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            if (i < offer.Count) slots[i].Bind(offer[i], cards.LevelOf(offer[i]), StyleOf(offer[i].kind), OnSlotClicked);
            else slots[i].gameObject.SetActive(false);
        }
        if (rerollButton != null)
        {
            rerollButton.onClick.RemoveListener(OnRerollClicked);
            rerollButton.onClick.AddListener(OnRerollClicked);
            rerollButton.interactable = cards.RerollAvailable;
        }
        UpdateRerollQuantity(cards.RerollStock);
        // Oferta do início do mapa (Badlands): sem reroll e sem build — os objetos nem aparecem.
        SetMapStartHidden(cards.CurrentSource == OfferSource.MapStart);
        (root != null ? root : gameObject).SetActive(true);
    }

    public void Hide()
    {
        CloseConfirm();
        SetMapStartHidden(false);
        if (root != null) root.SetActive(false);
    }

    // Teclas 1/2/3 (e as do teclado numérico) escolhem a carta da esquerda para a direita; R rerola.
    private void Update()
    {
        if (!IsVisible || PauseMenuUI.IsOpen || TutorGate.Blocking) return; // tutor na frente: teclas são dele
        if (IsConfirming && GamepadMenuSupport.BackPressedThisFrame) { CancelChoice(); return; } // B do controle
        var kb = Keyboard.current;
        if (kb == null) return;
        if (IsConfirming && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) { ConfirmChoice(); return; }
        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) PressSlot(0);
        else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) PressSlot(1);
        else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) PressSlot(2);
        // R = reroll (2026-12-11, pedido de jogador) — mesmo botão da tela, só quando ele está visível e ativo.
        else if (!IsConfirming && kb.rKey.wasPressedThisFrame && rerollButton != null
            && rerollButton.gameObject.activeInHierarchy && rerollButton.interactable) OnRerollClicked();
    }

    public void PressSlot(int index)
    {
        if (index >= 0 && index < slots.Length && slots[index] != null) slots[index].Click();
    }

    // Clique na carta: sem painel de confirmação na cena, ou com ataque automático ligado, escolhe direto.
    private void OnSlotClicked(CardDefinition card)
    {
        if (card == null || owner == null || TutorGate.Blocking) return;
        if (confirmPanel == null || !CardPickRules.NeedsConfirm(HeroController.AutoAttackOn)) { PlayPick(card); owner.Choose(card); return; }
        pendingCard = card;
        if (confirmInfo != null)
        {
            var style = StyleOf(card.kind);
            string name = style != null ? $"<color=#{ColorUtility.ToHtmlStringRGB(style.labelColor)}>{Loc.CardTitle(card)}</color>" : Loc.CardTitle(card);
            confirmInfo.text = string.Format(Loc.Ui(UiStrings.CardConfirm), name, owner.LevelOf(card) + 1);
        }
        confirmPanel.SetActive(true);
        SelectConfirmButton(); // controle: A confirma direto
    }

    // Controle: o botão Sim já vem selecionado (A confirma; B cancela pelo Update).
    private void SelectConfirmButton()
    {
        if (confirmYes != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(confirmYes.gameObject);
    }

    public void ConfirmChoice()
    {
        var card = pendingCard;
        CloseConfirm();
        Sfx.Play(SoundId.UiConfirm); // sistema de som
        if (card != null && owner != null) { PlayPick(card); owner.Choose(card); }
    }

    public void CancelChoice() { Sfx.Play(SoundId.UiCancel); CloseConfirm(); } // + som

    // Sistema de som: atributo (Stat) é o raro.
    private static void PlayPick(CardDefinition card) => Sfx.Play(card.kind == CardKind.Stat ? SoundId.CardPickRare : SoundId.CardPick);

    private void CloseConfirm()
    {
        pendingCard = null;
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    // Objetos do Cards_Popup que somem na oferta do mapa (achados pelo nome, criados pelo usuário).
    private static readonly string[] MapStartHiddenNames = { "Reroll_Background", "Background_Build" };
    private GameObject[] mapStartHidden;

    private void SetMapStartHidden(bool hidden)
    {
        if (mapStartHidden == null)
        {
            var found = new System.Collections.Generic.List<GameObject>();
            var top = root != null ? root.transform : transform;
            foreach (var t in top.GetComponentsInChildren<Transform>(true))
                if (System.Array.IndexOf(MapStartHiddenNames, t.name) >= 0) found.Add(t.gameObject);
            mapStartHidden = found.ToArray();
        }
        foreach (var go in mapStartHidden) if (go != null) go.SetActive(!hidden);
        if (rerollButton != null) rerollButton.gameObject.SetActive(!hidden);
    }

    private TMP_Text RerollQuantity
    {
        get
        {
            if (rerollQuantitySearched) return rerollQuantity;
            rerollQuantitySearched = true;
            var top = root != null ? root.transform : transform;
            foreach (var t in top.GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "Reroll_Quantity") { rerollQuantity = t; break; }
            return rerollQuantity;
        }
    }

    private void UpdateRerollQuantity(int stock)
    {
        var label = RerollQuantity;
        if (label != null) label.text = stock.ToString();
    }

    private void OnRerollClicked()
    {
        if (TutorGate.Blocking) return;
        CloseConfirm();
        Sfx.Play(SoundId.CardReroll); // sistema de som
        if (owner != null) owner.Reroll();
    }
}
