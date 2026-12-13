using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Rework do Ranger (2026-12-14 — docs/superpowers/specs/2026-12-14-ranger-rework-especializacoes-design.md): o lobo da
// Matilha (Ultimate do Beastmaster). Copia SÓ os quadros (m_Sprite) dos clipes do monstro Wolf para a pasta do pet,
// troca os eventos pelos do PetController e monta o Wolf.controller no molde do Bear.controller (DirX/DirY, IsMoving,
// AttackTrigger, DieTrigger, ActionSpeedMultiplier) — sem o estado Summon: o lobo nasce pronto, com o "puf" do Ranger.
// Prefab Wolf.prefab = cópia do Bear.prefab com o sprite e o controller do lobo. Também monta o clone do Beastmaster.
public static class RangerWolfPetBuilder
{
    private const string Src = "Assets/Animation/Monsters/Floor1/Wolf/";
    private const string Out = "Assets/Animation/Heros/Ranger/Passiva/Wolf";
    private const string BearPrefab = "Assets/Prefabs/Heros/Ranger/Bear.prefab";
    private const string WolfPrefab = "Assets/Prefabs/Heros/Ranger/Wolf.prefab";
    private const string CloneRanger = "Assets/Prefabs/Heros/Clones/Clone_Ranger.prefab";
    private const string CloneBeastmaster = "Assets/Prefabs/Heros/Clones/Clone_RangerBeastmaster.prefab";
    private static readonly string[] Dirs = { "se", "sw", "ne", "nw" };

    [MenuItem("Tools/Cards/Build Ranger Wolf Pet")]
    public static string Build()
    {
        if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/Animation/Heros/Ranger/Passiva", "Wolf");
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var d in Dirs)
        {
            clips["idle_" + d] = CloneAnimatorBuilder.SaveCopy(Clip("idle_" + d), Out + "/idle_" + d + ".anim", null, true);
            clips["move_" + d] = CloneAnimatorBuilder.SaveCopy(Clip("walk_" + d), Out + "/move_" + d + ".anim", null, true);
            clips["attack_" + d] = CloneAnimatorBuilder.SaveCopy(Clip("attack_" + d), Out + "/attack_" + d + ".anim", "AnimationHitEvent", false);
        }
        var die = SaveDie(Clip("die"), Out + "/die.anim");

        string path = Out + "/Wolf.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        else
        {
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub != ctrl) Object.DestroyImmediate(sub, true);
            ctrl.parameters = new AnimatorControllerParameter[0];
            ctrl.layers = new AnimatorControllerLayer[0];
            ctrl.AddLayer("Base Layer");
        }
        ctrl.AddParameter("DirX", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("DirY", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("AttackTrigger", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("DieTrigger", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "ActionSpeedMultiplier", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle"); idle.motion = CloneAnimatorBuilder.Tree(ctrl, "idle_", clips);
        var move = sm.AddState("Move"); move.motion = CloneAnimatorBuilder.Tree(ctrl, "move_", clips);
        var attack = sm.AddState("Attack"); attack.motion = CloneAnimatorBuilder.Tree(ctrl, "attack_", clips);
        attack.speedParameterActive = true; attack.speedParameter = "ActionSpeedMultiplier";
        var dieState = sm.AddState("Die"); dieState.motion = die;
        sm.defaultState = idle;
        CloneAnimatorBuilder.Cond(idle, move, AnimatorConditionMode.If);
        CloneAnimatorBuilder.Cond(move, idle, AnimatorConditionMode.IfNot);
        CloneAnimatorBuilder.Exit(attack, idle);
        var a1 = sm.AddAnyStateTransition(attack); a1.duration = 0f; a1.AddCondition(AnimatorConditionMode.If, 0, "AttackTrigger");
        var a2 = sm.AddAnyStateTransition(dieState); a2.duration = 0f; a2.AddCondition(AnimatorConditionMode.If, 0, "DieTrigger");
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        // Prefab: cópia do urso (PetController, colliders, sombra) com o sprite e o controller do lobo.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(WolfPrefab) == null) AssetDatabase.CopyAsset(BearPrefab, WolfPrefab);
        var root = PrefabUtility.LoadPrefabContents(WolfPrefab);
        root.name = "Wolf";
        var anim = root.GetComponentInChildren<Animator>();
        if (anim != null) anim.runtimeAnimatorController = ctrl;
        var sr = root.GetComponentInChildren<SpriteRenderer>();
        var first = AnimationUtility.GetObjectReferenceCurve(clips["idle_se"], EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
        if (sr != null && first != null && first.Length > 0) sr.sprite = first[0].value as Sprite;
        PrefabUtility.SaveAsPrefabAsset(root, WolfPrefab);
        PrefabUtility.UnloadPrefabContents(root);

        // Clone do Beastmaster: controller (assobio na ult) + prefab copiado do Clone_Ranger.
        CloneAnimatorBuilder.BuildRangerBeastmaster();
        var cloneCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            CloneAnimatorBuilder.OutDir + "/Clone_RangerBeastmaster/Clone_RangerBeastmaster.controller");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CloneBeastmaster) == null) AssetDatabase.CopyAsset(CloneRanger, CloneBeastmaster);
        var clone = PrefabUtility.LoadPrefabContents(CloneBeastmaster);
        clone.name = "Clone_RangerBeastmaster";
        var cloneAnim = clone.GetComponentInChildren<Animator>();
        if (cloneAnim != null) cloneAnim.runtimeAnimatorController = cloneCtrl;
        PrefabUtility.SaveAsPrefabAsset(clone, CloneBeastmaster);
        PrefabUtility.UnloadPrefabContents(clone);
        AssetDatabase.SaveAssets();
        return "lobo: " + clips.Count + " clipes + die; clone: " + (cloneCtrl != null);
    }

    private static AnimationClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(Src + name + ".anim");

    // Morte: só os quadros + AnimationDieEndEvent no mesmo instante do original (o PetController se destrói nele).
    private static AnimationClip SaveDie(AnimationClip src, string path)
    {
        var clip = new AnimationClip { frameRate = src.frameRate };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, AnimationUtility.GetObjectReferenceCurve(src, binding));
        float end = src.length;
        foreach (var e in AnimationUtility.GetAnimationEvents(src)) if (e.functionName == "AnimationDieEndEvent") end = e.time;
        AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { functionName = "AnimationDieEndEvent", time = end } });
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
