using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 2 do polimento visual: luz de fogo criada por código num filho (nenhum prefab editado) —
// Light2D pontual Additive (brilha por cima mesmo de dia) com cintilação leve. Quem cria liga/desliga com On
// (ex.: chama do Mage só enquanto o fogo está ativo; fireball durante o voo e o fogo no chão).
public class FireLight : MonoBehaviour
{
    private Light2D light2D;
    private float baseIntensity;
    private float seed;

    public bool On
    {
        get => light2D != null && light2D.enabled;
        set { if (light2D != null && light2D.enabled != value) light2D.enabled = value; }
    }

    public static FireLight Attach(Transform parent, float radius, float intensity, Color color)
    {
        var go = new GameObject("FireLight");
        go.transform.SetParent(parent, false);
        var fl = go.AddComponent<FireLight>();
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.blendStyleIndex = LightFlashPool.AdditiveBlendStyle;
        l.pointLightInnerRadius = 0f;
        l.pointLightOuterRadius = radius;
        l.falloffIntensity = 0.6f;
        l.color = color;
        l.intensity = intensity;
        l.enabled = false;
        fl.light2D = l;
        fl.baseIntensity = intensity;
        fl.seed = Random.Range(0f, 100f);
        return fl;
    }

    private void Update()
    {
        if (light2D == null || !light2D.enabled) return;
        light2D.intensity = baseIntensity * LightFlashRules.Flicker(Time.time, seed);
    }
}
