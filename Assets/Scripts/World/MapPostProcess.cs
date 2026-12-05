using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md):
// pós-processamento por mapa. Um Volume global (criado em runtime, nenhuma cena editada) com o perfil
// Resources/PostProcess/PP_<WeatherKind> — cor/contraste, white balance, vinheta leve e bloom com limite alto
// (só o que a luz Additive deixa acima de 1 brilha; a pixel art comum nunca borra). Mexer no perfil durante o
// Play muda na hora. Perfis criados por Tools/Luz/Criar perfis de pós.
// Clarão azul de 1 quadro (relatado 2026-12-05, Heartlands, logo após o Goblin Sapper plantar a bomba — a 1ª luz
// Additive do jogo): 3 travas sem efeito visual — luz Additive "guardiã" invisível sempre na câmera (a textura
// de luz desse estilo nunca começa a ser usada no meio do jogo), Stop NaN na câmera (pixel inválido não chega no
// pós) e teto de brilho no bloom (PostProcessProfilesSetup.BloomClamp).
public class MapPostProcess : MonoBehaviour
{
    public const string ResourceFolder = "PostProcess/PP_";
    private static MapPostProcess instance;

    private Volume volume;
    private UnityEngine.Rendering.Universal.Light2D keeper;
    private Camera target;

    public Volume Volume => volume;

    // Cria (ou reaproveita) o Volume e troca o perfil pro mapa. Seguro chamar a cada run/mapa.
    public static MapPostProcess Ensure(WeatherKind kind, Camera cam = null)
    {
        if (instance == null)
        {
            var go = new GameObject("Map_PostProcess");
            instance = go.AddComponent<MapPostProcess>();
            instance.volume = go.AddComponent<Volume>();
            instance.volume.isGlobal = true;
            instance.volume.priority = 10f;
        }
        instance.volume.sharedProfile = Resources.Load<VolumeProfile>(ResourceFolder + kind);
        if (cam == null) cam = Camera.main;
        instance.target = cam;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                data.stopNaN = true;
            }
        }
        instance.EnsureKeeper();
        var low = instance.GetComponent<LowHealthVignette>(); // etapa 5: vinheta vermelha de vida baixa
        if (low == null) low = instance.gameObject.AddComponent<LowHealthVignette>();
        low.Init(instance.volume);
        return instance;
    }

    public UnityEngine.Rendering.Universal.Light2D Keeper => keeper;

    // Luz Additive quase nula e minúscula, sempre no centro da câmera: o estilo Additive fica em uso desde o
    // primeiro quadro, então a textura dele nunca é "estreada" no meio da run.
    private void EnsureKeeper()
    {
        if (keeper != null) return;
        var go = new GameObject("Additive_Keeper");
        go.transform.SetParent(transform, false);
        keeper = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        keeper.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        keeper.blendStyleIndex = LightFlashPool.AdditiveBlendStyle;
        keeper.pointLightInnerRadius = 0f;
        keeper.pointLightOuterRadius = 0.5f;
        keeper.intensity = 0.001f;
        keeper.color = Color.black;
    }

    private void LateUpdate()
    {
        if (keeper == null || target == null) return;
        var p = target.transform.position;
        keeper.transform.position = new Vector3(p.x, p.y, 0f);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
