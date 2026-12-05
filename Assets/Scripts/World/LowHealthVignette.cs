using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 5 do polimento visual (docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md):
// vida do herói abaixo de 30% = vinheta vermelha pulsando (JuiceRules.VignetteLowHealth).
// Um 2º Volume global, com perfil criado em runtime contendo só a Vignette (cor + intensidade), por cima do
// Volume do mapa. O asset do perfil do mapa nunca é tocado, e trocar de mapa continua valendo (o Volume do mapa
// segue usando o sharedProfile). Sem herói, herói morto ou vida >= 30%: o Volume extra desliga e fica a vinheta
// normal do mapa. Criado pelo MapPostProcess.Ensure.
public class LowHealthVignette : MonoBehaviour
{
    public static readonly Color LowHealthColor = new(0.6f, 0f, 0f);
    public const float Priority = 20f;

    private Volume mapVolume;
    private Volume overlay;
    private VolumeProfile runtimeProfile;
    private Vignette vignette;

    public Volume Overlay => overlay;
    public bool Showing => overlay != null && overlay.enabled;

    public void Init(Volume map)
    {
        mapVolume = map;
        if (overlay != null) return;
        var go = new GameObject("LowHealth_Vignette");
        go.transform.SetParent(transform, false);
        overlay = go.AddComponent<Volume>();
        overlay.isGlobal = true;
        overlay.priority = Priority;
        runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        runtimeProfile.name = "LowHealth_Runtime";
        vignette = runtimeProfile.Add<Vignette>(true);
        vignette.active = true;
        vignette.color.Override(LowHealthColor);
        vignette.intensity.Override(0f);
        overlay.sharedProfile = runtimeProfile;
        overlay.enabled = false;
    }

    private void LateUpdate()
    {
        var hero = HeroController.Instance;
        float h01 = 1f;
        if (hero != null && hero.stats.health > 0f && hero.EffectiveMaxHealth > 0f)
            h01 = hero.stats.health / hero.EffectiveMaxHealth;
        Apply(h01, Time.unscaledTime);
    }

    // Público pro eval.
    public void Apply(float health01, float time)
    {
        if (overlay == null) return;
        float v = JuiceRules.VignetteLowHealth(health01, time);
        if (v <= 0f) { overlay.enabled = false; return; }
        vignette.intensity.value = Mathf.Max(BaseIntensity(), v);
        overlay.enabled = true;
    }

    // Só leitura do perfil do mapa.
    private float BaseIntensity()
    {
        var p = mapVolume != null ? mapVolume.sharedProfile : null;
        return p != null && p.TryGet(out Vignette baseV) && baseV.intensity.overrideState ? baseV.intensity.value : 0f;
    }

    private void OnDisable()
    {
        if (overlay != null) overlay.enabled = false;
    }

    // Perfil criado em código não é asset — se não destruir, vaza.
    private void OnDestroy()
    {
        if (runtimeProfile == null) return;
        if (Application.isPlaying) Destroy(runtimeProfile); else DestroyImmediate(runtimeProfile);
    }
}
