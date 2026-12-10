using System.Collections.Generic;
using UnityEngine;

// Etapas 1+2 — configuração da run de 25 min (docs/superpowers/specs/2026-11-24-etapas-1-2-run-25min-cartas-design.md, 5.x).
// Fica em Resources/RunSettings.asset. A ordem dos bosses é do usuário: cada espaço = 1 minuto,
// o Divine God sempre no último. Todos os números 🔢 são ajustáveis aqui, nunca no código.
[CreateAssetMenu(fileName = "RunSettings", menuName = "MonsterLLC/Run Settings")]
public class RunSettings : ScriptableObject
{
    [Header("Relógio e bosses")]
    [Tooltip("Ordem dos bosses (1 espaço por minuto). O Divine God (tier 10) tem que ser o último.")]
    public List<BossDefinitionSO> bossOrder = new();
    public float runSeconds = 1500f; // 🔢 25 min
    [Tooltip("Adendo alpha 0.2: segundo em que nasce o 1º boss; os outros vêm a cada bossIntervalSeconds.")]
    public float firstBossSeconds = 60f; // 🔢
    public float bossIntervalSeconds = 60f; // 🔢

    [Header("Dia e noite")]
    public float daySeconds = 60f; // 🔢
    public float nightSeconds = 30f; // 🔢
    [Tooltip("Velocidade dos monstros (e bosses) à noite.")]
    public float nightSpeedMultiplier = 1.15f; // 🔢

    [Header("Enrage do boss (alpha 0.2: sem limite, degraus de 15 s)")]
    public float enrageStepSeconds = 15f; // 🔢 cada degrau
    public float enrageMoveStartSeconds = 30f; // 🔢 segundos vivo até a velocidade começar a subir
    public float enrageMoveStepPercent = 10f; // 🔢 % de velocidade por degrau
    public float enrageHitStartSeconds = 60f; // 🔢 segundos vivo até o dano começar a subir
    public float enrageHitStepPercent = 25f; // 🔢 % de dano por degrau
    public float enrageAttackRateStartSeconds = 60f; // 🔢 segundos vivo até a velocidade de ataque subir
    public float enrageAttackRateStepPercent = 10f; // 🔢 % de velocidade de ataque por degrau
    public float enrageAttackRateMax = 2f; // 🔢 teto da velocidade de ataque
    [Tooltip("Segundos vivo em que o tom vermelho chega ao máximo (começa junto com a velocidade).")]
    public float enrageTintFullSeconds = 120f; // 🔢

    [Header("Troca de tier e mini boss")]
    [Tooltip("Segundos para os monstros do tier seguinte irem de 0% a 100% da horda. A troca TERMINA quando o boss do tier novo nasce.")]
    public float tierRampSeconds = 90f; // 🔢
    public float miniBossMinDelay = 15f; // 🔢 segundos depois do boss
    public float miniBossMaxDelay = 45f; // 🔢

