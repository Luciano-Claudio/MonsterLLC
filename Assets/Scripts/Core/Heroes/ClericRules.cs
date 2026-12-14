using UnityEngine;

// Ativação do Cleric (2026-12-11, usuário — spec docs/superpowers/specs/2026-12-11-cleric-ativacao-design.md):
// - Penance (DOT): projétil e Oração põem Fogo (50% do dano do acerto por segundo, 3 s). A Reza não.
// - Benediction (Cura): regeneração passiva de 1% da vida máxima por segundo (+ a carta "+Regeneração", mesma
//   tabela das curas por nível: 0,5/0,8/1,2/1,6/2 %/s — HealRules.RegenPercent).
// - Reza: 10% da vida máxima no total, em 4 ondas (2,5% cada). Item Fé: +1 projétil por nível.
public static class ClericRules
{
    public const float ShiftHealTotalPercent = 10f;   // 🔢 total das 4 ondas
    private const int ShiftHealWaves = 4;
    public const float FirePercentOfHit = 50f;        // mesmo número do veneno do Druid/Bloodletter
    public const float FireSeconds = 3f;
    public const float RegenPercentPerSecond = 1f;    // 🔢 Benediction

    public static bool? PenanceFor(string specId) => specId switch
    {
        "cleric_penance" => true,
        "cleric_benediction" => false,
        _ => null,
    };

    public static float HealWave(float maxHealth) => maxHealth * ShiftHealTotalPercent / 100f / ShiftHealWaves;

    public static float FireDps(float hitDamage) => hitDamage > 0f ? hitDamage * FirePercentOfHit / 100f : 0f;

    // Fração da vida máxima por segundo (mesma unidade de HealRules.ShopRegenPercent). Penance = 0.
    public static float RegenPercent(bool benediction, int cardLevel) =>
        benediction ? RegenPercentPerSecond / 100f + HealRules.RegenPercent(cardLevel) : 0f;

    public static int ProjectileCount(float cardProjectiles, int faithLevel) =>
        1 + Mathf.RoundToInt(cardProjectiles) + Mathf.Max(0, faithLevel);

    // ===== Rework (2026-12-14, docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md) =====
    // Julgamento: o fogo do raio pula de monstro em monstro (sem marca, raio 4, 1 por segundo) e marca cada um.
    public const float FireJumpRadius = 6f;       // 🔢 4 apagava cedo com monstros espalhados (teste em jogo)
    public const float FireJumpInterval = 1f;     // 🔢
    public const int FireBaseJumps = 3;           // 🔢

    public static int FireJumps(float cardSum) => FireBaseJumps + Mathf.RoundToInt(Mathf.Max(0f, cardSum));

    // O mais perto dentro do raio, sem marca e ainda não visitado por este fogo. Nenhum → -1.
    public static int PickJumpTarget(System.Collections.Generic.IReadOnlyList<float> distances,
        System.Collections.Generic.IReadOnlyList<bool> marked, System.Collections.Generic.IReadOnlyList<bool> visited, float radius)
    {
        int best = -1;
        for (int i = 0; i < distances.Count; i++)
        {
            if (distances[i] > radius || marked[i] || visited[i]) continue;
            if (best < 0 || distances[i] < distances[best]) best = i;
        }
        return best;
    }

    // Cobra de fogo (2026-12-14, pedido do usuário): sai do cajado e serpenteia como chicote de monstro em monstro
    // (o mais perto sem marca, raio FireJumpRadius) — 1 + FireJumps monstros. 1º acerto cheio, os seguintes metade.
    public const float SnakeSpeed = 10f;            // 🔢 unidades/s da cabeça
    public const int SnakeSegments = 8;             // 🔢 pedaços do corpo (sprite do fogo)
    public const float SnakeSegmentSpacing = 0.35f; // 🔢 distância entre pedaços
    public const float SnakeWaveAmplitude = 0.7f;   // 🔢 quanto ela ondula para os lados
    public const float SnakeWaveLength = 2.5f;      // 🔢 rad por unidade andada
    public const float SnakeLandDistance = 1.5f;    // 🔢 perto do alvo a onda some (aterrissa nele)
    public const float SnakeCatchRadius = 0.4f;     // 🔢

