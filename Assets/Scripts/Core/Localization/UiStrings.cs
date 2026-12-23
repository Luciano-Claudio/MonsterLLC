// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — TODAS as frases de UI montadas no código.
// Tools/Localization/Sync Code Strings lê este arquivo (todo campo LocString público e estático) e põe o inglês
// na tabela "UI Text". Frase com valor usa marcador ({0}) — nunca concatenar pedaços (a ordem das palavras
// muda de idioma pra idioma).
public static class UiStrings
{
    // Seletores da aba Tela (DisplaySettingsUI)
    public static readonly LocString ScreenFullscreen = new("txt.fullscreen", "FULLSCREEN");
    public static readonly LocString ScreenBorderless = new("txt.borderless", "BORDERLESS");
    public static readonly LocString ScreenWindowed = new("txt.windowed", "WINDOWED");
    public static readonly LocString OptionOff = new("txt.off", "OFF");
    public static readonly LocString OptionOn = new("txt.on", "ON");
    public static readonly LocString FpsUnlimited = new("txt.unlimited", "UNLIMITED");
    // Resumo final da run (feedback alpha 0.3)
    public static readonly LocString SummaryTabSummary = new("ui.summary.tab.summary", "Summary");
    public static readonly LocString SummaryTabDamage = new("ui.summary.tab.damage", "Damage");
    public static readonly LocString SummaryTabDefense = new("ui.summary.tab.defense", "Defense");
    public static readonly LocString SummaryTabHealing = new("ui.summary.tab.healing", "Healing");
    public static readonly LocString SummaryTabHealth = new("ui.summary.tab.health", "HP");
    public static readonly LocString SummaryTabBuild = new("ui.summary.tab.build", "Build");
    // UI fase 3 (2026-12-18): aba Status da pausa (ficha do herói) e botão Build.
    public static readonly LocString SummaryTabStatus = new("ui.summary.tab.status", "Status");
    public static readonly LocString PauseBuild = new("ui.pause.build", "Build");
    public static readonly LocString PauseBack = new("ui.pause.back", "Back");
    public static readonly LocString StatMaxHealth = new("ui.stat.max_health", "Max HP");
    public static readonly LocString StatDamage = new("ui.stat.damage", "Damage");
    public static readonly LocString StatCritChance = new("ui.stat.crit_chance", "Critical chance");
    public static readonly LocString StatCritDamage = new("ui.stat.crit_damage", "Critical damage");
    public static readonly LocString StatReduction = new("ui.stat.reduction", "Armor");
    public static readonly LocString StatRegen = new("ui.stat.regen", "Regeneration");
    public static readonly LocString StatSpeed = new("ui.stat.speed", "Move speed");
    public static readonly LocString StatArea = new("ui.stat.area", "Area");
    public static readonly LocString StatCooldown = new("ui.stat.cooldown", "Cooldown");
    public static readonly LocString StatProjectiles = new("ui.stat.projectiles", "Projectiles");
    public static readonly LocString StatMagnet = new("ui.stat.magnet", "Magnet");
    public static readonly LocString StatXp = new("ui.stat.xp", "XP");
    public static readonly LocString StatGold = new("ui.stat.gold", "Gold");
    public static readonly LocString StatLifesteal = new("ui.stat.lifesteal", "Lifesteal");
    // UI fase 4 (2026-12-18): chips do HUD e as fontes do popup.
    public static readonly LocString StatArmor = new("ui.stat.armor", "Armor");
    public static readonly LocString StatShield = new("ui.stat.shield", "Shield");
    public static readonly LocString SourceBase = new("ui.source.base", "Base");
    public static readonly LocString SourceShop = new("ui.source.shop", "Shop");
    public static readonly LocString SourceSpec = new("ui.source.spec", "Specialization");
    public static readonly LocString SourceWorld = new("ui.source.world", "World perks");
    public static readonly LocString SourceHero = new("ui.source.hero", "Hero ability");
    public static readonly LocString SourceActive = new("ui.source.active", "{0} (active now)");
    public static readonly LocString SourceNone = new("ui.source.none", "No bonus yet");
    public static readonly LocString SourceShield = new("ui.source.shield", "Absorbs damage before your HP");
    public static readonly LocString SummaryHero = new("ui.summary.hero", "Hero");
    public static readonly LocString SummaryMap = new("ui.summary.map", "Map");
    public static readonly LocString SummaryLevel = new("ui.summary.level", "Level");
    public static readonly LocString SummaryTimeLabel = new("ui.summary.time_label", "Time");
    public static readonly LocString SummaryGold = new("ui.summary.gold", "Gold earned");
    public static readonly LocString SummaryKills = new("ui.summary.kills", "Monsters killed");
    public static readonly LocString SummaryMiniBosses = new("ui.summary.mini_bosses", "Mini bosses killed");
    public static readonly LocString SummaryBossesKilled = new("ui.summary.bosses_killed", "Bosses killed");
    public static readonly LocString SummaryTotalDamage = new("ui.summary.total_damage", "Total damage");
    public static readonly LocString SummaryDps = new("ui.summary.dps", "Damage per second");
    public static readonly LocString SummaryBiggestHit = new("ui.summary.biggest_hit", "Biggest hit");
    public static readonly LocString SummaryCrits = new("ui.summary.crits", "Critical hits");
    public static readonly LocString SummaryDamageTaken = new("ui.summary.damage_taken", "Damage taken");
    public static readonly LocString SummaryHitsTaken = new("ui.summary.hits_taken", "Hits taken");
    public static readonly LocString SummaryBiggestTaken = new("ui.summary.biggest_taken", "Biggest hit taken");
    public static readonly LocString SummaryTopAttacker = new("ui.summary.top_attacker", "Hurt you the most");
    public static readonly LocString SummaryAvoided = new("ui.summary.avoided", "Damage prevented");
    public static readonly LocString SummaryHealed = new("ui.summary.healed", "Total healed");
    public static readonly LocString SummaryWasted = new("ui.summary.wasted", "Excess healing");
    public static readonly LocString SummaryBaseHealth = new("ui.summary.base_health", "Base HP");
    public static readonly LocString SummaryFinalHealth = new("ui.summary.final_health", "Final max HP");
    public static readonly LocString SummaryEscapes = new("ui.summary.escapes", "Deaths avoided");
    public static readonly LocString SummaryChests = new("ui.summary.chests", "Chests opened");
    public static readonly LocString SummaryVendors = new("ui.summary.vendors", "Merchants visited");
    public static readonly LocString SummaryRerolls = new("ui.summary.rerolls", "Rerolls used");
    public static readonly LocString SummaryCardsPicked = new("ui.summary.cards_picked", "Cards picked");
    public static readonly LocString SummaryItems = new("ui.summary.items", "Items");
    public static readonly LocString SummaryUpgrades = new("ui.summary.upgrades", "Upgrades");
    public static readonly LocString SummaryStats = new("ui.summary.stats", "Stats");
    public static readonly LocString SummaryCardLine = new("ui.summary.card_line", "Lv {0} · minute {1}");
    public static readonly LocString SummaryEmpty = new("ui.summary.empty", "Nothing here this run");
    public static readonly LocString SummaryOther = new("ui.summary.other", "Other");
    public static readonly LocString SummaryCarry = new("ui.summary.carry", "Carried the run (damage)");
    public static readonly LocString SummaryBySource = new("ui.summary.by_source", "By source");
    public static readonly LocString SummaryShopUpgrades = new("ui.summary.shop_upgrades", "Shop upgrades");
    public static readonly LocString SummaryBase = new("ui.summary.base", "Base");
    public static readonly LocString SummaryRegen = new("ui.summary.regen", "Regeneration");
    public static readonly LocString SummaryPickup = new("ui.summary.pickup", "Meat");
    public static readonly LocString SummaryBlink = new("ui.summary.blink", "Invulnerable after a hit");
    // Botão da habilidade no resumo final: "Salto (Ultimate)" (2026-12-11).
    public static readonly LocString SummarySlotPrimary = new("ui.summary.slot.primary", "Primary");
    public static readonly LocString SummarySlotSurvival = new("ui.summary.slot.survival", "Survival");
    public static readonly LocString SummarySlotUltimate = new("ui.summary.slot.ultimate", "Ultimate");
    public static readonly LocString SummaryOneShotGuard = new("ui.summary.oneshot", "One-shot guard");
    public static readonly LocString SummaryPerks = new("ui.summary.perks", "Perks");
    public static readonly LocString SummaryPet = new("ui.summary.pet", "Pet");
    public static readonly LocString SummaryClone = new("ui.summary.clone", "Clone");
    public static readonly LocString SummaryShop = new("ui.summary.shop", "Shop");
    public static readonly LocString SummaryShopArmor = new("ui.summary.shop_armor", "Armor (shop)");
    public static readonly LocString SummaryShopHealth = new("ui.summary.shop_health", "HP (shop)");
    public static readonly LocString SummaryShopRevival = new("ui.summary.shop_revival", "Revival (shop)");
    public static readonly LocString SummaryMeteors = new("ui.summary.meteors", "Meteor shower");
    public static readonly LocString SummaryDotFire = new("ui.summary.dot.fire", "Burn");
    public static readonly LocString SummaryDotBleeding = new("ui.summary.dot.bleeding", "Bleed");
    public static readonly LocString SummaryDotPoison = new("ui.summary.dot.poison", "Poison");
    public static readonly LocString SummaryDotShock = new("ui.summary.dot.shock", "Shock");
    public static readonly LocString SummaryDotSickness = new("ui.summary.dot.sickness", "Sickness");
    public static readonly LocString SummaryDotNature = new("ui.summary.dot.nature", "Nature");
    // Cartas
    // Tooltips das skills do HUD (feedback alpha 0.3).
    public static readonly LocString SkillDamage = new("ui.skill.damage", "Damage");
    public static readonly LocString SkillDamagePerSecond = new("ui.skill.damage_per_second", "Damage per second");
    public static readonly LocString SkillArea = new("ui.skill.area", "Area");
    public static readonly LocString SkillCooldown = new("ui.skill.cooldown", "Cooldown");
    public static readonly LocString SkillEnergyCost = new("ui.skill.energy_cost", "Energy cost");
    public static readonly LocString SkillDuration = new("ui.skill.duration", "Duration");
    public static readonly LocString SkillCount = new("ui.skill.count", "Count");
    public static readonly LocString SkillSlow = new("ui.skill.slow", "Slow");
    public static readonly LocString SkillPrimaryName = new("ui.skill.primary", "Primary Attack");
    public static readonly LocString SkillShiftName = new("ui.skill.shift", "Survival");
    public static readonly LocString SkillUltimateName = new("ui.skill.ultimate", "Ultimate");
    public static readonly LocString CardNew = new("ui.card.new", "NEW");
    public static readonly LocString CardLevelNext = new("ui.card.level_next", "Lv {0} → {1}");
    public static readonly LocString CardLevelToMax = new("ui.card.level_to_max", "Lv {0} → MAX");
    public static readonly LocString CardLevelOf = new("ui.card.level_of", "Lv {0}/{1}");
    public static readonly LocString CardConfirm = new("ui.card.confirm", "You picked: {0} (Lv {1})");
    // Rótulo do tipo da carta: chave igual à do texto de cena (LocText.KeyFor("txt", rótulo)).
    public static readonly LocString KindItem = new("txt.item", "Item");
    public static readonly LocString KindStat = new("txt.stat", "Stat");
    public static readonly LocString KindUpgrade = new("txt.upgrade", "Upgrade");

