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
// Colunas: Tabela | Chave | Inglês | Português | Revisado. Marque "x" em Revisado no que você já reescreveu: a
// coluna fica só na planilha (exportar de novo mantém as marcas) e o relatório conta quantos faltam.
// A importação recusa a linha que perde um marcador {0}/{1} do inglês (o número sumiria no jogo) e avisa quando
// as tags <b>/<color> não batem. O inglês não muda pela planilha (vem do código/conteúdo).
public static class L10nSpreadsheet
{
    public const string FilePath = "Traducao/textos-ptbr.csv";
    private const string Locale = "pt-BR";
    private static readonly string[] Header = { "Tabela", "Chave", "Inglês", "Português", "Revisado" };
    private static readonly string[] Tables = { Loc.UiTable, Loc.ContentTable };

    [MenuItem("Tools/Localization/Exportar planilha (pt-BR)")]
    public static void ExportMenu()
    {
        Debug.Log(Export());
        EditorUtility.RevealInFinder(FilePath);
    }

    [MenuItem("Tools/Localization/Importar planilha (pt-BR)")]
    public static void ImportMenu() => Debug.Log(Import());

    public static string Export()
    {
        var reviewed = ReadColumn(4);
        var sheetPt = ReadColumn(3);
        var rows = new List<string[]> { Header };
        int done = 0;
        foreach (var name in Tables)
        {
            var col = LocalizationEditorSettings.GetStringTableCollection(name);
            var en = col.GetTable("en") as StringTable;
            var pt = col.GetTable(Locale) as StringTable;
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
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, L10nSheet.Write(rows), new UTF8Encoding(true));
        return $"[L10nSpreadsheet] exportado {FilePath}: {rows.Count - 1} textos, revisados {done}, faltam {rows.Count - 1 - done}.";
    }

    public static string Import()
    {
        if (!File.Exists(FilePath)) return "[L10nSpreadsheet] não achei " + FilePath + " — exporte primeiro.";
        var rows = L10nSheet.Parse(L10nSheet.Decode(File.ReadAllBytes(FilePath)));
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
            var pt = col.GetTable(Locale) as StringTable;
            string english = en.GetEntry(shared.Id)?.Value ?? "";
            if (L10nSheet.LostChars(english.Replace("\r\n", "\n"), r[2]))
            {
                refused++;
                log.AppendLine($"RECUSADA linha {i + 1}: {r[1]} — símbolo virou \"?\" (salve como \"CSV UTF-8\" no Excel)");
                continue;
            }
            if (r[2] != english.Replace("\r\n", "\n")) englishEdited++;
            string text = r[3];
            if (string.IsNullOrWhiteSpace(text)) { log.AppendLine($"linha {i + 1}: {r[1]} sem português — mantive o atual"); continue; }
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

    private static Dictionary<string, string> ReadColumn(int column)
    {
        var map = new Dictionary<string, string>();
        if (!File.Exists(FilePath)) return map;
        var rows = L10nSheet.Parse(L10nSheet.Decode(File.ReadAllBytes(FilePath)));
        for (int i = 1; i < rows.Count; i++)
            if (rows[i].Length > column) map[rows[i][0] + "/" + rows[i][1]] = rows[i][column];
        return map;
    }
}
