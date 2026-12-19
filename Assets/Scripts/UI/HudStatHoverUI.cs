using UnityEngine;
using UnityEngine.EventSystems;

// Hover de um chip: popup com o nome, o valor de agora e as fontes. Some junto se o chip sumir.
public class HudStatHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private HudStat stat; // o HudStatStripUI também define no Awake
    private bool showing;

    public void Setup(HudStat stat) => this.stat = stat;

    public void OnPointerEnter(PointerEventData eventData)
    {
        var popup = PopupController.Instance;
        var hero = HeroController.Instance;
        if (popup == null || hero == null) return;
        var values = HeroStatSnapshot.Of(hero);
        string value = values != null ? HudStats.Value(stat, values.Value, hero.ShieldAmount) : null;
        // Total no título ("Armadura  32%"); a linha "Value" do popup simples fica escondida (valueText null).
        string title = Loc.Ui(HudStats.Label(stat)) + (value != null ? "  <color=#FFD966>" + value + "</color>" : "");
        popup.ShowSimple(gameObject, title, HudStatSources.Text(HudStatSources.Lines(stat, hero)));
        showing = true;
    }

    public void OnPointerExit(PointerEventData eventData) => Hide();
    private void OnDisable() => Hide();

    private void Hide()
    {
        if (!showing) return;
        showing = false;
        PopupController.Instance?.Hide();
    }
}
