using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tutor (docs/superpowers/specs/2026-12-09-tutor-design.md): o líder da guild fala no Tutor_Popup (UI_On_Game).
// Cada fala pausa o jogo (pausa forçada → ResumeGrace ao soltar), digita a 60 letras/s; 1º toque completa,
// 2º fecha. A introdução só fecha por Yes/No. Sem o popup na cena o tutor fica mudo e nada trava.
public class TutorDirector : MonoBehaviour
{
    private const string PopupName = "Tutor_Popup";

    public static TutorDirector Instance { get; private set; }

    private readonly TutorSession session = new TutorSession();
    private TutorTyping typing;
    private GameObject popup;
    private TMP_Text speech, hint, yesLabel, noLabel;
    private Button yes, no;
    private bool introAsked;
    private bool unblockAtLateUpdate;
    private int lineStartFrame;

    public bool IsOpen => popup != null && popup.activeSelf;
    public TutorSession Session => session;

    // Domain reload OFF: tira antes de pôr (mesmo padrão do VoidEventDirector).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        Instance = null;
        GameEvents.OnDayStart -= HandleRunStart;
        GameEvents.OnDayStart += HandleRunStart;
        GameEvents.OnRunEnded -= HandleRunEnded;
        GameEvents.OnRunEnded += HandleRunEnded;
    }

    private static void HandleRunStart()
    {
        TutorGate.Reset();
        TutorGate.Hold(); // cartas do começo esperam a introdução + fala do mapa
        var director = FindAnyObjectByType<TutorDirector>();
        if (director == null) director = new GameObject("TutorDirector").AddComponent<TutorDirector>();
        director.ResetRun();
    }

    private static void HandleRunEnded(bool victory)
    {
        if (Instance != null) Instance.CloseNow(resume: false);
        TutorGate.Reset();
    }

    private void Awake()
    {
        Instance = this;
        FindPopup();
    }

    // Gatilhos dos assuntos (cada um fala uma vez por run; a sessão ignora repetidos e o "No").
    private void OnEnable()
    {
        Unsubscribe();
        GameEvents.OnBossGroupSpawned += HandleBossGroup;
        GameEvents.OnDayNightPhaseChanged += HandlePhase;
        GameEvents.OnEnergyChanged += HandleEnergy;
        GameEvents.OnRerollDiceCollected += HandleRerollDie;
        GameEvents.OnHealthChanged += HandleHealth;
        EnemyController.MiniBossAppeared += HandleMiniBoss;
        VoidEventDirector.CountdownStarted += HandleVoidCountdown;
    }

    private void OnDisable() => Unsubscribe();

    private void Unsubscribe()
    {
        GameEvents.OnBossGroupSpawned -= HandleBossGroup;
        GameEvents.OnDayNightPhaseChanged -= HandlePhase;
        GameEvents.OnEnergyChanged -= HandleEnergy;
        GameEvents.OnRerollDiceCollected -= HandleRerollDie;
        GameEvents.OnHealthChanged -= HandleHealth;
        EnemyController.MiniBossAppeared -= HandleMiniBoss;
        VoidEventDirector.CountdownStarted -= HandleVoidCountdown;
        if (cardsSource != null) cardsSource.OfferReady -= HandleOfferReady;
        cardsSource = null;
    }

    private HeroCards cardsSource;

    private void HandleOfferReady(System.Collections.Generic.IReadOnlyList<CardDefinition> _) => Say(TutorTopic.Cards);
    private void HandlePhase(bool night) { if (night && !TutorLines.SkipNight(Map)) Say(TutorTopic.Night); }
    private void HandleEnergy(float cur, float max) { if (max > 0f && cur >= max) Say(TutorTopic.UltimateReady); }
    private void HandleRerollDie() => Say(TutorTopic.RerollDie);
    private void HandleHealth(float cur, float max) { if (cur > 0f && cur < 0.3f * max) Say(TutorTopic.LowHealth); }
    private void HandleMiniBoss() => Say(TutorTopic.MiniBoss);
    private void HandleVoidCountdown() => Say(TutorTopic.VoidEvent);

    private void HandleBossGroup(System.Collections.Generic.IReadOnlyList<Transform> bosses)
    {
        bool god = false;
        if (bosses != null)
            foreach (var b in bosses)
                if (b != null && b.GetComponent<DivineGodController>() != null) { god = true; break; }
        Say(god ? TutorTopic.DivineGod : TutorTopic.Boss);
    }

    // Assuntos sem evento: o vendedor e o baú existem (com seta ou já na tela).
    private void PollWorld()
    {
        if (HeroCards.Instance != cardsSource)
        {
            if (cardsSource != null) cardsSource.OfferReady -= HandleOfferReady;
            cardsSource = HeroCards.Instance;
            if (cardsSource != null) cardsSource.OfferReady += HandleOfferReady;
        }
        if (session.Declined) return;
        if (Vendor.Instance != null) Say(TutorTopic.Merchant);
        var chests = WorldChestSpawnManager.Instance;
        if (chests != null && chests.AliveChestTransform != null) Say(TutorTopic.Chest);
    }

    private void OnDestroy()
    {
        Unsubscribe();
        if (Instance != this) return;
        Instance = null;
        TutorGate.Reset();
        if (TimeManager.Instance != null) TimeManager.Instance.ResumeBy(this);
    }

    private void ResetRun()
    {
        if (popup == null) FindPopup();
        CloseNow(resume: true);
        session.Reset();
        introAsked = false;
        if (popup == null) TutorGate.Release(); // sem popup: mudo, nada trava
    }

    private void FindPopup()
    {
        popup = null;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == PopupName) { popup = t.gameObject; break; }
        if (popup == null) return;
        var root = popup.transform;
        speech = Text(root.Find("Text (TMP)"));
        hint = Text(root.Find("Text (TMP) (1)"));
        yes = ButtonAt(root.Find("Button"));
        no = ButtonAt(root.Find("Button (1)"));
        yesLabel = yes != null ? yes.GetComponentInChildren<TMP_Text>(true) : null;
        noLabel = no != null ? no.GetComponentInChildren<TMP_Text>(true) : null;
        // Os textos do popup vieram copiados de outro popup (chaves erradas): o tutor escreve tudo pelo código.
        foreach (var l in popup.GetComponentsInChildren<LocalizedStaticText>(true)) l.enabled = false;
        foreach (var a in popup.GetComponentsInChildren<Animator>(true)) a.updateMode = AnimatorUpdateMode.UnscaledTime; // retrato anima com o jogo pausado
        if (yes != null) { yes.onClick.RemoveListener(OnYes); yes.onClick.AddListener(OnYes); }
        if (no != null) { no.onClick.RemoveListener(OnNo); no.onClick.AddListener(OnNo); }
        popup.SetActive(false);
    }

    private static TMP_Text Text(Transform t) => t != null ? t.GetComponent<TMP_Text>() : null;
    private static Button ButtonAt(Transform t) => t != null ? t.GetComponent<Button>() : null;

    // Pede uma fala (uma vez por run; ignorado se o jogador recusou as dicas ou se não há popup).
    public void Say(TutorTopic topic)
    {
        if (popup == null) return;
        session.Request(topic);
    }

    private static string Map => MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.map : null;
    private static bool InGameplay => GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Gameplay;
    private static bool CardsVisible { get { var s = CardScreenUI.Find(); return s != null && s.IsVisible; } }

    // Pode mostrar esse assunto agora? Cartas: por cima da tela de cartas. O resto: jogo rodando (ou o próprio
    // tutor já aberto), sem tela de cartas nem menu de pausa.
    private bool CanShow(TutorTopic topic)
    {
        if (PauseMenuUI.IsOpen || !InGameplay || HeroController.Instance == null) return false;
        if (topic == TutorTopic.Cards) return CardsVisible;
        if (CardsVisible) return false;
        return IsOpen || GameplayGate.IsActive;
    }

    private void Update()
    {
        if (popup == null) return;
        PollWorld();
        if (!introAsked && RunSpecialization.IsSettled && HeroController.Instance != null && InGameplay)
        {
            introAsked = true;
            Say(TutorTopic.Intro);
        }

        if (!IsOpen)
        {
            if (!introAsked) return; // nada fala antes da introdução
            var head = session.Peek();
            if (head.HasValue && CanShow(head.Value)) Open();
            return;
        }

        if (PauseMenuUI.IsOpen) { Sfx.UiLoop(SoundId.TutorType, false); return; } // menu de pausa por cima: a fala espera
        typing.Tick(Time.unscaledDeltaTime);
        if (speech != null) speech.maxVisibleCharacters = typing.Visible;
        RefreshButtons();
        if (Time.frameCount != lineStartFrame && AnyPress(out bool submit)) HandlePress(submit);
        Sfx.UiLoop(SoundId.TutorType, IsOpen && typing.Typing); // som de digitação: o toque que completa corta na hora
    }

    private void LateUpdate()
    {
        if (!unblockAtLateUpdate) return;
        unblockAtLateUpdate = false;
        TutorGate.Blocking = IsOpen; // só solta no fim do frame: a tecla que fechou não escolhe carta
    }

    private void Open()
    {
        popup.SetActive(true);
        Sfx.Play(SoundId.TutorOpen);
        TutorGate.Blocking = true;
        if (TimeManager.Instance != null) TimeManager.Instance.PauseBy(this, forced: true);
        ShowNext();
    }

    private void ShowNext()
    {
        var topic = session.Next();
        if (!topic.HasValue) { CloseNow(resume: true); return; }
        string line = Loc.Ui(TutorLines.For(topic.Value, Map));
        if (speech != null)
        {
            speech.text = line;
            speech.maxVisibleCharacters = 0;
        }
        bool intro = topic.Value == TutorTopic.Intro;
        if (hint != null) { hint.text = Loc.Ui(UiStrings.TutorSkip); hint.gameObject.SetActive(!intro); }
        if (yesLabel != null) yesLabel.text = Loc.Ui("txt.yes", "Yes");
        if (noLabel != null) noLabel.text = Loc.Ui("txt.no", "No");
        typing.Start(line.Length);
        lineStartFrame = Time.frameCount;
        RefreshButtons();
    }

    private bool IsIntro => session.Current == TutorTopic.Intro;

    private void RefreshButtons()
    {
        bool show = IsIntro && typing.Complete;
        if (yes != null && yes.gameObject.activeSelf != show)
        {
            yes.gameObject.SetActive(show);
            if (show && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(yes.gameObject); // controle: Yes já selecionado
        }
        if (no != null && no.gameObject.activeSelf != show) no.gameObject.SetActive(show);
    }

    // Qualquer tecla (menos Esc), botão do mouse ou botão do controle (menos Start, analógico e direcional). submit = Enter.
    private static bool AnyPress(out bool submit)
    {
        submit = false;
        var kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame)
        {
            submit = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            return true;
        }
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame))
            return true;
        // Controle: só botões de verdade (usuário, 2026-12-09). Analógico e direcional NÃO contam — mexer o analógico
        // pulava a fala; o direcional fica para navegar entre Yes/No. Start é do menu de pausa.
        var pad = Gamepad.current;
        if (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
            || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
            || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
            || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame
            || pad.selectButton.wasPressedThisFrame
            || pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame))
            return true;
        return false;
    }

    private void HandlePress(bool submit)
    {
        bool intro = IsIntro;
        if (intro && typing.Complete)
        {
            if (submit) OnYes(); // Enter = Yes (o clique do mouse/controle vai pelo Button)
            return;
        }
        if (typing.Press(intro) == TutorPress.Close) CloseLine();
    }

    private void OnYes() => Answer(true);
    private void OnNo() => Answer(false);

    private void Answer(bool yesAnswer)
    {
        if (!IsOpen || !IsIntro || !typing.Complete || Time.frameCount == lineStartFrame) return;
        session.Answer(yesAnswer);
        if (yes != null) yes.gameObject.SetActive(false);
        if (no != null) no.gameObject.SetActive(false);
        if (!yesAnswer)
        {
            TutorGate.Release();
            CloseNow(resume: true);
            return;
        }
        session.Finish();
        ShowNext(); // Yes: fala do mapa em seguida
    }

    private void CloseLine()
    {
        bool wasMap = session.Current == TutorTopic.Map;
        session.Finish();
        if (wasMap) TutorGate.Release(); // abre as cartas do começo (Badlands/Dreadwood)
        var head = session.Peek();
        if (head.HasValue && CanShow(head.Value)) { ShowNext(); return; }
        CloseNow(resume: true);
    }

    private void CloseNow(bool resume)
    {
        Sfx.UiLoop(SoundId.TutorType, false);
        if (popup != null && popup.activeSelf)
        {
            popup.SetActive(false);
            if (resume) Sfx.Play(SoundId.TutorClose);
        }
        if (session.Current.HasValue) session.Finish();
        unblockAtLateUpdate = true;
        if (resume && TimeManager.Instance != null) TimeManager.Instance.ResumeBy(this);
    }
}
