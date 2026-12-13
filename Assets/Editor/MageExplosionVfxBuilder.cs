using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Rework do Mage (2026-12-14): VFX só visual com a explosão da bola de fogo do Mage — usado na Combustão (Immolation,
// pequena por monstro) e no Renascer/Revoada (Phoenix Pact, média por Fênix). Molde: Vfx_DotExplosion (mesmo prefab,
// outro clipe). O clipe é copiado SEM os eventos do MageFireball (o VFX não dá dano).
public static class MageExplosionVfxBuilder
{
    private const string SourceClip = "Assets/Animation/Heros/Mage/Ultimate/Projectile/Explosion.anim";
    private const string SourcePrefab = "Assets/Prefabs/Effects/Cards/Vfx_DotExplosion.prefab";
    private const string OutClip = "Assets/Animation/Effects/Cards/Vfx_MageExplosion.anim";
    private const string OutController = "Assets/Animation/Effects/Cards/Vfx_MageExplosion.controller";
    public const string OutPrefab = "Assets/Prefabs/Effects/Cards/Vfx_MageExplosion.prefab";

    [MenuItem("Tools/Cards/Build Mage Explosion Vfx")]
    public static void Build()
    {
        var src = AssetDatabase.LoadAssetAtPath<AnimationClip>(SourceClip);
        var clip = Object.Instantiate(src);
        AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.DeleteAsset(OutClip);
        AssetDatabase.CreateAsset(clip, OutClip);

        AssetDatabase.DeleteAsset(OutController);
        var controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(OutController, clip);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(OutPrefab) == null) AssetDatabase.CopyAsset(SourcePrefab, OutPrefab);
        var root = PrefabUtility.LoadPrefabContents(OutPrefab);
        root.name = "Vfx_MageExplosion";
        var animator = root.GetComponentInChildren<Animator>(true);
        animator.runtimeAnimatorController = controller;
        var sr = root.GetComponentInChildren<SpriteRenderer>(true);
        var frames = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        if (sr != null && frames.Length > 0)
        {
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, frames[0]);
            if (keys.Length > 0 && keys[0].value is Sprite first) sr.sprite = first;
        }
        PrefabUtility.SaveAsPrefabAsset(root, OutPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
    }
}
