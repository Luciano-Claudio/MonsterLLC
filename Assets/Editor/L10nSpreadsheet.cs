using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

// Planilha única com TODOS os textos do jogo em inglês e português, pra revisar/reescrever no Excel ou no Google
// Sheets e trazer de volta pro jogo.
//   Tools/Localization/Exportar planilha  -> Traducao/textos-ptbr.csv (fora de Assets: não vai no build)
//   Tools/Localization/Importar planilha  -> grava a coluna "Português" nas tabelas pt-BR
// Outros idiomas: mesma coisa em Traducao/textos-<código>.csv. Idioma novo = mais uma linha em Languages.
// Colunas: Tabela | Chave | Inglês | Português | Revisado. Marque "x" em Revisado no que você já reescreveu: a
// coluna fica só na planilha (exportar de novo mantém as marcas) e o relatório conta quantos faltam.
// A importação recusa a linha que perde um marcador {0}/{1} do inglês (o número sumiria no jogo) e avisa quando
// as tags <b>/<color> não batem. O inglês não muda pela planilha (vem do código/conteúdo).
public static class L10nSpreadsheet
{
    private static readonly Dictionary<string, (string file, string column)> Languages = new()
    {
        { "pt-BR", ("Traducao/textos-ptbr.csv", "Português") },
        { "es", ("Traducao/textos-es.csv", "Espanhol") },
        { "fr", ("Traducao/textos-fr.csv", "Francês") },
        { "de", ("Traducao/textos-de.csv", "Alemão") },
        { "it", ("Traducao/textos-it.csv", "Italiano") },
        { "ru", ("Traducao/textos-ru.csv", "Russo") },
        { "zh-Hans", ("Traducao/textos-zh.csv", "Chinês") },
        { "ja", ("Traducao/textos-ja.csv", "Japonês") },
        { "ko", ("Traducao/textos-ko.csv", "Coreano") },
    };
    private static readonly string[] Tables = { Loc.UiTable, Loc.ContentTable };

    [MenuItem("Tools/Localization/Exportar planilha (pt-BR)")]
    public static void ExportMenu() => ExportAndReveal("pt-BR");

    [MenuItem("Tools/Localization/Exportar planilha (espanhol)")]
    public static void ExportSpanishMenu() => ExportAndReveal("es");

    [MenuItem("Tools/Localization/Exportar planilha (francês)")]
    public static void ExportFrenchMenu() => ExportAndReveal("fr");

    [MenuItem("Tools/Localization/Exportar planilha (alemão)")]
    public static void ExportGermanMenu() => ExportAndReveal("de");

    [MenuItem("Tools/Localization/Exportar planilha (italiano)")]
    public static void ExportItalianMenu() => ExportAndReveal("it");

    [MenuItem("Tools/Localization/Exportar planilha (russo)")]
    public static void ExportRussianMenu() => ExportAndReveal("ru");

    [MenuItem("Tools/Localization/Exportar planilha (chinês)")]
    public static void ExportChineseMenu() => ExportAndReveal("zh-Hans");

    [MenuItem("Tools/Localization/Exportar planilha (japonês)")]
    public static void ExportJapaneseMenu() => ExportAndReveal("ja");

    private static void ExportAndReveal(string locale)
    {
        Debug.Log(Export(locale));
        EditorUtility.RevealInFinder(Languages[locale].file);
    }

    [MenuItem("Tools/Localization/Importar planilha (pt-BR)")]
    public static void ImportMenu() => Debug.Log(Import());

    [MenuItem("Tools/Localization/Importar planilha (espanhol)")]
    public static void ImportSpanishMenu() => Debug.Log(Import("es"));

    [MenuItem("Tools/Localization/Importar planilha (francês)")]
    public static void ImportFrenchMenu() => Debug.Log(Import("fr"));

    [MenuItem("Tools/Localization/Importar planilha (alemão)")]
    public static void ImportGermanMenu() => Debug.Log(Import("de"));

    [MenuItem("Tools/Localization/Importar planilha (italiano)")]
    public static void ImportItalianMenu() => Debug.Log(Import("it"));

    [MenuItem("Tools/Localization/Importar planilha (russo)")]
    public static void ImportRussianMenu() => Debug.Log(Import("ru"));

    [MenuItem("Tools/Localization/Importar planilha (chinês)")]
    public static void ImportChineseMenu() => Debug.Log(Import("zh-Hans"));

    [MenuItem("Tools/Localization/Importar planilha (japonês)")]
    public static void ImportJapaneseMenu() => Debug.Log(Import("ja"));

    [MenuItem("Tools/Localization/Exportar planilha (coreano)")]
    public static void ExportKoreanMenu() => ExportAndReveal("ko");

    [MenuItem("Tools/Localization/Importar planilha (coreano)")]
    public static void ImportKoreanMenu() => Debug.Log(Import("ko"));

