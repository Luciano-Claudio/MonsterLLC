using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Rework do Druid (2026-12-14 — docs/superpowers/specs/2026-12-14-druid-rework-especializacoes-design.md): monta os
// clipes do fungo da Coruja a partir das folhas já fatiadas do usuário (1ª linha = e, 2ª linha = w; Die numa linha só),
// o Fungus.controller (estados por nome, sem transições: o DruidFungus toca cada um) e o Fungus.prefab (sem collider).
public static class DruidFungusBuilder
{
    private const string Sheets = "Assets/Sprites/Heros/Druid/Shift/Fungus/";
    private const string Out = "Assets/Animation/Heros/Druid/Fungus";
    private const string PrefabPath = "Assets/Prefabs/Heros/Druid/Fungus.prefab";
    private const string SortingFrom = "Assets/Prefabs/Heros/Ranger/Bear.prefab"; // ordena como os pets, não como a vinha (chão)
    private const float Fps = 12f; // 🔢

    [MenuItem("Tools/Cards/Build Druid Fungus")]
    public static string Build()
    {
        if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/Animation/Heros/Druid", "Fungus");
        var clips = new List<AnimationClip>();
        clips.AddRange(Rows("Idle", "idle", true));
        clips.AddRange(Rows("Jump", "jump", true));
        clips.AddRange(Rows("Attack", "attack", false));
        clips.Add(SaveClip(Frames("Die"), Out + "/die.anim", false));

        string path = Out + "/Fungus.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var clip in clips)
        {
            var st = sm.AddState(clip.name);
            st.motion = clip;
            if (clip.name == "idle_e") sm.defaultState = st;
        }
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        var root = new GameObject("Fungus");
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = Frames("Idle")[0];
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(SortingFrom);
        var srcRenderer = src != null ? src.GetComponentInChildren<SpriteRenderer>() : null;
        if (srcRenderer != null) { sr.sortingLayerID = srcRenderer.sortingLayerID; sr.sortingOrder = srcRenderer.sortingOrder; }
        root.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        root.AddComponent<DruidFungus>();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return "fungo: " + clips.Count + " clipes; " + string.Join(",", clips.Select(c => c.name + ":" + c.length.ToString("0.00")));
    }

    // Folha de 2 linhas: 1ª metade dos quadros = e, 2ª = w.
    private static IEnumerable<AnimationClip> Rows(string sheet, string prefix, bool loop)
    {
        var frames = Frames(sheet);
        int half = frames.Count / 2;
        yield return SaveClip(frames.Take(half).ToList(), Out + "/" + prefix + "_e.anim", loop);
        yield return SaveClip(frames.Skip(half).ToList(), Out + "/" + prefix + "_w.anim", loop);
    }

    private static List<Sprite> Frames(string sheet) =>
        AssetDatabase.LoadAllAssetsAtPath(Sheets + sheet + ".png").OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToList();

    private static AnimationClip SaveClip(List<Sprite> frames, string path, bool loop)
    {
        var clip = new AnimationClip { frameRate = Fps };
        var keys = new ObjectReferenceKeyframe[frames.Count + 1];
        for (int i = 0; i < frames.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / Fps, value = frames[i] };
        keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / Fps, value = frames[frames.Count - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