    [Header("Gemas de XP (etapa 2)")]
    [Tooltip("Prefab da gema no chão (animação em loop). Sem prefab, usa o gemSprite parado.")]
    public GameObject gemPrefab;
    [Tooltip("Reserva: sprite da gema quando não há prefab.")]
    public Sprite gemSprite;
    [Header("Barra de vida de boss")]
    [Tooltip("Barra acima da cabeça de todo boss (sprites Health_Boss_Bar). Mini boss usa a barra normal do prefab dele.")]
    public GameObject bossHealthBarPrefab;
    [Header("Gold permanente")]
    [Tooltip("Prefab da moeda de gold no chão (animação em loop).")]
    public GameObject goldCoinPrefab;
    [Tooltip("Chance de cada monstro (bosses também) soltar 1 moeda.")]
    [Range(0f, 1f)] public float goldDropChance = 0.20f; // 🔢 20% (era 10% — amigos 2026-12-07: raro demais)
    public int goldPerCoin = 1; // 🔢
    [Header("Loot de boss e dado de reroll (loja permanente)")]
    [Tooltip("Gold Bag: cai sempre de boss e de mini boss.")]
    public GameObject goldBagPrefab;
    public int goldBagValue = 25; // 🔢
    [Tooltip("Baú ou vendedor sem nenhuma carta possível (build completa): solta 1 Gold Bag com este valor.")]
    public int emptyOfferGold = 50; // 🔢 (2026-12-10, usuário: baú/vendedor vazio vira ouro)
    [Tooltip("Subir de nível com todas as cartas completas: dá este ouro direto (sem tela de cartas).")]
    public int levelUpMaxedGold = 60; // 🔢 (2026-12-10, usuário)
    [Tooltip("Stat Item: só de boss; 10% + 10% por nível de Luck. Coletado, abre a tela de cartas.")]
    public GameObject statItemPrefab;
    [Range(0f, 1f)] public float statItemBaseChance = 0.10f; // 🔢
    [Tooltip("Reroll_Dice: +1 reroll. Chance em monstro comum e em mini boss/boss; Luck soma 25% da base por nível.")]
    public GameObject rerollDicePrefab;
    [Range(0f, 1f)] public float diceChanceCommon = 0.002f; // 🔢 0,2% (pedido do usuário 2026-11-30: caía demais com a horda)
    [Range(0f, 1f)] public float diceChanceBoss = 0.05f; // 🔢
    [Tooltip("Meat (2026-12-05): ao coletar, cura meatHeal de vida.")]
    public GameObject meatPrefab;
    [Range(0f, 1f)] public float meatChanceCommon = 0.05f; // 🔢 5% em monstro comum (era 1% — amigos 2026-12-07)
    [Range(0f, 1f)] public float meatChanceBoss = 0.05f; // 🔢 5% em mini boss/boss
    public float meatHeal = 4f; // 🔢
    [Tooltip("Pacote alpha 0.2 — Ímã: ao coletar, puxa todo o loot do chão. Sai de qualquer monstro.")]
    public GameObject magnetPrefab;
    [Range(0f, 1f)] public float magnetDropChance = 0.0005f; // 🔢 0,05%
    [Tooltip("Pacote alpha 0.2 — Congelar: ao coletar, congela todos os monstros (boss pela metade do tempo).")]
    public GameObject freezePrefab;
    [Range(0f, 1f)] public float freezeDropChance = 0.0001f; // 🔢 0,01%
    public float freezeSeconds = 5f; // 🔢
    [Tooltip("Tamanho do Meat no chão. Os outros loots usam gemScale; o Meat fica no tamanho do prefab (1).")]
    public float meatScale = 1f; // 🔢
    public float gemScale = 0.5f; // 🔢
    [Tooltip("Limite de gemas no chão (desempenho). Passou disso, uma gema existente absorve o XP da nova.")]
    public int maxGems = 400; // 🔢
    [Tooltip("Raio do ímã (unidades) antes das cartas de ímã.")]
    public float gemMagnetRadius = 3f; // 🔢
    public float gemFlySpeed = 12f; // 🔢 unidades/s
    public int miniBossGems = 5; // 🔢
    public int bossGems = 20; // 🔢

    [Header("Cartas: itens e Stats (etapa 3)")]
    [Tooltip("Espaços de item. Cheio: só sobem de nível os itens que o herói já tem.")]
    public int maxItemSlots = 6; // 🔢
    [Tooltip("A cada N níveis, a oferta de level up é de Stats.")]
    public int statEveryLevels = 5; // 🔢
    [Tooltip("Chance (%) de cada carta do baú virar um Stat.")]
    public float chestStatChancePercent = 15f; // 🔢
    [Tooltip("Stat Item (cai de boss): chance de vir 3 itens e de vir 3 upgrades, em %. O resto vem 3 atributos.")]
    public float statItemItemsChancePercent = 40f; // 🔢
    public float statItemUpgradesChancePercent = 40f; // 🔢

