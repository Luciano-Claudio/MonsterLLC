using System.Linq;
using UnityEditor;
using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual (ambiente vivo): cria o material de balanço em Resources, marca os
// props Vegetation_* como "sways" e gera Resources/Ambient/AmbientArt.asset (quadros do morcego do bestiário).
// Seguro rodar de novo.
public static class AmbientSetup
{
    public const string Folder = "Assets/Resources/Ambient";
    public const string MaterialAsset = Folder + "/SpriteLitSway.mat";
    public const string ArtAsset = Folder + "/AmbientArt.asset";
    public const string BatSheet = "Assets/Sprites/Monsters/Floor1/Bat/BatFlyIdle.png";

    [MenuItem("Tools/Ambiente/Configurar ambiente vivo")]
    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "Ambient");
        EnsureMaterial();
        int marked = MarkVegetation();
        EnsureArt();
        AssetDatabase.SaveAssets();
        Debug.Log($"[AmbientSetup] material ok, {marked} vegetações marcadas, arte ok");
    }

    private static void EnsureMaterial()
    {
        var shader = Shader.Find("MonsterLLC/Sprite-Lit-Sway");
        if (shader == null) { Debug.LogError("[AmbientSetup] shader MonsterLLC/Sprite-Lit-Sway não encontrado"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialAsset);
        if (mat == null) AssetDatabase.CreateAsset(new Material(shader) { name = "SpriteLitSway" }, MaterialAsset);
        else if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }
    }

    private static int MarkVegetation()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:EnvironmentPropSO"))
        {
            var so = AssetDatabase.LoadAssetAtPath<EnvironmentPropSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (so == null || so.id == null || !so.id.StartsWith("Vegetation_")) continue;
            if (!so.sways) { so.sways = true; EditorUtility.SetDirty(so); }
            n++;
        }
        return n;
    }

    private static void EnsureArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<AmbientArt>(ArtAsset);
        if (art == null) { art = ScriptableObject.CreateInstance<AmbientArt>(); AssetDatabase.CreateAsset(art, ArtAsset); }
        art.batFrames = AssetDatabase.LoadAllAssetsAtPath(BatSheet).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        EditorUtility.SetDirty(art);
    }
}
