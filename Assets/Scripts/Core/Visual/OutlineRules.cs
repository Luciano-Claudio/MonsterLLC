using UnityEngine;

// 2026-12-05 — etapa 7 do polimento visual (docs/superpowers/specs/2026-12-05-etapa7-contorno-design.md):
// contorno de 1 px no herói/pet (branco-quente, fixo) e aura pulsando em boss (vermelho) e mini boss (dourado).
public enum OutlineKind { Hero, Pet, Boss, MiniBoss }

public static class OutlineRules
{
    public const float PulseMin = 0.4f;
    public const float PulseHz = 1f;

    public static Color ColorFor(OutlineKind kind) => kind switch
    {
        OutlineKind.Hero => new Color(1f, 0.95f, 0.8f, 0.8f),
        OutlineKind.Pet => new Color(1f, 0.95f, 0.8f, 0.5f),
        OutlineKind.Boss => new Color(1f, 0.25f, 0.2f, 1f),
        _ => new Color(1f, 0.75f, 0.25f, 1f),
    };

    public static bool Pulses(OutlineKind kind) => kind == OutlineKind.Boss || kind == OutlineKind.MiniBoss;

    public static float PulseAlpha(float time) =>
        Mathf.Lerp(PulseMin, 1f, 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * PulseHz * time));
}
