using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Rework do Cleric (2026-12-14, docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md):
// prefabs FireSnake (cabeça da cobra de fogo do Julgamento — o corpo é montado em runtime), DivineOrb (orbe da Benediction) e Sanctuary (Ultimate da
// Benediction), e os clipes attack_benediction_{se,sw,ne,nw} da folha ClericAttack_Benediction do usuário.
// Molde: RogueBladeBuilder.
public static class ClericArtBuilder
{
    private const string Sprites = "Assets/Sprites/Heros/Cleric/";
    private const string Out = "Assets/Animation/Heros/Cleric/Benediction/";
    private const string Prefabs = "Assets/Prefabs/Heros/Cleric/";
    private const string ProjectilePrefab = Prefabs + "ClericProjectile.prefab";
    private const float Fps = 16f; // 🔢

    [MenuItem("Tools/Cleric/Build Art")]
    public static string Build()
    {
        return BuildFireSnake() + " | " + BuildOrb() + " | " + BuildSanctuary() + " | " + BuildAttackClips();
    }

    private static List<Sprite> Frames(string sheetPath) =>
        AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToList();

    // Cópia do ClericProjectile sem a parte de projétil (script, colisor, corpo, Animator): fica o sprite do fogo
    // (fly é de 1 quadro só), a camada/ordem e a Luz filha.
    private static string BuildFireSnake()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefab);
        var root = Object.Instantiate(src);
        root.name = "FireSnake";
        Object.DestroyImmediate(root.GetComponent<ClericProjectile>());
        foreach (var c in root.GetComponents<Collider2D>()) Object.DestroyImmediate(c);
        var rb = root.GetComponent<Rigidbody2D>();
        if (rb != null) Object.DestroyImmediate(rb);
        var anim = root.GetComponent<Animator>();
        if (anim != null) Object.DestroyImmediate(anim);
        root.AddComponent<ClericFireSnake>();
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "FireSnake.prefab");
        Object.DestroyImmediate(root);
        AssetDatabase.DeleteAsset(Prefabs + "FireJump.prefab"); // o fogo que pulava (substituído pela cobra)
        return "FireSnake: sprite " + RootSprite(Prefabs + "FireSnake.prefab");
    }

    private static string RootSprite(string path)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var sr = p != null ? p.GetComponent<SpriteRenderer>() : null;
        return sr != null && sr.sprite != null ? sr.sprite.name : "nenhum";
    }

    private static string BuildOrb()
    {
        var frames = Frames(Sprites + "Divine_Orb.png");
        var clip = SaveClip(frames, Out + "divine_orb.anim", loop: true);
        var ctrl = SingleStateController(Out + "divine_orb.controller", "divine_orb", clip);

        var root = new GameObject("DivineOrb");
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 0;
        var col = root.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.4f;
        root.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        root.AddComponent<ClericOrb>();
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "DivineOrb.prefab");
        Object.DestroyImmediate(root);
        return "DivineOrb: " + frames.Count + " quadros, " + clip.length.ToString("0.00") + " s";
    }

    private static string BuildSanctuary()
    {
        var frames = Frames(Sprites + "Sanctuary.png");
        var clip = SaveClip(frames, Out + "sanctuary.anim", loop: false,
            events: new[]
            {
                new AnimationEvent { time = 14 / Fps, functionName = "AnimationSanctuaryHitEvent" },
                new AnimationEvent { time = (frames.Count - 1) / Fps, functionName = "AnimationSanctuaryEndEvent" },
            });
        var ctrl = SingleStateController(Out + "sanctuary.controller", "sanctuary", clip);

        var root = new GameObject("Sanctuary");
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = -1; // como o Ground_Crack do Barbarian
        root.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        root.AddComponent<ClericSanctuary>();
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "Sanctuary.prefab");
        Object.DestroyImmediate(root);
        return "Sanctuary: " + frames.Count + " quadros, " + clip.length.ToString("0.00") + " s";
    }

    // Folha 4 linhas × 6 (ClericAttack_0..23, linha 0 em cima). Ordem conferida pelo desenho, igual à
    // ClericDivineFireDiagonal dos attack_* atuais: 0 = se (de frente, golpe p/ baixo-direita), 1 = sw, 2 = ne, 3 = nw.
    private static readonly string[] RowDirs = { "se", "sw", "ne", "nw" };

    private static string BuildAttackClips()
    {
        var frames = Frames(Sprites + "Attack/ClericAttack_Benediction.png");
        for (int row = 0; row < 4; row++)
        {
            var rowFrames = frames.Skip(row * 6).Take(6).ToList();
            SaveClip(rowFrames, Out + "attack_benediction_" + RowDirs[row] + ".anim", loop: false, holdLast: true,
                events: new[]
                {
                    new AnimationEvent { time = 3 / Fps, functionName = "AnimationProjectileLaunchEvent" },
                    new AnimationEvent { time = (rowFrames.Count - 1) / Fps, functionName = "AnimationProjectileEndEvent" },
                });
        }
        return "attack_benediction: " + frames.Count + " quadros em 4 clipes";
    }

    private static AnimatorController SingleStateController(string path, string state, AnimationClip clip)
    {
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var st = ctrl.layers[0].stateMachine.AddState(state);
        st.motion = clip;
        ctrl.layers[0].stateMachine.defaultState = st;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // loop: volta ao 1º quadro no fim. holdLast: repete o último quadro (clipe do herói segura a pose até o fim).
    private static AnimationClip SaveClip(List<Sprite> frames, string path, bool loop, bool holdLast = false,
        AnimationEvent[] events = null)
    {
        var clip = new AnimationClip { frameRate = Fps };
        int extra = loop || holdLast ? 1 : 0;
        var keys = new ObjectReferenceKeyframe[frames.Count + extra];
        for (int i = 0; i < frames.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / Fps, value = frames[i] };
        if (extra == 1)
            keys[frames.Count] = new ObjectReferenceKeyframe { time = frames.Count / Fps, value = loop ? frames[0] : frames[frames.Count - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (events != null) AnimationUtility.SetAnimationEvents(clip, events);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }
}
