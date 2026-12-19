using UnityEngine;
using UnityEngine.UI;

// Navegação do Main Menu (Exit/Credits/Settings/Continue/New_Game + Heros_Painel/Map_Painel).
// Vive no GameObject "Panel" (filho do Canvas, sempre ativo) e acha todo o resto por Find
// relativo — mesmo padrão do InventoryPanelController/InventoryTabUI: zero campo pra arrastar
// no Inspector, só precisa adicionar este componente ao "Panel".
//
// Esc (ação "Pause" do PlayerControls) sempre volta exatamente 1 passo:
// Credits/Settings/Heros_Painel -> Main Menu; Map_Painel -> Heros_Painel (resetando a escolha
// do herói). Os botões "Back_To_Menu" (Heros_Painel/Map_Painel) e "Close" (Settings) fazem a
// mesma coisa que o Esc faria na tela em que estão, de propósito (botão visível = mesmo atalho).
public class MainMenuNavigationUI : MonoBehaviour
{
    // Loja geral (2026-12-18): o botão Upgrades do menu principal abre o Stats_Painel (loja da conta);
    // Esc/Voltar nele -> menu principal. Clicar num herói vai direto pros mapas (o Select_Confirm não aparece mais).
    private enum MenuState { Main, Credits, Settings, HeroSelect, Stats, MapSelect }

    [Tooltip("Vida base/ataque base/história por herói, pro popup de hover do Hero Select (GDD Deadline 8.1, Seção 6).")]
    [SerializeField] private HeroDisplayTableSO heroDisplayTable;

    [Tooltip("Descrição por mundo/mapa, pro popup de hover do Map Select.")]
    [SerializeField] private WorldDisplayTableSO worldDisplayTable;

    private GameObject menuButtons;
    private GameObject creditsPanel;
    private GameObject settingsPanel;
    private GameObject herosPanel;
    private GameObject mapPanel;
    private GameObject selectConfirm;
    private GameObject statsPanel;
    private PermanentShopUI shop;

    private HeroCardHoverUI firstHero;
    private WorldCardHoverUI firstWorld;

    private MenuState state = MenuState.Main;
    private string selectedHero;
    private PlayerControls controls;

    private void Awake()
    {
        menuButtons = transform.Find("Menu_Buttons").gameObject;
        creditsPanel = transform.Find("Credits").gameObject;
        settingsPanel = transform.Find("Settings").gameObject;
        herosPanel = transform.Find("Heros_Painel").gameObject;
        mapPanel = transform.Find("Map_Painel").gameObject;
        selectConfirm = herosPanel.transform.Find("Select_Confirm")?.gameObject;
        statsPanel = transform.Find("Stats_Painel")?.gameObject;
        if (statsPanel != null) shop = statsPanel.GetComponent<PermanentShopUI>() ?? statsPanel.AddComponent<PermanentShopUI>();
        statsPanel?.transform.Find("Background/Back_To_Hero_Painel")?.GetComponent<Button>()?.onClick.AddListener(GoBack);

        // Etapas 1+2 (spec 5.1): a run é de uma vez só — sem Continue. O botão fica escondido
        // (o usuário remove da cena quando quiser).
        var continueButton = menuButtons.transform.Find("Continue");
        if (continueButton != null) continueButton.gameObject.SetActive(false);
        WireButton(menuButtons.transform, "New_Game", OpenHeroSelect);
        if (menuButtons.transform.Find("Upgrades") != null) WireButton(menuButtons.transform, "Upgrades", OpenStats);
        WireButton(menuButtons.transform, "Settings", OpenSettings);
        WireButton(menuButtons.transform, "Credits", OpenCredits);
        WireButton(menuButtons.transform, "Exit", QuitGame);

        WireButton(settingsPanel.transform, "Close", GoBack);
        creditsPanel.transform.Find("Credits_Window/Close")?.GetComponent<Button>()?.onClick.AddListener(GoBack); // painel montado por Tools/UI/Montar painel de créditos
        WireButton(herosPanel.transform, "Back_To_Menu", GoBack);
        WireButton(mapPanel.transform, "Back_To_Menu", GoBack);

        WireHeroCards();
        WireWorldCards();

        controls = PlayerControlsFactory.Create(); // teclas trocadas na aba Controls valem aqui também
        // Com a tela de loading por cima, o menu por trás não navega (Esc/B não fazem nada).
        controls.Gameplay.Pause.performed += ctx => { if (!LoadingVisible) GoBack(); };

        ShowMainMenu();
    }

    private void OnEnable() => controls?.Enable();
    private void OnDisable() => controls?.Disable();

    private void Update()
    {
        if (GamepadMenuSupport.BackPressedThisFrame && !LoadingVisible) GoBack(); // B do controle = voltar
    }

    private static bool LoadingVisible => LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsShowing;

    private static void WireButton(Transform root, string path, UnityEngine.Events.UnityAction action) =>
        root.Find(path).GetComponent<Button>().onClick.AddListener(action);

