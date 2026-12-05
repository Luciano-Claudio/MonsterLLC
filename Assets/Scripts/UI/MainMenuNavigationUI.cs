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
    // Loja permanente (2026-11-27): clicar num herói abre o Select_Confirm (Play / Upgrade); Upgrade abre o
    // Stats_Painel. Esc: Select_Confirm -> fecha; Stats_Painel -> lista de heróis.
    private enum MenuState { Main, Credits, Settings, HeroSelect, HeroConfirm, Stats, MapSelect }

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
    private Button upgradeButton;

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
        statsPanel = herosPanel.transform.Find("Stats_Painel")?.gameObject;
        if (statsPanel != null) shop = statsPanel.GetComponent<PermanentShopUI>() ?? statsPanel.AddComponent<PermanentShopUI>();
        if (selectConfirm != null)
        {
            upgradeButton = selectConfirm.transform.Find("Upgrade")?.GetComponent<Button>();
            upgradeButton?.onClick.AddListener(OpenStats);
            selectConfirm.transform.Find("Play_Game")?.GetComponent<Button>()?.onClick.AddListener(OpenMapSelect);
        }
        statsPanel?.transform.Find("Background/Back_To_Hero_Painel")?.GetComponent<Button>()?.onClick.AddListener(GoBack);

        // Etapas 1+2 (spec 5.1): a run é de uma vez só — sem Continue. O botão fica escondido
        // (o usuário remove da cena quando quiser).
        var continueButton = menuButtons.transform.Find("Continue");
        if (continueButton != null) continueButton.gameObject.SetActive(false);
        WireButton(menuButtons.transform, "New_Game", OpenHeroSelect);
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
    private void WireHeroCards()
    {
        var content = herosPanel.transform.Find("Heros_Scroll_View/Viewport/Content");
        foreach (var button in content.GetComponentsInChildren<Button>(true))
        {
            string heroKey = button.transform.parent.name.Replace("_Card", "").Replace("_", "");
            button.onClick.AddListener(() => OnHeroChosen(heroKey));

            var hover = button.gameObject.AddComponent<HeroCardHoverUI>();
            hover.Setup(heroKey, heroDisplayTable);
        }
    }

    // 2026-12-05: cada card é um mapa (Heartlands, Badlands, Dreadwood, Ashlands, The_Void) — a chave sai do
    // nome do card (MapCatalog.KeyFromCardName) e vai pro clique (bioma do mapa) e pro popup de hover.
    private void WireWorldCards()
    {
        var content = mapPanel.transform.Find("Map_Scroll_View/Viewport/Content");
        foreach (var button in content.GetComponentsInChildren<Button>(true))
        {
            string worldKey = MapCatalog.KeyFromCardName(button.transform.parent.name);
            button.onClick.AddListener(() => OnWorldChosen(worldKey));

            var hover = button.gameObject.AddComponent<WorldCardHoverUI>();
            hover.Setup(worldKey, worldDisplayTable);
        }
    }

    private void ShowOnly(GameObject active)
    {
        menuButtons.SetActive(active == menuButtons);
        creditsPanel.SetActive(active == creditsPanel);
        settingsPanel.SetActive(active == settingsPanel);
        herosPanel.SetActive(active == herosPanel);
        mapPanel.SetActive(active == mapPanel);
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
        if (statsPanel != null) statsPanel.SetActive(false);
    }

    // Card do herói -> Select_Confirm (Play / Upgrade). Sem Select_Confirm na cena: direto pro mapa (como antes).
    private void OnHeroChosen(string heroKey)
    {
        selectedHero = heroKey;
        if (selectConfirm == null) { OpenMapSelect(); return; }
        state = MenuState.HeroConfirm;
        var catalog = PermanentUpgradeCatalog.Load();
        var entry = catalog != null ? catalog.Find(heroKey) : null;
        var icon = selectConfirm.transform.Find("Icon_Hero")?.GetComponent<Image>();
        var iconSprite = entry == null ? null : entry.confirmIcon != null ? entry.confirmIcon : entry.heroImage;
        if (icon != null && iconSprite != null) icon.sprite = iconSprite;
        var label = selectConfirm.transform.Find("Hero_Name")?.GetComponent<TMPro.TMP_Text>();
        if (label != null) label.text = heroKey;
        if (upgradeButton != null) upgradeButton.interactable = entry != null && entry.upgrades.Count > 0; // só os heróis da alpha têm loja
        if (statsPanel != null) statsPanel.SetActive(false);
        selectConfirm.SetActive(true);
    }

    private void OpenMapSelect()
    {
        if (selectConfirm != null) selectConfirm.SetActive(false);
        state = MenuState.MapSelect;
        ShowOnly(mapPanel);
    }

    private void OpenStats()
    {
        if (statsPanel == null || shop == null || string.IsNullOrEmpty(selectedHero)) return;
        if (selectConfirm != null) selectConfirm.SetActive(false);
        state = MenuState.Stats;
        statsPanel.SetActive(true);
        shop.Open(selectedHero);
    }

    private void CloseHeroOverlays()
    {
        if (selectConfirm != null) selectConfirm.SetActive(false);
        if (statsPanel != null) statsPanel.SetActive(false);
        state = MenuState.HeroSelect;
        selectedHero = null;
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
                ShowMainMenu();
                break;
            case MenuState.HeroConfirm:
            case MenuState.Stats:
                CloseHeroOverlays(); // fica na lista de heróis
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
