using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu de pause da _TestScene (Esc). Vive no GameObject "Canvas" (o HUD, sempre ativo) e acha o
// resto por Find relativo — mesmo padrão do MainMenuNavigationUI: zero campo pra arrastar no
// Inspector, só precisa adicionar este componente ao "Canvas".
//
// Esc (ação "Pause" do PlayerControls) sempre volta exatamente 1 passo: Settings -> Menu_Esc;
// Menu_Esc -> fecha (volta pro jogo); fechado -> abre o Menu_Esc. O botão "Resume" faz a mesma
// coisa que o Esc faria estando no Menu_Esc, e "Close" do Settings faz a mesma coisa que o Esc
// faria estando no Settings — de propósito (botão visível = mesmo atalho).
public class PauseMenuUI : MonoBehaviour
{
    private enum MenuState { Closed, Menu, Settings }

    private GameObject menuEscPanel;
    private GameObject settingsPanel;

    private MenuState state = MenuState.Closed;
    private PlayerControls controls;

    // A tela de cartas ignora as teclas 1/2/3 com o menu de pausa aberto por cima.
    public static bool IsOpen { get; private set; }

    private void Awake()
    {
        menuEscPanel = transform.Find("Menu_Esc").gameObject;
        settingsPanel = transform.Find("Settings").gameObject;

        WireButton(menuEscPanel.transform, "Resume", CloseMenu);
        WireButton(menuEscPanel.transform, "Settings", OpenSettings);
        WireButton(menuEscPanel.transform, "Main_Menu", GoToMainMenu);
        WireButton(menuEscPanel.transform, "Exit", QuitGame);

        WireButton(settingsPanel.transform, "Close", OpenMenu);

        controls = PlayerControlsFactory.Create(); // teclas trocadas na aba Controls valem aqui também
        controls.Gameplay.Pause.performed += ctx => GoBack();

        menuEscPanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    private void OnEnable() => controls?.Enable();
    private void OnDisable() { controls?.Disable(); IsOpen = false; }

    private void Update()
    {
        // B do controle = voltar, só com a pausa aberta (no jogo, B é a habilidade de sobrevivência).
        if (state != MenuState.Closed && GamepadMenuSupport.BackPressedThisFrame) GoBack();
    }

    private static void WireButton(Transform root, string path, UnityEngine.Events.UnityAction action) =>
        root.Find(path).GetComponent<Button>().onClick.AddListener(action);

    private void GoBack()
    {
        if (RebindCapture.IsBlocking) return; // Esc/Start durante "aperte uma tecla" só cancela a captura
        switch (state)
        {
            case MenuState.Closed:
                if (!CanOpenNow()) return; // loading, tela de especialização etc.: Esc não faz nada
                OpenMenu();
                break;
            case MenuState.Menu:
                CloseMenu();
                break;
            case MenuState.Settings:
                OpenMenu(); // já fecha o Settings e reabre o Menu_Esc
                break;
        }
    }

    private static bool CanOpenNow() => PauseGateRules.CanOpen(
        inGameplay: GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Gameplay,
        loadingVisible: LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsShowing,
        heroPresent: HeroController.Instance != null,
        specializationSettled: RunSpecialization.IsSettled);

    private void OpenMenu()
    {
        bool wasClosed = state == MenuState.Closed;
        if (wasClosed) Sfx.Play(SoundId.Pause); // sistema de som
        state = MenuState.Menu;
        IsOpen = true;
        menuEscPanel.SetActive(true);
        settingsPanel.SetActive(false);

        // Só pausa de verdade na transição Closed -> Menu — vindo do Settings já está pausado,
        // chamar de novo não quebra nada (TimeManager.Pause() é idempotente), mas não precisa.
        if (wasClosed) TimeManager.Instance.PauseBy(this);
    }

    private void CloseMenu()
    {
        state = MenuState.Closed;
        IsOpen = false;
        menuEscPanel.SetActive(false);
        settingsPanel.SetActive(false);

        // Despausa aqui, não só reagindo ao Esc — clicar em "Resume" com o mouse precisa
        // despausar igual, já que esse é o único jeito de fechar o menu a partir dele.
        // Etapas 1+2: pausa com dono — a tela de cartas/câmera de boss continuam segurando a pausa delas.
        TimeManager.Instance.ResumeBy(this);
    }

    private void OpenSettings()
    {
        state = MenuState.Settings;
        menuEscPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private static void GoToMainMenu() => RunExit.ToMainMenu(); // D9.5 — mesma saída limpa da morte (ver RunExit)

    private static void QuitGame() => Application.Quit();
}