    public static float SnakeHitFactor(int touchIndex) => touchIndex <= 0 ? 1f : 0.5f;

    // Deslocamento lateral da cabeça: senoide pela distância andada, sumindo nos últimos SnakeLandDistance.
    public static float SnakeWaveOffset(float traveled, float remaining) =>
        SnakeWaveAmplitude * Mathf.Sin(traveled * SnakeWaveLength) * Mathf.Clamp01(remaining / SnakeLandDistance);

    // Reza (Shift) e Ultimate explodem as marcas: Word of Pain 1 s / 4 s; cada estouro cura 0,5%, até o teto por uso.
    public const float ShiftExplodeSeconds = 1f;  // 🔢
    public const float UltExplodeSeconds = 4f;    // 🔢 (no Cleric a Ultimate usa a duração da Oração, que nasce em 4 s)
    public const float MarkHealEach = 0.5f;       // 🔢 % da vida máxima por marca
    public const float MarkHealCapBase = 10f;     // 🔢 % por uso (= a Reza antiga)

    public static float MarkHealCap(int cardLevel) => MarkHealCapBase + 5f * Mathf.Max(0, cardLevel);
    public static float MarkHealPercent(int explosions, float cap) => Mathf.Min(Mathf.Max(0, explosions) * MarkHealEach, cap);

    // Benediction: orbes girando (dano de contato) que saem perseguindo no ataque e voltam.
    public const int OrbBaseCount = 1;            // 🔢 começa com 1 (justo com os outros heróis, 2026-12-14)
    public const float OrbitRadius = 1.5f;        // 🔢
    public const float OrbAngularSpeed = 3f;      // 🔢 rad/s
    public const float OrbContactInterval = 0.5f; // 🔢 por monstro
    public const float OrbSeekSpeed = 12f;        // 🔢
    public const float OrbReturnSpeed = 14f;      // 🔢
    public const float OrbSeekTimeout = 3f;       // 🔢
    public const float OrbCatchRadius = 0.3f;     // 🔢
    // Rebote (usuário 2026-12-14, "o primary tá muito fraco"): acerta o alvo e quica em mais 2 monstros perto antes de
    // voltar, com dano caindo 100% / 75% / 50%. Ricochet Fate soma +1 quique (também 50%).
    public const int OrbBaseBounces = 2;          // 🔢
    public const float OrbBounceRange = 4f;       // 🔢 raio em volta do monstro atingido
    public static int OrbBounces(bool ricochetFate) => OrbBaseBounces + (ricochetFate ? 1 : 0);
    public static float OrbBounceFactor(int hitIndex) => hitIndex <= 0 ? 1f : hitIndex == 1 ? 0.75f : 0.5f;

    public static int OrbCount(float cardProjectiles, int faithLevel) =>
        OrbBaseCount + Mathf.RoundToInt(Mathf.Max(0f, cardProjectiles)) + Mathf.Max(0, faithLevel);

    public static float OrbSlotAngle(int index, int count, float baseAngle) =>
        baseAngle + 2f * Mathf.PI * index / Mathf.Max(1, count);

    public static bool OrbCanContactHit(float lastHit, float now) => now - lastHit >= OrbContactInterval;

    // Santuário (Ultimate da Benediction): 300% na tela inteira e cura 10% (+5% por nível da carta).
    public const float SanctuaryDamageMultiplier = 3f; // 🔢
    public const float SanctuaryHealBase = 10f;        // 🔢

    public static float SanctuaryHealPercent(int cardLevel) => SanctuaryHealBase + 5f * Mathf.Max(0, cardLevel);
}
