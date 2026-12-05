using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 2026-12-05 — monta o painel de créditos dentro de Canvas/Main_Menu/Credits (cena Main_Menu), no mesmo estilo do
// painel de Settings: moldura UI_Buttons_Painel_34, botão Close, rolagem igual à aba Controls, fonte ThaleahFat.
// Fonte dos nomes: Assets/Credits.txt. Para mudar os créditos: editar Entries abaixo e rodar o menu de novo
// (apaga e recria só o Credits_Window; o resto da cena fica intacto).
public static class CreditsPanelBuilder
{
    public const string WindowName = "Credits_Window";
    private static readonly Color Gold = new(1f, 0.82f, 0.4f);
    private static readonly Color LinkColor = new(0.6f, 0.85f, 1f);

    private struct Entry
    {
        public string header, name, url, note;
        public Entry(string header, string name = null, string url = null, string note = null)
        { this.header = header; this.name = name; this.url = url; this.note = note; }
    }

    private static readonly Entry[] Entries =
    {
        new("Created by"),
        new(null, "Luciano Claudio", null, "Game Design & Programming"),
        new("Art"),
        new(null, "Krishna Palacio", "https://krishna-palacio.itch.io/"),
        new(null, "Luciano Claudio", null, "Additional art edits"),
        new("Music"),
        new(null, "xDeviruchi", "https://xdeviruchi.itch.io/"),
        new(null, "HydroGene", "https://hydrogene.itch.io/"),
        new("SFX & Ambience"),
        new(null, "northlineshop", "https://northlineshop.itch.io/"),
        new(null, "Magory", "https://magory.itch.io/"),
        new("Thank you for playing!"),
    };

    [MenuItem("Tools/UI/Montar painel de créditos")]
    public static void Build()
    {
        var nav = Object.FindAnyObjectByType<MainMenuNavigationUI>(FindObjectsInactive.Include);
        if (nav == null) { Debug.LogError("[CreditsPanelBuilder] abra a cena Main_Menu"); return; }
        var credits = nav.transform.Find("Credits");
        var settings = nav.transform.Find("Settings");
        var controlsScroll = settings != null ? settings.Find("Controls") : null;
        var close = settings != null ? settings.Find("Close") : null;
        var sampleText = settings != null ? settings.Find("Header/Sound/Text (TMP)")?.GetComponent<TMP_Text>() : null;
        if (credits == null || settings == null || controlsScroll == null || close == null || sampleText == null)
        { Debug.LogError("[CreditsPanelBuilder] hierarquia do menu mudou (Credits/Settings/Controls/Close)"); return; }
        var font = sampleText.font;

        var old = credits.Find(WindowName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        // Moldura (igual ao Settings).
        var window = new GameObject(WindowName, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(window, "Credits panel");
        var wrt = (RectTransform)window.transform;
        wrt.SetParent(credits, false);
        var srt = (RectTransform)settings;
        wrt.anchorMin = wrt.anchorMax = new Vector2(0.5f, 0.5f);
        wrt.sizeDelta = srt.sizeDelta;
        wrt.anchoredPosition = Vector2.zero;
        var wimg = window.GetComponent<Image>();
        var simg = settings.GetComponent<Image>();
        wimg.sprite = simg.sprite;
        wimg.type = simg.type;
        wimg.preserveAspect = simg.preserveAspect;

        // Botão fechar (cópia do Close do Settings; o clique é ligado pelo MainMenuNavigationUI).
        var closeCopy = Object.Instantiate(close.gameObject, wrt);
        closeCopy.name = "Close";
        var closeBtn = closeCopy.GetComponent<Button>();
        for (int i = closeBtn.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEditor.Events.UnityEventTools.RemovePersistentListener(closeBtn.onClick, i);

        // Título.
        var title = NewText("Title", wrt, font, "Credits", 72, Gold, TextAlignmentOptions.Center);
        var trt = title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(800f, 100f);
        trt.anchoredPosition = new Vector2(0f, -140f);

        // Rolagem (cópia da aba Controls, conteúdo esvaziado).
        var scroll = Object.Instantiate(controlsScroll.gameObject, wrt);
        scroll.name = "Credits_Scroll";
        scroll.SetActive(true);
        var scrt = (RectTransform)scroll.transform;
        scrt.anchoredPosition = new Vector2(0f, -60f);
        scrt.sizeDelta = new Vector2(900f, 700f);
        var content = scroll.transform.Find("Viewport/Content");
        for (int i = content.childCount - 1; i >= 0; i--) Object.DestroyImmediate(content.GetChild(i).gameObject);
        // A aba Controls usa ContentSizeFitter MinSize nos 2 eixos (linhas de tamanho fixo); texto com quebra de linha
        // tem largura mínima ~0 e virava 1 letra por linha. Aqui: largura = a da área visível, altura = a do conteúdo.
        var crt = (RectTransform)content;
        crt.anchorMin = new Vector2(0f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.sizeDelta = Vector2.zero;
        crt.anchoredPosition = Vector2.zero;
        var fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter != null)
        {
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 6f;
        layout.padding = new RectOffset(20, 40, 10, 20);

        int n = 0;
        foreach (var e in Entries)
        {
            if (e.header != null)
            {
                if (n > 0) Spacer(content, 14f);
                NewText("Header_" + n, content, font, e.header, 46, Gold, TextAlignmentOptions.Center);
            }
            else
            {
                string line = e.url != null ? $"<link=\"{e.url}\"><u>{e.name}</u></link>" : e.name;
                var t = NewText("Name_" + n, content, font, line, 38, Color.white, TextAlignmentOptions.Center);
                if (e.url != null)
                {
                    t.color = LinkColor;
                    t.raycastTarget = true;
                    t.gameObject.AddComponent<CreditsLinks>();
                }
                if (e.note != null) NewText("Note_" + n, content, font, e.note, 28, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.Center);
            }
            n++;
        }

        EditorSceneManager.MarkSceneDirty(credits.gameObject.scene);
        EditorSceneManager.SaveScene(credits.gameObject.scene);
        Debug.Log("[CreditsPanelBuilder] painel de créditos montado e cena salva");
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    private static void Spacer(Transform parent, float height)
    {
        var go = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().minHeight = height;
    }
}