    // HUD
    public static readonly LocString XpLevel = new("ui.xp.level", "LV: {0}");
    public static readonly LocString XpMax = new("ui.xp.max", "MAX");
    public static readonly LocString ToggleOn = new("ui.toggle.on", "On");
    public static readonly LocString ToggleOff = new("ui.toggle.off", "Off");

    // Popups do Main_Menu
    public static readonly LocString HeroBaseHp = new("ui.hero.base_hp", "Base HP:");
    public static readonly LocString HeroBaseAttack = new("ui.hero.base_attack", "Base Attack:");
    public static readonly LocString KeywordPassive = new("ui.keyword.passive", "Passive");
    public static readonly LocString KeywordUltimate = new("ui.keyword.ultimate", "Ultimate");
    public static readonly LocString MapNoDebuffs = new("ui.map.no_debuffs", "No debuffs. A normal run.");
    public static readonly LocString MapDebuffs = new("ui.map.debuffs", "Debuffs:");
    public static readonly LocString MapDebuffHpAndDamage = new("ui.map.debuff_hp_and_damage", "Monsters have {0} HP and damage");
    public static readonly LocString MapDebuffHpDamage = new("ui.map.debuff_hp_damage", "Monsters have {0} HP and {1} damage");
    public static readonly LocString MapDebuffHp = new("ui.map.debuff_hp", "Monsters and bosses have {0} HP");
    public static readonly LocString MapDebuffSpeed = new("ui.map.debuff_speed", "Monsters and bosses are {0} faster");
    // 2026-12-08 — mapas-desafio: vantagem de cada mapa e o card Random.
    public static readonly LocString MapBonuses = new("ui.map.bonuses", "Bonus:");
    public static readonly LocString MapBonusMegaCard = new("ui.map.bonus_mega_card", "Start the run choosing 1 of 3 exclusive mega cards");
    public static readonly LocString MapBonusStatCard = new("ui.map.bonus_stat_card", "Start the run choosing a stat card");
    // The Void (entrega 3): nomes dos eventos, mostrados no The_Void_Timer_Event depois da contagem.
    public static readonly LocString VoidFreeze = new("ui.void.freeze", "Enemies Frozen");
    public static readonly LocString VoidClear = new("ui.void.clear", "Horde Vanished");
    public static readonly LocString VoidUltimateCharge = new("ui.void.ultimate_charge", "Ultimate Charged");
    public static readonly LocString VoidMagnet = new("ui.void.magnet", "Magnet");
    public static readonly LocString VoidSkyChest = new("ui.void.sky_chest", "Sky Chest");
    public static readonly LocString VoidFury = new("ui.void.fury", "+50% Damage");
    public static readonly LocString VoidFreeShift = new("ui.void.free_shift", "No Survival Cooldown");
    public static readonly LocString VoidDoubleGold = new("ui.void.double_gold", "Double Gold");
    public static readonly LocString VoidFeast = new("ui.void.feast", "Feast");
    public static readonly LocString VoidShrink = new("ui.void.shrink", "Tiny Enemies");
    public static readonly LocString VoidDoubleBoss = new("ui.void.double_boss", "Two Bosses");
    public static readonly LocString VoidSwift = new("ui.void.swift", "Faster Enemies");
    public static readonly LocString VoidGiants = new("ui.void.giants", "Giant Enemies");
    public static readonly LocString VoidNoHeal = new("ui.void.no_heal", "No Healing");
    public static readonly LocString VoidPromotion = new("ui.void.promotion", "New Mini Bosses");
    public static readonly LocString VoidRegen = new("ui.void.regen", "Enemies Regenerating");
    public static readonly LocString VoidMeteors = new("ui.void.meteors", "Meteor Shower");
    public static readonly LocString VoidTeleport = new("ui.void.teleport", "Teleport");
    public static readonly LocString VoidRoulette = new("ui.void.roulette", "Roulette");
    public static readonly LocString VoidRouletteCard = new("ui.void.roulette_card", "Roulette: {0}");
    public static readonly LocString MapBonusVoidEvents = new("ui.map.bonus_void_events", "Random events happen during the run. Some help you");
    public static readonly LocString MapDebuffVoidEvents = new("ui.map.debuff_void_events", "Others make the run harder");
    public static readonly LocString MapBonusSkyCards = new("ui.map.bonus_sky_cards", "Cards fall from the sky near you. Grab one to choose a card");
    public static readonly LocString MapDebuffSkyCardMonster = new("ui.map.debuff_sky_card_monster", "Monsters race for the card. The one that grabs it becomes a mini boss");
    public static readonly LocString MapRandomTitle = new("ui.map.random_title", "Random");
    public static readonly LocString MapRandom = new("ui.map.random", "Plays a random map. You earn {0} gold");
    public static readonly LocString MapRandomReveal = new("ui.map.random_reveal", "Random: {0}");
    public static readonly LocString MapDebuffHeal = new("ui.map.debuff_heal", "Healing from cards and Meat is reduced by {0}");
    public static readonly LocString MapDebuffLoot = new("ui.map.debuff_loot", "Dropped loot vanishes after {0} if not collected");
    public static readonly LocString MapDebuffNight = new("ui.map.debuff_night", "It is always night");

