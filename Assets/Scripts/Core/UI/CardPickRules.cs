// Confirmação da carta (Panel_Confirm) só quando o jogador ataca clicando: com o ataque automático
// ligado não há clique de ataque para cair na tela sem querer (feedback da alpha, 2026-12-10).
public static class CardPickRules
{
    public static bool NeedsConfirm(bool autoAttackOn) => !autoAttackOn;
}
