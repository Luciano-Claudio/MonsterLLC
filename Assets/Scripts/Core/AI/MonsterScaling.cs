using UnityEngine;

// D9.6a + etapas 1+2 (1,5x por tier a partir da média REAL do T1: 6,9 de vida / 2,3 de dano) — escala dos monstros por tier (docs/superpowers/specs/2026-11-22-d9-6ab-monstros-xp-nivel-design.md, 3.1).
// Ciclo de risco e recompensa: cada tier é bem mais forte, mas paga desproporcionalmente mais XP
// (XP cresce mais rápido que a vida). Valores = melee típico do tier; ranged tem menos vida e mais
// dano; mini boss é um melee bem mais forte. Cada monstro mantém a proporção dele no tier.
public enum MonsterKind { Melee, Ranged, MiniBoss }

public static class MonsterScaling
{
    // Índice = tier (0 sem uso). Padrões = tabela aprovada; o MonsterScalingSettings (Resources)
    // substitui em runtime/no Editor via SetTables (os testes usam os padrões).
    // Balanceamento ×10 (2026-12-10, docs/superpowers/specs/2026-12-10-balanceamento-x10-tabelas.md): tabelas do
    // BalanceModel arredondadas (o teste Tables_follow_the_balance_model confere a 10%). Já ×10.
    public static float[] TierHealth { get; private set; } = { 0, 39f, 120f, 380f, 1600f, 3800f, 6900f, 8700f, 13000f, 19000f, 26000f };
    // Rebalanceamento 2026-12-25 (usuário): dano mais baixo do T4 em diante — herói com 3 pips em cada upgrade aguenta ~8
    // golpes de um comum no Heartlands. Era { 17, 34, 67, 170, 280, 560, 640, 950, 1200, 1200 } (BalanceModel).
    public static float[] TierDamage { get; private set; } = { 0, 17f, 34f, 67f, 140f, 190f, 350f, 420f, 520f, 620f, 680f };
    public static int[] TierXp { get; private set; } = { 0, 1, 4, 15, 50, 160, 500, 1500, 4500, 13000, 38000 };

    private static readonly float[] DefaultHealth = { 0, 39f, 120f, 380f, 1600f, 3800f, 6900f, 8700f, 13000f, 19000f, 26000f };
    private static readonly float[] DefaultDamage = { 0, 17f, 34f, 67f, 140f, 190f, 350f, 420f, 520f, 620f, 680f };

    // Dano que os PREFABS guardam (tabela da última vez que o MonsterScalingApplier rodou = appliedTierDamage do asset).
    // Quem nasce com tier é corrigido por TierDamage ÷ isto (SpawnDamageFactor), sem reescrever os prefabs.
    private static readonly float[] DefaultBakedDamage = { 0, 17f, 34f, 67f, 170f, 280f, 560f, 640f, 950f, 1200f, 1200f };
    public static float[] BakedTierDamage { get; private set; } = (float[])DefaultBakedDamage.Clone();

    public static void SetBakedDamage(float[] baked)
    {
        if (baked != null && baked.Length == 11) BakedTierDamage = baked;
        else if (baked != null) Debug.LogWarning($"[MonsterScaling] tabela de dano gravada com {baked.Length - 1} tiers (esperado 10) — ignorada");
    }

    // Fator do dano de quem nasce no tier: tabela atual ÷ tabela gravada nos prefabs. Tier desconhecido = 1.
    public static float SpawnDamageFactor(int tier)
    {
        if (tier < 1 || tier >= TierDamage.Length || tier >= BakedTierDamage.Length) return 1f;
        float baked = BakedTierDamage[tier];
        return baked > 0f ? TierDamage[tier] / baked : 1f;
    }
    private static readonly int[] DefaultXp = { 0, 1, 4, 15, 50, 160, 500, 1500, 4500, 13000, 38000 };

