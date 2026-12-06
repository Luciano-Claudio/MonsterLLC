using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 2026-12-06 — reorganiza o Main_Menu no "jeito Credits" (feedback da alpha: tudo grande demais).
// Regras:
// - escala da pixel art: peças pequenas (botões, cartas, ícones, ouro) a 4x (1 pixel da arte = 4 px em 1080p);
//   janelas numa escala inteira que caiba;
// - texto em 4 tamanhos fixos, sem auto-size: título 72 dourado, seção 46 dourado, texto 38 branco,
//   nota 28 branco translúcido;
// - cada tela é uma janela centralizada sobre o fundo escurecido igual ao do Credits, com título dourado.
// Mantém todos os nomes que o código procura (MainMenuNavigationUI, loja, cards). Apply é idempotente.
public static class MainMenuRestyle
{
    public const int Px = 4;
    public const float Title = 72f, Section = 46f, Body = 38f, Note = 28f;
    public static readonly Color Gold = new(1f, 0.82f, 0.4f);
    public static readonly Color NoteColor = new(1f, 1f, 1f, 0.7f);
    public const string GameName = "HeroShatter";
    public const float ButtonSmall = 30f; // texto de botão com palavra longa (abas, Reset Default, Upgrade Hero)
    public const float CardName = 28f; // nome embaixo das cartas (5 lado a lado)
    private static TMP_FontAsset font;

    [MenuItem("Tools/UI/Restilizar menu principal")]
    public static void Run()
    {
        var nav = Object.FindAnyObjectByType<MainMenuNavigationUI>(FindObjectsInactive.Include);
        if (nav == null) { Debug.LogError("[MainMenuRestyle] abra a cena Main_Menu"); return; }
        var scene = nav.gameObject.scene;
        if (scene.isDirty) { Debug.LogError("[MainMenuRestyle] salve a cena antes (há mudanças não salvas)"); return; }
        string backup = Path.Combine(Path.GetTempPath(), "Main_Menu.before-restyle.unity");
        File.Copy(scene.path, backup, true);
        Undo.RegisterFullObjectHierarchyUndo(nav.gameObject, "Restilizar menu");
        Apply(nav.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MainMenuRestyle] menu restilizado e cena salva (backup: " + backup + ")");
    }

    public static void Apply(Transform menu)
    {
        var dim = menu.Find("Credits")?.GetComponent<Image>();
        font = menu.Find("Credits/Credits_Window/Title")?.GetComponent<TMP_Text>()?.font;
        MainScreen(menu);
        Gold_(menu.Find("Gold"));
        SettingsTexts(menu.Find("Settings"));
        HeroPanel(menu.Find("Heros_Painel"), dim);
        MapPanel(menu.Find("Map_Painel"), dim);
    }

    // ---------- tela inicial ----------
    private static void MainScreen(Transform menu)
    {
        var buttons = menu.Find("Menu_Buttons") as RectTransform;
        if (buttons == null) return;
        Place(buttons, new Vector2(-520f, -110f), new Vector2(400f, 440f));
        var logo = (menu.Find("Logo") ?? buttons.Find("Logo")) as RectTransform;
        if (logo != null)
        {
            logo.SetParent(buttons, false); // some junto com os botões quando uma janela abre
            var t = logo.GetComponent<TMP_Text>();
            t.text = GameName;
            Text(t, 120f, Gold);
            t.alignment = TextAlignmentOptions.Center;
            Place(logo, new Vector2(0f, 360f), new Vector2(900f, 160f));
        }
        string[] order = { "New_Game", "Settings", "Credits", "Exit" };
        for (int i = 0; i < order.Length; i++)
        {
            var b = buttons.Find(order[i]) as RectTransform;
            if (b == null) continue;
            NativeSize(b, Px);
            b.anchoredPosition = new Vector2(0f, 165f - i * 110f);
            ButtonText(b, Body);
        }
    }

