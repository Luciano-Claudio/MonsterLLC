using UnityEngine;

// 2026-12-05 — etapa 7 do polimento visual (docs/superpowers/specs/2026-12-05-etapa7-contorno-design.md):
// aura pulsando em boss (vermelho) e mini boss (dourado). O contorno no herói/pet foi testado e removido a pedido
// do usuário (2026-12-05).
// Danger (pacote alpha 0.2): projétil e área de perigo de monstro, magenta, pra não sumir no meio da horda.
public enum OutlineKind { Boss, MiniBoss, Danger }

public static class OutlineRules
{
    public const float PulseMin = 0.4f;
    public const float PulseHz = 1f;

    public static Color ColorFor(OutlineKind kind) => kind switch
    {
        OutlineKind.Boss => new Color(1f, 0.25f, 0.2f, 1f),
        OutlineKind.Danger => new Color(1f, 0.2f, 1f, 1f),
        _ => new Color(1f, 0.75f, 0.25f, 1f),
    };

    public static bool Pulses(OutlineKind kind) => true;

    public static float PulseAlpha(float time) =>
        Mathf.Lerp(PulseMin, 1f, 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * PulseHz * time));
}
