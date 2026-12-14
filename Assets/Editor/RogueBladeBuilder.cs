using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Rework do Rogue (2026-12-14): prefabs Boomerang e Shuriken (RogueBlade) com o giro de 4 quadros da arte do usuário
// (Assets/Sprites/Heros/Rogue/Attack/, os 4 quadros SÃO o giro — a lâmina não rotaciona pela direção).
// Molde: DruidFungusBuilder. Camada, ordem e layer copiadas da RogueBomb.
public static class RogueBladeBuilder
{
    private const string Sheets = "Assets/Sprites/Heros/Rogue/Attack/";
    private const string Out = "Assets/Animation/Heros/Rogue/BladeDance/";
    private const string Prefabs = "Assets/Prefabs/Heros/Rogue/";
    private const string SortingFrom = "Assets/Prefabs/Heros/Rogue/RogueBomb.prefab";
    private const float Fps = 16f; // 🔢

    [MenuItem("Tools/Rogue/Build Blades")]
    public static string Build()
    {
        return Make("Boomerang", "boomerang_spin", 0.8f) + " | " + Make("Shuriken_projectile", "shuriken_spin", 0.4f, "Shuriken");
    }

    // colliderRadius em unidades locais (só o raio de acerto — o RogueBlade usa OverlapCircle com ele).
    private static string Make(string sheet, string clipName, float colliderRadius, string prefabName = null)
    {
        prefabName ??= sheet;
        var frames = AssetDatabase.LoadAllAssetsAtPath(Sheets + sheet + ".png").OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToList();
        var clip = SaveClip(frames, Out + clipName + ".anim");

        string ctrlPath = Out + clipName + ".controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var st = ctrl.layers[0].stateMachine.AddState(clipName);
        st.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = st;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        var root = new GameObject(prefabName);
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(SortingFrom);
        if (src != null) root.layer = src.layer;
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        var srcRenderer = src != null ? src.GetComponentInChildren<SpriteRenderer>() : null;
        if (srcRenderer != null) { sr.sortingLayerID = srcRenderer.sortingLayerID; sr.sortingOrder = srcRenderer.sortingOrder; }
        var col = root.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = colliderRadius;
        root.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        root.AddComponent<RogueBlade>();
        string path = Prefabs + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefabName + ": " + frames.Count + " quadros, " + clip.length.ToString("0.00") + " s";
    }

    private static AnimationClip SaveClip(List<Sprite> frames, string path)
    {
        var clip = new AnimationClip { frameRate = Fps };
        var keys = new ObjectReferenceKeyframe[frames.Count + 1];
        for (int i = 0; i < frames.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / Fps, value = frames[i] };
        keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / Fps, value = frames[0] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
