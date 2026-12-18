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
        // Ultimate (2026-12-10, clone reflexo): clipe da ult do herói; o evento do impacto vira AnimationCloneUltimateEvent
        // (Ranger: a 1ª faca — o clone joga as 8 de uma vez).
        Build(Load("Assets/Animation/Heros/Barbarian/Barbarian.controller"), "Clone_Barbarian", "idle_", "walk_", "attack_", "AnimationAttackHitEvent",
            "ult_", "AnimationUltimateLandEvent");
        Build(elk, "Clone_DruidFeral", "elk_idle_", "elk_walk_", "elk_attack_", "AnimationElkClawHitEvent",
            "shift_ult_", "AnimationElkHeadbuttHitEvent");
        Build(Load("Assets/Animation/Heros/Ranger/Ranger.controller"), "Clone_Ranger", "idle_", "walk_", "attack_", "AnimationShootEvent",
            "ult_", "AnimationThrowKnife_");
        Build(Load("Assets/Animation/Heros/Druid/Druid.controller"), "Clone_DruidForest", "idle_", "walk_", "attack_", "AnimationVineSummonEvent",
            "ult_leaves_", "AnimationLeavesSpellEvent");
        Build(Load("Assets/Animation/Heros/Mage/Mage.controller"), "Clone_Mage", "idle_", "walk_", "attack_continuous_", "AnimationFireStartEvent",
            "ult_", "AnimationUltimateLaunchEvent");
        BuildRogue();
        BuildCleric();
        BuildPaladin();
        AssetDatabase.SaveAssets();
    }

    // Paladin (2026-12-11): martelos no golpe; na ult o clone lança 8 martelos em círculo (Paladin.CloneUltimate).
    [MenuItem("Tools/Cards/Build Paladin Clone Animator")]
    public static void BuildPaladin()
    {
        Build(Load("Assets/Animation/Heros/Paladin/Paladin.controller"), "Clone_Paladin", "idle_", "walk_", "attack_", "AnimationHammerThrowEvent",
            "ultimate_", "AnimationUltimateBladesStartEvent");
        AssetDatabase.SaveAssets();
    }

    // Gunslinger (2026-12-11): rajada no golpe (1 repetição do Attack_Shoot = 1 tiro); a Ultimate do clone dispara os
    // tiros em sequência pelo código (Gunslinger.CloneUltimate) — o clipe de tiro serve de pose.
    [MenuItem("Tools/Cards/Build Gunslinger Clone Animator")]
    public static void BuildGunslinger()
    {
        Build(Load("Assets/Animation/Heros/Gunslinger/Gunslinger.controller"), "Clone_Gunslinger", "idle_", "walk_", "attack_shoot_", "AnimationShotFireEvent",
            "attack_shoot_", "AnimationShotFireEvent");
        AssetDatabase.SaveAssets();
    }

    // Assassin (2026-12-12): o ataque do herói só existe em e/n/s/w (attack_start_*) — cada diagonal do clone usa o lado
    // mais perto; o evento do fim do "Start" solta as lâminas (Assassin.CloneAttack). Sem Ultimate no clone.
    [MenuItem("Tools/Cards/Build Assassin Clone Animator")]
    public static void BuildAssassin()
    {
        Build(Load("Assets/Animation/Heros/Assassin/Assassin.controller"), "Clone_Assassin", "idle_", "walk_", "attack_start_", "AnimationDashStartEndEvent",
            attackDirMap: new Dictionary<string, string> { { "ne", "e" }, { "se", "s" }, { "sw", "w" }, { "nw", "n" } });
        AssetDatabase.SaveAssets();
    }

    // Blood Mage (2026-12-12): golpe = projéteis; ult = pose de sugar (sem o salto — o clone solta o anel parado).
    [MenuItem("Tools/Cards/Build Blood Mage Clone Animator")]
    public static void BuildBloodMage()
    {
        Build(Load("Assets/Animation/Heros/Blood_Mage/BloodMage.controller"), "Clone_BloodMage", "idle_", "walk_", "attack_", "AnimationProjectileLaunchEvent",
            "shift_", "AnimationExtractBloodEvent");
        AssetDatabase.SaveAssets();
    }

    // Cleric (2026-12-11): 1 clone só — projéteis no golpe, Oração na ult (a especialização vem do herói).
    [MenuItem("Tools/Cards/Build Cleric Clone Animator")]
    public static void BuildCleric()
    {
        Build(Load("Assets/Animation/Heros/Cleric/Cleric.controller"), "Clone_Cleric", "idle_", "walk_", "attack_", "AnimationProjectileLaunchEvent",
            "ult_", "AnimationPrayerCastEvent");
        AssetDatabase.SaveAssets();
    }

    // Rogue (2026-12-10): o golpe do clone segue a especialização — Bloodletter ataca com o pulso e solta a bomba na
    // ult; Bombardier o contrário (bomba no golpe, pulso na ult).
    [MenuItem("Tools/Cards/Build Rogue Clone Animators")]
    public static void BuildRogue()
    {
        var rogue = Load("Assets/Animation/Heros/Rogue/Rogue.controller");
        Build(rogue, "Clone_RogueBloodletter", "idle_", "walk_", "attack_start_", "AnimationAttackStartEndEvent", "ult_", "AnimationBombLaunchEvent");
        Build(rogue, "Clone_RogueBombardier", "idle_", "walk_", "ult_", "AnimationBombLaunchEvent", "attack_start_", "AnimationAttackStartEndEvent");
        AssetDatabase.SaveAssets();
    }

    // Ranger Beastmaster (rework 2026-12-14): golpe = flechas (marcam); ult = o assobio (summonpet, sem direção — o
    // mesmo clipe nas 4) e o evento de chamar o urso vira AnimationCloneUltimateEvent (Ranger.CloneUltimate solta a Matilha).
    [MenuItem("Tools/Cards/Build Ranger Beastmaster Clone Animator")]
    public static void BuildRangerBeastmaster()
    {
        Build(Load("Assets/Animation/Heros/Ranger/Ranger.controller"), "Clone_RangerBeastmaster", "idle_", "walk_", "attack_", "AnimationShootEvent",
            "summonpet", "AnimationSummonPetEvent",
            ultDirMap: new Dictionary<string, string> { { "ne", "" }, { "se", "" }, { "sw", "" }, { "nw", "" } });
        AssetDatabase.SaveAssets();
    }

    // Mage Phoenix Pact (rework 2026-12-14): golpe = a chama; ult = o summonpet do Mage (já tem 4 direções) e o evento de
    // invocar vira AnimationCloneUltimateEvent (Mage.CloneUltimate solta a Revoada). Prefab copiado do Clone_Mage.
    [MenuItem("Tools/Cards/Build Mage Phoenix Pact Clone")]
    public static void BuildMagePhoenixPact()
    {
        var ctrl = Build(Load("Assets/Animation/Heros/Mage/Mage.controller"), "Clone_MagePhoenixPact", "idle_", "walk_", "attack_continuous_",
            "AnimationFireStartEvent", "summonpet_", "AnimationSummonPetEvent");
        const string src = "Assets/Prefabs/Heros/Clones/Clone_Mage.prefab", dst = "Assets/Prefabs/Heros/Clones/Clone_MagePhoenixPact.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null) AssetDatabase.CopyAsset(src, dst);
        var clone = PrefabUtility.LoadPrefabContents(dst);
        clone.name = "Clone_MagePhoenixPact";
        var anim = clone.GetComponentInChildren<Animator>();
        if (anim != null) anim.runtimeAnimatorController = ctrl;
        PrefabUtility.SaveAsPrefabAsset(clone, dst);
        PrefabUtility.UnloadPrefabContents(clone);
        AssetDatabase.SaveAssets();
    }

    // Barbarian Lâminas Despertas (2026-12-18): o clone arremessa a espada no golpe e na ult (Tempestade de Espadas) — os
    // dois com o throw_* do Barbarian_Blades (override); idle/walk do herói. Prefab copiado do Clone_Barbarian.
    [MenuItem("Tools/Cards/Build Barbarian Blades Clone")]
    public static void BuildBarbarianBlades()
    {
        var ctrl = Build(Load("Assets/Animation/Heros/Barbarian/Throw/Barbarian_Blades.overrideController"), "Clone_BarbarianBlades", "idle_", "walk_",
            "throw_", "AnimationAttackHitEvent", "throw_", "AnimationAttackHitEvent");
        const string src = "Assets/Prefabs/Heros/Clones/Clone_Barbarian.prefab", dst = "Assets/Prefabs/Heros/Clones/Clone_BarbarianBlades.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(dst) == null) AssetDatabase.CopyAsset(src, dst);
        var clone = PrefabUtility.LoadPrefabContents(dst);
        clone.name = "Clone_BarbarianBlades";
        var anim = clone.GetComponentInChildren<Animator>();
        if (anim != null) anim.runtimeAnimatorController = ctrl;
        PrefabUtility.SaveAsPrefabAsset(clone, dst);
        PrefabUtility.UnloadPrefabContents(clone);
        AssetDatabase.SaveAssets();
    }

    private static RuntimeAnimatorController Load(string path) => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);

    public static AnimatorController Build(RuntimeAnimatorController hero, string outName, string idlePrefix, string walkPrefix, string attackPrefix, string hitEvent,
        string ultPrefix = null, string ultEvent = null, Dictionary<string, string> attackDirMap = null, Dictionary<string, string> ultDirMap = null)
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
            string attackDir = attackDirMap != null ? attackDirMap[d] : d;
            clips["attack_" + d] = SaveCopy(source[attackPrefix + attackDir], folder + "/attack_" + d + ".anim", hitEvent, false);
            if (ultPrefix != null)
                clips["ult_" + d] = SaveCopy(source[ultPrefix + (ultDirMap != null ? ultDirMap[d] : d)], folder + "/ult_" + d + ".anim", ultEvent, false, "AnimationCloneUltimateEvent");
        }

        string path = folder + "/" + outName + ".controller";
        // Reaproveita o asset (mesmo GUID): os prefabs Clone_* apontam para ele. Limpa estados, árvores e parâmetros.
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
        if (ultPrefix != null) ctrl.AddParameter("UltimateTrigger", AnimatorControllerParameterType.Trigger);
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
        if (ultPrefix != null)
        {
            var ult = sm.AddState("Ultimate"); ult.motion = Tree(ctrl, "ult_", clips);
            // Ultimate por clone (2026-12-11): a carta de velocidade da Ultimate acelera o clone também.
            ult.speedParameterActive = true; ult.speedParameter = "ActionSpeedMultiplier";
            Exit(ult, idle);
            var u = sm.AddAnyStateTransition(ult); u.duration = 0f; u.AddCondition(AnimatorConditionMode.If, 0, "UltimateTrigger");
        }
        var a2 = sm.AddAnyStateTransition(die); a2.duration = 0f; a2.AddCondition(AnimatorConditionMode.If, 0, "DieTrigger");
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    internal static void Exit(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to); t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f;
    }

    internal static void Cond(AnimatorState from, AnimatorState to, AnimatorConditionMode mode)
    {
        var t = from.AddTransition(to); t.hasExitTime = false; t.duration = 0f; t.AddCondition(mode, 0, "IsMoving");
    }

    internal static BlendTree Tree(AnimatorController ctrl, string prefix, Dictionary<string, AnimationClip> clips)
    {
        var bt = new BlendTree { name = prefix + "tree", blendType = BlendTreeType.FreeformDirectional2D, blendParameter = "DirX", blendParameterY = "DirY", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(bt, ctrl);
        for (int i = 0; i < Dirs.Length; i++) bt.AddChild(clips[prefix + Dirs[i]], Positions[i]);
        return bt;
    }

    // Só os quadros da raiz (m_Sprite) — outras curvas do herói (hitboxes, filhos) não existem no clone.
    // hitEvent casa pelo começo do nome (Ranger: "AnimationThrowKnife_" = a 1ª faca); vale o 1º evento que casar.
    internal static AnimationClip SaveCopy(AnimationClip src, string path, string hitEvent, bool loop, string outHitEvent = "AnimationAttackHitEvent")
    {
        var clip = new AnimationClip { frameRate = src.frameRate };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, AnimationUtility.GetObjectReferenceCurve(src, binding));
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (hitEvent != null)
        {
            float hit = -1f, end = src.length;
            var events = AnimationUtility.GetAnimationEvents(src);
            foreach (var e in events) if (hit < 0f && e.functionName.StartsWith(hitEvent)) hit = e.time;
            if (hit < 0f) { Debug.LogError($"CloneAnimatorBuilder: {src.name} não tem o evento {hitEvent}"); hit = 0f; }
            if (events.Length > 0) end = Mathf.Max(hit, events[events.Length - 1].time);
            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { functionName = outHitEvent, time = hit },
                new AnimationEvent { functionName = "AnimationAttackEndEvent", time = end },
            });
        }
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
