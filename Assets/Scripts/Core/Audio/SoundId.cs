// Sistema de som — 1 id por momento com som (tabelas do spec 2026-12-02-sistema-de-som-design.md).
// Só ACRESCENTAR no fim: o SoundLibrary.asset guarda o valor como número.
public enum SoundId
{
    BarbarianSwing, BarbarianSlam, BarbarianShift, BarbarianUltimate,
    RangerShot, RangerShift, RangerUltimate,
    MageFlame, MageTeleport, MageFireballCast, MageFireballExplode,
    ProjectileHit, HeroHurt, ShieldAbsorb, LowHealth, HeroDeath, UltimateReady,
    EnemyHit, CriticalHit, EnemyDeath, MiniBossSpawn, MiniBossDeath, MimicReveal,
    BossWarning, BossSpawn, BossDeath, BossDeathBoom, ExplosionSmall, ExplosionBig,
    XpGem, Coin, GoldBag, RerollDice, StatItem,
    LevelUp, CardsOpen, CardHover, CardPick, CardPickRare, CardReroll, ChestOpen, ChestReward, Vendor,
    Heal, ShieldGain, ShieldBreak, ExtraLife, Frost, SpiritLink, ExecuteRay, DotExplosion, Thorns, SoulDrop,
    UiClick, UiHover, UiConfirm, UiCancel, UiPurchase, UiPurchaseCoins, UiError, UiTab, Pause, RunStart, HordeTier,
    BossCountdown, // loop (AudioManager.SetLoop), não Sfx.Play
    RangerSummon, // assobio chamando o urso (Beastmaster)
    RangerKnife, // cada faca lançada na Ultimate (8 por giro)
    // 2026-12-09 (docs/som/2026-12-09-sons-que-faltam.md, prioridade A) — começam com som PROVISÓRIO no SoundLibrary.
    TutorOpen, TutorType /* loop: Sfx.UiLoop, só enquanto digita */, TutorClose,
    PetPhoenixAttack, PetBearAttack, PetPhoenixSummon,
    SkyCardFall, SkyCardLand, MeteorFall, MeteorImpact,
    VoidEventGood, VoidEventBad, VoidEventWild,
    SpecOpen, SpecPick, MapReveal,
    // Lista B (2026-12-09): ataques de monstro/boss, estados do herói, cartas e pets.
    EnemySwing, EnemyShoot, BossCharge, BossSlam,
    HeroStun, HeroTrapped,
    CardExtraHit, DotSpread, CardBuffOn,
    PetVanish, PetBloodAttack,
    // Druid (ativação, 2026-12-09)
    DruidVine, DruidClaw, DruidOwl, DruidRoar, DruidHeadbutt, DruidLeaves, DruidTransform,
    // Rogue (ativação, 2026-12-10)
    RoguePulse, RogueBombThrow, RogueBombExplode, RogueRoll,
    // Cleric (ativação, 2026-12-11)
    ClericBoltCast, ClericBoltHit, ClericPrayer, ClericHealWave,
    // Paladin (ativação, 2026-12-11)
    PaladinHammerThrow, PaladinHammerImpact, PaladinShieldBash, PaladinBlades, PaladinBubbleUp, PaladinBubbleBreak,
    // Gunslinger (ativação, 2026-12-11)
    GunslingerShot, GunslingerChargedShot, GunslingerFan, GunslingerFirePatch,
    // Assassin (ativação, 2026-12-12)
    AssassinThrust, AssassinExecute, AssassinBackstab, AssassinShadowSpawn, AssassinShadowExplode,
    // Blood Mage (ativação, 2026-12-12)
    BloodBolt, BloodCost, BloodDrain, BloodOrbArrive, BloodSummon,
}

public enum SoundCategory { Sfx, Ui }

// Lag (2026-12-11): quantidade de SoundId calculada uma vez — Enum.GetValues cria um array novo a cada chamada.
public static class SoundIds
{
    public static readonly int Count = System.Enum.GetValues(typeof(SoundId)).Length;
}