    [Header("Cartas: oferta de level up e atributos (etapa 4)")]
    [Tooltip("Chance (%) de cada carta do level up comum ser Upgrade (senão, Item).")]
    public float levelUpUpgradeChancePercent = 60f; // 🔢
    [Tooltip("No máximo N itens por oferta de level up; o excedente vira Upgrade.")]
    public int maxItemsPerOffer = 2; // 🔢
    [Tooltip("Atributos (Stats) que o herói pode ter. Cheio: Stat nenhum aparece mais.")]
    public int maxStatSlots = 6; // 🔢
    [Tooltip("Cartas que SEMPRE aparecem no 1º level up (pedido do usuário: dano e vida gerais).")]
    public List<CardDefinition> firstLevelUpCards = new();
    [Tooltip("TESTE: cartas que entram em TODA oferta (level up, baú, vendedor, Stat Item), mesmo sem a especialização. Esvaziar depois do teste.")]
    public List<CardDefinition> testAlwaysOfferCards = new();
    [Tooltip("Peso dos itens que o herói JÁ TEM no sorteio de item (level up e vendedor). 1 = mesmo peso dos novos.")]
    public float ownedItemWeight = 3f; // 🔢
    [Tooltip("Com 1 carta de cura na mão, chance (por oferta) de uma cura NOVA poder aparecer (pedido do usuário 2026-11-30).")]
    public float newHealCardChancePercent = 5f; // 🔢
    [Tooltip("Peso dos upgrades prioritários (primário, dano geral, vida geral) no sorteio de Upgrade do level up, até priorityFadeStartLevel.")]
    public float priorityUpgradeWeightEarly = 2.5f; // 🔢
    [Tooltip("Peso dos upgrades prioritários a partir de priorityFadeEndLevel (entre os dois níveis, cai em linha reta).")]
    public float priorityUpgradeWeightLate = 1.5f; // 🔢
    public int priorityFadeStartLevel = 5; // 🔢
    public int priorityFadeEndLevel = 20; // 🔢

    [Header("Baú e vendedor no mundo (etapa 3)")]
    [Tooltip("Aparições de baú por run (sorteado entre mín e máx, espalhado em faixas iguais).")]
    public int chestMinCount = 4; // 🔢
    public int chestMaxCount = 5; // 🔢
    [Tooltip("Aparições do vendedor por run.")]
    public int vendorMinCount = 6; // 🔢
    public int vendorMaxCount = 8; // 🔢
    [Tooltip("Segundos do começo da run sem baú nem vendedor.")]
    public float rewardQuietSeconds = 60f; // 🔢
    [Tooltip("Prefab do vendedor (criado no mundo em runtime).")]
    public GameObject vendorPrefab;

    [Header("Efeitos de itens e Stats (etapa 3)")]
    [Tooltip("Teto da redução de dano somada (perks + Iron Plate + Iron Will), em %.")]
    public float damageReductionCapPercent = 75f; // 🔢
    [Tooltip("Blast Charm: raio da explosão (unidades).")]
    public float blastRadius = 1.5f; // 🔢
    [Tooltip("Blast Charm: dano da explosão em % do dano do ataque primário do herói.")]
    public float blastDamagePercent = 100f; // 🔢

    // Catálogo de cartas (docs/superpowers/specs/2026-11-25-catalogo-cartas-design.md) — valores
    // secundários dos efeitos. Os valores por nível ficam nas próprias cartas.
    [Header("Catálogo de cartas — dano e crítico")]
    public float baseCritChancePercent = 5f; // 🔢 crítico base de todo ataque direto (decisão do usuário)
    public float executeThreshold = 0.30f; // 🔢 Executioner's Mark
    public float elementalSupremacyBonus = 0.25f; // 🔢
    public float finalJudgmentBonus = 0.30f; // 🔢
    public float trophyPerBoss = 0.05f; // 🔢
    public float trophyCap = 1.0f; // 🔢 bosses + mini-bosses
    public float trophyMarkDuration = 10f; // 🔢 todo boss que aparece fica marcado
    public float trophyMarkDamageTaken = 0.25f; // 🔢 boss marcado toma +25% de TODO dano (inclusive DoT)
    public float focusPerHit = 0.05f; // 🔢 Predator's Focus
    public float focusCap = 0.50f; // 🔢
    public int endlessKillsPerStep = 5; // 🔢 Endless Hunger (feedback alpha 0.3: era 30 até +25%)
    public float endlessPerStep = 0.01f; // 🔢
    public float endlessCap = 1f; // 🔢 +100%
    public float finalStandThreshold = 0.30f; // 🔢
    public float finalStandDamage = 0.20f; // 🔢
    public float finalStandReduction = 0.20f; // 🔢
    public float feverPerStack = 0.02f; // 🔢 Critical Fever
    public int feverMaxStacks = 10; // 🔢
    public float feverDuration = 4f; // 🔢
    public float bloodFrenzyThreshold = 0.40f; // 🔢
    public float bloodFrenzyBonus = 0.25f; // 🔢 dano e velocidade
    public float bloodFrenzyDuration = 4f; // 🔢
    public int echoFangEvery = 4; // 🔢
    public float critSecondImpactPercent = 0.50f; // 🔢 Shattered Fortune
    public float overkillPercent = 0.50f; // 🔢
    public float overkillRange = 3f; // 🔢
    public int crowdBreakerTargets = 3; // 🔢
    public float crowdBreakerBonus = 0.40f; // 🔢
    public float relentlessMoveSeconds = 2f; // 🔢 Relentless Momentum
    public float relentlessDamage = 0.50f; // 🔢
    public float relentlessArea = 0.30f; // 🔢
    public float relentlessCastingPerHit = 0.25f; // 🔢 segundos (feedback alpha 0.3: era 0,1 e 0,5/s)
    public float relentlessCastingPerSecond = 1.5f; // 🔢 teto por segundo

