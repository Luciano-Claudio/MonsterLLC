using UnityEngine;
using UnityEngine.EventSystems;

// 2026-12-04 — passar o mouse num item ou atributo das barras do HUD (InventoryHudUI) mostra o popup com o
// nome, o nível e o que a carta faz AGORA (total no nível atual — CardText.Owned). Adicionado sozinho pelo
// InventoryHudUI em cada espaço; espaço vazio fica escondido, então nunca recebe hover.
public class HudCardHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private InventoryHudUI hud;
    private int index;

    public void Setup(InventoryHudUI hud, int index)
    {
        this.hud = hud;
        this.index = index;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        var card = hud != null ? hud.CardAt(index) : null;
        if (card == null || PopupController.Instance == null) return;
        int level = HeroCards.Instance != null ? Mathf.Max(1, HeroCards.Instance.LevelOf(card)) : 1;
        var run = RunSettings.Current;
        string description = CardText.Owned(card, level, run.frostChanceByLevel, run.cinderBurnDamagePerSecondFactor);
        PopupController.Instance.ShowCard(gameObject, card.title, CardText.LevelText(level, card.maxLevel), description);
    }

    public void OnPointerExit(PointerEventData eventData) => PopupController.Instance?.Hide();
}
