using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — copia o INGLÊS dos assets (cartas,
// especializações, loja permanente, heróis, mapas, loot) pra tabela "Content" (cria se não existir).
// Rodar de novo sempre que um texto em inglês mudar: atualiza a entrada en e avisa quais traduções ficaram
// desatualizadas (precisam ser refeitas).
public static class L10nContentSync
{
    public const string TableName = "Content";

    [MenuItem("Tools/Localization/Sync Content Table")]
    public static void Menu() => Debug.Log(Run());

    public static string Run()
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
        if (collection == null)
        {
            collection = LocalizationEditorSettings.CreateStringTableCollection(TableName, "Assets/Localization");
            foreach (var t in collection.StringTables) LocalizationEditorSettings.SetPreloadTableFlag(t, true);
        }
        var en = (StringTable)collection.GetTable("en");
        var log = new StringBuilder();
        int added = 0, changed = 0;

        void Put(string key, string english)
        {
            if (string.IsNullOrWhiteSpace(english)) return;
            var entry = en.GetEntry(key);
            if (entry == null) { en.AddEntry(key, english); added++; return; }
            if (entry.Value == english) return;
            entry.Value = english; changed++;
            log.AppendLine($"  inglês mudou: {key} — rever as traduções");
        }

        foreach (var guid in AssetDatabase.FindAssets("t:CardDefinition"))
        {
            var d = AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (d == null || string.IsNullOrEmpty(d.id)) continue;
            Put(LocKeys.CardTitle(d.id), d.title);
            Put(LocKeys.CardDescription(d.id), d.description);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:SpecializationDefinition"))
        {
            var s = AssetDatabase.LoadAssetAtPath<SpecializationDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (s == null || string.IsNullOrEmpty(s.id)) continue;
            Put(LocKeys.SpecName(s.id), s.displayName);
            Put(LocKeys.SpecDescription(s.id), s.description);
            for (int i = 0; i < 3; i++)
            {
                if (s.skillNames != null && i < s.skillNames.Length && !string.IsNullOrEmpty(s.skillNames[i])) Put(LocKeys.SkillName(s.id, i), s.skillNames[i]);
                if (s.skillDescriptions != null && i < s.skillDescriptions.Length && !string.IsNullOrEmpty(s.skillDescriptions[i])) Put(LocKeys.SkillDescription(s.id, i), s.skillDescriptions[i]);
            }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:PermanentUpgradeDefinition"))
        {
            var p = AssetDatabase.LoadAssetAtPath<PermanentUpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (p == null || string.IsNullOrEmpty(p.id)) continue;
            Put(LocKeys.ShopTitle(p.id), p.title);
            Put(LocKeys.ShopDescription(p.id), p.description);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:HeroDisplayTableSO"))
        {
            var table = AssetDatabase.LoadAssetAtPath<HeroDisplayTableSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (table?.heroes == null) continue;
            foreach (var h in table.heroes) if (h != null && !string.IsNullOrEmpty(h.heroKey)) Put(LocKeys.HeroStory(h.heroKey), h.story);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:WorldDisplayTableSO"))
        {
            var table = AssetDatabase.LoadAssetAtPath<WorldDisplayTableSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (table?.worlds == null) continue;
            foreach (var w in table.worlds) if (w != null && !string.IsNullOrEmpty(w.worldKey)) Put(LocKeys.MapStory(w.worldKey), w.story);
        }
        // Loot de materiais está desligado na run (RunSettings.lootEnabled): sem textos dele na planilha.
        bool lootOn = false;
        foreach (var guid in AssetDatabase.FindAssets("t:RunSettings"))
        {
            var rs = AssetDatabase.LoadAssetAtPath<RunSettings>(AssetDatabase.GUIDToAssetPath(guid));
            if (rs != null && rs.lootEnabled) lootOn = true;
        }
        if (lootOn)
        foreach (var guid in AssetDatabase.FindAssets("t:LootPricingSettings"))
        {
            var loot = AssetDatabase.LoadAssetAtPath<LootPricingSettings>(AssetDatabase.GUIDToAssetPath(guid));
            if (loot?.prices == null) continue;
            foreach (var e in loot.prices)
            {
                if (e == null || string.IsNullOrEmpty(e.itemName)) continue;
                Put(LocKeys.LootName(e.itemName), e.itemName);
                Put(LocKeys.LootDescription(e.itemName), e.description);
            }
        }

        EditorUtility.SetDirty(en);
        EditorUtility.SetDirty(collection.SharedData);
        AssetDatabase.SaveAssets();
        log.Insert(0, $"[L10nContentSync] novas={added} inglês mudou={changed} total={collection.SharedData.Entries.Count}\n");
        return log.ToString();
    }
}