    public static string Export(string locale = "pt-BR")
    {
        var (filePath, column) = Languages[locale];
        var reviewed = ReadColumn(filePath, 4);
        var sheetPt = ReadColumn(filePath, 3);
        var rows = new List<string[]> { new[] { "Tabela", "Chave", "Inglês", column, "Revisado" } };
        int done = 0;
        foreach (var name in Tables)
        {
            var col = LocalizationEditorSettings.GetStringTableCollection(name);
            var en = col.GetTable("en") as StringTable;
            var pt = col.GetTable(locale) as StringTable;
            foreach (var shared in col.SharedData.Entries)
            {
                string id = name + "/" + shared.Key;
                string ptNow = pt?.GetEntry(shared.Id)?.Value ?? "";
                if (sheetPt.TryGetValue(id, out var inSheet) && !string.IsNullOrWhiteSpace(inSheet) && inSheet != ptNow.Replace("\r\n", "\n"))
                    return $"[L10nSpreadsheet] NÃO exportei: a planilha tem textos ainda não importados (ex.: {shared.Key}). " +
                           "Importe primeiro (Tools/Localization/Importar planilha) pra não perder o que você escreveu.";
                string mark = reviewed.TryGetValue(id, out var m) ? m : "";
                if (!string.IsNullOrWhiteSpace(mark)) done++;
                rows.Add(new[] { name, shared.Key, en?.GetEntry(shared.Id)?.Value ?? "", ptNow, mark });
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(filePath));
        File.WriteAllText(filePath, L10nSheet.Write(rows), new UTF8Encoding(true));
        return $"[L10nSpreadsheet] exportado {filePath}: {rows.Count - 1} textos, revisados {done}, faltam {rows.Count - 1 - done}.";
    }

    public static string Import(string locale = "pt-BR")
    {
        string filePath = Languages[locale].file;
        if (!File.Exists(filePath)) return "[L10nSpreadsheet] não achei " + filePath + " — exporte primeiro.";
        var rows = L10nSheet.Parse(L10nSheet.Decode(File.ReadAllBytes(filePath)));
        var log = new StringBuilder();
        int changed = 0, refused = 0, unknown = 0, done = 0, total = 0, englishEdited = 0;
        var dirty = new HashSet<Object>();

        for (int i = 1; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Length < 4) { log.AppendLine($"linha {i + 1}: colunas faltando — ignorada"); continue; }
            total++;
            if (r.Length > 4 && !string.IsNullOrWhiteSpace(r[4])) done++;
            var col = LocalizationEditorSettings.GetStringTableCollection(r[0]);
            var shared = col != null ? col.SharedData.GetEntry(r[1]) : null;
            if (shared == null) { unknown++; log.AppendLine($"linha {i + 1}: chave desconhecida {r[0]}/{r[1]}"); continue; }

            var en = col.GetTable("en") as StringTable;
            var pt = col.GetTable(locale) as StringTable;
            string english = en.GetEntry(shared.Id)?.Value ?? "";
            if (L10nSheet.LostChars(english.Replace("\r\n", "\n"), r[2]))
            {
                refused++;
                log.AppendLine($"RECUSADA linha {i + 1}: {r[1]} — símbolo virou \"?\" (salve como \"CSV UTF-8\" no Excel)");
                continue;
            }
            if (r[2] != english.Replace("\r\n", "\n")) englishEdited++;
            string text = r[3];
            if (string.IsNullOrWhiteSpace(text)) { log.AppendLine($"linha {i + 1}: {r[1]} sem tradução — mantive o atual"); continue; }
            if (L10nSheet.IsSheetError(text))
            {
                refused++;
                log.AppendLine($"RECUSADA linha {i + 1}: {r[1]} — a planilha virou fórmula ({text.Trim()}); texto que começa com + ou - " +
                               "precisa ser importado no Sheets sem \"converter texto em números, datas e fórmulas\"");
                continue;
            }
            if (!LocText.SamePlaceholders(english, text))
            {
                refused++;
                log.AppendLine($"RECUSADA linha {i + 1}: {r[1]} — marcadores {{n}} diferentes do inglês: \"{english}\"");
                continue;
            }
            if (!L10nSheet.SameTags(english, text))
                log.AppendLine($"aviso linha {i + 1}: {r[1]} — tags <b>/<color> diferentes do inglês (importada mesmo assim)");

            var entry = pt.GetEntry(shared.Id);
            if (entry != null && entry.Value == text) continue;
            pt.AddEntry(shared.Id, text);
            dirty.Add(pt);
            changed++;
        }

        foreach (var o in dirty) EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssets();
        if (englishEdited > 0)
            log.AppendLine($"{englishEdited} linha(s) com o inglês mudado na planilha — o inglês não é importado (vem do código/conteúdo).");
        log.Insert(0, $"[L10nSpreadsheet] importado: {changed} alterados, {refused} recusados, {unknown} chaves desconhecidas. Revisados {done} de {total}, faltam {total - done}.\n");
        return log.ToString();
    }

    private static Dictionary<string, string> ReadColumn(string filePath, int column)
    {
        var map = new Dictionary<string, string>();
        if (!File.Exists(filePath)) return map;
        var rows = L10nSheet.Parse(L10nSheet.Decode(File.ReadAllBytes(filePath)));
        for (int i = 1; i < rows.Count; i++)
            if (rows[i].Length > column) map[rows[i][0] + "/" + rows[i][1]] = rows[i][column];
        return map;
    }
}
