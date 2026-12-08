using UnityEngine;
using UnityEngine.EventSystems;

// Hover de 1 card de mundo/mapa no Map Select (GDD Deadline 8.1, Seção 6, extensão pedida pelo
// usuário) — mesmo critério do HeroCardHoverUI (AddComponent em runtime, via
// MainMenuNavigationUI.WireWorldCards). entry nula (mundo sem linha na WorldDisplayTableSO
// ainda) mostra "???" em vez de quebrar.
public class WorldCardHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private string worldKey;
    private WorldDisplayTableSO table;

    public void Setup(string worldKey, WorldDisplayTableSO table)
    {
        this.worldKey = worldKey;
        this.table = table;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Card Random (2026-12-08): sem história, só a regra (mapa sorteado, +50% de gold).
        if (MapCatalog.IsRandom(worldKey))
        {
            PopupController.Instance?.ShowSimple(gameObject, UiStrings.MapRandomTitle.In(Loc.Ui),
                $"<color={PopupRichText.SafeColor}>{MapCatalog.RandomText(Loc.Ui)}</color>");
            return;
        }
        // História (WorldDisplayTableSO, se tiver) + debuffs do mapa (MapCatalog, 2026-12-05).
        string debuffs = PopupRichText.MapDebuffs(worldKey, Loc.Ui);
        string description = table != null && table.TryGetEntry(worldKey, out var entry) && !string.IsNullOrWhiteSpace(entry.story)
            ? Loc.MapStory(worldKey, entry.story) + "\n\n" + debuffs
            : debuffs;
        PopupController.Instance?.ShowSimple(gameObject, MapCatalog.DisplayName(worldKey), description);
    }

    public void OnPointerExit(PointerEventData eventData) => PopupController.Instance?.Hide();
}