    [Header("Catálogo de cartas — DOT")]
    public int dotExplosionEveryTicks = 8; // 🔢 Affliction Heart
    public float dotExplosionRadius = 1.5f; // 🔢
    public float plagueRadius = 2.5f; // 🔢 Plague Herald
    public int plagueTargets = 2; // 🔢
    public float deathsEchoPercent = 0.50f; // 🔢
    public float deathsEchoRadius = 1.5f; // 🔢
    public int afflictionHarvestEvery = 20; // 🔢 ticks
    public float afflictionHarvestEnergyPercent = 2f; // 🔢 % da energia máxima

    [Header("Catálogo de cartas — defesa, cura e movimento")]
    public float wellspringCooldown = 10f; // 🔢
    public float thornCooldown = 0.5f; // 🔢 Thornwake Armor
    public int thornBaseCount = 2; // 🔢 espinhos = base + porNível x nível (2 + 2n = 4/6/8/10/12)
    public int thornCountPerLevel = 2; // 🔢
    public float thornScale = 0.5f; // 🔢 escala do projétil (Thunder Blade) usado como espinho
    public float thornDamagePerLevel = 0.03f; // 🔢 igual ao valor por nível da carta (usado pra contar o nível)
    public float thornSpeed = 10f; // 🔢
    public float thornRange = 4f; // 🔢
    [Tooltip("Prefab do espinho do Thornwake Armor (precisa de HeroProjectile). Provisório: a Thunder Blade.")]
    public GameObject thornProjectilePrefab;
    public float lastEmberCooldown = 120f; // 🔢 2 minutos (2026-12-10, usuário)
    public float lastEmberInvulnerable = 2f; // 🔢
    public float graveboundRadius = 2.5f; // 🔢
    public int graveboundMaxEnemies = 10; // 🔢
    public int titanKillsPerStep = 25; // 🔢 Titan's Tribute
    public float titanPerStep = 0.01f; // 🔢
    public float titanCap = 0.50f; // 🔢
    public float survivorPerBoss = 0.05f; // 🔢 Survivor's Legacy
    public float survivorCap = 0.50f; // 🔢
    public float survivorBossKillEnergyPercent = 25f; // 🔢 % da Ultimate na hora ao matar boss
    public float survivorFlashSeconds = 0.8f; // 🔢 flash Heal azul no herói (não é cura)
    public Color survivorTint = new Color(0.45f, 0.7f, 1f, 1f);
    public float goldenMomentumBonus = 0.20f; // 🔢
    public float goldenMomentumDuration = 2f; // 🔢
    public int goldenPulseEvery = 50; // 🔢 coletas (1 por coleta, nunca o valor em gold)
    public float goldenPulseRadius = 6f; // 🔢
    public int goldenPulseMaxTargets = 10; // 🔢 monstro marcado solta 1 moeda garantida ao morrer
    public float dangerousXpBonus = 0.30f; // 🔢 Dangerous Bargain
    public float dangerousDamageTaken = 0.15f; // 🔢
    public float scarPerStack = 0.03f; // 🔢 Scars of Battle
    public int scarMaxStacks = 5; // 🔢
    public float scarDuration = 4f; // 🔢
    public int unbrokenKills = 15; // 🔢
    public float unbrokenShield = 0.20f; // 🔢 fração da vida máxima
    public float unbrokenDuration = 8f; // 🔢
    public float adrenalineThreshold = 0.25f; // 🔢
    public float adrenalineBonus = 0.40f; // 🔢
    public float adrenalineDuration = 4f; // 🔢
    public float adrenalineCooldown = 20f; // 🔢
    public float adrenalineShockRadius = 3f; // 🔢 onda de choque: monstros neste raio
    public float adrenalineStunDuration = 1.5f; // 🔢 (boss: metade)
    public float adrenalineKnockbackForce = 4f; // 🔢 igual ao knockback padrão do golpe do Barbarian
    public float warriorsHeal = 0.25f; // 🔢 Warrior's Feast
    public float warriorsShield = 0.15f; // 🔢
    public float warriorsDuration = 10f; // 🔢
    public float movingFortressSeconds = 1.5f; // 🔢
    public float movingFortressReduction = 0.15f; // 🔢
    public float spiritLinkEnergyPercent = 10f; // 🔢 % da energia máxima
    public int spiritLinkBolts = 8; // 🔢 no máximo, 1 por monstro (bosses primeiro)
    public float spiritLinkMaxRadius = 7f; // 🔢 só monstros a até esta distância do herói recebem raio
    public float spiritLinkBoltRadius = 1f; // 🔢 monstro a esta distância do ponto atingido toma Stun
    public float spiritLinkStunDuration = 0.3f; // 🔢 sem dano (boss: metade)

