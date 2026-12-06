using UnityEngine;
using UnityEngine.UI;

// Barras da gameplay com 6 espaços, sempre visíveis. Etapa 3: "Inventory_Background" mostra os ITENS
// do herói (HeroCards.OwnedItems). Etapa 4 (docs/superpowers/specs/2026-11-24-etapa-4-especializacoes-tags-design.md):
// o mesmo componente no "Atribute_Background", com kind = Stat, mostra os ATRIBUTOS (OwnedStats).
// Na ordem em que foram pegos. Espaço vazio fica escondido. Upgrades de habilidade não aparecem em barra nenhuma.
// Alpha (2026-12-06, pedido do amigo, aprovado pelo usuário): o nível voltou, como número no canto do
// ícone (CardLevelBadge) — tinha saído na etapa 4 junto com o "Quantity".
public class InventoryHudUI : MonoBehaviour
{
    [SerializeField] private CardKind kind = CardKind.Item;
    [Tooltip("Fonte do número de nível. Vazio = a de qualquer texto do Canvas.")]
    [SerializeField] private TMPro.TMP_FontAsset levelFont;

    private Image[] icons;
    private TMPro.TMP_Text[] levels;

    private void Awake()
    {
        int count = transform.childCount;
        icons = new Image[count];
        levels = new TMPro.TMP_Text[count];
        var font = levelFont != null ? levelFont : CardLevelBadge.FallbackFont(this);
        for (int i = 0; i < count; i++)
        {
            icons[i] = transform.GetChild(i).GetComponent<Image>();
            if (icons[i] == null) continue;
            levels[i] = CardLevelBadge.Ensure(icons[i].rectTransform, font);
            icons[i].raycastTarget = true; // recebe o mouse pro popup
            var hover = icons[i].GetComponent<HudCardHoverUI>();
            if (hover == null) hover = icons[i].gameObject.AddComponent<HudCardHoverUI>();
            hover.Setup(this, i);
        }
    }

    // Carta mostrada no espaço i agora (null = espaço vazio) — usado pelo popup de hover.
    public CardDefinition CardAt(int index)
    {
        var cards = HeroCards.Instance;
        var list = cards == null ? null : kind == CardKind.Stat ? cards.OwnedStats : cards.OwnedItems;
        return list != null && index >= 0 && index < list.Count ? list[index] : null;
    }

    private void OnEnable()
    {
        GameEvents.OnItemsChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => GameEvents.OnItemsChanged -= Refresh;

    private void Refresh()
    {
        if (icons == null) return;
        var cards = HeroCards.Instance;
        var list = cards == null ? null : kind == CardKind.Stat ? cards.OwnedStats : cards.OwnedItems;
        for (int i = 0; i < icons.Length; i++)
        {
            bool has = list != null && i < list.Count && list[i] != null;
            if (icons[i] == null) continue;
            icons[i].gameObject.SetActive(has);
            if (!has) continue;
            icons[i].sprite = list[i].icon;
            CardLevelBadge.Set(levels[i], cards.LevelOf(list[i]));
        }
    }
}
