using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI fase 3 (2026-12-18 — docs/superpowers/specs/2026-12-18-ui-fase3-info-run-design.md): ícones pequenos logo abaixo
// da barra de vida, só dos efeitos condicionais LIGADOS agora, cada um com o número atual (ex.: armadura por monstro
// perto "12%"). Hover mostra a carta (HudCardHoverUI). Montada por código (a _TestScene não é salva) — o
// PlayerHealthBarUI chama Attach no Awake. Fica à DIREITA da barra de vida (logo abaixo já é o painel de itens).
// Fase 4 (HUD limpo) pode mudar o lugar.
public class ActiveEffectsBarUI : MonoBehaviour
{
    private const int MaxSlots = 6;
    private const float IconSize = 56f, Spacing = 12f, LabelHeight = 30f, Refresh = 0.25f, GapFromBar = 70f;

    private class Slot { public GameObject root; public Image icon; public TMP_Text label; public CardDefinition card; }

    private readonly List<Slot> slots = new();
    private float nextRefresh;

    public static ActiveEffectsBarUI Attach(RectTransform healthBar, TMP_FontAsset font)
    {
        var go = new GameObject("Active_Effects", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(healthBar, false);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(GapFromBar, 0f);
        rt.sizeDelta = new Vector2(MaxSlots * (IconSize + Spacing), IconSize + LabelHeight);
        var layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Spacing;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var bar = go.AddComponent<ActiveEffectsBarUI>();
        for (int i = 0; i < MaxSlots; i++) bar.slots.Add(bar.NewSlot(rt, font, i));
        return bar;
    }

    private Slot NewSlot(RectTransform parent, TMP_FontAsset font, int index)
    {
        var slot = new Slot();
        slot.root = new GameObject("Effect_" + index, typeof(RectTransform));
        var rt = (RectTransform)slot.root.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(IconSize, IconSize + LabelHeight);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        var irt = (RectTransform)iconGo.transform;
        irt.SetParent(rt, false);
        irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 1f);
        irt.sizeDelta = new Vector2(IconSize, IconSize);
        irt.anchoredPosition = Vector2.zero;
        slot.icon = iconGo.GetComponent<Image>();
        slot.icon.preserveAspect = true;
        slot.icon.raycastTarget = true; // recebe o hover
        var s = slot; // a carta do espaço muda com o tempo; o hover lê a de agora
        iconGo.AddComponent<HudCardHoverUI>().Setup(() => s.card);

        var labelGo = new GameObject("Value", typeof(RectTransform));
        var lrt = (RectTransform)labelGo.transform;
        lrt.SetParent(rt, false);
        lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0f);
        lrt.sizeDelta = new Vector2(IconSize + Spacing, LabelHeight);
        lrt.anchoredPosition = Vector2.zero;
        var label = labelGo.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = 26f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, 0.85f, 0.4f);
        label.raycastTarget = false;
        slot.label = label;

        slot.root.SetActive(false);
        return slot;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + Refresh;
        var effects = HeroController.Instance != null ? ActiveEffects.Merge(HeroStateCardEffects.ExtraReductionParts) : null;
        int shown = 0;
        if (effects != null)
            foreach (var (stat, value) in effects)
            {
                if (shown >= slots.Count) break;
                var card = CardSources.CardFor(stat);
                if (card == null) continue;
                var slot = slots[shown++];
                slot.card = card;
                slot.icon.sprite = card.icon;
                slot.label.text = ActiveEffects.Text(value);
                if (!slot.root.activeSelf) slot.root.SetActive(true);
            }
        for (int i = shown; i < slots.Count; i++)
        {
            slots[i].card = null;
            if (slots[i].root.activeSelf) slots[i].root.SetActive(false);
        }
    }
}
