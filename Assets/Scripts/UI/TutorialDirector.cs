using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Tutorial novo (docs/superpowers/specs/2026-12-18-tutorial-design.md) — substitui o tutor (líder da guild).
// 1) Começo da run (depois da especialização): 5 passos com a tela escura e só a peça explicada acesa — Auto
//    Play primeiro. Segura as cartas do começo (TutorGate) até fechar.
// 2) Boss: a câmera de revelação fica no boss (TutorialHold.Camera) enquanto o cartão está aberto; à noite, a
//    noite vem como 2ª página. 3) Avisos curtos sem pausa (TutorialRun). Toggle "Tutorial" desligado = nada.
public class TutorialDirector : MonoBehaviour
{
    public static TutorialDirector Instance { get; private set; }

    private readonly TutorialRun run = new TutorialRun();
    private TutorialOverlayUI overlay;
    private Transform hud;
    private HeroCards cardsSource;

    private enum Mode { None, Opening, Boss }
    private Mode mode;
    private int page;
    private bool openingStarted;
    private readonly List<string> bossPages = new List<string>();
    private Transform bossTarget;
    private float bossDelay;
    private int openFrame;
    private bool unblockAtLateUpdate;

    public TutorialRun Run => run;
    public bool IsOpen => mode != Mode.None;

