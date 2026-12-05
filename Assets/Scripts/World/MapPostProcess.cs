using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md):
// pós-processamento por mapa. Um Volume global (criado em runtime, nenhuma cena editada) com o perfil
// Resources/PostProcess/PP_<WeatherKind> — cor/contraste, white balance, vinheta leve e bloom com limite alto
// (só o que a luz Additive deixa acima de 1 brilha; a pixel art comum nunca borra). Mexer no perfil durante o
// Play muda na hora. Perfis criados por Tools/Luz/Criar perfis de pós.
public class MapPostProcess : MonoBehaviour
{
    public const string ResourceFolder = "PostProcess/PP_";
    private static MapPostProcess instance;

    private Volume volume;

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
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