    private static void Gold_(Transform gold)
    {
        if (gold is not RectTransform rt) return;
        NativeSize(rt, Px); // 48x32 -> 192x128
        rt.anchoredPosition = new Vector2(-820f, 455f);
        var label = rt.Find("Gold") as RectTransform;
        if (label != null)
        {
            label.anchoredPosition = new Vector2(34f, 0f);
            label.sizeDelta = new Vector2(80f, 50f);
            Text(label.GetComponent<TMP_Text>(), Body, null);
        }
    }

    // ---------- Settings: mesma janela do Credits, só a escala de texto ----------
    private static void SettingsTexts(Transform settings)
    {
        if (settings == null) return;
        foreach (var t in settings.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<Toggle>(true) != null) { Text(t, 20f, null); continue; } // nomes dos temas, lado a lado
            if (t.GetComponentInParent<Button>(true) != null) { Text(t, t.transform.parent.name == "Reset_Default" ? 24f : ButtonSmall, null); continue; }
            if (!t.enableAutoSizing && t.fontSize <= Body) continue;
            Text(t, Body, null);
        }
    }

    // ---------- escolha de herói ----------
    private static void HeroPanel(Transform panel, Image dim)
    {
        if (panel is not RectTransform) return;
        var window = Window(panel, dim, "Choose Your Hero");
        var scroll = panel.Find("Heros_Scroll_View") as RectTransform;
        if (scroll != null)
        {
            Place(scroll, new Vector2(0f, 60f), new Vector2(1120f, 330f));
            Cards(scroll.Find("Viewport/Content"), "Name");
        }
        var confirm = panel.Find("Select_Confirm") as RectTransform;
        if (confirm != null)
        {
            confirm.anchoredPosition = new Vector2(0f, -255f);
            confirm.localScale = Vector3.one * 0.75f;
            foreach (var t in confirm.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name == "Hero_Name") { Text(t, Section / 0.75f, Gold); ((RectTransform)t.transform).sizeDelta = new Vector2(420f, 100f); t.alignment = TextAlignmentOptions.Left; ((RectTransform)t.transform).anchoredPosition = new Vector2(-180f, 0f); continue; }
                Text(t, (t.transform.parent.name == "Upgrade" ? ButtonSmall : Body) / 0.75f, null);
            }
        }
        BackButton(panel.Find("Back_To_Menu"), window);
        var stats = panel.Find("Stats_Painel/Background") as RectTransform;
        if (stats != null)
        {
            const float k = 0.7f;
            stats.localScale = Vector3.one * k;
            if (dim != null) { var root = stats.parent.GetComponent<Image>(); root.sprite = dim.sprite; root.type = dim.type; root.color = new Color(0f, 0f, 0f, 0.7f); }
            foreach (var t in stats.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.transform.parent == stats && t.name == "Text (TMP)") { t.text = "Hero Upgrades"; Text(t, Section / k, Gold); continue; } // era "Selecao de atributos" (o jogo é em inglês)
                if (t.name == "Name_Permanent_Stat") { Text(t, Note / k, null); continue; }
                if (t.name == "Description_Permanent_Stat") { Text(t, Body / k, null, true); continue; }
                if (t.transform.parent.name == "Sell_Everything") { t.text = "Sell All Upgrades"; Text(t, Note / k, null); continue; }
                if (t.transform.parent.name == "Back_To_Hero_Painel") { Text(t, ButtonSmall / k, null); continue; }
                Text(t, Body / k, null);
            }
        }
    }

    // Janela de upgrades (Stats_Painel/Background, moldura Menu_Stats_6 176x128) a 8x = 1408x1024 na tela, cobrindo a
    // janela de herói. O conteúdo continua na escala 0,7 (cards do tamanho aprovado); só o espaço local cresce, e o
    // viewport passa a mostrar 2 fileiras de cards. Mexe só no Stats_Painel (menu próprio: não desfaz ajustes à mão).
    [MenuItem("Tools/UI/Ajustar janela de upgrades")]
    public static void RunStatsWindow()
    {
        var nav = Object.FindAnyObjectByType<MainMenuNavigationUI>(FindObjectsInactive.Include);
        if (nav == null) { Debug.LogError("[MainMenuRestyle] abra a cena Main_Menu"); return; }
        var scene = nav.gameObject.scene;
        if (scene.isDirty) { Debug.LogError("[MainMenuRestyle] salve a cena antes (há mudanças não salvas)"); return; }
        File.Copy(scene.path, Path.Combine(Path.GetTempPath(), "Main_Menu.before-stats.unity"), true);
        var bg = nav.transform.Find("Heros_Painel/Stats_Painel/Background") as RectTransform;
        if (bg == null) { Debug.LogError("[MainMenuRestyle] Stats_Painel/Background não encontrado"); return; }
        Undo.RegisterFullObjectHierarchyUndo(bg.gameObject, "Janela de upgrades");
        StatsWindow(bg);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void StatsWindow(RectTransform bg)
    {
        const float k = 0.7f;
        bg.localScale = Vector3.one * k;
        bg.anchoredPosition = Vector2.zero;
        bg.sizeDelta = new Vector2(176 * 8, 128 * 8) / k; // 1408x1024 na tela
        void At(string name, Vector2 pos, Vector2? size = null)
        {
            var rt = bg.Find(name) as RectTransform;
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            if (size.HasValue) rt.sizeDelta = size.Value;
        }
        At("Text (TMP)", new Vector2(0f, 610f));
        At("Hero_Image", new Vector2(-780f, 520f), new Vector2(320f, 320f));
        At("Back_To_Hero_Painel", new Vector2(810f, 600f));
        At("Sell_Everything", new Vector2(0f, 480f));
        At("Scroll View", new Vector2(0f, 10f), new Vector2(1420f, 800f));
        At("Background_Description", new Vector2(0f, -540f));
        // Nome longo do card (ex. "Ultimate Generation") não cabe no tamanho de nota: diminui só ele.
        foreach (var t in bg.GetComponentsInChildren<TMP_Text>(true))
            if (t.name == "Name_Permanent_Stat")
            {
                Text(t, (t.text.Length > 12 ? 20f : Note) / k, null);
            }
    }

    // ---------- escolha de mapa ----------
    private static void MapPanel(Transform panel, Image dim)
    {
        if (panel is not RectTransform) return;
        var window = Window(panel, dim, "Choose Your Map");
        var scroll = panel.Find("Map_Scroll_View") as RectTransform;
        if (scroll != null)
        {
            Place(scroll, new Vector2(0f, -10f), new Vector2(1120f, 400f));
            var content = scroll.Find("Viewport/Content");
            Cards(content, "Text (TMP)");
            if (content != null)
                foreach (var t in content.GetComponentsInChildren<TMP_Text>(true))
                    if (t.name == "Text (TMP) (1)") // "recommended"
                    {
                        Text(t, Note, null);
                        var rt = (RectTransform)t.transform;
                        rt.anchoredPosition = new Vector2(0f, 132f);
                        rt.sizeDelta = new Vector2(220f, 36f);
                    }
        }
        BackButton(panel.Find("Back_To_Menu"), window);
    }

    // Cartas 40x56 a 4x (160x224), nome embaixo em texto 38.
    private static void Cards(Transform content, string nameChild)
    {
        if (content == null) return;
        var grid = content.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.cellSize = new Vector2(134f, 56 * Px); // fundo mais estreito que a moldura (proporção 230:275 da cena)
            grid.spacing = new Vector2(80f, 100f);
            grid.padding = new RectOffset(20, 20, 50, 60);
        }
        foreach (Transform card in content)
        {
            var frame = card.Find("Card") as RectTransform;
            if (frame != null)
            {
                frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
                frame.anchoredPosition = Vector2.zero;
                frame.sizeDelta = new Vector2(40 * Px, 56 * Px);
            }
            var icon = card.Find("Icon") as RectTransform;
            if (icon != null) { NativeSize(icon, 6); icon.anchoredPosition = Vector2.zero; }
            foreach (Transform c in card)
            {
                var img = c.GetComponent<Image>();
                if (c.name == "Image" && img != null && img.sprite != null) { NativeSize((RectTransform)c, Px); ((RectTransform)c).anchoredPosition = Vector2.zero; }
                var t = c.GetComponent<TMP_Text>();
                if (t != null && (c.name == nameChild || (nameChild == "Name" && c.name != "Text (TMP) (1)")) && c.name != "Text (TMP) (1)")
                {
                    Text(t, CardName, null);
                    var rt = (RectTransform)c;
                    rt.anchoredPosition = new Vector2(0f, -136f);
                    rt.sizeDelta = new Vector2(220f, 44f);
                }
            }
        }
    }

    // Fundo escurecido igual ao Credits + janela (moldura do próprio painel, a 8x) + título dourado.
    private static RectTransform Window(Transform panel, Image dim, string title)
    {
        var bg = panel.GetComponent<Image>();
        var frameSprite = bg.sprite != null && bg.sprite.name != (dim != null && dim.sprite != null ? dim.sprite.name : "") ? bg.sprite : null;
        var window = panel.Find("Window") as RectTransform;
        if (window == null)
        {
            var go = new GameObject("Window", typeof(RectTransform), typeof(Image));
            go.layer = panel.gameObject.layer;
            window = (RectTransform)go.transform;
            window.SetParent(panel, false);
            window.SetAsFirstSibling();
            var img = go.GetComponent<Image>();
            img.sprite = frameSprite;
            img.raycastTarget = true;
        }
        var wimg = window.GetComponent<Image>();
        if (wimg.sprite == null) wimg.sprite = frameSprite;
        Place(window, new Vector2(0f, 0f), new Vector2(160 * 8, 96 * 8));
        if (dim != null) { bg.sprite = dim.sprite; bg.type = dim.type; bg.color = dim.color; }

        var titleRt = window.Find("Title") as RectTransform;
        if (titleRt == null)
        {
            var go = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.layer = panel.gameObject.layer;
            titleRt = (RectTransform)go.transform;
            titleRt.SetParent(window, false);
            go.GetComponent<TextMeshProUGUI>().raycastTarget = false;
        }
        var tt = titleRt.GetComponent<TMP_Text>();
        if (font != null) tt.font = font;
        tt.text = title;
        Text(tt, Title, Gold);
        tt.alignment = TextAlignmentOptions.Center;
        Place(titleRt, new Vector2(0f, 290f), new Vector2(900f, 100f));
        return window;
    }

    private static void BackButton(Transform back, RectTransform window)
    {
        if (back is not RectTransform rt) return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        NativeSize(rt, Px); // 54x22 -> 216x88
        rt.anchoredPosition = new Vector2(-490f, 290f);
        var icon = rt.Find("Image") as RectTransform;
        if (icon != null) { NativeSize(icon, Px); icon.anchoredPosition = new Vector2(-62f, 3f); }
        var label = rt.Find("Text (TMP)") as RectTransform;
        if (label != null)
        {
            label.anchoredPosition = new Vector2(18f, 3f);
            label.sizeDelta = new Vector2(-70f, -16f);
            Text(label.GetComponent<TMP_Text>(), Body, null);
        }
    }

    // ---------- utilitários ----------
    private static void ButtonText(RectTransform button, float size)
    {
        var label = button.Find("Text (TMP)") as RectTransform;
        if (label == null) return;
        label.anchoredPosition = new Vector2(0f, 3f);
        label.sizeDelta = new Vector2(-24f, -16f);
        Text(label.GetComponent<TMP_Text>(), size, null);
    }

    private static void Text(TMP_Text t, float size, Color? color, bool wrap = false)
    {
        if (t == null) return;
        t.enableAutoSizing = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.fontSize = size;
        t.overflowMode = TextOverflowModes.Overflow;
        if (color.HasValue) t.color = color.Value;
    }

    private static void NativeSize(RectTransform rt, int px)
    {
        var img = rt.GetComponent<Image>();
        if (img == null || img.sprite == null) return;
        rt.sizeDelta = img.sprite.rect.size * px;
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
