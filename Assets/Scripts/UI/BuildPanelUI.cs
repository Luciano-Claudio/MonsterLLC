using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Painel BUILD da tela de escolha de cartas (alpha, 2026-12-06 — amigo: "mostrar quais cartas você já tem e os
// níveis"). Só na escolha de cartas — durante a run as barras de baixo (InventoryHudUI) mostram itens e atributos.
// 2026-12-08 (pedido do usuário): os UPGRADES também entram, na Row_Upgrades (Icon_0..17), na ordem em que foram pegos.
// Cada ícone com o nível no canto e o popup de hover das barras.
// Montado na cena (filho do Cards_Popup): Row_Upgrades, Row_Items e Row_Stats, cada um com Label (em cima) e Icons
// (Icon_N). Ícone sobrando fica escondido; linha que não existe na cena é ignorada.
public class BuildPanelUI : MonoBehaviour
{
    [Tooltip("Fonte do número de nível. Vazio = a de qualquer texto do Canvas.")]
    [SerializeField] private TMPro.TMP_FontAsset levelFont;

    private static readonly string[] RowNames = { "Row_Items", "Row_Stats", "Row_Upgrades" };

    private Image[][] icons;
    private TMPro.TMP_Text[][] levels;

    private static IReadOnlyList<CardDefinition> ListOf(int row)
    {
        var cards = HeroCards.Instance;
        if (cards == null) return null;
        return row == 0 ? cards.OwnedItems : row == 1 ? cards.OwnedStats : cards.OwnedUpgrades;
    }

    private void Awake()
    {
        var font = levelFont != null ? levelFont : CardLevelBadge.FallbackFont(this);
        icons = new Image[RowNames.Length][];
        levels = new TMPro.TMP_Text[RowNames.Length][];
        for (int r = 0; r < RowNames.Length; r++)
        {
            var holder = transform.Find(RowNames[r] + "/Icons");
            int count = holder != null ? holder.childCount : 0;
            icons[r] = new Image[count];
            levels[r] = new TMPro.TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                var img = holder.GetChild(i).GetComponent<Image>();
                icons[r][i] = img;
                if (img == null) continue;
                img.raycastTarget = true; // recebe o mouse pro popup
                levels[r][i] = CardLevelBadge.Ensure(img.rectTransform, font);
                int row = r, index = i;
                var hover = img.GetComponent<HudCardHoverUI>();
                if (hover == null) hover = img.gameObject.AddComponent<HudCardHoverUI>();
                hover.Setup(() => { var list = ListOf(row); return list != null && index < list.Count ? list[index] : null; });
            }
        }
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
        for (int r = 0; r < RowNames.Length; r++)
        {
            var list = ListOf(r);
            for (int i = 0; i < icons[r].Length; i++)
            {
                var img = icons[r][i];
                if (img == null) continue;
                bool has = list != null && i < list.Count && list[i] != null;
                img.gameObject.SetActive(has);
                if (!has) continue;
                img.sprite = list[i].icon;
                CardLevelBadge.Set(levels[r][i], cards.LevelOf(list[i]));
            }
        }
    }
}