    // Os 10 cards (<Hero>_Card) ficam em Heros_Scroll_View/Viewport/Content; o Button de
    // verdade mora num filho ANINHADO também chamado "Card" (não no <Hero>_Card raiz) — por
    // isso GetComponentsInChildren, não Find direto. A chave do herói (p.ex. "BloodMage") sai
    // do nome do card raiz, removendo o sufixo "_Card" e os "_" (== nome da classe C# do
    // herói, mesma convenção do heroToSpawn/availableHeroes em MainMenuUI).
    // UI fase 2 (2026-12-18): cards em Hero_Grid (sem rolagem) e painel fixo Detail_Panel à direita.
    private void WireHeroCards()
    {
        var content = herosPanel.transform.Find("Hero_Grid") ?? herosPanel.transform.Find("Heros_Scroll_View/Viewport/Content");
        var panel = DetailPanelOf(herosPanel);
        foreach (var button in content.GetComponentsInChildren<Button>(true))
        {
            var card = button.transform.parent;
            string heroKey = card.name.Replace("_Card", "").Replace("_", "");
            button.onClick.AddListener(() => OnHeroChosen(heroKey));

            var hover = button.gameObject.AddComponent<HeroCardHoverUI>();
            hover.Setup(heroKey, heroDisplayTable, panel, card.GetComponent<Image>()?.sprite,
                card.Find("Icon")?.GetComponent<Image>()?.sprite, CardLabel(card));
            if (firstHero == null) firstHero = hover;
        }
    }

    // Nome embaixo do card: o TMP que não está dentro do botão "Card".
    private static TMPro.TMP_Text CardLabel(Transform card)
    {
        foreach (Transform c in card) { var t = c.GetComponent<TMPro.TMP_Text>(); if (t != null) return t; }
        return null;
    }

    private static MenuDetailPanelUI DetailPanelOf(GameObject screen)
    {
        var t = screen.transform.Find("Detail_Panel");
        if (t == null) return null;
        return t.GetComponent<MenuDetailPanelUI>() ?? t.gameObject.AddComponent<MenuDetailPanelUI>();
    }

    // 2026-12-05: cada card é um mapa (Heartlands, Badlands, Dreadwood, Ashlands, The_Void) — a chave sai do
    // nome do card (MapCatalog.KeyFromCardName) e vai pro clique (bioma do mapa) e pro popup de hover.
    private void WireWorldCards()
    {
        var content = mapPanel.transform.Find("Map_Grid") ?? mapPanel.transform.Find("Map_Scroll_View/Viewport/Content");
        var panel = DetailPanelOf(mapPanel);
        foreach (var button in content.GetComponentsInChildren<Button>(true))
        {
            var card = button.transform.parent;
            string worldKey = MapCatalog.KeyFromCardName(card.name);
            button.onClick.AddListener(() => OnWorldChosen(worldKey));

            var hover = button.gameObject.AddComponent<WorldCardHoverUI>();
            hover.Setup(worldKey, worldDisplayTable, panel, card.GetComponent<Image>()?.sprite);
            if (firstWorld == null) firstWorld = hover;
        }
    }

    private void ShowOnly(GameObject active)
    {
        menuButtons.SetActive(active == menuButtons);
        creditsPanel.SetActive(active == creditsPanel);
        settingsPanel.SetActive(active == settingsPanel);
        herosPanel.SetActive(active == herosPanel);
        mapPanel.SetActive(active == mapPanel);
        if (statsPanel != null) statsPanel.SetActive(active == statsPanel);
    }

    private void ShowMainMenu()
    {
        state = MenuState.Main;
        ShowOnly(menuButtons);
    }

    private void OpenCredits()
    {
        state = MenuState.Credits;
        ShowOnly(creditsPanel);
    }

    private void OpenSettings()
    {
        state = MenuState.Settings;
        ShowOnly(settingsPanel);
    }

    private void OpenHeroSelect()
    {
        state = MenuState.HeroSelect;
        selectedHero = null;
        ShowOnly(herosPanel);
        if (selectConfirm != null) selectConfirm.SetActive(false);
        firstHero?.Present();
    }

    // Card do herói -> direto pra escolha de mapa.
    private void OnHeroChosen(string heroKey)
    {
        selectedHero = heroKey;
        OpenMapSelect();
    }

    private void OpenMapSelect()
    {
        if (selectConfirm != null) selectConfirm.SetActive(false);
        state = MenuState.MapSelect;
        ShowOnly(mapPanel);
        firstWorld?.Present();
    }

    private void OpenStats()
    {
        if (statsPanel == null || shop == null) return;
        state = MenuState.Stats;
        ShowOnly(statsPanel);
        shop.Open();
    }

    private void OnWorldChosen(string map)
    {
        if (MainMenuUI.Instance != null) MainMenuUI.Instance.StartRun(selectedHero, map);
        else Debug.LogWarning("[MainMenuNavigationUI] MainMenuUI não está nesta cena — New Game não inicia a run de verdade ainda.");
    }

    private void GoBack()
    {
        if (RebindCapture.IsBlocking) return; // Esc/Start durante "aperte uma tecla" só cancela a captura
        switch (state)
        {
            case MenuState.Credits:
            case MenuState.Settings:
            case MenuState.HeroSelect:
            case MenuState.Stats:
                ShowMainMenu();
                break;
            case MenuState.MapSelect:
                OpenHeroSelect(); // já reseta selectedHero e reabre o Heros_Painel
                break;
            case MenuState.Main:
                break; // nada a fazer, já está na tela inicial
        }
    }

    private static void QuitGame() => Application.Quit();
}
