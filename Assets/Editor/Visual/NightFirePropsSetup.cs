using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 3 do polimento visual (docs/superpowers/specs/2026-12-05-etapa3-noite-design.md): fogos
// raros espalhados pelo gerador de mapa — fogueira (Heartlands/Badlands/Dreadwood), tocha em pé (Ashlands) e
// velas com luz roxa (The Void). Estrutura copiada das fogueiras/tochas que o usuário montou na cena de teste
// (SpriteRenderer na camada Foreground + Animator + Light2D Multiply), sem collider.
// Idempotente: só cria o que falta; não sobrescreve prefab/clipe/SO que já existe (ajuste fino é no asset).
public static class NightFirePropsSetup
{
    public const string PrefabDir = "Assets/Prefabs/Terrian/Props/NightFires";
    public const string AnimDir = "Assets/Animation/Light";
    public const string TerrainRoot = "Assets/Sprites/Terrian";

    private const string FireplaceSheet = "Assets/Sprites/Enviroment/Dwarven/Ilumination/FloorFireplace/FloorFireplace.png";
    private const string FireplaceGlowSheet = "Assets/Sprites/Enviroment/Dwarven/Ilumination/FloorFireplace/FloorFireplaceLight.png";
    private const string FireplaceController = AnimDir + "/FloorFireplace_0.controller"; // do usuário (12 fps)
    private const string TorchSheet = "Assets/Sprites/Enviroment/Dungeon/Torch.png";
    private const string CandleSheet = "Assets/Sprites/Enviroment/Dungeon/Candle.png";

    public static readonly Color FireColor = new(1f, 0.65f, 0.3f);
    public static readonly Color VoidColor = new(0.7f, 0.45f, 1f);

    public const float Spacing = 32f; // divide o chunk de 64: grade certinha, sem 2 fogos colados na divisa
    public const float Density = 0.2f;

    [MenuItem("Tools/Luz/Criar fogos noturnos")]
    public static void CreateAll()
    {
        Directory.CreateDirectory(PrefabDir);

        // Tocha e vela foram fatiadas justas (retângulo diferente por quadro): pivô na base de cada quadro,
        // senão a arte "pula" de um quadro pro outro.
        SetBasePivots(TorchSheet, cellWidth: 16, centerX: 7.5f, baseY: 3f);
        SetBasePivots(CandleSheet, cellWidth: 8, centerX: 3.5f, baseY: 0f);

        var glowCtrl = Controller(AnimDir + "/FloorFireplaceGlow.controller", AnimDir + "/FloorFireplaceGlow.anim", FireplaceGlowSheet, 12f);
        var torchCtrl = Controller(AnimDir + "/DungeonTorch.controller", AnimDir + "/DungeonTorch.anim", TorchSheet, 10f);
        var candleCtrl = Controller(AnimDir + "/Candle.controller", AnimDir + "/Candle.anim", CandleSheet, 8f);
        var fireplaceCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(FireplaceController);

        var campfire = Prefab("NightFire_Campfire", root => BuildCampfire(root, fireplaceCtrl, glowCtrl));
        var torch = Prefab("NightFire_Torch", root => BuildTorch(root, torchCtrl));
        var candles = Prefab("NightFire_Candles", root => BuildCandles(root, candleCtrl));

        AddProp("Tier1_Nature", "Tier1", "NightFire_Campfire_T1", campfire, CopyForbidden("Tier1_Nature", "EnvironmentProp_Hickory_Tree_1"));
        AddProp("Tier2-3_Desert", "Tier2-3", "NightFire_Campfire_T2", campfire, CopyForbidden("Tier2-3_Desert", "EnvironmentProp_Animal_Carcase_1"));
        AddProp("Tier4-5_Corruption_Florest", "Tier4-5", "NightFire_Campfire_T4", campfire, CopyForbidden("Tier4-5_Corruption_Florest", "EnvironmentProp_DeadTree_1"));
        AddProp("Tier6-8_Fire", "Tier6-8", "NightFire_Torch_T6", torch, CopyForbidden("Tier6-8_Fire", "EnvironmentProp_Big_monolith_0"));
        AddProp("Tier9_Nightmare", "Tier9", "NightFire_Candles_T9", candles, new List<TerrainDefinitionSO>
        {
            Load<TerrainDefinitionSO>(TerrainRoot + "/Tier9_Nightmare/TerrianDefinitionSO/Void-Darkness1.asset"),
            Load<TerrainDefinitionSO>(TerrainRoot + "/Tier9_Nightmare/TerrianDefinitionSO/Void-Darkness2.asset"),
        });

        AssetDatabase.SaveAssets();
    }

    // ---------- prefabs ----------

    private static void BuildCampfire(GameObject root, RuntimeAnimatorController body, RuntimeAnimatorController glowCtrl)
    {
        Body(root, Sprites(FireplaceSheet)[0], body, order: 0);
        var glowGo = Child(root, "Glow", Vector2.zero);
        var glow = Body(glowGo, Sprites(FireplaceGlowSheet)[0], glowCtrl, order: 1);
        var light = Light(root, new Vector2(0f, 0.25f), FireColor, radius: 3f);
        root.AddComponent<NightFireLight>().Setup(light, 1f, glow);
    }

