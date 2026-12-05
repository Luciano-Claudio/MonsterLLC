using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Ferramenta de Editor (2026-12-04, pedido do usuário) — pra escolher a arte de cada terreno: gera, pra CADA
// bioma (Tier1 Nature, Tier2-3 Desert, Tier4-5 Corruption Forest, Tier6-8 Fire, Tier9 Nightmare), 1 PNG de
// 309x46 com 10 cortes de 30x46 pixels lado a lado e 1 pixel vazio (transparente) entre eles, cada corte num
// lugar aleatório do mundo. Os props entram na foto (árvores/rochas com collider ficam na layer Collision); os
// cortes ímpares (2º, 4º...) miram num prop com collider, pra sempre ter alguns com árvore/rocha. Usa o pipeline REAL
// de geração (mesmo esquema do MenuBackgroundExporter): força o bioma inteiro (forcedTierGroupOverride), pinta
// 3x3 chunks longe da origem, fotografa com câmera ortográfica casada com o PPU (1 pixel de sprite = 1 pixel
// do PNG) e limpa tudo depois. Rodar de novo = 10 cortes novos.
public static class TerrainCutsExporter
{
    private const int CutWidth = 30;
    private const int CutHeight = 46;
    private const int CutsPerImage = 10;
    private const int Gap = 1; // pixel vazio entre os cortes
    private static int SheetWidth => CutWidth * CutsPerImage + Gap * (CutsPerImage - 1);
    private const float PixelsPerUnit = 8f; // PPU das sprites de terreno
    private const string OutputFolder = "Sprites/UI/Terrain_Cuts"; // dentro de Assets/

    // Bem longe da origem e da área do MenuBackgroundExporter (chunk 30,30): nunca cai na safe zone nem em
    // chunks que a sessão de Play já pintou em volta do herói.
    private const int MinChunk = 200;
    private const int MaxChunk = 800;

    [MenuItem("MonsterLLC/World Generation/Gerar cortes de terreno 30x46 (todos os biomas)")]
    public static void ExportAll()
    {
        var generator = Prepare();
        if (generator == null) return;
        var rng = new System.Random(System.Environment.TickCount);
        var saved = new List<string>();
        for (int group = 0; group < WorldTierSelector.TierGroupCount; group++)
            if (generator.tierBiomes[group] != null) saved.Add(ExportGroup(generator, group, rng));
        AssetDatabase.Refresh();
        Debug.Log("[TerrainCutsExporter] Pronto:\n" + string.Join("\n", saved));
    }

