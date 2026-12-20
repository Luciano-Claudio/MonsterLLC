using System.Globalization;
using System.Text.RegularExpressions;

// Cores dos popups de hover do Main_Menu (heróis e mapas), 2026-12-07 — pedido do usuário: "a cor única preta
// tá muito chapada, coloque cores a mais". Cores escuras e saturadas: o fundo do Popup_Box é lilás claro.
// Tradução (Fase 1): rótulos e frases vêm de UiStrings com tradutor opcional (sem ele = inglês).
public static class PopupRichText
{
    public const string HpColor = "#B02A30";      // vermelho
    public const string AttackColor = "#C0661C";  // laranja
    public const string KeywordColor = "#6A3FA0"; // roxo (Passive:, Ultimate:)
    public const string DangerColor = "#B02A30";  // debuffs e seus números
    public const string SafeColor = "#2E7D32";    // mapa sem debuff
    public const string MutedColor = "#8A7A94";   // separador

    // Cor clara no fundo claro do popup some (2026-12-19, valores dourados dos chips do HUD): vai com o material de
    // contorno preto (Resources/Fonts & Materials/ChakraPetch - Dark Outline), só naquele trecho.
    public const string GoldColor = "#FFD966";
    public const string DarkOutlineMaterial = "ChakraPetch - Dark Outline";
    public static string Outlined(string text, string color = GoldColor) =>
        $"<material=\"{DarkOutlineMaterial}\"><color={color}>{text}</color></material>";

    public static string HeroStats(int baseHp, float baseDamage, System.Func<LocString, string> tr = null) =>
        $"<color={HpColor}>{UiStrings.HeroBaseHp.In(tr)}</color> <b>{baseHp}</b>   <color={MutedColor}>|</color>   " +
        $"<color={AttackColor}>{UiStrings.HeroBaseAttack.In(tr)}</color> <b>{baseDamage.ToString("0.##", CultureInfo.InvariantCulture)}</b>";

    // "Passive:" e "Ultimate:" (já no idioma da história) em roxo e negrito.
    public static string HighlightKeywords(string text, System.Func<LocString, string> tr = null)
    {
        if (string.IsNullOrEmpty(text)) return text;
        foreach (var word in new[] { UiStrings.KeywordPassive.In(tr), UiStrings.KeywordUltimate.In(tr) })
            text = Regex.Replace(text, Regex.Escape(word) + @"\s*[:：]", m => $"<color={KeywordColor}><b>{m.Value}</b></color>");
        return text;
    }

    // Debuffs do mapa: título e valores (+50%, 25%, 10s) em vermelho; sem debuff em verde.
    // Vantagem (verde) primeiro, depois o preço (vermelho). Sem nenhum dos dois = "corrida normal" em verde.
    public static string MapDebuffs(string map, System.Func<LocString, string> tr = null)
    {
        var bonuses = MapCatalog.BonusLines(map);
        var lines = MapCatalog.DebuffLines(map);
        if (lines.Count == 0 && bonuses.Count == 0) return $"<color={SafeColor}>{UiStrings.MapNoDebuffs.In(tr)}</color>";
        string text = "";
        if (bonuses.Count > 0)
            text = $"<color={SafeColor}><b>{UiStrings.MapBonuses.In(tr)}</b></color>\n- " + string.Join("\n- ", bonuses.ConvertAll(l => l.text.In(tr)));
        if (lines.Count == 0) return text;
        var parts = lines.ConvertAll(l => string.Format(l.text.In(tr),
            System.Array.ConvertAll(l.values, v => (object)$"<color={DangerColor}><b>{v}</b></color>")));
        if (text.Length > 0) text += "\n\n";
        return text + $"<color={DangerColor}><b>{UiStrings.MapDebuffs.In(tr)}</b></color>\n- " + string.Join("\n- ", parts);
    }
}
