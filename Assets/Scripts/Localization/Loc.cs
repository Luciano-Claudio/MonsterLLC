using UnityEngine.Localization.Settings;

// Tradução, Fase 0/1 (docs/superpowers/plans/2026-12-07-traducao.md) — ponto único pra texto montado no código e
// vindo de assets (cartas, especializações, loja, heróis, mapas, loot). Sempre recebe o texto em inglês junto:
// - tabela/chave faltando, ou o sistema ainda inicializando → devolve o inglês (nunca a chave crua);
// - WebGL não carrega tabela de forma síncrona: só consulta depois da inicialização (tabelas pré-carregadas).
public static class Loc
{
    public const string UiTable = "UI Text";
    public const string ContentTable = "Content";

    public static string Get(string table, string key, string english)
    {
        string translated = null;
        if (!string.IsNullOrEmpty(key) && LocalizationSettings.HasSettings
            && LocalizationSettings.InitializationOperation.IsDone)
        {
            // Chave fora da tabela (ex.: herói inativo "txt.bloodmage") cai no inglês SEM pedir ao Localization — pedir
            // gerava o aviso "No translation found" no console a cada popup/tela.
            try
            {
                var t = LocalizationSettings.StringDatabase.GetTable(table);
                var entry = t != null ? t.GetEntry(key) : null;
                translated = entry != null ? CjkLineBreak.Glue(entry.GetLocalizedString(), t.LocaleIdentifier.Code) : null;
            }
            catch (System.Exception) { translated = null; } // tabela que não existe ainda
        }
        return LocText.OrFallback(translated, english);
    }

    // Idioma atual usa vírgula decimal? "1,2 s" x "1.2 s".
    public static bool UsesDecimalComma =>
        LocalizationSettings.HasSettings && LocalizationSettings.SelectedLocale != null
        && NumberText.LocaleUsesComma(LocalizationSettings.SelectedLocale.Identifier.Code);

    // Todo número montado no Core (dano, vida, ouro, cartas...) segue o idioma atual.
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void WireNumbers() => NumberText.UsesComma = () => UnityEngine.Application.isPlaying && UsesDecimalComma;

    public static string Ui(string key, string english) => Get(UiTable, key, english);
    public static string Ui(LocString s) => Get(UiTable, s.Key, s.English);
    public static string Content(string key, string english) => Get(ContentTable, key, english);

    // Conteúdo (tabela "Content", chaves em LocKeys).
    public static string CardTitle(CardDefinition d) => d == null ? "" : Content(LocKeys.CardTitle(d.id), d.title);
    public static string CardDescription(CardDefinition d) => d == null ? "" : Content(LocKeys.CardDescription(d.id), d.description);
    public static string SpecName(SpecializationDefinition s) => s == null ? "" : Content(LocKeys.SpecName(s.id), s.displayName);
    public static string SpecDescription(SpecializationDefinition s) => s == null ? "" : Content(LocKeys.SpecDescription(s.id), s.description);
    public static string ShopTitle(PermanentUpgradeDefinition p) => p == null ? "" : Content(LocKeys.ShopTitle(p.id), p.title);
    public static string ShopDescription(PermanentUpgradeDefinition p) => p == null ? "" : Content(LocKeys.ShopDescription(p.id), p.description);
    public static string HeroStory(string heroKey, string english) => Content(LocKeys.HeroStory(heroKey), english);
    public static string MapStory(string worldKey, string english) => Content(LocKeys.MapStory(worldKey), english);
    public static string LootName(string itemName) => Content(LocKeys.LootName(itemName), itemName);
    public static string LootDescription(string itemName, string english) => Content(LocKeys.LootDescription(itemName), english);
}
