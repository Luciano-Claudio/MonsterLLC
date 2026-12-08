using UnityEngine;

// Pacote alpha 0.2 (Task 4): monstro comum contorna a "área isolada" do boss/mini boss (raio 4) em vez de
// se amontoar em volta dele. Perto do herói (3) o desvio desliga — herói encostado no boss continua cercado.
// Puro, sem alocação — testado em BossAvoidanceRulesTests.
public static class BossAvoidanceRules
{
    public const float ZoneRadius = 4f;
    public const float HeroDisableRadius = 3f;
    public const float LookaheadMargin = 2f; // começa a curvar 2 unidades antes da borda

    public static Vector2 Steer(Vector2 position, Vector2 desired, Vector2 hero, Vector2 zoneCenter,
        float zoneRadius = ZoneRadius, float heroDisableRadius = HeroDisableRadius)
    {
        if (desired.sqrMagnitude < 1e-6f) return desired;
        desired = desired.normalized;
        if ((hero - position).sqrMagnitude <= heroDisableRadius * heroDisableRadius) return desired;

        Vector2 offset = position - zoneCenter;
        float d = offset.magnitude;
        if (d < 1e-4f || d >= zoneRadius + LookaheadMargin) return desired;
        Vector2 outward = offset / d;

        // Parte da direção que não entra na zona; se ia reto pro centro, escolhe um lado fixo.
        float inward = -Vector2.Dot(desired, outward);
        Vector2 tangent = desired + inward * outward;
        if (tangent.sqrMagnitude < 1e-4f) tangent = new Vector2(-outward.y, outward.x);
        tangent.Normalize();

        if (d < zoneRadius) return (outward + tangent).normalized; // dentro: sai de lado
        if (inward <= 0f) return desired;                          // já está se afastando
        float w = Mathf.Clamp01((zoneRadius + LookaheadMargin - d) / LookaheadMargin);
        Vector2 r = Vector2.Lerp(desired, tangent, w);
        return r.sqrMagnitude > 1e-6f ? r.normalized : tangent;
    }
}
