using UnityEngine;

// Balanceamento ×10 (docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md, seção 6) — modelo numérico.
// O jogo não é validado em jogo: as tabelas dos monstros saem DAQUI, a partir de metas em SEGUNDOS (tempo pra matar,
// % da vida perdida por segundo cercado), nunca em "golpes".
//
// Jogador: valor = base × multiplicador_da_build_fechada ^ BuildCompletion[tier] — a fração da build fechada por tier
// veio da medição em jogo (Barbarian com 1,5k de vida aos 10:36; nível máximo com itens 5/5 aos 21:40): a build fecha
// no tier 5–6 e depois o herói PARA de crescer. TodayDamageBuild reproduz a tabela de hoje (spec 6.2) com as regras
// antigas, pra provar que a curva é a medida.
//
// Monstro comum: vida = DPS médio (build de dano, loja parcial) × tempo alvo; dano do golpe = vida média × % alvo/s ÷
// golpes por segundo cercado (a piscada limita a 2,5/s). Boss: DPS × tempo alvo do boss.
public static class BalanceModel
{
    public enum ShopProfile { None, Partial, Full }
    public enum BuildKind { Damage, Dot, Life }

    public struct HeroBase
    {
        public string key; public float damage; public float maxHealth; public float cooldown; public float shotMultiplier;
        public float BaseDps => damage * shotMultiplier / cooldown;
        public HeroBase(string key, float damage, float maxHealth, float cooldown, float shotMultiplier)
        { this.key = key; this.damage = damage; this.maxHealth = maxHealth; this.cooldown = cooldown; this.shotMultiplier = shotMultiplier; }
    }

    // Bases ×10 aprovadas pelo usuário (2026-12-10). Druid: 2 vinhas (Floresta) — o Feral chega ao mesmo DPS com o
    // veneno em todo golpe; vida do Feral = 2× (forma de urso), não entra na média.
    public static readonly HeroBase[] Heroes =
    {
        new HeroBase("Barbarian", 40f, 600f, 1f, 1f),
        new HeroBase("Ranger", 30f, 300f, 1.2f, 2f),
        new HeroBase("Mage", 40f, 240f, 0.8f, 1f),
        new HeroBase("Druid", 40f, 360f, 2f, 2f),
        new HeroBase("Rogue", 40f, 280f, 1f, 1f),
    };

    public static readonly float[] BuildCompletion = { 0f, 0.10f, 0.30f, 0.50f, 0.70f, 0.85f, 0.93f, 0.97f, 1f, 1f, 1f };

    // Metas (spec 6.3, perfil de loja parcial). Índice = tier.
    public static readonly float[] TargetCommonKillSeconds = { 0f, 0.5f, 0.5f, 0.5f, 0.7f, 0.7f, 0.8f, 0.8f, 1f, 1.5f, 2f };
    public static readonly float[] TargetBossKillSeconds = { 0f, 5f, 5f, 5f, 8f, 8f, 11f, 11f, 14f, 17f, 0f };
    public static readonly float[] TargetLossPerSecond = { 0f, 0.08f, 0.08f, 0.08f, 0.10f, 0.10f, 0.15f, 0.15f, 0.20f, 0.25f, 0.25f };
    public static float HitsPerSecondSurrounded => 1f / HitProtectionRules.BlinkSeconds;

    // ---- Build fechada (cartas reais, regras novas de acúmulo) ----
    public const float ItemHealthPerLevel = 0.05f; // 🔢 recalibrado: com a vida multiplicando, 6 itens × 5 níveis = 1,05^30 ≈ 4,3× (hoje ~4×)
    private const int ItemLevels = 30;             // 6 itens × 5 níveis
    private static float GeneralDamage => Mathf.Pow(1.3f, 10f);   // upgrade de dano geral 10/10
    private static float GeneralHealth => Mathf.Pow(1.2f, 10f);   // upgrade de vida geral 10/10
    private static float PrimaryCooldownSpeed => 1f / Mathf.Pow(0.85f, 4f); // 4 níveis de −15% sobre o que sobra
    private static float CritFactor(float chance, float mult) => 1f + Mathf.Min(1f, chance) * (mult - 1f);
    // Build de dano: Deadeye Lens 5/5 (+12%/nível) + Razor Crown 5/5, Critical Fever ×1,2, Endless Hunger ×2,
    // Executioner's Mark ×1,15, Echo Fang ×1,25.
    private static float DamageItems => CritFactor(0.05f + 0.12f * 5f, 2f + 0.25f * 5f) * 1.2f * 2f * 1.15f * 1.25f;
    // Build de vida: troca Fever/Execute/Echo por itens de vida/defesa — mantém crítico e Hunger. Vida ×2,25
    // (Titan's Tribute +50%, Survivor's Legacy +50%, como na medição de hoje).
    private static float LifeItemsDamage => DamageItems / (1.2f * 1.15f * 1.25f);
    private const float LifeItemsHealth = 2.25f;
    // Build de DoT: acúmulos de veneno/fogo (~0,5× do golpe por segundo, 6 acúmulos, Withering +40%, Supremacia +25%,
    // metade do tempo cheio no alvo) + Hunger.
    private static float DotItems => 2f * (1f + 0.5f * 6f * 1.4f * 1.25f * 0.5f);

