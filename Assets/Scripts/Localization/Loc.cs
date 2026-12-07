using UnityEngine.Localization.Settings;

// Tradução, Fase 0 (docs/superpowers/plans/2026-12-07-traducao.md) — ponto único pra texto montado no código e
// vindo de assets (cartas, especializações, loja, heróis, mapas). Sempre recebe o texto em inglês junto:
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
            try { translated = LocalizationSettings.StringDatabase.GetLocalizedString(table, key); }
            catch (System.Exception) { translated = null; } // tabela que não existe ainda
        }
        return LocText.OrFallback(translated, english);
    }

    public static string Ui(string key, string english) => Get(UiTable, key, english);
    public static string Content(string key, string english) => Get(ContentTable, key, english);
}
