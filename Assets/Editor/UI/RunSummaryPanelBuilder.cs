using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 2026-12-10 (feedback alpha 0.3) — resumo final da run em 6 abas, no estilo dos créditos. Mexe SÓ em
// Canvas/GameOver_Painel e Canvas/Victory_Painel da _TestScene: fundo Shop_Painel_1 em escala inteira (×6),
// barra de abas, rolagem com modelos de linha (nome | valor | % | barra). Título, Survival_Time, Total e
// Back_To_Menu continuam os do usuário (só reposicionados). Rodar de novo apaga e recria só o que ele criou.
public static class RunSummaryPanelBuilder
{
    private const string ScenePath = "Assets/Scenes/_TestScene.unity";
    private const string PanelSpritePath = "Assets/Sprites/UI/UI_On_Game/Classic/Shop_Painel.png";
    private const string PanelSpriteName = "Shop_Painel_1";
    private const int PixelScale = 6; // 256×144 → 1536×864 (referência 1920×1080)
    private const string TabsName = "Summary_Tabs", ScrollName = "Summary_Scroll", TemplatesName = "Summary_Templates";

    private static readonly Color Gold = new(1f, 0.82f, 0.4f);
    private static readonly Color Dim = new(1f, 1f, 1f, 0.7f);
    private static readonly Color BarBack = new(0f, 0f, 0f, 0.35f);

    [MenuItem("Tools/UI/Montar resumo da run")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var screen = Object.FindAnyObjectByType<RunSummaryScreen>(FindObjectsInactive.Include);
        if (screen == null) { Debug.LogError("[RunSummaryPanelBuilder] RunSummaryScreen não encontrado na _TestScene"); return; }

        Sprite panelSprite = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(PanelSpritePath))
            if (o is Sprite s && s.name == PanelSpriteName) panelSprite = s;
        if (panelSprite == null) { Debug.LogError("[RunSummaryPanelBuilder] sprite " + PanelSpriteName + " não encontrado"); return; }

