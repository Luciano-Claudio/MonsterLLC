using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Clone (carta, 2026-12-10 — docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md): monta o Animator do
// clone de cada herói no molde do Bear.controller (DirX/DirY, IsMoving, AttackTrigger, DieTrigger, ActionSpeedMultiplier;
// Summon/Idle/Move/Attack/Die). Copia SÓ os quadros (m_Sprite da raiz) de idle/walk/attack do herói e troca os eventos
// pelos do PetController: AnimationAttackHitEvent no instante do acerto do herói e AnimationAttackEndEvent no fim.
// Summon/Die = fumaça do Assassin.
public static class CloneAnimatorBuilder
{
    public const string OutDir = "Assets/Animation/Cards/Clones";
    private static readonly string[] Dirs = { "se", "sw", "ne", "nw" };
    private static readonly Vector2[] Positions = { new(0.7f, -0.7f), new(-0.7f, -0.7f), new(0.7f, 0.7f), new(-0.7f, 0.7f) };

    [MenuItem("Tools/Cards/Build Clone Animators")]
    public static void BuildAll()
    {
        var druid = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Heros/Druid/Druid.prefab").GetComponent<Druid>();
        var elk = new SerializedObject(druid).FindProperty("elkAnimatorController").objectReferenceValue as RuntimeAnimatorController;
        Build(Load("Assets/Animation/Heros/Barbarian/Barbarian.controller"), "Clone_Barbarian", "idle_", "walk_", "attack_", "AnimationAttackHitEvent");
        Build(elk, "Clone_DruidFeral", "elk_idle_", "elk_walk_", "elk_attack_", "AnimationElkClawHitEvent");
        Build(Load("Assets/Animation/Heros/Ranger/Ranger.controller"), "Clone_Ranger", "idle_", "walk_", "attack_", "AnimationShootEvent");
        Build(Load("Assets/Animation/Heros/Druid/Druid.controller"), "Clone_DruidForest", "idle_", "walk_", "attack_", "AnimationVineSummonEvent");
        Build(Load("Assets/Animation/Heros/Mage/Mage.controller"), "Clone_Mage", "idle_", "walk_", "attack_continuous_", "AnimationFireStartEvent");
        AssetDatabase.SaveAssets();
    }

    private static RuntimeAnimatorController Load(string path) => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);

    public static AnimatorController Build(RuntimeAnimatorController hero, string outName, string idlePrefix, string walkPrefix, string attackPrefix, string hitEvent)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animation/Cards")) AssetDatabase.CreateFolder("Assets/Animation", "Cards");
        if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/Animation/Cards", "Clones");
        string folder = OutDir + "/" + outName;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(OutDir, outName);

        var source = new Dictionary<string, AnimationClip>();
        foreach (var c in hero.animationClips) source[c.name] = c;

        var clips = new Dictionary<string, AnimationClip>();
        foreach (var d in Dirs)
        {
            clips["idle_" + d] = SaveCopy(source[idlePrefix + d], folder + "/idle_" + d + ".anim", null, true);
            clips["move_" + d] = SaveCopy(source[walkPrefix + d], folder + "/move_" + d + ".anim", null, true);
            clips["attack_" + d] = SaveCopy(source[attackPrefix + d], folder + "/attack_" + d + ".anim", hitEvent, false);
        }

        string path = folder + "/" + outName + ".controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("DirX", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("DirY", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("AttackTrigger", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("DieTrigger", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "ActionSpeedMultiplier", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        var sm = ctrl.layers[0].stateMachine;
        var summon = sm.AddState("Summon");
        summon.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/Cards/Companions/smoke_appear.anim");
        var idle = sm.AddState("Idle"); idle.motion = Tree(ctrl, "idle_", clips);
        var move = sm.AddState("Move"); move.motion = Tree(ctrl, "move_", clips);
        var attack = sm.AddState("Attack"); attack.motion = Tree(ctrl, "attack_", clips);
        attack.speedParameterActive = true; attack.speedParameter = "ActionSpeedMultiplier";
        var die = sm.AddState("Die");
        die.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/Cards/Companions/smoke_disappear.anim");
        sm.defaultState = summon;
        Exit(summon, idle);
        Cond(idle, move, AnimatorConditionMode.If);
        Cond(move, idle, AnimatorConditionMode.IfNot);
        Exit(attack, idle);
        var a1 = sm.AddAnyStateTransition(attack); a1.duration = 0f; a1.AddCondition(AnimatorConditionMode.If, 0, "AttackTrigger");
        var a2 = sm.AddAnyStateTransition(die); a2.duration = 0f; a2.AddCondition(AnimatorConditionMode.If, 0, "DieTrigger");
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static void Exit(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to); t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f;
    }

    private static void Cond(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
    {
        var t = from.AddTransition(to); t.hasExitTime = false; t.duration = 0f; t.AddCondition(mode, 0, "IsMoving");
    }

    private static BlendTree Tree(AnimatorController ctrl, string prefix, Dictionary<string, AnimationClip> clips)
    {
        var bt = new BlendTree { name = prefix + "tree", blendType = BlendTreeType.FreeformDirectional2D, blendParameter = "DirX", blendParameterY = "DirY", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(bt, ctrl);
        for (int i = 0; i < Dirs.Length; i++) bt.AddChild(clips[prefix + Dirs[i]], Positions[i]);
        return bt;
    }

    // Só os quadros da raiz (m_Sprite) — outras curvas do herói (hitboxes, filhos) não existem no clone.
    private static AnimationClip SaveCopy(AnimationClip src, string path, string hitEvent, bool loop)
    {
        var clip = new AnimationClip { frameRate = src.frameRate };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, AnimationUtility.GetObjectReferenceCurve(src, binding));
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (hitEvent != null)
        {
            float hit = 0f, end = src.length;
            var events = AnimationUtility.GetAnimationEvents(src);
            foreach (var e in events) if (e.functionName == hitEvent) hit = e.time;
            if (events.Length > 0) end = Mathf.Max(hit, events[events.Length - 1].time);
            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { functionName = "AnimationAttackHitEvent", time = hit },
                new AnimationEvent { functionName = "AnimationAttackEndEvent", time = end },
            });
        }
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