    private static ChunkTerrainGenerator Prepare()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[TerrainCutsExporter] Só funciona em Play Mode (precisa do Tilemap/pipeline de geração rodando de verdade). Dê Play na _TestScene e rode de novo.");
            return null;
        }
        var generator = Object.FindFirstObjectByType<ChunkTerrainGenerator>();
        if (generator == null) Debug.LogWarning("[TerrainCutsExporter] Nenhum ChunkTerrainGenerator na cena.");
        return generator;
    }

    private static string ExportGroup(ChunkTerrainGenerator generator, int group, System.Random rng)
    {
        int chunkSize = generator.settings.chunkSize;
        var sheet = new Texture2D(SheetWidth, CutHeight, TextureFormat.RGBA32, false);
        sheet.SetPixels32(new Color32[SheetWidth * CutHeight]); // tudo transparente (os separadores ficam assim)
        int previousOverride = generator.forcedTierGroupOverride;
        generator.forcedTierGroupOverride = group;

        try
        {
            for (int i = 0; i < CutsPerImage; i++)
            {
                var center = new ChunkCoord(rng.Next(MinChunk, MaxChunk), rng.Next(MinChunk, MaxChunk));
                var painted = new List<ChunkCoord>();
                try
                {
                    // 3x3: as RuleTiles e os props das bordas do chunk do meio enxergam os vizinhos certos.
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            var coord = new ChunkCoord(center.X + dx, center.Y + dy);
                            generator.PaintChunkForExport(coord);
                            painted.Add(coord);
                        }

                    float halfW = CutWidth / PixelsPerUnit * 0.5f, halfH = CutHeight / PixelsPerUnit * 0.5f;
                    Vector2Int origin = center.ToWorldOrigin(chunkSize); // canto do chunk (tem deslocamento de meio chunk)
                    Vector2 focus = new Vector2(origin.x + 4 + (float)rng.NextDouble() * (chunkSize - 8),
                                                origin.y + 4 + (float)rng.NextDouble() * (chunkSize - 8));
                    if (i % 2 == 1 && TryPickColliderProp(generator, origin, chunkSize, rng, out var prop)) focus = prop;
                    // Canto inferior esquerdo alinhado à grade de pixels (1/8 de unidade) — sem pixel borrado.
                    float left = Mathf.Round((focus.x - halfW) * PixelsPerUnit) / PixelsPerUnit;
                    float bottom = Mathf.Round((focus.y - halfH) * PixelsPerUnit) / PixelsPerUnit;
                    var cut = Capture(left + halfW, bottom + halfH);
                    sheet.SetPixels(i * (CutWidth + Gap), 0, CutWidth, CutHeight, cut.GetPixels());
                    Object.DestroyImmediate(cut);
                }
                finally
                {
                    foreach (var coord in painted) generator.ClearChunkForExport(coord);
                }
            }

            sheet.Apply();
            string name = BiomeFolderName(generator.tierBiomes[group], group);
            string folder = Path.Combine(Application.dataPath, OutputFolder);
            Directory.CreateDirectory(folder);
            string file = $"Terrain_Cuts_{name}.png";
            File.WriteAllBytes(Path.Combine(folder, file), sheet.EncodeToPNG());
            return $"Assets/{OutputFolder}/{file}";
        }
        finally
        {
            generator.forcedTierGroupOverride = previousOverride;
            Object.DestroyImmediate(sheet);
        }
    }

    // Centro visual (bounds dos sprites) de um prop com collider dentro do chunk do meio.
    private static bool TryPickColliderProp(ChunkTerrainGenerator generator, Vector2Int origin, int chunkSize, System.Random rng, out Vector2 focus)
    {
        focus = default;
        if (generator.propContainer == null) return false;
        var candidates = new List<Vector2>();
        var area = new Rect(origin.x + 3, origin.y + 3, chunkSize - 6, chunkSize - 6);
        foreach (Transform prop in generator.propContainer)
        {
            if (!prop.gameObject.activeInHierarchy || !area.Contains(prop.position)) continue;
            if (prop.GetComponentInChildren<Collider2D>() == null) continue;
            var renderers = prop.GetComponentsInChildren<SpriteRenderer>();
            if (renderers.Length == 0) continue;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            candidates.Add(bounds.center);
        }
        if (candidates.Count == 0) return false;
        focus = candidates[rng.Next(candidates.Count)];
        return true;
    }

    // "Assets/Sprites/Terrian/Tier1_Nature/TerrianDefinitionSO/BiomeProfile_Tier1.asset" -> "Tier1_Nature".
    private static string BiomeFolderName(BiomeProfileSO biome, int group)
    {
        string path = AssetDatabase.GetAssetPath(biome);
        var dir = string.IsNullOrEmpty(path) ? null : Directory.GetParent(path)?.Parent;
        return dir != null ? dir.Name : $"Group{group}";
    }

    private static Texture2D Capture(float centerX, float centerY)
    {
        var cameraObj = new GameObject("TerrainCutsExportCamera");
        var cam = cameraObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = CutHeight / PixelsPerUnit * 0.5f;
        cam.transform.position = new Vector3(centerX, centerY, -10f);
        // Tudo menos UI, herói, monstros, ataques, pickups e interagíveis — inclui Collision (árvores/rochas).
        cam.cullingMask = ~LayerMask.GetMask("UI", "Player", "Enemy", "HeroAttack", "EnemyAttack", "Pickup", "Interactable");
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.allowMSAA = false;
        cam.allowHDR = false;

        var rt = new RenderTexture(CutWidth, CutHeight, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        var tex = new Texture2D(CutWidth, CutHeight, TextureFormat.RGBA32, false);
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, CutWidth, CutHeight), 0, 0);
            tex.Apply();
            return tex;
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(cameraObj);
        }
    }
}
