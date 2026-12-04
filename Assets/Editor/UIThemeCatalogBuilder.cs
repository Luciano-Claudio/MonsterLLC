using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 2026-12-04 — gera Assets/Resources/UIThemeCatalog.asset a partir das subpastas de UI_On_Game.
// Tema novo = pasta nova com os mesmos PNGs/fatias: o catálogo se refaz sozinho quando um arquivo
// dessas pastas é importado, apagado ou movido (sem precisar abrir menu nenhum).
public class UIThemeCatalogBuilder : AssetPostprocessor
{
    public const string ThemesRoot = "Assets/Sprites/UI/UI_On_Game";
    private const string CatalogPath = "Assets/Resources/UIThemeCatalog.asset";
    private static bool scheduled;

    [MenuItem("MonsterLLC/Gerar catálogo de temas de UI")]
    public static void Build()
    {
        scheduled = false;
        var catalog = AssetDatabase.LoadAssetAtPath<UIThemeCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<UIThemeCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        var folders = AssetDatabase.GetSubFolders(ThemesRoot)
            .Select(f => f.Replace('\\', '/'))
            .OrderBy(f => Path.GetFileName(f) == UIThemeCatalog.DefaultTheme ? 0 : 1) // Classic primeiro
            .ThenBy(f => Path.GetFileName(f))
            .ToList();

        // Só é tema a pasta que tem PNGs com os mesmos nomes do Classic (Heros_Skills e afins ficam fora).
        var classicFiles = new HashSet<string>(PngsIn(ThemesRoot + "/" + UIThemeCatalog.DefaultTheme).Select(Path.GetFileName));
        var themes = new List<UIThemeCatalog.Theme>();
        foreach (var folder in folders)
        {
            var pngs = PngsIn(folder).ToList();
            if (!pngs.Any(p => classicFiles.Contains(Path.GetFileName(p)))) continue;
            var theme = new UIThemeCatalog.Theme { name = Path.GetFileName(folder) };
            foreach (var path in pngs)
                theme.sprites.AddRange(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                    .OrderBy(s => s.name, System.StringComparer.Ordinal));
            themes.Add(theme);
        }

        catalog.themes = themes;
        catalog.Rebuild();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssetIfDirty(catalog);
        Debug.Log($"[UITheme] catálogo gerado: {string.Join(", ", themes.Select(t => $"{t.name} ({t.sprites.Count})"))}");
    }

    // Texturas diretamente na pasta (sem subpastas), ordenadas pelo nome do arquivo.
    private static IEnumerable<string> PngsIn(string folder) =>
        AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == folder)
            .OrderBy(p => p, System.StringComparer.Ordinal);

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (scheduled) return;
        bool touches = imported.Concat(deleted).Concat(moved).Concat(movedFrom)
            .Any(p => p.StartsWith(ThemesRoot + "/") && p.Substring(ThemesRoot.Length + 1).Contains('/'));
        if (!touches) return;
        scheduled = true;
        EditorApplication.delayCall += Build; // fora do import em andamento
    }
}
