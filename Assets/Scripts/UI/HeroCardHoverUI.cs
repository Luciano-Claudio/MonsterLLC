using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Card de herói no Hero Select. UI fase 2 (2026-12-18): mouse em cima ou foco do controle preenche o painel fixo
// da direita (MenuDetailPanelUI) — retrato, vida/dano, as 2 especializações e a história. Sem popup.
// AddComponent em runtime pelo MainMenuNavigationUI.WireHeroCards.
public class HeroCardHoverUI : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    private string heroKey;
    private HeroDisplayTableSO table;
    private MenuDetailPanelUI panel;
    private Sprite cardImage, icon;
    private TMPro.TMP_Text label;

    // label = o nome já traduzido embaixo do card (mesmo texto que o jogador vê na grade).
    public void Setup(string heroKey, HeroDisplayTableSO table, MenuDetailPanelUI panel, Sprite cardImage, Sprite icon, TMPro.TMP_Text label)
    {
        this.heroKey = heroKey;
        this.table = table;
        this.panel = panel;
        this.cardImage = cardImage;
        this.icon = icon;
        this.label = label;
    }

    public void OnPointerEnter(PointerEventData eventData) => Present();
    public void OnSelect(BaseEventData eventData) => Present();

    public void Present()
    {
        if (panel == null) return;
        panel.LastPresenter = Present; // o painel refaz quando o idioma termina de carregar/trocar
        string stats = "", story = "";
        if (table != null && table.TryGetEntry(heroKey, out var entry))
        {
            stats = PopupRichText.HeroStats(entry.baseHp, entry.baseDamage, Loc.Ui);
            story = PopupRichText.HighlightKeywords(Loc.HeroStory(heroKey, entry.story), Loc.Ui);
        }
        var specs = new List<(string, string)>();
        var catalog = SpecializationCatalog.Load();
        if (catalog != null)
        {
            var list = new List<SpecializationDefinition>();
            catalog.ForHero(heroKey, list);
            foreach (var s in list) specs.Add((Loc.SpecName(s), Loc.SpecDescription(s)));
        }
        string specText = MenuDetailText.Specs(specs);
        string body = string.IsNullOrEmpty(specText) ? story : string.IsNullOrEmpty(story) ? specText : specText + "\n\n" + story;
        // Pela chave do rótulo (LocalizedStaticText só traduz o texto um frame depois de a tela abrir).
        var loc = label != null ? label.GetComponent<LocalizedStaticText>() : null;
        string title = loc != null ? Loc.Ui(loc.Key, loc.English) : label != null && !string.IsNullOrEmpty(label.text) ? label.text : heroKey;
        panel.Show(cardImage, icon, title, stats, body);
    }
}
