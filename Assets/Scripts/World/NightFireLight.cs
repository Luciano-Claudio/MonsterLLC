using UnityEngine;
using UnityEngine.Rendering.Universal;

// 2026-12-05 — etapa 3 do polimento visual (docs/superpowers/specs/2026-12-05-etapa3-noite-design.md): fogos
// espalhados pelo mapa (fogueira, tocha, velas). O fogo anima sempre; a luz (Multiply, cor suave, raio pequeno)
// acende com a escuridão do ciclo: nada de dia, cheia à noite. Calculado a cada quadro, sem estado preso:
// prop escondido/reativado pelo streaming volta certo, e run que começa à noite já nasce acesa.
public class NightFireLight : MonoBehaviour
{
    [SerializeField] private Light2D fireLight;
    [SerializeField] private float baseIntensity = 1f;
    [Tooltip("Brilho desenhado por cima do fogo (opcional): fraco de dia, cheio à noite.")]
    [SerializeField] private SpriteRenderer glow;
    [SerializeField, Range(0f, 1f)] private float glowDayAlpha = 0.3f;

    private float seed;

    public Light2D FireLight => fireLight;
    public SpriteRenderer Glow => glow;

    public void Setup(Light2D light2D, float intensity, SpriteRenderer glowRenderer)
    {
        fireLight = light2D;
        baseIntensity = intensity;
        glow = glowRenderer;
    }

    private void OnEnable()
    {
        seed = Random.Range(0f, 100f);
        // Fogos vizinhos não piscam em sincronia: cada fogo começa num ponto diferente do clipe. O mesmo ponto
        // vale para todos os Animators do objeto (fogueira e o brilho dela andam juntos).
        float phase = Random.value;
        foreach (var anim in GetComponentsInChildren<Animator>())
            if (anim.runtimeAnimatorController != null) anim.Play(0, -1, phase);
        Refresh();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        float dark = DayNightLightController.Darkness01;
        if (fireLight != null)
        {
            bool on = dark > 0.01f;
            if (fireLight.enabled != on) fireLight.enabled = on;
            if (on) fireLight.intensity = baseIntensity * dark * LightFlashRules.Flicker(Time.time, seed);
        }
        if (glow != null)
        {
            var c = glow.color;
            c.a = Mathf.Lerp(glowDayAlpha, 1f, dark);
            glow.color = c;
        }
    }
}
