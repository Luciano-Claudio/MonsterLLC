using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 2026-12-05 — etapa 1 do polimento visual: coloca o filho "Shadow" (BlobShadow) em todo prefab de criatura
// (raiz com EnemyController/HeroController/PetController ou subclasse). Pode rodar de novo: quem já tem
// "Shadow" é pulado. Tamanho inicial = largura do collider trigger da raiz (a caixa de acerto); voadores
// (lista pelo nome) ficam com a sombra mais baixa, menor e mais clara. Depois o usuário ajusta à mão.
public static class BlobShadowPrefabApplier
{
    public const string ShadowName = "Shadow";
    public static readonly string[] Roots = { "Assets/Prefabs/Monstros", "Assets/Prefabs/Bosses", "Assets/Prefabs/MiniBosses", "Assets/Prefabs/Heros" };

    public static readonly HashSet<string> Flyers = new()
    {
        "Bat", "Flying_Skull", "Burning_Skull", "Ghost", "Wraith", "Spectre", "Gargoyle", "Imp", "Observer", "Winged",
        "Air_Elemental", "Divine_Angel", "Dragon_Hatchling", "Fire_Draco", "Dragon", "Undead_Dragon", "Phoenix",
    };

    public class Report
    {
        public readonly List<string> Applied = new(), Skipped = new(), NoTrigger = new(), NoOwner = new();
        public override string ToString() =>
            $"aplicados={Applied.Count} pulados={Skipped.Count} semDesenhoNemTrigger={NoTrigger.Count} [{string.Join(",", NoTrigger)}] semSprite={NoOwner.Count} [{string.Join(",", NoOwner)}]";
    }

    [MenuItem("Tools/Sombras/Aplicar em todas as criaturas")]
    private static void Menu()
    {
        var paths = AssetDatabase.FindAssets("t:Prefab", Roots).Select(AssetDatabase.GUIDToAssetPath).ToList();
        Debug.Log("[BlobShadow] " + ApplyAll(paths));
    }

    public static bool IsCreature(GameObject root) =>
        root.GetComponent<EnemyController>() != null || root.GetComponent<HeroController>() != null || root.GetComponent<PetController>() != null;

    public static Report ApplyAll(IEnumerable<string> prefabPaths)
    {
        var report = new Report();
        foreach (var path in prefabPaths)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || !IsCreature(asset)) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                switch (ApplyTo(root, name))
                {
                    case Result.Skipped: report.Skipped.Add(name); continue;
                    case Result.AppliedNoTrigger: report.NoTrigger.Add(name); break;
                    case Result.AppliedNoOwner: report.NoOwner.Add(name); break;
                }
                report.Applied.Add(name);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        return report;
    }

    public enum Result { Applied, AppliedNoTrigger, AppliedNoOwner, Skipped }

    public static Result ApplyTo(GameObject root, string prefabName)
    {
        if (root.transform.Find(ShadowName) != null) return Result.Skipped;

        bool flying = Flyers.Contains(prefabName);
        var ownerSr = root.GetComponent<SpriteRenderer>();
        float visual = VisualWidth(ownerSr);
        bool hasTrigger = TryTriggerWidth(root, out float hurtbox);
        float width = BlobShadowRules.ChooseWidth(visual, hurtbox);
        var size = BlobShadowRules.SizeFromWidth(width, flying);

        var go = new GameObject(ShadowName);
        go.transform.SetParent(root.transform, false);
        go.transform.SetAsLastSibling();
        go.transform.localPosition = new Vector3(0f, flying ? BlobShadowRules.FlyingOffsetY : 0f, 0f);
        go.AddComponent<SpriteRenderer>();
        var shadow = go.AddComponent<BlobShadow>();
        shadow.widthPx = size.x;
        shadow.heightPx = size.y;
        shadow.alpha = flying ? BlobShadowRules.FlyingAlpha : BlobShadowRules.GroundAlpha;
        shadow.owner = ownerSr;
        go.GetComponent<SpriteRenderer>().sprite = BlobShadowSpriteAssets.GetOrCreate(size.x, size.y);
        shadow.Apply();

        if (shadow.owner == null) return Result.AppliedNoOwner;
        return visual > 0f || hasTrigger ? Result.Applied : Result.AppliedNoTrigger;
    }

    // Largura dos pixels opacos (alpha > 0.1) do sprite atual do dono, em unidades, já com a escala da raiz.
    // Lê o PNG do disco (a textura importada pode não ser legível). 0 = sem sprite.
    private static float VisualWidth(SpriteRenderer sr)
    {
        if (sr == null || sr.sprite == null) return 0f;
        var s = sr.sprite;
        string path = AssetDatabase.GetAssetPath(s.texture);
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return 0f;
        var tex = new Texture2D(2, 2);
        try
        {
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) return 0f;
            var r = s.rect;
            int minX = int.MaxValue, maxX = -1;
            for (int y = (int)r.y; y < (int)(r.y + r.height); y++)
                for (int x = (int)r.x; x < (int)(r.x + r.width); x++)
                    if (tex.GetPixel(x, y).a > 0.1f) { if (x < minX) minX = x; if (x > maxX) maxX = x; }
            if (maxX < 0) return 0f;
            return (maxX - minX + 1) / s.pixelsPerUnit * Mathf.Abs(sr.transform.localScale.x);
        }
        finally { Object.DestroyImmediate(tex); }
    }

    // Maior largura entre os colliders trigger da RAIZ (a caixa de acerto), já com a escala da raiz.
    private static bool TryTriggerWidth(GameObject root, out float width)
    {
        width = 0f;
        float scale = Mathf.Abs(root.transform.localScale.x);
        foreach (var c in root.GetComponents<Collider2D>())
        {
            if (!c.isTrigger) continue;
            float w = c switch
            {
                BoxCollider2D b => b.size.x,
                CircleCollider2D ci => ci.radius * 2f,
                CapsuleCollider2D ca => ca.size.x,
                _ => 0f,
            };
            width = Mathf.Max(width, w * scale);
        }
        return width > 0f;
    }
}