    [Header("Catálogo de cartas — projéteis (Ranger)")]
    public float homingBaseRadius = 3f; // 🔢 Predator's Eye (+1 por nível)
    public float shardDamagePercent = 0.40f; // 🔢 Shattered Prism
    public float ricochetRange = 4f; // 🔢 Ricochet Fate
    public float ricochetDamagePercent = 0.60f; // 🔢

    [Header("Efeitos das cartas (prefabs sem collider, tocados por CardVfx)")]
    public GameObject vfxDotExplosion; // Affliction Heart
    public GameObject vfxEchoSlash; // Echo Fang
    public GameObject vfxCritImpact; // Shattered Fortune
    public GameObject vfxExecuteRay; // Executioner's Mark
    public GameObject vfxEmberBurst; // Last Ember
    public GameObject vfxSoulDrop; // Soul Furnace
    public GameObject vfxCardShield; // escudo das cartas (Unbroken, Warrior's Feast...) — cópia do escudo do Paladin
    public GameObject vfxShockwave; // Adrenaline Rush
    public GameObject vfxFlameTrail; // Rastro de Chamas (FlameTrailPatch)
    public GameObject vfxStatusClip; // Status.controller inteiro (Fire/Shock/Heal/Ice) — chamas, raios, espalhamento

    public float executeVfxInterval = 1f; // 🔢 raio do Executioner's Mark: no máximo 1 por monstro a cada isto
    public float soulDropFlightSeconds = 0.4f; // 🔢 gotinha do Soul Furnace até o herói
    public float plagueVfxSeconds = 0.5f; // 🔢 status do DoT espalhado (Plague Herald) no vizinho

    [Header("Cinder Halo (chamas orbitando que incendeiam)")]
    public float cinderBurnDamagePerSecondFactor = 0.5f; // 🔢 dps do Fire = EffectsBaseDamage x isto
    public float cinderBurnDuration = 3f; // 🔢
    public float cinderTouchRadius = 0.5f; // 🔢 distância chama-monstro que conta como toque
    public float cinderReapplyInterval = 0.5f; // 🔢 mesma chama não reaplica no mesmo monstro antes disto

