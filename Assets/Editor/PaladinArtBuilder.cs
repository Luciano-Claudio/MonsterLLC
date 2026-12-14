using System.Linq;
using UnityEditor;
using UnityEngine;

// Rework do Paladin (2026-12-14, docs/superpowers/specs/2026-12-14-paladin-rework-especializacoes-design.md):
// prefab SkyHammer (Ultimate do Judgment) com as folhas do usuário Fall_Hammer (6 × 128x256) e Impact_Hammer
// (16 × 256x256; só quadros 100% transparentes ficam de fora — o 16º é o fim do fade, quase invisível, e fica). Camada/ordem copiadas do PaladinHammer.
public static class PaladinArtBuilder
{
    private const string Sprites = "Assets/Sprites/Heros/Paladin/";
    private const string Prefabs = "Assets/Prefabs/Heros/Paladin/";

    [MenuItem("Tools/Paladin/Build Sky Hammer")]
    public static string Build()
    {
        var fall = Frames(Sprites + "Fall_Hammer.png");
        var impact = Frames(Sprites + "Impact_Hammer.png").Where(s => !IsEmpty(s)).ToArray();

        var root = new GameObject("SkyHammer");
        var visualObj = new GameObject("Visual");
        visualObj.transform.SetParent(root.transform, false);
        var sr = visualObj.AddComponent<SpriteRenderer>();
        sr.sprite = fall.Length > 0 ? fall[0] : null;
        var hammerSrc = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "PaladinHammer.prefab");
        var srcSr = hammerSrc != null ? hammerSrc.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (srcSr != null) { sr.sortingLayerID = srcSr.sortingLayerID; sr.sortingOrder = srcSr.sortingOrder; sr.sharedMaterial = srcSr.sharedMaterial; }

        var hammer = root.AddComponent<PaladinSkyHammer>();
        var so = new SerializedObject(hammer);
        so.FindProperty("visual").objectReferenceValue = sr;
        SetArray(so.FindProperty("fallFrames"), fall);
        SetArray(so.FindProperty("impactFrames"), impact);
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "SkyHammer.prefab");
        Object.DestroyImmediate(root);
        return "SkyHammer: queda=" + fall.Length + " impacto=" + impact.Length + " camada=" + (srcSr != null ? srcSr.sortingLayerName + "/" + srcSr.sortingOrder : "padrão");
    }

    private static Sprite[] Frames(string sheetPath) =>
        AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

    private static void SetArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    // Quadro 100% vazio da folha.
    private static bool IsEmpty(Sprite s)
    {
        var tex = s.texture;
        if (!tex.isReadable)
        {
            var path = AssetDatabase.GetAssetPath(tex);
            var copy = new Texture2D(2, 2);
            copy.LoadImage(System.IO.File.ReadAllBytes(path));
            bool empty = AllClear(copy, s.rect);
            Object.DestroyImmediate(copy);
            return empty;
        }
        return AllClear(tex, s.rect);
    }

    private static bool AllClear(Texture2D tex, Rect r)
    {
        var px = tex.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
        foreach (var p in px) if (p.a > 0.01f) return false;
        return true;
    }
}