    private static void BuildTorch(GameObject root, RuntimeAnimatorController ctrl)
    {
        Body(root, Sprites(TorchSheet)[0], ctrl, order: 0);
        var light = Light(root, new Vector2(0f, 2f), FireColor, radius: 2.5f); // na chama, não no pé
        root.AddComponent<NightFireLight>().Setup(light, 0.9f, null);
    }

    private static void BuildCandles(GameObject root, RuntimeAnimatorController ctrl)
    {
        var frames = Sprites(CandleSheet);
        var spots = new[] { (new Vector2(-0.625f, 0f), 1f), (new Vector2(0.25f, 0.375f), 0.85f), (new Vector2(0.75f, -0.125f), 1.15f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var go = Child(root, "Candle_" + (char)('A' + i), spots[i].Item1);
            Body(go, frames[0], ctrl, order: 0).GetComponent<Animator>().speed = spots[i].Item2; // não piscam juntas
        }
        var light = Light(root, new Vector2(0f, 0.75f), VoidColor, radius: 2f);
        root.AddComponent<NightFireLight>().Setup(light, 0.8f, null);
    }

    private static SpriteRenderer Body(GameObject go, Sprite sprite, RuntimeAnimatorController ctrl, int order)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = SortingLayer.NameToID("Foreground"); // ordena por Y com herói e monstros
        sr.sortingOrder = order;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;
        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        return sr;
    }

    private static Light2D Light(GameObject root, Vector2 pos, Color color, float radius)
    {
        var go = Child(root, "Light", pos);
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.blendStyleIndex = 0; // Multiply: só clareia, nunca vira borrão por cima dos sprites
        l.color = color;
        l.pointLightInnerRadius = 0f;
        l.pointLightOuterRadius = radius;
        l.falloffIntensity = 0.6f;
        l.intensity = 0f;
        l.enabled = false; // NightFireLight acende conforme a escuridão
        return l;
    }

    private static GameObject Child(GameObject parent, string name, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        return go;
    }

    private static GameObject Prefab(string name, System.Action<GameObject> build)
    {
        string path = PrefabDir + "/" + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var root = new GameObject(name);
        try
        {
            build(root);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { Object.DestroyImmediate(root); }
    }

    // ---------- props + biomas ----------

    private static List<TerrainDefinitionSO> CopyForbidden(string tierFolder, string referenceProp)
    {
        var src = Load<EnvironmentPropSO>($"{TerrainRoot}/{tierFolder}/TerrianDefinitionSO/{referenceProp}.asset");
        return new List<TerrainDefinitionSO>(src.forbiddenTerrains);
    }

    private static void AddProp(string tierFolder, string biomeSuffix, string id, GameObject prefab, List<TerrainDefinitionSO> forbidden)
    {
        string dir = $"{TerrainRoot}/{tierFolder}/TerrianDefinitionSO";
        string path = $"{dir}/EnvironmentProp_{id}.asset";
        var so = AssetDatabase.LoadAssetAtPath<EnvironmentPropSO>(path);
        if (so == null)
        {
            so = ScriptableObject.CreateInstance<EnvironmentPropSO>();
            so.id = id;
            so.prefab = prefab;
            so.minSpacing = Spacing;
            so.density = Density;
            so.jitter = 0.6f;
            so.forbiddenTerrains = forbidden;
            so.footprintSize = new Vector2(2f, 2f);
            so.canSpawnInSafeZone = false;
            so.avoidTerrainEdges = false;
            AssetDatabase.CreateAsset(so, path);
        }
        var biome = Load<BiomeProfileSO>($"{dir}/BiomeProfile_{biomeSuffix}.asset");
        if (!biome.props.Contains(so))
        {
            biome.props.Add(so);
            EditorUtility.SetDirty(biome);
        }
    }

    // ---------- clipes, controllers, pivôs ----------

    private static RuntimeAnimatorController Controller(string ctrlPath, string clipPath, string sheet, float fps)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrlPath);
        if (ctrl != null) return ctrl;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = SpriteClip(Sprites(sheet), fps);
            AssetDatabase.CreateAsset(clip, clipPath);
        }
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);
    }

    public static AnimationClip SpriteClip(Sprite[] frames, float fps)
    {
        var clip = new AnimationClip { frameRate = fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        // O Unity já soma 1 quadro ao fim de clipe de sprite (8 quadros a 12 fps = 0,67 s, igual o clipe do usuário).
        var keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    public static Sprite[] Sprites(string sheet) =>
        AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

    // Pivô de cada quadro = ponto (célula·i + centerX, baseY) da folha, em pixels. Mantém nomes e IDs dos sprites.
    public static void SetBasePivots(string sheet, int cellWidth, float centerX, float baseY)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(sheet);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = provider.GetSpriteRects();
        bool changed = false;
        foreach (var r in rects)
        {
            int cell = Mathf.FloorToInt((r.rect.x + r.rect.width * 0.5f) / cellWidth);
            var pivot = new Vector2((cell * cellWidth + centerX - r.rect.x) / r.rect.width, (baseY - r.rect.y) / r.rect.height);
            if (r.alignment == SpriteAlignment.Custom && Vector2.Distance(r.pivot, pivot) < 1e-4f) continue;
            r.alignment = SpriteAlignment.Custom;
            r.pivot = pivot;
            changed = true;
        }
        if (!changed) return;
        provider.SetSpriteRects(rects);
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static T Load<T>(string path) where T : Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) throw new FileNotFoundException("NightFirePropsSetup: asset não encontrado", path);
        return a;
    }
}