    // Loja permanente
    public static readonly LocString ShopHeader = new("ui.shop.header", "Permanent Upgrades");
    public static readonly LocString ShopRefund = new("ui.shop.refund", "Refund All Upgrades");
    // Loja geral (2026-12-18)
    public static readonly LocString ShopNow = new("ui.shop.now", "Now: {0}");
    public static readonly LocString ShopNext = new("ui.shop.next", "Next: {0}");
    public static readonly LocString ShopRefundConfirm = new("ui.shop.refund_confirm", "Click again to refund");
    public static readonly LocString ShopLevel = new("ui.shop.level", "Lv {0}/{1}");
    public static readonly LocString MenuUpgrades = new("ui.menu.upgrades", "Upgrades");

    // Carregamento e Controles
    public static readonly LocString Loading = new("ui.loading.generic", "Loading...");
    public static readonly LocString LoadingEnter = new("ui.loading.enter", "Entering world...");
    public static readonly LocString LoadingWorld = new("ui.loading.world", "Generating world...");
    public static readonly LocString LoadingEntities = new("ui.loading.entities", "Loading entities...");
    public static readonly LocString LoadingShop = new("ui.loading.shop", "Reopening shop...");
    // UI fase 2 (2026-12-18): etapas do loading (✓/●/○) e dicas que trocam a cada 5 s.
    public static readonly LocString LoadingStepScene = new("ui.loading.step_scene", "Loading scene");
    public static readonly LocString LoadingStepHero = new("ui.loading.step_hero", "Creating hero");
    public static readonly LocString LoadingStepWorld = new("ui.loading.step_world", "Generating world");
    public static readonly LocString LoadingStepEnter = new("ui.loading.step_enter", "Entering world");
    public static readonly LocString LoadingRandomMap = new("ui.loading.random_map", "Random map");
    public static readonly LocString Tip01 = new("ui.tip.01", "Auto Play uses your attack, Survival skill and Ultimate for you. You only need to move.");
    public static readonly LocString Tip02 = new("ui.tip.02", "Each hero has 2 specializations: you pick one at the start of every run.");
    public static readonly LocString Tip03 = new("ui.tip.03", "The gold you collect stays with you after the run. Spend it in Upgrades.");
    public static readonly LocString Tip04 = new("ui.tip.04", "Upgrades count for every hero.");
    public static readonly LocString Tip05 = new("ui.tip.05", "The Legendary Weapon strengthens each hero's weapon in a different way.");
    public static readonly LocString Tip06 = new("ui.tip.06", "The Random map gives +50% gold.");
    public static readonly LocString Tip07 = new("ui.tip.07", "Heartlands is the easiest map. Each map after it gives monsters more HP, damage and speed.");
    public static readonly LocString Tip08 = new("ui.tip.08", "In Dreadwood, cards and Meat heal half as much and monsters are faster.");
    public static readonly LocString Tip09 = new("ui.tip.09", "In The Void it is always night.");
    public static readonly LocString Tip10 = new("ui.tip.10", "A maxed shop upgrade can be turned off and back on for free.");
    public static readonly LocString Tip11 = new("ui.tip.11", "Refunding your upgrades returns 100% of the gold.");
    public static readonly LocString Tip12 = new("ui.tip.12", "Every new level lets you choose a card.");
    public static readonly LocString Tip13 = new("ui.tip.13", "Reroll swaps the cards you are offered.");
    public static readonly LocString Tip14 = new("ui.tip.14", "Pets hunt across the whole screen.");
    public static readonly LocString Tip15 = new("ui.tip.15", "Magnet pulls what monsters drop from farther away.");
    public static readonly LocString Tip16 = new("ui.tip.16", "The Revival upgrade gives you a second chance in the run.");
    public static readonly LocString Tip17 = new("ui.tip.17", "Keep moving: standing still lets the horde surround you.");
    public static readonly LocString Tip18 = new("ui.tip.18", "Each hero plays very differently. Try them all!");
    public static readonly LocString Tip19 = new("ui.tip.19", "Esc (or Start on the controller) pauses the game.");
    public static readonly LocString Tip20 = new("ui.tip.20", "Each map has its own rule: read it before choosing.");
    public static readonly LocString[] LoadingTips = { Tip01, Tip02, Tip03, Tip04, Tip05, Tip06, Tip07, Tip08, Tip09, Tip10, Tip11, Tip12, Tip13, Tip14, Tip15, Tip16, Tip17, Tip18, Tip19, Tip20 };
    public static readonly LocString ControlsPressKey = new("ui.controls.press_key", "Press a key or mouse button.\nEsc cancels.");
    public static readonly LocString ControlsPressButton = new("ui.controls.press_button", "Press a controller button.\nEsc on the keyboard cancels.");

