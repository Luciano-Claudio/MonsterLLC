using UnityEditor;
using UnityEngine;

// 2026-12-05 — etapa 7 do polimento visual: cria Resources/Visual/SpriteLitOutline.mat (shader
// MonsterLLC/Sprite-Lit-Outline). Seguro rodar de novo.
public static class OutlineSetup
{
    public const string Folder = "Assets/Resources/Visual";
    public const string MaterialAsset = Folder + "/SpriteLitOutline.mat";

    [MenuItem("Tools/Luz/Criar material de contorno")]
    public static void Run()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "Visual");
        var shader = Shader.Find("MonsterLLC/Sprite-Lit-Outline");
        if (shader == null) { Debug.LogError("[OutlineSetup] shader MonsterLLC/Sprite-Lit-Outline não encontrado"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialAsset);
        if (mat == null) AssetDatabase.CreateAsset(new Material(shader) { name = "SpriteLitOutline" }, MaterialAsset);
        else if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }
        AssetDatabase.SaveAssets();
    }
}
