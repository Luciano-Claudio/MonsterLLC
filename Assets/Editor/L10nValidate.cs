using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

// Tradução, Fase 0 (docs/superpowers/plans/2026-12-07-traducao.md) — confere TODAS as tabelas de texto:
// - entrada sem tradução num idioma (vai cair no inglês em runtime — avisa, não é erro);
// - tradução com marcadores {n} diferentes do inglês (ERRO: string.Format quebra ou some um número).
public static class L10nValidate
{
    [MenuItem("Tools/Localization/Validate Tables")]
    public static void Run() => Debug.Log(Report());

    public static string Report()
    {
        var sb = new StringBuilder();
        int errors = 0, missing = 0, entries = 0;
        foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
        {
            var english = collection.GetTable("en") as UnityEngine.Localization.Tables.StringTable;
            if (english == null) { sb.AppendLine($"[{collection.TableCollectionName}] sem tabela en"); errors++; continue; }
            foreach (var shared in collection.SharedData.Entries)
            {
                entries++;
                string en = english.GetEntry(shared.Id)?.Value;
                foreach (var table in collection.StringTables)
                {
                    if (table == english) continue;
                    string tr = table.GetEntry(shared.Id)?.Value;
                    if (string.IsNullOrWhiteSpace(tr)) { missing++; continue; }
                    if (!LocText.SamePlaceholders(en, tr))
                    {
                        errors++;
                        sb.AppendLine($"ERRO [{collection.TableCollectionName}] {shared.Key} ({table.LocaleIdentifier.Code}): marcadores diferentes do inglês — \"{en}\" vs \"{tr}\"");
                    }
                }
            }
        }
        sb.Insert(0, $"[L10nValidate] chaves={entries} sem tradução={missing} erros={errors}\n");
        return sb.ToString();
    }
}
