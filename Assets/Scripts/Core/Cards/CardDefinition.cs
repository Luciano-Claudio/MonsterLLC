using UnityEngine;

// Etapas 1+2 (docs/superpowers/specs/2026-11-24-etapas-1-2-run-25min-cartas-design.md, 6.3/6.4) — uma
// carta de upgrade. Genérica (heroId vazio) ou específica de um herói. Pegar a mesma de novo sobe o
// nível dela até maxLevel. Dano multiplica por nível (valuePerLevel^nível); o resto soma.
// Só ACRESCENTAR no fim (valor serializado como número nos assets).
public enum CardStat { Damage, Area, Cooldown, AnimSpeed, MoveSpeed, Magnet, MaxHealth, DamageTaken, Regen, XpGain, Thorns, BlastChance,
    ProjectileCount, PetSize, PetAttackSpeed, PetCooldown, // etapa 4: quantidade de projéteis e pet
    // Catálogo de cartas (docs/superpowers/specs/2026-11-25-catalogo-cartas-design.md) — SEMPRE no fim.
    // Itens:
    BossHealthPercentDamage, EchoFang, ExecuteBonus, Lifesteal, CritDamage, PetBond, CritSecondImpact, ShiftHeal,
    DotStacks, DotDuration, DotSpread, DotTargetBonus, DotCrit, DotExplosion, ThornSpikes, HeroSize, HealEffectiveness,
    CheatDeath, CrowdArmor, ProjectileHoming, ProjectileSplit, ProjectileSize, ProjectileSpeed, KillHeal, KillEnergy,
    GoldGain, CritChance,
    // Atributos (valor 1 = tem):
    TitansTribute, TrophyHunter, EndlessHunger, GoldenMomentum, SurvivorsLegacy, DangerousBargain, RelentlessMomentum,
    PredatorsFocus, CriticalFever, CrowdBreaker, BloodFrenzy, DeathsEcho, Overkill, FinalStand, ScarsOfBattle, Unbroken,
    AdrenalineRush, ShieldBattery, WarriorsFeast, MovingFortress, RicochetFate, AfflictionHarvest, ElementalSupremacy,
    RelentlessCasting, SpiritLink, FinalJudgment, CollectorsInstinct, MerchantsWhisper, GreedboundSoul, TreasureSense,
    // Upgrade do Mage:
    FlameDuration,
    // Efeitos das cartas (docs/superpowers/specs/2026-11-27-efeitos-cartas-design.md):
    CinderHalo, Frostbite,
    // Cartas de pet (docs/superpowers/specs/2026-12-08-pets-ia-cartas-design.md):
    Pack, SearingBite, VitalBond, SharedFury,
    // Item Chamado de Meteoros (2026-12-09):
    MeteorCall,
    // Druid Feral: duração da Rachadura da Ultimate (2026-12-09):
    GroundCrackDuration,
    // Cartas impactantes, 1ª leva (docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md):
    AwakenedWeapon, CloneCall, Avatar, AbyssPull, BruteMass, FlameTrail, // SacredGrove (88) removida em 2026-12-10
    Lodestone, // Magnetita (2026-12-10) — reusa o 88 da SacredGrove (nenhum asset usava mais)
    AutoUltimate, UltimateShatter, // cartas de Ultimate, 2ª leva (2026-12-10): 89, 90
    BoomerangRange, // Rogue — 91: era a duração do pulso; desde o rework (2026-12-14) é o alcance do bumerangue
    FireDuration, PrayerDuration, // Cleric (2026-12-11): + segundos de Fogo da Penance (92), duração da Oração (93)
    // Paladin (2026-12-11): tamanho da bolha da Aegis (94), + segundos de Stun (95), empurrão do golpe de escudo (96),
    // velocidade de giro (97) e duração (98) das espadas da Ultimate
    BubbleSize, StunDuration, Knockback, OrbitSpeed, UltimateDuration,
    // Gunslinger (2026-12-11): alcance da bala (99), monstros atravessados no Deadeye (100), duração da pocinha do Hellfire (101)
    Range, Pierce, PatchDuration,
    // Assassin (2026-12-12): limite de execução, dano em boss/mini boss, sombras (duração, quantidade, lentidão) — 102–106
    ExecuteThreshold, EliteDamage, ShadowDuration, ShadowCount, Slow,
    // Assassin, megas do Badlands (2026-12-12) — 107–112: executa mini boss (limite), carga extra do teleporte,
    // execução na Ultimate estende a forma, sombra solta golpe ao sumir, sombras extras no teleporte, sombras explodem no fim da Ultimate
    MiniBossExecute, ShiftCharges, UltExecuteExtend, ShadowBlade, ShiftShadows, UltShadowBurst,
    // Blood Mage (2026-12-12) — 113–119: custo de vida menor, dano/duração do sangramento, cura do Shift, duração/quantidade/
    // dano dos Elementais temporários; megas do Badlands 120–125: sem custo abaixo de 50%, sugar espalha sangramento, anel cura
    // por monstro sangrando, projétil que mata invoca, Shift invoca 2, temporário explode ao sumir
    HealthCost, BleedDamage, BleedDuration, DrainHeal, SummonDuration, SummonCount, SummonDamage,
    FreeCastBelowHalf, DrainSpreadBleed, UltBleedHeal, KillSummon, ShiftExtraSummon, SummonBurst,
    UltRings,
    CrackSlow, StoneSkin, BladeDamage,
    // Rework do Ranger (2026-12-14): Hemorragia, Sangria Voraz, Matilha Maior, Presa Marcada
    BleedStacks, SangriaHeal, WolfCount, MarkDamage,
    // Rework do Mage (2026-12-14): Combustão Voraz, Brasas Vivas, Ninho de Fênix, Revoada Maior
    CombustionDamage, EmberCap, PhoenixCount, FlockCount,
    ThickHide, FungusTargets,
    // Rework do Rogue (2026-12-14): alvos por shuriken, bombinhas da bomba gigante, pares de mini bombas da Cambalhota
    ShurikenTargets, GiantBombShards, RollBombPairs,
    // Rework do Cleric (2026-12-14): pulos do fogo, teto de cura do estouro, raio da órbita, dano dos orbes, cura do Santuário
    FireJumps, MarkHeal, OrbitRadius, OrbDamage, SanctuaryHeal,
    PetCount } // semana da build (2026-12-18): carta "Mais Pets" de todo herói de pet (1 → 4 fixos)
