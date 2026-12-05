using System;
using UnityEngine;

// 2026-12-05 — etapa 2 do polimento visual (docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md):
// a luz global deixa de ter só 2 estados (dia/noite) e vira uma rampa contínua pela posição no ciclo:
//   dia (f = pos/day):           0→0,2 amanhecer→dia · 0,2→0,75 dia · 0,75→1 dia→entardecer
//   noite (g = (pos-day)/night): 0→0,15 entardecer→noite · 0,15→0,85 noite · 0,85→1 noite→amanhecer
// Misturas em smoothstep (sem degrau). forceNight (boss final / The Void) = noite pura.
[Serializable]
public struct DayPalette
{
    public Color dawn;
    public float dawnIntensity;
    public Color day;
    public float dayIntensity;
    public Color dusk;
    public float duskIntensity;
    public Color night;
    public float nightIntensity;
}

public static class DayCycleRules
{
    public static (Color color, float intensity) Evaluate(DayPalette p, float elapsed, float daySeconds, float nightSeconds, bool forceNight)
    {
        if (forceNight) return (p.night, p.nightIntensity);
        float cycle = daySeconds + nightSeconds;
        if (cycle <= 0f || daySeconds <= 0f) return (p.day, p.dayIntensity);

        float pos = Mathf.Repeat(elapsed, cycle);
        if (pos < daySeconds)
        {
            float f = pos / daySeconds;
            if (f < 0.2f) return Mix(p.dawn, p.dawnIntensity, p.day, p.dayIntensity, f / 0.2f);
            if (f < 0.75f) return (p.day, p.dayIntensity);
            return Mix(p.day, p.dayIntensity, p.dusk, p.duskIntensity, (f - 0.75f) / 0.25f);
        }
        if (nightSeconds <= 0f) return (p.night, p.nightIntensity);
        float g = (pos - daySeconds) / nightSeconds;
        if (g < 0.15f) return Mix(p.dusk, p.duskIntensity, p.night, p.nightIntensity, g / 0.15f);
        if (g < 0.85f) return (p.night, p.nightIntensity);
        return Mix(p.night, p.nightIntensity, p.dawn, p.dawnIntensity, (g - 0.85f) / 0.15f);
    }

    private static (Color, float) Mix(Color a, float ia, Color b, float ib, float t)
    {
        t = Mathf.Clamp01(t);
        t = t * t * (3f - 2f * t);
        return (Color.Lerp(a, b, t), Mathf.Lerp(ia, ib, t));
    }
}
