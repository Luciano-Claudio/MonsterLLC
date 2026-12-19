using UnityEngine;
using UnityEngine.EventSystems;

// Card de mapa no Map Select. UI fase 2 (2026-12-18): mouse em cima ou foco do controle preenche o painel fixo
// da direita (MenuDetailPanelUI) com a imagem do card, o nome, a história e as regras do mapa (MapCatalog).
// Card Random: só a regra (mapa sorteado, +50% de gold). AddComponent em runtime pelo MainMenuNavigationUI.
public class WorldCardHoverUI : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    private string worldKey;
    private WorldDisplayTableSO table;
    private MenuDetailPanelUI panel;
    private Sprite portrait;

    public void Setup(string worldKey, WorldDisplayTableSO table, MenuDetailPanelUI panel, Sprite portrait)
    {
        this.worldKey = worldKey;
        this.table = table;
        this.panel = panel;
        this.portrait = portrait;
    }

    public void OnPointerEnter(PointerEventData eventData) => Present();
    public void OnSelect(BaseEventData eventData) => Present();

    public void Present()
    {
        if (panel == null) return;
        panel.LastPresenter = Present; // o painel refaz quando o idioma termina de carregar/trocar
        if (MapCatalog.IsRandom(worldKey))
        {
            panel.Show(portrait, null, UiStrings.MapRandomTitle.In(Loc.Ui), null,
                $"<color={PopupRichText.SafeColor}>{MapCatalog.RandomText(Loc.Ui)}</color>");
            return;
        }
        string debuffs = PopupRichText.MapDebuffs(worldKey, Loc.Ui);
        string body = table != null && table.TryGetEntry(worldKey, out var entry) && !string.IsNullOrWhiteSpace(entry.story)
            ? Loc.MapStory(worldKey, entry.story) + "\n\n" + debuffs
            : debuffs;
        panel.Show(portrait, null, MapCatalog.DisplayName(worldKey), null, body);
    }
}
