using TMPro;
using UnityEngine;

// Número do nível no canto inferior direito de um ícone de carta (barras de Itens/Atributos e painel BUILD).
// Criado em runtime como filho "Level" do ícone — reaproveita se já existir (dá pra ajustar à mão na cena).
public static class CardLevelBadge
{
    public const string ChildName = "Level";

    public static TMP_Text Ensure(RectTransform icon, TMP_FontAsset font)
    {
        if (icon == null) return null;
        var existing = icon.Find(ChildName);
        if (existing != null) return existing.GetComponent<TMP_Text>();

        var go = new GameObject(ChildName, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(icon, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        // Sobra um pouco pra fora à direita/embaixo, como um selo no canto.
        rt.offsetMin = new Vector2(0f, -icon.rect.height * 0.12f);
        rt.offsetMax = new Vector2(icon.rect.height * 0.12f, 0f);

        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = Mathf.Max(14f, icon.rect.height * 0.6f); // 🔢
        text.alignment = TextAlignmentOptions.BottomRight;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        // Contorno preto pra ler em cima de qualquer ícone. Material próprio, compartilhado por todos os números:
        // text.outlineWidth criaria uma instância por texto e dava NullReference com o ícone ainda desligado
        // (barras vazias no Awake — o TMP não se inicializou).
        var outlined = OutlinedMaterial(text.font);
        if (outlined != null) text.fontSharedMaterial = outlined;
        return text;
    }

    private static TMP_FontAsset cachedFont;
    private static Material cachedMaterial;

    private static Material OutlinedMaterial(TMP_FontAsset font)
    {
        if (font == null || font.material == null) return null;
        if (cachedFont == font && cachedMaterial != null) return cachedMaterial;
        cachedFont = font;
        cachedMaterial = new Material(font.material) { name = font.material.name + " (Level Outline)" };
        cachedMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        cachedMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f); // 🔢
        cachedMaterial.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
        return cachedMaterial;
    }

    public static void Set(TMP_Text badge, int level)
    {
        if (badge != null) badge.text = BuildView.IconLevelText(level);
    }

    // Fonte do HUD quando o campo não foi preenchido: a de qualquer texto do mesmo Canvas.
    public static TMP_FontAsset FallbackFont(Component near)
    {
        var canvas = near != null ? near.GetComponentInParent<Canvas>() : null;
        var any = canvas != null ? canvas.GetComponentInChildren<TMP_Text>(true) : null;
        return any != null ? any.font : null;
    }
}
