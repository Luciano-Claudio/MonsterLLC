using UnityEngine;
using UnityEngine.EventSystems;

// Tooltips das skills (feedback alpha 0.3): passar o mouse no ícone do primário/Shift/Ultimate do HUD mostra o nome,
// o que a skill faz e os números de AGORA (lidos no hover — HeroController.SkillTooltipText). Adicionado sozinho
// pelo SkillsHUDUI nos 3 botões; slot = posição no HUD (no Bombardier o slot 0 é a bomba).
public class SkillHoverUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private int slot;
    private bool showing;

    public void Setup(int hudSlot) => slot = hudSlot;

    public void OnPointerEnter(PointerEventData eventData)
    {
        var hero = HeroController.Instance;
        if (hero == null || PopupController.Instance == null) return;
        PopupController.Instance.ShowSimple(gameObject, hero.SkillTitle(slot), hero.SkillTooltipText(slot));
        showing = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!showing) return;
        showing = false;
        PopupController.Instance?.Hide();
    }

    // Herói morreu / cena trocou com o mouse em cima: a caixa não pode ficar presa na tela (sem animação aqui).
    private void OnDisable()
    {
        if (!showing) return;
        showing = false;
        PopupController.Instance?.HideImmediate();
    }
}