    // Domain reload OFF: tira antes de pôr.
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
        TutorialHold.Camera = false;
        var director = FindAnyObjectByType<TutorialDirector>();
        if (director == null) director = new GameObject("TutorialDirector").AddComponent<TutorialDirector>();
        director.ResetRun();
    }

    private static void HandleRunEnded(bool victory)
    {
        if (Instance != null) Instance.Close(resume: false);
        TutorGate.Reset();
        TutorialHold.Camera = false;
    }

    private void Awake()
    {
        Instance = this;
        FindOverlay();
    }

    private void FindOverlay()
    {
        overlay = FindAnyObjectByType<TutorialOverlayUI>(FindObjectsInactive.Include);
        hud = overlay != null ? overlay.transform.parent : null;
        if (overlay != null && !overlay.gameObject.activeSelf) overlay.gameObject.SetActive(true);
    }

    private static string Map => MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.map : null;
    private static bool InGameplay => GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Gameplay;
    private static bool CardsVisible { get { var s = CardScreenUI.Find(); return s != null && s.IsVisible; } }

    private void ResetRun()
    {
        if (overlay == null) FindOverlay();
        Close(resume: true);
        bool on = overlay != null && TutorialPrefs.Enabled;
        run.Reset(on, TutorLines.EndlessNight(Map));
        openingStarted = false;
        if (on) TutorGate.Hold(); // cartas do começo esperam o tutorial guiado
    }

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

    private void OnDestroy()
    {
        Unsubscribe();
        if (Instance != this) return;
        Instance = null;
        TutorGate.Reset();
        TutorialHold.Camera = false;
        if (TimeManager.Instance != null) TimeManager.Instance.ResumeBy(this);
    }

    private void HandleOfferReady(IReadOnlyList<CardDefinition> _) => run.RequestToast(TutorialTip.Cards);
    private void HandlePhase(bool night) { if (night) run.NightStarted(); }
    private void HandleEnergy(float cur, float max) { if (max > 0f && cur >= max) run.RequestToast(TutorialTip.UltimateReady); }
    private void HandleRerollDie() => run.RequestToast(TutorialTip.RerollDie);
    private void HandleHealth(float cur, float max) { if (cur > 0f && cur < 0.3f * max) run.RequestToast(TutorialTip.LowHealth); }
    private void HandleMiniBoss() => run.RequestToast(TutorialTip.MiniBoss);
    private void HandleVoidCountdown() => run.RequestToast(TutorialTip.VoidEvent);

    // Boss: segura a câmera nele (a revelação já pausa e vai até ele) e abre o cartão quando ela chega.
    private void HandleBossGroup(IReadOnlyList<Transform> bosses)
    {
        if (bosses == null || bosses.Count == 0 || bosses[0] == null || mode != Mode.None) return;
        bool god = false;
        foreach (var b in bosses) if (b != null && b.GetComponent<DivineGodController>() != null) { god = true; break; }
        var timer = DayTimer.Instance; // noite agora ou começando já já (o 1º boss casa com a 1ª noite)
        bool night = timer != null && (timer.IsNight || (timer.Schedule != null && timer.Schedule.IsNight(timer.RunElapsed + TutorialRun.NightSoonSeconds)));
        var pages = run.BossAppeared(god, night);
        if (pages.Count == 0) return;
        bossPages.Clear();
        foreach (var p in pages) bossPages.Add(Loc.Ui(TutorLines.For(p)));
        bossTarget = bosses[0];
        TutorialHold.Camera = true;
        bossDelay = 0.7f; // tempo da câmera chegar no boss
        mode = Mode.Boss;
        page = -1;
        Pause();
    }

    private void Update()
    {
        if (overlay == null) return;
        PollWorld();
        run.Tick(Time.deltaTime);

        if (!openingStarted && run.Enabled && RunSpecialization.IsSettled && HeroController.Instance != null && InGameplay && !CardsVisible)
            StartOpening();

        if (mode == Mode.Boss && page < 0)
        {
            bossDelay -= Time.unscaledDeltaTime;
            if (bossDelay <= 0f) ShowBossPage(0);
        }
        else if (mode != Mode.None)
        {
            if (mode == Mode.Boss && bossTarget != null) overlay.SetHole(BossHole());
            if (!PauseMenuUI.IsOpen && Time.frameCount != openFrame) HandleInput();
        }

        if (mode == Mode.None && !overlay.ToastBusy && openingStarted)
        {
            var tip = run.NextToast();
            if (tip.HasValue) overlay.ShowToast(Loc.Ui(TutorLines.For(tip.Value)));
        }
    }

    private void LateUpdate()
    {
        if (!unblockAtLateUpdate) return;
        unblockAtLateUpdate = false;
        TutorGate.Blocking = mode != Mode.None;
    }

    // Assuntos sem evento: o mercador e o baú existem.
    private void PollWorld()
    {
        if (HeroCards.Instance != cardsSource)
        {
            if (cardsSource != null) cardsSource.OfferReady -= HandleOfferReady;
            cardsSource = HeroCards.Instance;
            if (cardsSource != null) cardsSource.OfferReady += HandleOfferReady;
        }
        if (!run.Enabled || !openingStarted) return;
        if (Vendor.Instance != null) run.RequestToast(TutorialTip.Merchant);
        var chests = WorldChestSpawnManager.Instance;
        if (chests != null && chests.AliveChestTransform != null) run.RequestToast(TutorialTip.Chest);
    }

    private void StartOpening()
    {
        openingStarted = true;
        mode = Mode.Opening;
        Pause();
        ShowOpeningPage(0);
    }

    private void ShowOpeningPage(int index)
    {
        page = index;
        var steps = TutorialSteps.Opening;
        var step = steps[index];
        bool last = index == steps.Count - 1;
        string text = step.target == TutorialTarget.None ? Loc.Ui(TutorLines.Map(Map)) : Loc.Ui(step.text);
        overlay.ShowCard(text, $"{index + 1}/{steps.Count}", Loc.Ui(last ? UiStrings.TutorialGo : UiStrings.TutorialNext),
            last ? null : Loc.Ui(UiStrings.TutorialSkip), HoleFor(step.target));
        openFrame = Time.frameCount;
        Sfx.Play(SoundId.TutorOpen);
    }

    private void ShowBossPage(int index)
    {
        page = index;
        bool last = index == bossPages.Count - 1;
        string counter = bossPages.Count > 1 ? $"{index + 1}/{bossPages.Count}" : null;
        overlay.ShowCard(bossPages[index], counter, Loc.Ui(last ? UiStrings.TutorialGo : UiStrings.TutorialNext), null, BossHole());
        openFrame = Time.frameCount;
        Sfx.Play(SoundId.TutorOpen);
    }

    private Rect? BossHole() => bossTarget != null ? overlay.RectOfWorld(bossTarget.position + Vector3.up * 0.6f, new Vector2(300f, 300f)) : (Rect?)null;

    private Rect? HoleFor(TutorialTarget target)
    {
        if (hud == null || target == TutorialTarget.None) return null;
        var rects = new List<Rect>();
        void Add(string path) { var t = hud.Find(path) as RectTransform; if (t != null && t.gameObject.activeInHierarchy) rects.Add(overlay.RectOf(t)); }
        switch (target)
        {
            case TutorialTarget.AutoToggles:
                Add("Skills/Background_Skills/Toggle_AutoAttack"); Add("Skills/Background_Skills/Toggle_AutoShift"); Add("Skills/Background_Skills/Toggle_AutoUlt");
                break;
            case TutorialTarget.SkillButtons:
                Add("Skills/Background_Skills/Primary_Attack"); Add("Skills/Background_Skills/Shift"); Add("Skills/Background_Skills/Ultimate");
                break;
            case TutorialTarget.StatChips:
                var chips = hud.Find("Hud_Stats");
                if (chips != null) foreach (Transform c in chips) if (c.gameObject.activeSelf) rects.Add(overlay.RectOf((RectTransform)c));
                break;
            case TutorialTarget.BuildStrip:
                Add("XP_Background"); Add("Inventory_Background"); Add("Atribute_Background");
                break;
        }
        if (rects.Count == 0) return null;
        return SpotlightMath.Hole(rects, 0f, new Rect(-1e5f, -1e5f, 2e5f, 2e5f));
    }

    // Qualquer tecla (menos Esc), clique ou botão do controle avança; clique em "Pular" ou Select pula.
    private void HandleInput()
    {
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && overlay.PointerOverSkip(mouse.position.ReadValue())) { Skip(); return; }
        var pad = Gamepad.current;
        if (pad != null && pad.selectButton.wasPressedThisFrame && mode == Mode.Opening) { Skip(); return; }
        if (AnyPress()) Advance();
    }

    private static bool AnyPress()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame) return true;
        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
        var pad = Gamepad.current;
        return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
            || pad.buttonWest.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame
            || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame);
    }

    private void Advance()
    {
        if (mode == Mode.Opening)
        {
            if (page + 1 < TutorialSteps.Opening.Count) ShowOpeningPage(page + 1);
            else Close(resume: true);
        }
        else if (mode == Mode.Boss)
        {
            if (page + 1 < bossPages.Count) ShowBossPage(page + 1);
            else Close(resume: true);
        }
    }

    // "Pular tutorial" (bug do usuário, 2026-12-22: noite/mercador/baú continuavam aparecendo): acaba o tutorial
    // inteiro — nesta run e nas próximas (o toggle "Tutorial" da tela de mapas desliga; dá pra religar lá).
    private void Skip()
    {
        run.Skip();
        TutorialPrefs.Enabled = false;
        overlay.HideToast();
        Close(resume: true);
    }

    private void Pause()
    {
        TutorGate.Blocking = true;
        if (TimeManager.Instance != null) TimeManager.Instance.PauseBy(this, forced: true);
    }

    private void Close(bool resume)
    {
        bool wasOpen = mode != Mode.None;
        if (overlay != null) overlay.HideCard();
        if (mode == Mode.Opening) TutorGate.Release(); // abre as cartas do começo
        mode = Mode.None;
        page = 0;
        bossTarget = null;
        TutorialHold.Camera = false;
        unblockAtLateUpdate = true; // a tecla que fechou não escolhe carta neste frame
        if (wasOpen && resume) Sfx.Play(SoundId.TutorClose);
        if (TimeManager.Instance != null) TimeManager.Instance.ResumeBy(this);
    }

    // Eval/testes: fecha o que estiver aberto (equivale a "Pular").
    public void CloseNow() => Close(resume: true);
}