    [Header("Marcas acima do monstro (Golden Momentum / Trophy Hunter)")]
    public float markOffsetY = 0.6f; // 🔢 acima do filho Status
    public RuntimeAnimatorController markGoldController; // Status_Gold.controller (loop)
    public Sprite markTrophySprite; // 1º quadro do Word of Pain (parado)

    [Header("Imunidade a controle do boss (boss e mini-boss)")]
    public int bossCcMaxCount = 3; // 🔢 controles (congelar, Stun...) seguidos...
    public float bossCcWindow = 5f; // 🔢 ...dentro destes segundos...
    public float bossCcImmunity = 5f; // 🔢 ...deixam o boss imune a controle por estes segundos

    [Header("Frostbite Charm (acertos congelam)")]
    public float[] frostChanceByLevel = { 0.05f, 0.08f, 0.12f, 0.16f, 0.20f }; // 🔢 chance de congelar nos níveis 1..5
    public float frostDuration = 1f; // 🔢 segundos de Ice no monstro
    public float frostBossFactor = 0.5f; // 🔢 bosses congelam esta fração do tempo

    [Header("Sistemas fora da run (etapa 3 religa baú/vendedor dando cartas)")]
    [Tooltip("Gold por kill/sobrevivência dentro da run. Não existe mais gold na run (etapas 1+2).")]
    public bool runGoldEnabled = false;
    [Tooltip("Monstros dropando loot (materiais) pra Bag.")]
    public bool lootEnabled = false;
    [Tooltip("Baús e Chest Mimic nascendo no mundo.")]
    public bool chestsEnabled = false;
    [Tooltip("Vendedor no mundo.")]
    public bool vendorEnabled = false;
    [Tooltip("Fase 1: o mundo inteiro usa um único bioma (o do T1), sem trocar por distância/tier.")]
    public bool singleBiome = true;

    // Asset carregado uma vez (lido por kill/morte/célula de chunk — nunca Resources.Load por chamada).
    // Sem asset (cena de teste antiga): os padrões do código (tudo desligado, bioma único).
    private static RunSettings current;
    public static RunSettings Current
    {
        get
        {
            if (current == null) current = Load();
            if (current == null) current = CreateInstance<RunSettings>();
            return current;
        }
    }

    public static bool Flag(System.Func<RunSettings, bool> read) => read(Current);

    public static RunSettings Load() => Resources.Load<RunSettings>("RunSettings");

    // Tier de cada espaço (0 = espaço vazio).
    public int[] BossTiers()
    {
        var tiers = new int[bossOrder.Count];
        for (int i = 0; i < tiers.Length; i++) tiers[i] = bossOrder[i] != null ? bossOrder[i].tier : 0;
        return tiers;
    }

    // Pacote alpha 0.2: a partida sorteia 1 boss por tier (BossDraw). Nulo onde o tier não tem boss.
    public List<BossDefinitionSO> DrawRunBosses(System.Func<int, int> randomBelow)
    {
        var picks = BossDraw.PickPerTier(BossTiers(), randomBelow);
        var run = new List<BossDefinitionSO>(picks.Length);
        foreach (int i in picks) run.Add(i >= 0 ? bossOrder[i] : null);
        return run;
    }

    // Pacote alpha 0.2: bossOrder é a lista de TODOS os bosses; a partida sorteia 1 por tier.
    public string[] Validate()
    {
        var warnings = new List<string>();
        for (int i = 0; i < bossOrder.Count; i++)
            if (bossOrder[i] == null) warnings.Add($"Item {i + 1} da lista de bosses está vazio.");
            else if (bossOrder[i].prefab == null || bossOrder[i].prefab.GetComponent("EnemyController") == null)
                warnings.Add($"Item {i + 1} ({bossOrder[i].name}): prefab sem EnemyController (nunca nasce).");
        var tiers = BossTiers();
        for (int t = 1; t <= BossDraw.TierCount; t++)
            if (System.Array.IndexOf(tiers, t) < 0) warnings.Add($"Nenhum boss no tier {t} (esse espaço da partida fica sem boss).");
        return warnings.ToArray();
    }

    private void OnValidate()
    {
        foreach (var w in Validate()) Debug.LogWarning("[RunSettings] " + w, this);
    }
}
