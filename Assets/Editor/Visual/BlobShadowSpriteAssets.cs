using System.IO;
using UnityEditor;
using UnityEngine;

// 2026-12-05 — etapa 1 do polimento visual: gera a elipse da sombra como PNG de verdade (asset), desenhada por
// código pixel a pixel com BlobShadowRules.IsInsideEllipse — sem IA, só a máscara matemática. Asset (e não
// textura de runtime) pra o prefab guardar uma referência válida e a sombra aparecer no Editor sem dar Play.
public static class BlobShadowSpriteAssets
{
    public const string DefaultFolder = "Assets/Sprites/Effects/BlobShadows";

    [InitializeOnLoadMethod]
    private static void Hook() => BlobShadow.EditorSpriteProvider = (w, h) => GetOrCreate(w, h);

    public static Sprite GetOrCreate(int w, int h, string folder = DefaultFolder)
    {
        w = Mathf.Max(2, w);
        h = Mathf.Max(2, h);
        string path = $"{folder}/BlobShadow_{w}x{h}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory(folder);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = BlobShadowRules.IsInsideEllipse(x, y, w, h)
                    ? new Color32(0, 0, 0, 255)
                    : new Color32(0, 0, 0, 0);
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = BlobShadowRules.PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
