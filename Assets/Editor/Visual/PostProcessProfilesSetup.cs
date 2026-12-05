using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 2 do polimento visual: cria os 5 perfis de pós por mapa (se faltarem) e liga o HDR do URP
// (necessário pro bloom pegar só o que passa de 1). Valores iniciais do plano; calibrados com o usuário depois,
// direto nos assets (Assets/Resources/PostProcess).
public static class PostProcessProfilesSetup
{
    public const string Folder = "Assets/Resources/PostProcess";
    // Teto de brilho que entra no bloom: nenhum pixel isolado (inválido ou absurdamente claro) estoura a tela.
    public const float BloomClamp = 3f;

    private struct Tone { public float saturation, temperature, tint; }

    [MenuItem("Tools/Luz/Criar perfis de pós")]
    public static void CreateAll()
    {
        EnableHdr();
        Create(WeatherKind.CloudShadows, new Tone { saturation = 10f, temperature = 5f });
        Create(WeatherKind.Arid, new Tone { saturation = 5f, temperature = 15f });
        Create(WeatherKind.Rain, new Tone { saturation = -10f, temperature = -10f });
        Create(WeatherKind.Volcanic, new Tone { saturation = 5f, temperature = 12f, tint = 5f });
        Create(WeatherKind.VoidFog, new Tone { saturation = -5f, tint = 15f });
        Create(WeatherKind.None, new Tone());
        ApplyBloomClamp();
        AssetDatabase.SaveAssets();
    }

    // Também nos perfis que já existem (podem ter sido calibrados à mão — só mexe no clamp).
    public static int ApplyBloomClamp()
    {
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:VolumeProfile", new[] { Folder }))
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(AssetDatabase.GUIDToAssetPath(guid));
            if (profile == null || !profile.TryGet<Bloom>(out var bloom)) continue;
            bloom.clamp.Override(BloomClamp);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            n++;
        }
        return n;
    }

    public static void EnableHdr()
    {
        var asset = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (asset == null || asset.supportsHDR) return;
        asset.supportsHDR = true;
        EditorUtility.SetDirty(asset);
    }

    private static void Create(WeatherKind kind, Tone tone)
    {
        string path = $"{Folder}/PP_{kind}.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) return;
        System.IO.Directory.CreateDirectory(Folder);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var color = Add<ColorAdjustments>(profile);
        color.postExposure.Override(0.15f);
        color.contrast.Override(10f);
        color.saturation.Override(tone.saturation);

        var wb = Add<WhiteBalance>(profile);
        wb.temperature.Override(tone.temperature);
        wb.tint.Override(tone.tint);

        var vignette = Add<Vignette>(profile);
        vignette.intensity.Override(0.2f);
        vignette.smoothness.Override(0.5f);

        var bloom = Add<Bloom>(profile);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.6f);
    }

    private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
    {
        var c = profile.Add<T>(true);
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }
}