    // Só aceita tabelas com exatamente os 10 tiers (+ índice 0); fora disso avisa e mantém a atual.
    public static void SetTables(float[] health, float[] damage, int[] xp)
    {
        if (health != null && health.Length == 11) TierHealth = health; else if (health != null) Debug.LogWarning($"[MonsterScaling] tabela de vida com {health.Length - 1} tiers (esperado 10) — ignorada");
        if (damage != null && damage.Length == 11) TierDamage = damage; else if (damage != null) Debug.LogWarning($"[MonsterScaling] tabela de dano com {damage.Length - 1} tiers (esperado 10) — ignorada");
        if (xp != null && xp.Length == 11) TierXp = xp; else if (xp != null) Debug.LogWarning($"[MonsterScaling] tabela de XP com {xp.Length - 1} tiers (esperado 10) — ignorada");
    }

    // Volta aos padrões do código (os testes usam isto: sem domain reload, o asset do boot ficaria).
    public static void ResetTables()
    {
        TierHealth = (float[])DefaultHealth.Clone();
        TierDamage = (float[])DefaultDamage.Clone();
        TierXp = (int[])DefaultXp.Clone();
        BakedTierDamage = (float[])DefaultBakedDamage.Clone();
    }

    // Balanceamento ×10 (spec 6.3): vida do boss = DPS esperado × tempo alvo pra matar (5 s no 1º boss, subindo até
    // ~17 s no tier 9) — o 1º boss ficou ~7× mais fraco que antes. Divine God = ~20 tiros do Ranger no máximo (spec 7).
    private static readonly float[] BossHealthByTier = { 0, 390f, 1200f, 3800f, 19000f, 44000f, 95000f, 120000f, 180000f, 220000f, 220000f };
    public const float FinalBossHealth = 210000f;
    public const float FinalBossDamage = 5000f; // 2026-12-21: no lugar da morte em 1 golpe; 2026-12-25 (usuário): 10 mil → 5 mil no Heartlands (o The Void multiplica)
    public const float BossDamageFactor = 2f;

    public static float TargetBossHealth(int tier, bool finalBoss, float ratioToTierBossAverage)
        => (finalBoss ? FinalBossHealth : BossHealthByTier[ClampTier(tier)]) * ratioToTierBossAverage;

    public static float TargetBossDamage(int tier, float ratioToTierBossAverage)
        => TierDamage[ClampTier(tier)] * BossDamageFactor * ratioToTierBossAverage;

    public const float RangedHealthFactor = 0.7f;
    public const float RangedDamageFactor = 1.4f;
    public const float MiniBossHealthFactor = 8f;
    public const float MiniBossDamageFactor = 1f; // pacote alpha 0.2: era 1,5 — mini boss "bem nerfado" (bosses não sorteados viram mini boss)
    public const int MiniBossXpFactor = 3;
    public const int BossXpFactor = 10;

    private static int ClampTier(int tier) => Mathf.Clamp(tier, 1, TierHealth.Length - 1);

    public static float TargetHealth(int tier, MonsterKind kind, float ratioToTierAverage)
    {
        float factor = kind == MonsterKind.Ranged ? RangedHealthFactor : kind == MonsterKind.MiniBoss ? MiniBossHealthFactor : 1f;
        return TierHealth[ClampTier(tier)] * factor * ratioToTierAverage;
    }

    public static float TargetDamage(int tier, MonsterKind kind, float ratioToTierAverage)
    {
        float factor = kind == MonsterKind.Ranged ? RangedDamageFactor : kind == MonsterKind.MiniBoss ? MiniBossDamageFactor : 1f;
        return TierDamage[ClampTier(tier)] * factor * ratioToTierAverage;
    }

    // Monstro sem tier conhecido (spawn de teste, summon sem definição) vale como T1.
    public static int XpForKill(int tier, bool isBoss, bool isMiniBoss)
    {
        int xp = tier >= 1 ? TierXp[ClampTier(tier)] : TierXp[1];
        if (isBoss) return xp * BossXpFactor;
        if (isMiniBoss) return xp * MiniBossXpFactor;
        return xp;
    }

    // Velocidade média do tier: balanceamento ×10 (spec 6.3) — +20% no tier 10 em relação ao tier 1, linear (2,5 → 3).
    // Cada monstro mantém a proporção dele (os rápidos continuam rápidos).
    public static float TierSpeed(int tier) => BalanceModel.TierSpeed(ClampTier(tier));
}
