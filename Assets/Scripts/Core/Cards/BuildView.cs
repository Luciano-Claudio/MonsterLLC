// Build na escolha de cartas (alpha, 2026-12-06 — amigo: "mostrar quais cartas você já tem e os níveis").
// Textos de nível: o selo da carta oferecida e o número no canto dos ícones (barras do HUD e painel BUILD
// da tela de cartas). O painel mostra Itens, Atributos e (2026-12-08, pedido do usuário) Upgrades.
public static class BuildView
{
    // Selo da carta oferecida: nunca pega = NEW; senão o nível de agora e o que vira (MAX no último).
    public static string OfferLevelText(int currentLevel, int maxLevel, System.Func<LocString, string> tr = null)
    {
        if (currentLevel <= 0) return UiStrings.CardNew.In(tr);
        return currentLevel + 1 >= maxLevel
            ? string.Format(UiStrings.CardLevelToMax.In(tr), currentLevel)
            : string.Format(UiStrings.CardLevelNext.In(tr), currentLevel, currentLevel + 1);
    }

    // Número no canto do ícone. 0 = sem número.
    public static string IconLevelText(int level) => level > 0 ? level.ToString() : "";
}
