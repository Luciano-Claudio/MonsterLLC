using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md):
// clarão de luz nas explosões. Pool fixo de Light2D pontuais no estilo Additive (brilham por cima mesmo de dia,
// sem escurecer o resto) — teto de MaxFlashes por causa da horda; o mais antigo é reciclado. Criado sob demanda
// na cena ativa (some com ela; recriado na próxima explosão).
public class LightFlashPool : MonoBehaviour
{
    public const int MaxFlashes = 24;
    public const int AdditiveBlendStyle = 1; // Renderer2D: 0 Multiply, 1 Additive
    // Additive soma cor por cima de tudo: forte demais vira borrão (relatado 2026-12-05 com a tocha do Goblin
    // Raider). Um botão só pra todos os clarões: força e raio escalados aqui.
    public const float Strength = 0.4f;
    public const float RadiusScale = 0.8f;

    // Cores prontas (números redondos) pra os pontos de explosão do jogo.
    public static readonly Color Fire = new(1f, 0.55f, 0.2f);
    public static readonly Color HotWhite = new(1f, 0.85f, 0.6f);

    private static LightFlashPool instance;

    private Light2D[] lights;
    private float[] starts, durations, peaks;

    public static void Flash(Vector2 position, Color color, float radius, float intensity = 1f, float duration = 0.3f)
    {
        if (!Application.isPlaying) return;
        if (instance == null) instance = Create();
        instance.Play(position, color, radius, intensity, duration);
    }

    private static LightFlashPool Create()
    {
        var go = new GameObject("Light_Flashes");
        var pool = go.AddComponent<LightFlashPool>();
        pool.lights = new Light2D[MaxFlashes];
        pool.starts = new float[MaxFlashes];
        pool.durations = new float[MaxFlashes];
        pool.peaks = new float[MaxFlashes];
        for (int i = 0; i < MaxFlashes; i++)
        {
            var child = new GameObject("Flash_" + i);
            child.transform.SetParent(go.transform, false);
            var l = child.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.blendStyleIndex = AdditiveBlendStyle;
            l.pointLightInnerRadius = 0f;
            l.falloffIntensity = 0.6f;
            l.intensity = 0f;
            l.enabled = false;
            pool.lights[i] = l;
            pool.starts[i] = float.NegativeInfinity;
            pool.durations[i] = 0.3f;
        }
        return pool;
    }

    private void Play(Vector2 position, Color color, float radius, float intensity, float duration)
    {
        float now = Time.time;
        int slot = LightFlashRules.PickSlot(starts, now, duration);
        var l = lights[slot];
        l.transform.position = new Vector3(position.x, position.y, 0f);
        l.color = color;
        l.pointLightOuterRadius = Mathf.Max(0.5f, radius * RadiusScale);
        l.intensity = 0f;
        l.enabled = true;
        starts[slot] = now;
        durations[slot] = Mathf.Max(0.05f, duration);
        peaks[slot] = intensity * Strength;
    }

    private void Update()
    {
        float now = Time.time;
        for (int i = 0; i < lights.Length; i++)
        {
            var l = lights[i];
            if (!l.enabled) continue;
            float t = (now - starts[i]) / durations[i];
            if (t >= 1f) { l.enabled = false; continue; }
            l.intensity = LightFlashRules.Envelope(t) * peaks[i];
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
