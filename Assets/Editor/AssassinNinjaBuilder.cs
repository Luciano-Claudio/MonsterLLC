using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Clone Ninja do Assassin (2026-12-18): Animator com os clipes do PRÓPRIO herói (attack_start/end nas 4 retas,
// ult_attack_start/end nas 4 diagonais da forma sombria, idle) — os Animation Events deles chegam no AssassinNinjaClone.
// AttackTrigger/UltAttackTrigger começam; o "Start" segura o último quadro (clone invisível) até AttackReturnTrigger.
public static class AssassinNinjaBuilder
{
    private const string Dir = "Assets/Animation/Heros/Assassin/";
    private const string CtrlPath = Dir + "AssassinNinja.controller";
    public const string PrefabPath = "Assets/Prefabs/Heros/Assassin/AssassinNinja.prefab";
    private static readonly string[] Ortho = { "e", "n", "s", "w" };
    private static readonly Vector2[] OrthoPos = { new(1f, 0f), new(0f, 1f), new(0f, -1f), new(-1f, 0f) };
    private static readonly string[] Diag = { "ne", "nw", "se", "sw" };
    private static readonly Vector2[] DiagPos = { new(0.7f, 0.7f), new(-0.7f, 0.7f), new(0.7f, -0.7f), new(-0.7f, -0.7f) };

    [MenuItem("Tools/Heroes/Build Assassin Ninja Clone")]
    public static string Build()
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
        else
        {
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(CtrlPath)) if (sub != ctrl) Object.DestroyImmediate(sub, true);
            ctrl.parameters = new AnimatorControllerParameter[0];
            ctrl.layers = new AnimatorControllerLayer[0];
            ctrl.AddLayer("Base Layer");
        }
        foreach (var p in new[] { "AimX", "AimY", "DiagonalAimX", "DiagonalAimY" }) ctrl.AddParameter(p, AnimatorControllerParameterType.Float);
        foreach (var p in new[] { "AttackTrigger", "UltAttackTrigger", "AttackReturnTrigger" }) ctrl.AddParameter(p, AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter(new AnimatorControllerParameter { name = "ActionSpeedMultiplier", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle"); idle.motion = Tree(ctrl, "idle_", Diag, DiagPos, "DiagonalAimX", "DiagonalAimY");
        var start = Action(sm, ctrl, "DashStart", "attack_start_", Ortho, OrthoPos, "AimX", "AimY");
        var end = Action(sm, ctrl, "DashEnd", "attack_end_", Ortho, OrthoPos, "AimX", "AimY");
        var ultStart = Action(sm, ctrl, "UltDashStart", "ult_attack_start_", Diag, DiagPos, "DiagonalAimX", "DiagonalAimY");
        var ultEnd = Action(sm, ctrl, "UltDashEnd", "ult_attack_end_", Diag, DiagPos, "DiagonalAimX", "DiagonalAimY");
        sm.defaultState = idle;
        Trigger(idle, start, "AttackTrigger");
        Trigger(idle, ultStart, "UltAttackTrigger");
        Trigger(start, end, "AttackReturnTrigger");
        Trigger(ultStart, ultEnd, "AttackReturnTrigger");
        Exit(end, idle); Exit(ultEnd, idle);
        EditorUtility.SetDirty(ctrl);

        // Prefab: corpo do Assassin (mesma camada/material), cor preta aplicada pelo AssassinNinjaClone.
        var hero = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Heros/Assassin/Assassin.prefab");
        var heroSr = hero.GetComponent<SpriteRenderer>();
        var go = new GameObject("AssassinNinja");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = heroSr.sprite; sr.sortingLayerID = heroSr.sortingLayerID; sr.sortingOrder = heroSr.sortingOrder;
        sr.sharedMaterial = heroSr.sharedMaterial; sr.spriteSortPoint = heroSr.spriteSortPoint;
        sr.color = AssassinNinjaClone.NinjaColor;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        go.AddComponent<AssassinNinjaClone>();
        PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        return "ctrl=" + ctrl.animationClips.Length + " clipes";
    }

    private static AnimatorState Action(AnimatorStateMachine sm, AnimatorController ctrl, string name, string prefix, string[] dirs, Vector2[] pos, string px, string py)
    {
        var s = sm.AddState(name);
        s.motion = Tree(ctrl, prefix, dirs, pos, px, py);
        s.speedParameterActive = true; s.speedParameter = "ActionSpeedMultiplier";
        return s;
    }

    private static BlendTree Tree(AnimatorController ctrl, string prefix, string[] dirs, Vector2[] pos, string px, string py)
    {
        var bt = new BlendTree { name = prefix + "tree", blendType = BlendTreeType.FreeformDirectional2D, blendParameter = px, blendParameterY = py, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(bt, ctrl);
        for (int i = 0; i < dirs.Length; i++)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Dir + prefix + dirs[i] + ".anim");
            if (clip == null) Debug.LogError("AssassinNinjaBuilder: falta " + prefix + dirs[i]);
            bt.AddChild(clip, pos[i]);
        }
        return bt;
    }

    private static void Trigger(AnimatorState from, AnimatorState to, string trigger)
    {
        var t = from.AddTransition(to); t.hasExitTime = false; t.duration = 0f; t.AddCondition(AnimatorConditionMode.If, 0, trigger);
    }

    private static void Exit(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to); t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f;
    }
}
