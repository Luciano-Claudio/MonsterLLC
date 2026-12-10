using UnityEngine;
using UnityEngine.EventSystems;

// Resumo final (feedback 2026-12-10): passar o mouse numa linha de carta ou melhoria da loja mostra o mesmo popup
// do BUILD da tela de cartas (nome, nível e o que faz). O nível vem da linha — na morte o herói já foi destruído.
public class RunSummaryHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private CardDefinition card;
    private PermanentUpgradeDefinition shop;
    private int level;
    private bool showing;

    public void Setup(CardDefinition card, PermanentUpgradeDefinition shop, int level)
    {
        this.card = card; this.shop = shop; this.level = Mathf.Max(1, level);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        var popup = PopupController.Instance;
        if (popup == null) return;
        if (card != null)
        {
            var run = RunSettings.Current;
            string description = CardText.Owned(card, level, run.frostChanceByLevel, run.cinderBurnDamagePerSecondFactor, Loc.CardDescription(card));
            popup.ShowCard(gameObject, Loc.CardTitle(card), CardText.LevelText(level, card.maxLevel, Loc.Ui), description);
        }
        else if (shop != null)
            popup.ShowCard(gameObject, Loc.ShopTitle(shop), string.Format(Loc.Ui(UiStrings.CardLevelOf), level, shop.maxLevel), Loc.ShopDescription(shop));
        else return;
        popup.DrawAbove(GetComponentInParent<Canvas>()); // depois de abrir: override de Canvas desligado não pega
        showing = true;
    }

    public void OnPointerExit(PointerEventData eventData) => Hide();

    // Troca de aba destrói as linhas — o popup não pode ficar órfão na tela.
    private void OnDisable() => Hide();

    private void Hide()
    {
        if (!showing) return;
        showing = false;
        PopupController.Instance?.Hide();
    }
}
