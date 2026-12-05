// 2026-12-05 — etapa 6 (ambiente vivo): balanço da vegetação. Espelha AmbientRules.SwayOffsetPx — mudar os dois juntos.
// Calculado em espaço de mundo (funciona com ou sem batch de sprites): base e altura vêm por planta (MaterialPropertyBlock).
#ifndef MONSTERLLC_SWAY_INCLUDED
#define MONSTERLLC_SWAY_INCLUDED

float _AmbientTime; // global, avançado só com o jogo rodando (PlantPushSystem) — pausa congela o vento

float3 ApplySway(float3 positionOS)
{
    float3 wp = TransformObjectToWorld(positionOS);
    float h = saturate((wp.y - _SwayBaseY) / max(_SwayHeight, 0.01));
    float px = floor((sin(_AmbientTime * 1.6 + _SwayPhase) * 1.0 + _SwayPush) * h + 0.5);
    wp.x += px / 8.0;
    return TransformWorldToObject(wp);
}
#endif