    // Resumo da run (tela reserva, criada por código quando a cena não tem a própria)
    public static readonly LocString SummaryVictory = new("ui.summary.victory", "Victory");
    public static readonly LocString SummaryDefeat = new("ui.summary.defeat", "Defeat");
    public static readonly LocString SummaryTime = new("ui.summary.time", "Time: {0}");
    public static readonly LocString SummaryBosses = new("ui.summary.bosses", "Bosses: {0} / {1}");
    public static readonly LocString SummaryContinue = new("ui.summary.continue", "Continue");

    // Tutor (docs/superpowers/specs/2026-12-09-tutor-design.md): falas curtas do líder da guild.
    // Tutorial novo (docs/superpowers/specs/2026-12-18-tutorial-design.md): passos do começo da run.
    public static readonly LocString TutorialStepAuto = new("ui.tutorial.step_auto", "Your hero fights automatically! These 3 boxes turn auto Primary, Survival and Ultimate on or off. Turn one off if you'd rather use it yourself.");
    public static readonly LocString TutorialStepSkills = new("ui.tutorial.step_skills", "These are your skills. The key under each one uses it by hand. The Ultimate charges as you kill monsters.");
    public static readonly LocString TutorialStepChips = new("ui.tutorial.step_chips", "Your hidden stats: crit, armor, speed and more. Hover one to see where its bonuses come from.");
    public static readonly LocString TutorialStepBuild = new("ui.tutorial.step_build", "Level up and pick a card. Your items and attributes show up here. You just move and survive!");
    public static readonly LocString TutorialNext = new("ui.tutorial.next", "Next");
    public static readonly LocString TutorialGo = new("ui.tutorial.go", "Let's go!");
    public static readonly LocString TutorialSkip = new("ui.tutorial.skip", "Skip tutorial");
    public static readonly LocString TutorialToggle = new("ui.tutorial.toggle", "Tutorial");
    // Botões da aba Controls (ControlRules.KeyLabel): Xbox / PlayStation.
    public static readonly LocString KeyCross = new("ui.key.cross", "A / Cross");
    public static readonly LocString KeyTriangle = new("ui.key.triangle", "Y / Triangle");
    public static readonly LocString KeyCircle = new("ui.key.circle", "B / Circle");
    public static readonly LocString KeySquare = new("ui.key.square", "X / Square");
    public static readonly LocString KeyDpadUp = new("ui.key.dpad_up", "D-Pad Up");
    public static readonly LocString KeyDpadDown = new("ui.key.dpad_down", "D-Pad Down");
    public static readonly LocString KeyDpadLeft = new("ui.key.dpad_left", "D-Pad Left");
    public static readonly LocString KeyDpadRight = new("ui.key.dpad_right", "D-Pad Right");
    public static readonly LocString KeyLeftStick = new("ui.key.left_stick", "Left Stick");
    public static readonly LocString KeyRightStick = new("ui.key.right_stick", "Right Stick");
    public static readonly LocString KeyLeftClick = new("ui.key.left_click", "Left Click");
    public static readonly LocString KeyRightClick = new("ui.key.right_click", "Right Click");
    public static readonly LocString KeyMiddleClick = new("ui.key.middle_click", "Middle Click");
    public static readonly LocString KeySpace = new("ui.key.space", "Space");
    public static readonly LocString KeyLeftShift = new("ui.key.left_shift", "Left Shift");
    public static readonly LocString KeyRightShift = new("ui.key.right_shift", "Right Shift");
    public static readonly LocString KeyLeftCtrl = new("ui.key.left_ctrl", "Left Ctrl");
    public static readonly LocString KeyRightCtrl = new("ui.key.right_ctrl", "Right Ctrl");
    public static readonly LocString KeyLeftAlt = new("ui.key.left_alt", "Left Alt");
    public static readonly LocString KeyRightAlt = new("ui.key.right_alt", "Right Alt");
    public static readonly LocString TutorMapHeartlands = new("ui.tutor.map_heartlands", "Let's see where that drunk wizard sent you... Heartlands. It's calm here, no dimensional shifts. Monsters are still aggressive, but this world is pretty easy. Enjoy it.");
    public static readonly LocString TutorMapBadlands = new("ui.tutor.map_badlands", "Let's see where that drunk wizard sent you... Badlands. I hate this filthy desert. Monsters here are much tougher, so take a MEGA card.");
    public static readonly LocString TutorMapDreadwood = new("ui.tutor.map_dreadwood", "Let's see where that drunk wizard sent you... Dreadwood. This place scares me. Watch out: monsters are faster and healing is weaker. Grab a Stat card to make it easier.");
    public static readonly LocString TutorMapAshlands = new("ui.tutor.map_ashlands", "Let's see where that drunk wizard sent you... Ashlands. Hot, hot, hot. I don't know how anyone stands this place. Cards fall from the sky here, try to grab them before the monsters do.");
    public static readonly LocString TutorMapVoid = new("ui.tutor.map_void", "Let's see where that drunk wizard sent you... The Void?! Personally, I think it's the worst place and the funniest one... Night is eternal here and, out of nowhere, random events happen. Good luck.");
    public static readonly LocString TutorCards = new("ui.tutor.cards", "Pick ONE card. Upgrades boost skills, Stats boost you, Items add tricks.");
    public static readonly LocString TutorMerchant = new("ui.tutor.merchant", "A friend of mine brought you some stuff. Follow the arrow.");
    public static readonly LocString TutorChest = new("ui.tutor.chest", "A chest! Could be loot... or a Mimic. Careful.");
    public static readonly LocString TutorBoss = new("ui.tutor.boss", "A boss! Kill it fast, it gets angrier with time.");
    public static readonly LocString TutorNight = new("ui.tutor.night", "Nightfall. Darker for you, not for them. And at night, more of them show up. Careful!");
    public static readonly LocString TutorUltimate = new("ui.tutor.ultimate", "Ultimate ready! Show them who's boss.");
    public static readonly LocString TutorReroll = new("ui.tutor.reroll", "A reroll die! Use it to swap cards you don't like.");
    public static readonly LocString TutorMiniBoss = new("ui.tutor.miniboss", "Mini boss. Tougher than the rest, don't get cornered.");
    public static readonly LocString TutorLowHealth = new("ui.tutor.low_health", "You look awful. Eat the meat monsters drop.");
    public static readonly LocString TutorVoidEvent = new("ui.tutor.void_event", "Hear that ticking? Something's coming.");
    public static readonly LocString TutorDivineGod = new("ui.tutor.divine_god", "The Divine God. Kill it and the run is yours.");
}