    // Loja permanente NA ÉPOCA EM QUE AS TABELAS DOS MONSTROS FORAM DERIVADAS: dano +10%/nv (5), vida +10%/nv (3),
    // armadura 2%/nv (5), regeneração 0,5/0,8/1,2%/s. Parcial = cerca de metade dos níveis.
    // CONGELADO DE PROPÓSITO (2026-12-11): a loja real virou dano +20%/nv (5) e vida +20%/nv (5) — buff só pro
    // jogador (feedback: Barbarian com loja cheia morria no minuto 16). Atualizar estes valores e rodar o
    // MonsterScalingApplier de novo subiria os monstros junto e anularia o buff.
    private static float ShopDamage(ShopProfile p) => p == ShopProfile.Full ? 1.5f : p == ShopProfile.Partial ? 1.3f : 1f;
    private static float ShopHealth(ShopProfile p) => p == ShopProfile.Full ? 1.3f : p == ShopProfile.Partial ? 1.2f : 1f;
    private static float ShopArmor(ShopProfile p) => p == ShopProfile.Full ? 0.10f : p == ShopProfile.Partial ? 0.04f : 0f;
    private static float ShopRegen(ShopProfile p) => p == ShopProfile.Full ? 0.012f : p == ShopProfile.Partial ? 0.005f : 0f;

    // Multiplicador do DANO DE UM GOLPE da build fechada (sem a recarga).
    private static float HitMultiplier(BuildKind b, ShopProfile p) =>
        GeneralDamage * ShopDamage(p) * (b == BuildKind.Damage ? DamageItems : b == BuildKind.Life ? LifeItemsDamage : DotItems);

    private static float DpsMultiplier(BuildKind b, ShopProfile p) => HitMultiplier(b, p) * PrimaryCooldownSpeed;

    private static float HealthMultiplier(BuildKind b, ShopProfile p) =>
        GeneralHealth * Mathf.Pow(1f + ItemHealthPerLevel, ItemLevels) * ShopHealth(p) * (b == BuildKind.Life ? LifeItemsHealth : 1f);

    private static float Grow(float multiplier, int tier) => Mathf.Pow(multiplier, BuildCompletion[Mathf.Clamp(tier, 1, 10)]);

    public static (float dps, float hp) Player(HeroBase h, BuildKind b, ShopProfile p, int tier) =>
        (h.BaseDps * Grow(DpsMultiplier(b, p), tier), h.maxHealth * Grow(HealthMultiplier(b, p), tier));

    public static float AverageDps(BuildKind b, ShopProfile p, int tier)
    {
        float sum = 0f;
        foreach (var h in Heroes) sum += Player(h, b, p, tier).dps;
        return sum / Heroes.Length;
    }

    public static float AverageHealth(BuildKind b, ShopProfile p, int tier)
    {
        float sum = 0f;
        foreach (var h in Heroes) sum += Player(h, b, p, tier).hp;
        return sum / Heroes.Length;
    }

    // Fração da vida perdida por segundo cercado (golpes limitados pela piscada; armadura da loja reduz).
    public static float LossPerSecond(float monsterHit, BuildKind b, ShopProfile p, int tier) =>
        monsterHit * HitsPerSecondSurrounded * (1f - ShopArmor(p)) / AverageHealth(b, p, tier);

    // Quanto aguenta cercado, com a regeneração da loja (sem cartas de cura).
    public static float SurroundedSeconds(float monsterHit, BuildKind b, ShopProfile p, int tier)
    {
        float net = LossPerSecond(monsterHit, b, p, tier) - ShopRegen(p);
        return net <= 0f ? float.PositiveInfinity : 1f / net;
    }

    public static (float[] health, float[] damage) DeriveTierTables()
    {
        var health = new float[11];
        var damage = new float[11];
        for (int t = 1; t <= 10; t++)
        {
            health[t] = AverageDps(BuildKind.Damage, ShopProfile.Partial, t) * TargetCommonKillSeconds[t];
            // A conta inversa do LossPerSecond (com a armadura da loja parcial).
            damage[t] = TargetLossPerSecond[t] * AverageHealth(BuildKind.Damage, ShopProfile.Partial, t)
                / (HitsPerSecondSurrounded * (1f - ShopArmor(ShopProfile.Partial)));
        }
        return (health, damage);
    }

    public static float[] DeriveBossHealth()
    {
        var boss = new float[11];
        for (int t = 1; t <= 10; t++) boss[t] = AverageDps(BuildKind.Damage, ShopProfile.Partial, t) * TargetBossKillSeconds[t];
        return boss;
    }

    // "Tiro" do Ranger no nível máximo, build de dano fechada: dano médio de 1 ataque (com crítico), num alvo, sem DoT.
    public static float RangerShot(ShopProfile p)
    {
        var r = Heroes[1];
        return r.damage * r.shotMultiplier * HitMultiplier(BuildKind.Damage, p);
    }

    public static float DivineGodHealth() => 20f * RangerShot(ShopProfile.Full);

    // +20% no tier 10 em relação ao tier 1, linear (spec 6.3).
    public static float TierSpeed(int tier) => 2.5f * (1f + 0.2f * (Mathf.Clamp(tier, 1, 10) - 1) / 9f);

    // ---- Âncora: a build de dano de HOJE (regras antigas, sem ×10, loja cheia) — spec 6.2 ----
    public static (float dps, float hp) TodayDamageBuild(float damage, float cooldown, float maxHealth, int tier)
    {
        float crit = 1f + (0.05f + 0.25f) * (2f + 1.25f - 1f);
        float dps = GeneralDamage * 1.5f * (1f / 0.4f) * crit * 1.2f * 2f * 1.15f * 1.25f;
        float hp = GeneralHealth * (1f + 6f * 5f * 0.1f) * 1.3f;
        return (damage / cooldown * Grow(dps, tier), maxHealth * Grow(hp, tier));
    }
}
