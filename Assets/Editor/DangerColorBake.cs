using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Grava em cada prefab de projétil/área de perigo de monstro a cor de destaque da paleta dele (DangerTint), lida dos
// pixels do sprite e de todos os quadros das animações (DangerPaletteRules.Accent). Lê a textura por RenderTexture,
// então não precisa de Read/Write. Backup dos prefabs em Temp/bak_danger antes de salvar.
// Prefab de projétil novo = rodar de novo.
public static class DangerColorBake
{
    private static readonly System.Type[] DangerTypes =
    {
        typeof(EnemyProjectile), typeof(GoblinSapperBomb), typeof(GroundTargetHazard),
        typeof(SpiderWebProjectile), typeof(RatPeopleThrowProjectile),
    };

    [MenuItem("Tools/Visual/Bake Danger Colors")]
    public static void BakeAll() => Debug.Log(Bake());

    public static string Bake()
    {
        var log = new System.Text.StringBuilder();
        var readCache = new Dictionary<Texture2D, Color32[]>();
        Directory.CreateDirectory("Temp/bak_danger");
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || !IsDanger(asset)) continue;

            var pixels = new List<Color32>();
            foreach (var sprite in SpritesOf(asset)) pixels.AddRange(Pixels(sprite, readCache));
            var accent = DangerPaletteRules.Accent(pixels.ToArray());

            File.Copy(path, "Temp/bak_danger/" + Path.GetFileName(path), true);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var tint = root.GetComponent<DangerTint>();
                if (tint == null) tint = root.AddComponent<DangerTint>();
                tint.accent = accent;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            log.AppendLine($"{Path.GetFileNameWithoutExtension(path)}: #{ColorUtility.ToHtmlStringRGB(accent)} ({pixels.Count} px)");
        }
        return log.ToString();
    }

    private static bool IsDanger(GameObject go)
    {
        foreach (var t in DangerTypes) if (go.GetComponent(t) != null) return true;
        return false;
    }

    private static IEnumerable<Sprite> SpritesOf(GameObject go)
    {
        var seen = new HashSet<Sprite>();
        foreach (var r in go.GetComponentsInChildren<SpriteRenderer>(true))
            if (r.sprite != null && seen.Add(r.sprite)) yield return r.sprite;
        foreach (var anim in go.GetComponentsInChildren<Animator>(true))
        {
            if (anim.runtimeAnimatorController == null) continue;
            foreach (var clip in anim.runtimeAnimatorController.animationClips)
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                    foreach (var key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                        if (key.value is Sprite s && seen.Add(s)) yield return s;
        }
    }

    private static Color32[] Pixels(Sprite sprite, Dictionary<Texture2D, Color32[]> cache)
    {
        var tex = sprite.texture;
        if (!cache.TryGetValue(tex, out var all))
        {
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            all = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            cache[tex] = all;
        }
        var rect = sprite.textureRect;
        int x0 = Mathf.FloorToInt(rect.x), y0 = Mathf.FloorToInt(rect.y);
        int w = Mathf.FloorToInt(rect.width), h = Mathf.FloorToInt(rect.height);
        var result = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                result[y * w + x] = all[(y0 + y) * tex.width + x0 + x];
        return result;
    }
}
