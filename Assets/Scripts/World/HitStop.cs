using UnityEngine;

// 2026-12-05 — etapa 5 do polimento visual (docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md):
// tranco curto (o jogo inteiro congela poucos quadros) nos golpes que importam — JuiceRules.HitStopSeconds.
// Usa Time.timeScale 0 contado em tempo real (o resto do jogo deixa o timeScale sempre em 1; pausa é flag).
// Sempre volta a 1: pelo relógio real, no OnDisable/OnDestroy (troca de cena, menu) e nunca começa com o
// jogo pausado ou com o timeScale já mexido por outra coisa.
public class HitStop : MonoBehaviour
{
    private static HitStop instance;
    private static float lastUnscaled = -10f;

    private float remaining;

    public static bool IsActive => instance != null && instance.remaining > 0f;

    public static bool Request(float seconds)
    {
        if (seconds <= 0f || !GameplayGate.IsActive) return false;
        if (!Mathf.Approximately(Time.timeScale, 1f)) return false;
        float now = Time.unscaledTime;
        if (!JuiceRules.CanHitStop(now, lastUnscaled)) return false;
        lastUnscaled = now;
        if (instance == null) instance = new GameObject("Hit_Stop").AddComponent<HitStop>();
        instance.remaining = seconds;
        Time.timeScale = 0f;
        return true;
    }

    // Público pro eval (o Update usa o relógio real).
    public static void AdvanceForTest(float unscaledDt) { if (instance != null) instance.Tick(unscaledDt); }
    public static void ResetForTest() { lastUnscaled = -10f; if (instance != null) instance.Restore(); }

    private void Update() => Tick(Time.unscaledDeltaTime);

    private void Tick(float dt)
    {
        if (remaining <= 0f) return;
        remaining -= dt;
        if (remaining <= 0f) Restore();
    }

    private void Restore()
    {
        if (remaining > 0f || Mathf.Approximately(Time.timeScale, 0f)) Time.timeScale = 1f;
        remaining = 0f;
    }

    private void OnDisable() { if (remaining > 0f) { remaining = 0f; Time.timeScale = 1f; } }

    private void OnDestroy()
    {
        if (remaining > 0f) Time.timeScale = 1f;
        if (instance == this) instance = null;
    }
}