public enum CardAbility { None, Primary, Shift, Ultimate }
// Tipo da carta (muda fundo, rótulo e cor no Cards_Popup): Item = vendedor; Upgrade/Stat = baú;
// subir de nível pode trazer os 3. Stat = os atributos (etapa 4).
public enum CardKind { Item, Upgrade, Stat }

// 2026-12-08 — cartas mega do Badlands: 1 bônus de (habilidade, atributo). Dano = multiplicador (1,5 = +50%);
// o resto soma (0,4 de Cooldown = -40%; 2 de ProjectileCount = +2).
[System.Serializable]
public struct CardBonus
{
    public CardAbility ability;
    public CardStat stat;
    public float value;
}

[CreateAssetMenu(fileName = "Card", menuName = "MonsterLLC/Card")]
public class CardDefinition : ScriptableObject
{
    public string id;
    public CardKind kind = CardKind.Upgrade;
    public string title;
    [Tooltip("Texto da carta. {0} = o valor do próximo nível (ex.: 25%).")]
    [TextArea] public string description;
    public Sprite icon;
    public CardAbility ability;
    public CardStat stat;
    [Tooltip("Dano: multiplicador por nível (1,25 = +25% por nível, multiplicando). Os outros: soma por nível (0,15 = +15%; no cooldown, -10% por 0,10).")]
    public float valuePerLevel = 0.1f; // 🔢
    public int maxLevel = 5; // 🔢
    [Tooltip("Peso extra de aparição (1 = normal; 1,1 = +10%). Multiplica o peso de prioridade dos upgrades.")]
    public float offerWeight = 1f; // 🔢
    [Tooltip("Somado UMA vez quando a carta tem nível >= 1 (ex.: Blast Charm 5% + 5%/nível = 10% no nível 1).")]
    public float baseValue = 0f; // 🔢
    [Tooltip("Itens (etapa 3): vida máxima por nível, em fração da vida base (0,10 = +10% por nível).")]
    public float healthPerLevel = 0f; // 🔢
    [Tooltip("Vazio = vale pra todos os heróis; senão, só pro herói com esse nome (ex.: Barbarian).")]
    public string heroId = "";
    // Etapa 4 — tags que a especialização precisa ter (basta UMA). None = aparece para todos.
    public SpecTag requiredTags = SpecTag.None;
    // Cleric (2026-12-11): a especialização NÃO pode ter nenhuma destas (ex.: carta só da Benediction exclui Dot).
    public SpecTag excludedTags = SpecTag.None;
    [Tooltip("Carta de cura (pedido do usuário 2026-11-30): com 1 cura na mão, uma cura NOVA só entra na oferta com RunSettings.newHealCardChancePercent. A que ele já tem sobe normal.")]
    public bool heal;
    [Tooltip("Pré-requisito: só aparece com a carta deste id no nível requiresCardLevel (ex.: Collector's Instinct pede Magnetic Pull 10). Vazio = sem pré-requisito.")]
    public string requiresCardId = "";
    public int requiresCardLevel;
    [Tooltip("Mapas-desafio (2026-12-08): vários bônus numa carta só. Preenchido = ability/stat/valuePerLevel/baseValue da carta são ignorados.")]
    public CardBonus[] bonuses = new CardBonus[0];
    [Tooltip("Só aparece na escolha do começo da run deste mapa (ex.: Badlands). Vazio = qualquer oferta.")]
    public string exclusiveMap = "";

    public bool HasBonuses => bonuses != null && bonuses.Length > 0;

    // Dano sempre multiplica. Vida: o UPGRADE geral de vida multiplica (×1,2/nível, etapa 4); a vida
    // dos itens (healthPerLevel) e o Stat Vitality continuam somando.
    public bool Multiplicative => stat == CardStat.Damage || (stat == CardStat.MaxHealth && kind == CardKind.Upgrade);
}