        var so = new SerializedObject(screen);
        foreach (var (panelName, field) in new[] { ("GameOver_Painel", "gameOver"), ("Victory_Painel", "victory") })
        {
            var panel = screen.transform.Find(panelName);
            if (panel == null) { Debug.LogError("[RunSummaryPanelBuilder] falta " + panelName); return; }
            BuildPanel(panel, panelSprite, so.FindProperty(field));
        }
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[RunSummaryPanelBuilder] resumo montado nos 2 painéis e cena salva");
    }

    private static void BuildPanel(Transform panel, Sprite sprite, SerializedProperty prop)
    {
        var background = panel.Find("Background") as RectTransform;
        var title = background.Find("Text (TMP)")?.GetComponent<TMP_Text>();
        var time = background.Find("Survival_Time") as RectTransform;
        var total = background.Find("Total") as RectTransform;
        var back = background.Find("Back_To_Menu") as RectTransform;
        // Corpo com a fonte/material do texto do botão (nítido nos 2 painéis); o título do Game Over tem brilho forte.
        var body = back != null ? back.GetComponentInChildren<TMP_Text>(true) : null;
        var font = body != null ? body.font : title != null ? title.font : null;
        var material = body != null ? body.fontSharedMaterial : null;

        foreach (var old in new[] { TabsName, ScrollName, TemplatesName })
        {
            var t = background.Find(old);
            if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
        }

        // Fundo: Shop_Painel_1 em escala inteira.
        var bg = background.GetComponent<Image>();
        Undo.RecordObject(bg, "Resumo"); Undo.RecordObject(background, "Resumo");
        bg.sprite = sprite;
        bg.type = Image.Type.Simple;
        bg.preserveAspect = false;
        background.sizeDelta = new Vector2(sprite.rect.width * PixelScale, sprite.rect.height * PixelScale);
        background.anchoredPosition = Vector2.zero;

        // Título (texto do usuário), Survival_Time / Back_To_Menu / Total na base.
        if (title != null)
        {
            Undo.RecordObject(title, "Resumo"); Undo.RecordObject(title.rectTransform, "Resumo");
            title.fontSize = 72;
            title.color = Gold;
            title.rectTransform.anchoredPosition = new Vector2(0f, 345f);
        }
        Place(time, new Vector2(-470f, -352f), 0.7f);
        Place(back, new Vector2(0f, -352f), 0.7f);
        Place(total, new Vector2(470f, -352f), 0.7f);

        // Barra de abas.
        var tabs = NewRect(TabsName, background);
        tabs.anchoredPosition = new Vector2(0f, 268f);
        tabs.sizeDelta = new Vector2(1320f, 60f);
        var h = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8f; h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = true;
        var buttons = new Button[RunSummaryTabs.Count];
        var labels = new TMP_Text[RunSummaryTabs.Count];
        for (int i = 0; i < RunSummaryTabs.Count; i++)
        {
            var tab = NewRect("Tab_" + i, tabs);
            var img = tab.gameObject.AddComponent<Image>();
            img.color = BarBack;
            buttons[i] = tab.gameObject.AddComponent<Button>();
            buttons[i].targetGraphic = img;
            labels[i] = NewText("Label", tab, font, material, RunSummaryTabs.TabName(i).English, 34, Color.white, TextAlignmentOptions.Center);
            Stretch(labels[i].rectTransform);
        }

        // Rolagem: viewport com RectMask2D, conteúdo em coluna que cresce com as linhas, barra à direita.
        var scrollRt = NewRect(ScrollName, background);
        scrollRt.anchoredPosition = new Vector2(0f, -32f);
        scrollRt.sizeDelta = new Vector2(1320f, 520f);
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;
        var viewport = NewRect("Viewport", scrollRt);
        Stretch(viewport); viewport.offsetMax = new Vector2(-24f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var wheel = viewport.gameObject.AddComponent<Image>(); wheel.color = Color.clear; // roda do mouse na área toda
        var content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero; content.anchoredPosition = Vector2.zero;
        var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 4f; v.padding = new RectOffset(16, 16, 8, 16);
        v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var bar = NewRect("Scrollbar", scrollRt);
        bar.anchorMin = new Vector2(1f, 0f); bar.anchorMax = new Vector2(1f, 1f); bar.pivot = new Vector2(1f, 0.5f);
        bar.sizeDelta = new Vector2(12f, 0f); bar.anchoredPosition = Vector2.zero;
        bar.gameObject.AddComponent<Image>().color = BarBack;
        var area = NewRect("Sliding Area", bar); Stretch(area);
        var handle = NewRect("Handle", area); Stretch(handle);
        var handleImg = handle.gameObject.AddComponent<Image>(); handleImg.color = Gold;
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop; scrollbar.handleRect = handle; scrollbar.targetGraphic = handleImg;
        scroll.viewport = viewport; scroll.content = content; scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        // Modelos (desligados): seção 46 dourado, linha 38 (nome | valor | % | barra), nota 28.
        var templates = NewRect(TemplatesName, background);
        templates.gameObject.SetActive(false);
        var header = NewText("Header", templates, font, material, "Header", 46, Gold, TextAlignmentOptions.Center);
        header.gameObject.AddComponent<LayoutElement>().minHeight = 64f;
        var note = NewText("Note", templates, font, material, "—", 28, Dim, TextAlignmentOptions.Center);
        note.gameObject.AddComponent<LayoutElement>().minHeight = 40f;
        var row = NewRect("Row", templates);
        row.gameObject.AddComponent<LayoutElement>().minHeight = 50f;
        var name = NewText("Name", row, font, material, "Name", 38, Color.white, TextAlignmentOptions.MidlineLeft);
        Anchor(name.rectTransform, 0f, 0.5f);
        var value = NewText("Value", row, font, material, "0", 38, Color.white, TextAlignmentOptions.MidlineRight);
        Anchor(value.rectTransform, 0.5f, 0.75f);
        var percent = NewText("Percent", row, font, material, "0%", 28, Dim, TextAlignmentOptions.MidlineRight);
        Anchor(percent.rectTransform, 0.75f, 0.83f);
        var barBack = NewRect("Bar", row);
        barBack.anchorMin = new Vector2(0.85f, 0.3f); barBack.anchorMax = new Vector2(1f, 0.7f); barBack.offsetMin = barBack.offsetMax = Vector2.zero;
        barBack.gameObject.AddComponent<Image>().color = BarBack;
        var fill = NewRect("Fill", barBack);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0.5f, 1f); fill.offsetMin = fill.offsetMax = Vector2.zero;
        fill.gameObject.AddComponent<Image>().color = Gold;

        // Liga tudo no RunSummaryScreen.
        SetArray(prop.FindPropertyRelative("tabButtons"), buttons);
        SetArray(prop.FindPropertyRelative("tabLabels"), labels);
        prop.FindPropertyRelative("content").objectReferenceValue = content;
        prop.FindPropertyRelative("scroll").objectReferenceValue = scroll;
        prop.FindPropertyRelative("headerTemplate").objectReferenceValue = header.gameObject;
        prop.FindPropertyRelative("rowTemplate").objectReferenceValue = row.gameObject;
        prop.FindPropertyRelative("noteTemplate").objectReferenceValue = note.gameObject;
    }

    private static void Place(RectTransform rt, Vector2 position, float scale)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Resumo");
        rt.anchoredPosition = position;
        rt.localScale = new Vector3(scale, scale, 1f);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Resumo");
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static void Anchor(RectTransform rt, float from, float to)
    {
        rt.anchorMin = new Vector2(from, 0f); rt.anchorMax = new Vector2(to, 1f);
        rt.offsetMin = new Vector2(6f, 0f); rt.offsetMax = new Vector2(-6f, 0f);
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, TMP_FontAsset font, Material material, string text, float size, Color color, TextAlignmentOptions align)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (material != null) t.fontSharedMaterial = material;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        return t;
    }

    private static void SetArray(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
