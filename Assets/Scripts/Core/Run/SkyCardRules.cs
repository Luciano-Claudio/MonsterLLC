using System.Collections.Generic;
using UnityEngine;

public enum SkyCardPhase { Falling, Landed, Gone }
public enum SkyCardTaker { None, Hero, Monster }

// Ashlands (entrega 2 dos mapas-desafio, docs/superpowers/specs/2026-12-08-mapas-desafios-design.md): a cada 60 s uma
// sombra aparece perto do herói; 2 s depois a carta cai nela e fica 15 s no chão. Os monstros comuns mais perto correm
// até ela; quem pegar primeiro leva (herói = escolha de carta do baú; monstro = vira mini boss).
public static class SkyCardRules
{
    public const float Interval = 60f;
    public const float WarnSeconds = 2f;
    public const float GroundSeconds = 15f;
    public const float LureRadius = 8f;
    public const float PickupRadius = 1f;
    public const float MinDropDistance = 3f;
    public const float MaxDropDistance = 6f;
    public const float RelureEvery = 1f;
    public const int MaxLured = 5;

    private const float ShadowStartScale = 0.4f;

    public static SkyCardPhase PhaseAt(float age) =>
        age < WarnSeconds ? SkyCardPhase.Falling : age < WarnSeconds + GroundSeconds ? SkyCardPhase.Landed : SkyCardPhase.Gone;

    // A sombra é a vantagem do herói (2 s para chegar antes); os monstros só correm quando a carta toca o chão.
    public static bool LuresAt(SkyCardPhase phase) => phase == SkyCardPhase.Landed;

    // Card_Ashlands (desenho do usuário): a carta gira em loop, CardFps quadros por segundo.
    public const float CardFps = 10f;
    public static int FrameAt(float age, int frameCount) =>
        frameCount <= 0 ? 0 : (int)Mathf.Repeat(Mathf.Floor(age * CardFps + 0.0001f), frameCount);

    public static float ShadowScale(float age) => Mathf.Lerp(ShadowStartScale, 1f, Mathf.Clamp01(age / WarnSeconds));

    public static bool DueToDrop(ref float timer, float dt)
    {
        timer += dt;
        if (timer < Interval) return false;
        timer -= Interval;
        return true;
    }

    // Distâncias ao quadrado até a carta; float.MaxValue = ninguém. Só a carta no chão pode ser pega; empate = herói.
    public static SkyCardTaker Taker(SkyCardPhase phase, float heroDistSqr, float nearestMonsterDistSqr)
    {
        if (phase != SkyCardPhase.Landed) return SkyCardTaker.None;
        float r = PickupRadius * PickupRadius;
        if (heroDistSqr < r) return SkyCardTaker.Hero;
        if (nearestMonsterDistSqr < r) return SkyCardTaker.Monster;
        return SkyCardTaker.None;
    }

    // Índices dos até MaxLured monstros mais perto da carta dentro de LureRadius, do mais perto ao mais longe.
    // Inserção ordenada num array fixo — sem alocar (roda a cada RelureEvery s sobre ~300 monstros).
    private static readonly int[] bestIndex = new int[MaxLured];
    private static readonly float[] bestSqr = new float[MaxLured];

    public static void PickLured(IReadOnlyList<Vector2> monsters, Vector2 card, List<int> result)
    {
        result.Clear();
        int count = 0;
        float limit = LureRadius * LureRadius;
        for (int i = 0; i < monsters.Count; i++)
        {
            float sqr = (monsters[i] - card).sqrMagnitude;
            if (sqr > limit) continue;
            if (count == MaxLured && sqr >= bestSqr[count - 1]) continue;
            int pos = count < MaxLured ? count++ : MaxLured - 1;
            while (pos > 0 && bestSqr[pos - 1] > sqr)
            {
                bestSqr[pos] = bestSqr[pos - 1];
                bestIndex[pos] = bestIndex[pos - 1];
                pos--;
            }
            bestSqr[pos] = sqr;
            bestIndex[pos] = i;
        }
        for (int i = 0; i < count; i++) result.Add(bestIndex[i]);
    }
}
