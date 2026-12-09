using UnityEngine;

// Meteoros (2026-12-09, arte do usuário em Sprites/Item/Meteor.png, caindo da direita para a esquerda).
// Dois usos com a mesma queda e a mesma explosão (raio 1,5, Stun 1 s; boss/mini boss metade):
// - Chuva de meteoros do The Void: 8 sombras em volta do herói (1 bem em cima dele: parado, toma), 1,5 s de aviso; acerta monstros (25% da vida
//   máxima; boss/mini boss 10%) E o herói (20% da vida máxima dele + Stun).
// - Item Chamado de Meteoros: a cada 8 s, 2/3/4/5/6 meteoros nos monstros mais perto; 100% do dano do primário;
//   nunca acerta o herói.
public static class MeteorRules
{
    public const float Radius = 1.5f; // 🔢 raio da explosão
    public const float FallSeconds = 0.4f; // o meteoro aparece nos últimos 0,4 s do aviso
    public const float FallDistance = 8f; // de onde ele vem (diagonal de cima-direita)
    public const float StunSeconds = 1f; // 🔢
    public const float BossStunFactor = 0.5f;
    public const int FramesPerSecond = 12;

    // Evento do The Void.
    public const int ShowerCount = 8; // 🔢
    public const float ShowerMinDistance = 1f, ShowerMaxDistance = 6f; // 🔢 (+1 meteoro em cima do herói)
    public const float ShowerWarnSeconds = 1.5f; // 🔢
    public const float MonsterHealthFraction = 0.25f, BossHealthFraction = 0.10f, HeroHealthFraction = 0.20f; // 🔢

    // Item.
    public const float ItemInterval = 8f; // 🔢
    public const float ItemWarnSeconds = 0.5f; // 🔢 aviso curto: o alvo é o monstro, não o herói
    public const float ItemTargetRange = 9f; // 🔢 só monstros até esta distância do herói
    private static readonly int[] CountByLevel = { 0, 2, 3, 4, 5, 6 }; // 🔢

    public static int ItemCount(int level)
    {
        if (level <= 0) return 0;
        return CountByLevel[Mathf.Min(level, CountByLevel.Length - 1)];
    }

    public static float ShowerDamage(float maxHealth, bool bossOrMini) =>
        maxHealth * (bossOrMini ? BossHealthFraction : MonsterHealthFraction);

    public static float HeroDamage(float heroMaxHealth) => heroMaxHealth * HeroHealthFraction;

    public static float StunFor(bool bossOrMini) => StunSeconds * (bossOrMini ? BossStunFactor : 1f);

    public static bool Visible(float untilLand) => untilLand <= FallSeconds;

    // Distância do meteoro até o ponto de queda: vem da diagonal de cima-direita (o rastro do sprite aponta para lá).
    private static readonly Vector2 FromUpperRight = new Vector2(1f, 1f).normalized;
    public static Vector2 FallOffset(float untilLand) => FromUpperRight * (FallDistance * Mathf.Clamp01(untilLand / FallSeconds));

    public static bool InBlast(Vector2 center, Vector2 point) => (point - center).sqrMagnitude <= Radius * Radius;

    // angle01/radius01 em [0,1] — quem chama passa Random.value.
    public static Vector2 ShowerPoint(Vector2 center, float angle01, float radius01)
    {
        float a = angle01 * Mathf.PI * 2f;
        float r = Mathf.Lerp(ShowerMinDistance, ShowerMaxDistance, Mathf.Clamp01(radius01));
        return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
    }
}
