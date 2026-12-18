using System.Collections.Generic;
using UnityEngine;

// Ativação do Paladin (docs/superpowers/specs/2026-12-11-paladin-ativacao-design.md) — regras puras.
public static class PaladinRules
{
    public const string AegisId = "paladin_divine_aegis";
    public const string JudgmentId = "paladin_judgment";

    public const float BubbleCurrentFraction = 0.25f;  // 🔢 bolha = 1/4 da vida ATUAL (usuário)
    public const float BubbleMinMaxFraction = 0.05f;   // 🔢 nunca nasce vazia com o herói quase morto
    public const float BubbleCardPerLevel = 0.25f;     // 🔢 carta +Tamanho da bolha
    // Rework 2026-12-14 (usuário): sem bolha por tempo — o Shift dá +1 carga e a Ultimate +2; somam na mesma bolha.
    public const int ShiftCharges = 1;                 // 🔢
    public const int UltimateCharges = 2;              // 🔢
    public const float BatteryEnergyPercent = 20f;     // 🔢 Shield Battery: bolha quebrou → +20% da energia máxima
    // Ataque básico do Judgment (2026-12-15, usuário: Stun de todo acerto estava forte demais): empurra sempre e atordoa
    // pouco, no máximo 2x por monstro — depois ele fica imune a ESTE Stun (Golpe de Escudo e Ultimate seguem atordoando).
    public const float PrimaryStunSeconds = 0.5f;      // 🔢 (antes 1 s em todo acerto)
    public const int PrimaryStunMax = 2;               // 🔢 por monstro
    public const float PrimaryKnockbackForce = 6f;     // 🔢 golpe do Barbarian = 4, Golpe de Escudo = 12

    // true = Divine Aegis, false = Judgment, null = outra spec (não muda nada).
    public static bool? AegisFor(string specId) => specId == AegisId ? true : specId == JudgmentId ? false : (bool?)null;

    public static float BubbleHealth(float currentHealth, float maxHealth, int cardLevel) =>
        Mathf.Max(currentHealth * BubbleCurrentFraction, maxHealth * BubbleMinMaxFraction)
        * (1f + BubbleCardPerLevel * Mathf.Max(0, cardLevel));

    // Cada carga soma 1 BubbleHealth no escudo atual; teto = vida máxima.
    public static float AddCharges(float shield, int charges, float currentHealth, float maxHealth, int cardLevel) =>
        Mathf.Min(Mathf.Max(0f, shield) + Mathf.Max(0, charges) * BubbleHealth(currentHealth, maxHealth, cardLevel), maxHealth);

    // Martelo do Céu (Ultimate do Judgment, pelo clone): queda + puxão, impacto 400% em raio 6 com 2 s de Stun.
    public const float SkyHammerFallSeconds = 1f;      // 🔢
    public const float SkyHammerDamageMultiplier = 4f; // 🔢
    public const float SkyHammerRadius = 6f;           // 🔢
    public const float SkyHammerStun = 2f;             // 🔢

    // Alvo do martelo: o chefe mais perto do herói (-1 = nenhum chefe).
    public static int PickBoss(IReadOnlyList<Vector2> bossPositions, Vector2 hero)
    {
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < bossPositions.Count; i++)
        {
            float d = (bossPositions[i] - hero).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    // 1 + cartas "+1 Martelo" + loja "Martelos".
    // Égide (2026-12-18, usuário): "melee-ranged" — o martelo voa pouco. O Julgamento mantém o alcance do prefab.
    public const float AegisHammerRange = 4f; // 🔢 + raio da explosão (2) ≈ 6
    public static float HammerRange(bool aegis, float baseRange) => aegis ? Mathf.Min(baseRange, AegisHammerRange) : baseRange;

    // Escudo do Vingador (Shift do Julgamento, 2026-12-18): teleguiado, quica de monstro em monstro e volta ao Paladin.
    public const int AvengerBaseHits = 3;        // 🔢 + cartas "Ricochete"
    public const float AvengerStun = 1f;         // 🔢 dobro do martelo (0,5 s)
    public const float AvengerSpeed = 15f;       // 🔢 mesma do bumerangue
    // Alcance = a tela inteira (usuário, 2026-12-18: "deve sempre bater num monstro que está na tela").
    public const float AvengerFallbackDistance = 6f; // 🔢 ninguém na tela: voa até aqui na mira e volta
    public static int AvengerHits(float cardBonus) => AvengerBaseHits + Mathf.Max(0, Mathf.RoundToInt(cardBonus));

    // 1º alvo: dentro do alcance, o mais alinhado com a mira (empate → o mais perto). Sem mira: o mais perto. -1 = ninguém.
    public static int AvengerFirstTarget(IReadOnlyList<Vector2> enemies, Vector2 hero, Vector2 aim, float range)
    {
        bool hasAim = aim.sqrMagnitude > 0.0001f;
        Vector2 a = hasAim ? aim.normalized : Vector2.zero;
        int best = -1; float bestDot = float.NegativeInfinity, bestDist = float.PositiveInfinity;
        for (int i = 0; i < enemies.Count; i++)
        {
            Vector2 d = enemies[i] - hero; float dist = d.magnitude;
            if (dist > range) continue;
            float dot = hasAim && dist > 0.0001f ? Vector2.Dot(d / dist, a) : 0f;
            if (dot > bestDot + 0.0001f || (Mathf.Abs(dot - bestDot) <= 0.0001f && dist < bestDist)) { best = i; bestDot = dot; bestDist = dist; }
        }
        return best;
    }

    // Próximo ricochete: o mais perto que ainda não foi atingido, dentro do alcance. -1 = volta para o Paladin.
    public static int AvengerNextTarget(IReadOnlyList<Vector2> enemies, IReadOnlyList<bool> struck, Vector2 from, float range)
    {
        int best = -1; float bestDist = range * range;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (struck[i]) continue;
            float d = (enemies[i] - from).sqrMagnitude;
            if (d <= bestDist) { best = i; bestDist = d; }
        }
        return best;
    }

    public static int HammerCount(float cardHammers, int shopLevel) =>
        1 + Mathf.Max(0, Mathf.RoundToInt(cardHammers)) + Mathf.Max(0, shopLevel);

    // Espadas da Ultimate: nunca ímpar — 2, 4, 8.
    public static int BladeCount(int cardLevel) => cardLevel <= 0 ? 2 : cardLevel == 1 ? 4 : 8;

    // Já atordoado não gasta: o golpe e a explosão do mesmo martelo (ou vários martelos juntos) contam como 1.
    public static bool PrimaryCanStun(int stunsTaken, bool alreadyStunned) => !alreadyStunned && stunsTaken < PrimaryStunMax;

    // cardFactor = 1 + carta Heavy Verdict.
    public static float PrimaryKnockback(float cardFactor) => PrimaryKnockbackForce * Mathf.Max(0f, cardFactor);

    // Onde o martelo cai: ponto do mouse (Ultimate manual) > chefe > maior horda > frente do clone.
    public static Vector2 SkyHammerTarget(Vector2? playerPoint, Vector2? boss, Vector2? crowd, Vector2 front) =>
        playerPoint ?? boss ?? crowd ?? front;
}
