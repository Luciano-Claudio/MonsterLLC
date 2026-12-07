using System.Globalization;
using System.Text.RegularExpressions;

// Cores dos popups de hover do Main_Menu (heróis e mapas), 2026-12-07 — pedido do usuário: "a cor única preta
// tá muito chapada, coloque cores a mais". Cores escuras e saturadas: o fundo do Popup_Box é lilás claro.
public static class PopupRichText
{
    public const string HpColor = "#B02A30";      // vermelho
    public const string AttackColor = "#C0661C";  // laranja
    public const string KeywordColor = "#6A3FA0"; // roxo (Passive:, Ultimate:)
    public const string DangerColor = "#B02A30";  // debuffs e seus números
    public const string SafeColor = "#2E7D32";    // mapa sem debuff
    public const string MutedColor = "#8A7A94";   // separador

    public static string HeroStats(int baseHp, float baseDamage) =>
        $"<color={HpColor}>HP Base:</color> <b>{baseHp}</b>   <color={MutedColor}>|</color>   " +
        $"<color={AttackColor}>Ataque Base:</color> <b>{baseDamage.ToString("0.##", CultureInfo.InvariantCulture)}</b>";

    // "Passive:" e "Ultimate:" em roxo e negrito.
    public static string HighlightKeywords(string text) =>
        string.IsNullOrEmpty(text) ? text : Regex.Replace(text, @"\b(Passive|Ultimate):", $"<color={KeywordColor}><b>$1:</b></color>");

    // Texto do MapCatalog.DebuffText: "Debuffs:" e os números (+50%, 25%, 10s) em vermelho; sem debuff em verde.
    public static string Debuffs(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (!text.StartsWith("Debuffs:")) return $"<color={SafeColor}>{text}</color>";
        text = $"<color={DangerColor}><b>Debuffs:</b></color>" + text.Substring("Debuffs:".Length);
        return Regex.Replace(text, @"\+?\d+(?:\.\d+)?(?:%|s\b)", m => $"<color={DangerColor}><b>{m.Value}</b></color>");
    }
}
