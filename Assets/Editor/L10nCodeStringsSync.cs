using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — copia o inglês de toda frase montada no
// código (campos LocString públicos e estáticos de UiStrings) pra tabela "UI Text". Rodar de novo sempre que
// UiStrings mudar; avisa quais traduções ficaram desatualizadas.
public static class L10nCodeStringsSync
{
    [MenuItem("Tools/Localization/Sync Code Strings")]
    public static void Menu() => Debug.Log(Run());

    public static string Run()
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection(Loc.UiTable);
        if (collection == null) return "[L10nCodeStringsSync] tabela \"UI Text\" não existe";
        var en = (StringTable)collection.GetTable("en");
        var log = new StringBuilder();
        int added = 0, changed = 0, total = 0;

        foreach (var field in typeof(UiStrings).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.FieldType != typeof(LocString)) continue;
            var s = (LocString)field.GetValue(null);
            total++;
            var entry = en.GetEntry(s.Key);
            if (entry == null) { en.AddEntry(s.Key, s.English); added++; continue; }
            if (entry.Value == s.English) continue;
            entry.Value = s.English; changed++;
            log.AppendLine($"  inglês mudou: {s.Key} — rever as traduções");
        }

        EditorUtility.SetDirty(en);
        EditorUtility.SetDirty(collection.SharedData);
        AssetDatabase.SaveAssets();
        log.Insert(0, $"[L10nCodeStringsSync] frases={total} novas={added} inglês mudou={changed} total na tabela={collection.SharedData.Entries.Count}\n");
        return log.ToString();
    }
}
