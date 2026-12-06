using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Aplica TileGutterExtrude em toda folha de textura usada por algum TileBase (Tile, RuleTile...): corrige
// as linhas pretas entre os tiles na build WebGL. Só pinta o vão transparente em volta dos tiles — o
// fatiamento (rects/fileIDs) não muda, então RuleTiles e o visual no Editor ficam idênticos.
public static class TileGutterExtrudeTool
{
    [MenuItem("Tools/Tiles/Extrudar bordas das folhas de tiles")]
    public static void Run() => Debug.Log(Apply(write: true));

    public static string Apply(bool write)
    {
        var textures = new HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:TileBase"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(obj is UnityEngine.Tilemaps.TileBase)) continue;
                var it = new SerializedObject(obj).GetIterator();
                while (it.Next(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue is Sprite s && s.texture != null)
                        textures.Add(AssetDatabase.GetAssetPath(s.texture));
            }
        }

        var report = new System.Text.StringBuilder();
        int totalChanged = 0, sheets = 0;
        foreach (var texPath in textures)
        {
            if (!texPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer == null || importer.spriteImportMode != SpriteImportMode.Multiple) continue;

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(texPath))) { Object.DestroyImmediate(tex); continue; }
            var rects = new List<RectInt>();
#pragma warning disable 618
            foreach (var meta in importer.spritesheet)
#pragma warning restore 618
                rects.Add(new RectInt(Mathf.RoundToInt(meta.rect.x), Mathf.RoundToInt(meta.rect.y),
                                      Mathf.RoundToInt(meta.rect.width), Mathf.RoundToInt(meta.rect.height)));
            var pixels = tex.GetPixels32();
            int changed = TileGutterExtrude.Extrude(pixels, tex.width, tex.height, rects);
            if (changed > 0)
            {
                sheets++;
                totalChanged += changed;
                report.AppendLine($"{texPath}: {changed} px");
                if (write)
                {
                    tex.SetPixels32(pixels);
                    File.WriteAllBytes(texPath, tex.EncodeToPNG());
                    AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
                }
            }
            Object.DestroyImmediate(tex);
        }
        return $"[TileGutterExtrude] {(write ? "gravado" : "simulação")}: {sheets} folhas, {totalChanged} px (de {textures.Count} texturas de tiles)\n{report}";
    }
}
