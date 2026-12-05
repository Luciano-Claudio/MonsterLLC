using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Ferramenta de Editor (2026-12-04, pedido do usuário) — pra escolher a arte de cada terreno: gera, pra CADA
// bioma (Tier1 Nature, Tier2-3 Desert, Tier4-5 Corruption Forest, Tier6-8 Fire, Tier9 Nightmare), 1 PNG de
// 2800x392 com 10 cortes de 280x392 lado a lado, cada corte num lugar aleatório do mundo. Usa o pipeline REAL
// de geração (mesmo esquema do MenuBackgroundExporter): força o bioma inteiro (forcedTierGroupOverride), pinta
// 3x3 chunks longe da origem, fotografa com câmera ortográfica casada com o PPU (1 pixel de sprite = 1 pixel
// do PNG) e limpa tudo depois. Rodar de novo = 10 cortes novos.
public static class TerrainCutsExporter
{
    private const int CutWidth = 280;
    private const int CutHeight = 392;
    private const int CutsPerImage = 10;
    private const float PixelsPerUnit = 8f; // PPU das sprites de terreno
    private const string OutputFolder = "Sprites/UI/Terrain_Cuts"; // dentro de Assets/

    // Bem longe da origem e da área do MenuBackgroundExporter (chunk 30,30): nunca cai na safe zone nem em
    // chunks que a sessão de Play já pintou em volta do herói.
    private const int MinChunk = 200;
    private const int MaxChunk = 800;

    [MenuItem("MonsterLLC/World Generation/Gerar cortes de terreno 280x392 (todos os biomas)")]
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
        var sheet = new Texture2D(CutWidth * CutsPerImage, CutHeight, TextureFormat.RGBA32, false);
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

                    // Canto inferior esquerdo do corte em célula inteira (alinhado à grade de pixels), dentro do chunk do meio.
                    int cutUnitsW = Mathf.CeilToInt(CutWidth / PixelsPerUnit);
                    int cutUnitsH = Mathf.CeilToInt(CutHeight / PixelsPerUnit);
                    Vector2Int origin = center.ToWorldOrigin(chunkSize); // canto do chunk (tem deslocamento de meio chunk)
                    float left = origin.x + rng.Next(0, Mathf.Max(1, chunkSize - cutUnitsW));
                    float bottom = origin.y + rng.Next(0, Mathf.Max(1, chunkSize - cutUnitsH));
                    var cut = Capture(left + CutWidth / PixelsPerUnit * 0.5f, bottom + CutHeight / PixelsPerUnit * 0.5f);
                    sheet.SetPixels(i * CutWidth, 0, CutWidth, CutHeight, cut.GetPixels());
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
        cam.cullingMask = 1 << 0; // Default — Tilemap/props; sem UI/herói/monstros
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
