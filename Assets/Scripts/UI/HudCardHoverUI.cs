using UnityEngine;
using UnityEngine.EventSystems;

// 2026-12-04 — passar o mouse num item ou atributo das barras do HUD (InventoryHudUI) mostra o popup com o
// nome, o nível e o que a carta faz AGORA (total no nível atual — CardText.Owned). Adicionado sozinho pelo
// InventoryHudUI (e pelo BuildPanelUI da tela de cartas) em cada espaço; espaço vazio fica escondido, então nunca recebe hover.
public class HudCardHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private System.Func<CardDefinition> cardNow;

    public void Setup(InventoryHudUI hud, int index) => cardNow = () => hud != null ? hud.CardAt(index) : null;

    // Painel BUILD: quem chama diz qual carta o ícone mostra agora.
    public void Setup(System.Func<CardDefinition> cardNow) => this.cardNow = cardNow;

    public void OnPointerEnter(PointerEventData eventData)
    {
        var card = cardNow?.Invoke();
        if (card == null || PopupController.Instance == null) return;
        int level = HeroCards.Instance != null ? Mathf.Max(1, HeroCards.Instance.LevelOf(card)) : 1;
        var run = RunSettings.Current;
        string description = CardText.Owned(card, level, run.frostChanceByLevel, run.cinderBurnDamagePerSecondFactor, Loc.CardDescription(card));
        PopupController.Instance.ShowCard(gameObject, Loc.CardTitle(card), CardText.LevelText(level, card.maxLevel, Loc.Ui), description);
    }

    public void OnPointerExit(PointerEventData eventData) => PopupController.Instance?.Hide();
}
