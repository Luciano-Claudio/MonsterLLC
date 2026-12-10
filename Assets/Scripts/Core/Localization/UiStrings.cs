// Tradução, Fase 1 (docs/superpowers/plans/2026-12-07-traducao.md) — TODAS as frases de UI montadas no código.
// Tools/Localization/Sync Code Strings lê este arquivo (todo campo LocString público e estático) e põe o inglês
// na tabela "UI Text". Frase com valor usa marcador ({0}) — nunca concatenar pedaços (a ordem das palavras
// muda de idioma pra idioma).
public static class UiStrings
{
    // Cartas
    // Tooltips das skills do HUD (feedback alpha 0.3).
    public static readonly LocString SkillDamage = new("ui.skill.damage", "Damage");
    public static readonly LocString SkillDamagePerSecond = new("ui.skill.damage_per_second", "Damage per second");
    public static readonly LocString SkillArea = new("ui.skill.area", "Area");
    public static readonly LocString SkillCooldown = new("ui.skill.cooldown", "Cooldown");
    public static readonly LocString SkillEnergyCost = new("ui.skill.energy_cost", "Energy cost");
    public static readonly LocString SkillDuration = new("ui.skill.duration", "Duration");
    public static readonly LocString SkillCount = new("ui.skill.count", "Count");
    public static readonly LocString SkillPrimaryName = new("ui.skill.primary", "Primary Attack");
    public static readonly LocString SkillShiftName = new("ui.skill.shift", "Shift");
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
    public static readonly LocString XpLevel = new("ui.xp.level", "Lv {0}");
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
    public static readonly LocString VoidFreeze = new("ui.void.freeze", "Freeze");
    public static readonly LocString VoidClear = new("ui.void.clear", "Clear");
    public static readonly LocString VoidUltimateCharge = new("ui.void.ultimate_charge", "Ultimate Charged");
    public static readonly LocString VoidMagnet = new("ui.void.magnet", "Magnet");
    public static readonly LocString VoidSkyChest = new("ui.void.sky_chest", "Sky Chest");
    public static readonly LocString VoidFury = new("ui.void.fury", "Fury");
    public static readonly LocString VoidFreeShift = new("ui.void.free_shift", "Free Shift");
    public static readonly LocString VoidDoubleGold = new("ui.void.double_gold", "Double Gold");
    public static readonly LocString VoidFeast = new("ui.void.feast", "Feast");
    public static readonly LocString VoidShrink = new("ui.void.shrink", "Shrink");
    public static readonly LocString VoidDoubleBoss = new("ui.void.double_boss", "Double Boss");
    public static readonly LocString VoidSwift = new("ui.void.swift", "Swift");
    public static readonly LocString VoidGiants = new("ui.void.giants", "Giants");
    public static readonly LocString VoidNoHeal = new("ui.void.no_heal", "No Healing");
    public static readonly LocString VoidPromotion = new("ui.void.promotion", "Promotion");
    public static readonly LocString VoidRegen = new("ui.void.regen", "Regeneration");
    public static readonly LocString VoidMeteors = new("ui.void.meteors", "Meteor Shower");
    public static readonly LocString VoidTeleport = new("ui.void.teleport", "Teleport");
    public static readonly LocString VoidRoulette = new("ui.void.roulette", "Roulette");
    public static readonly LocString VoidRouletteCard = new("ui.void.roulette_card", "Roulette: {0}");
    public static readonly LocString MapBonusVoidEvents = new("ui.map.bonus_void_events", "Random events happen during the run. Some help you");
    public static readonly LocString MapDebuffVoidEvents = new("ui.map.debuff_void_events", "Others make the run harder");
    public static readonly LocString MapBonusSkyCards = new("ui.map.bonus_sky_cards", "Cards fall from the sky near you. Grab one to choose a card");
    public static readonly LocString MapDebuffSkyCardMonster = new("ui.map.debuff_sky_card_monster", "Monsters race for the card. The one that grabs it becomes a mini boss");
    public static readonly LocString MapRandomTitle = new("ui.map.random_title", "Random");
    public static readonly LocString MapRandom = new("ui.map.random", "Plays a random map. Gold earned is {0}");
    public static readonly LocString MapRandomReveal = new("ui.map.random_reveal", "Random: {0}");
    public static readonly LocString MapDebuffHeal = new("ui.map.debuff_heal", "Healing from cards and Meat is reduced by {0}");
    public static readonly LocString MapDebuffLoot = new("ui.map.debuff_loot", "Dropped loot vanishes after {0} if not collected");
    public static readonly LocString MapDebuffNight = new("ui.map.debuff_night", "It is always night");

    // Loja permanente
    public static readonly LocString ShopHeader = new("ui.shop.header", "Permanent Upgrades");
    public static readonly LocString ShopRefund = new("ui.shop.refund", "Refund All Upgrades");

    // Carregamento e Controles
    public static readonly LocString Loading = new("ui.loading.generic", "Loading...");
    public static readonly LocString LoadingEnter = new("ui.loading.enter", "Entering world...");
    public static readonly LocString LoadingWorld = new("ui.loading.world", "Generating world...");
    public static readonly LocString LoadingEntities = new("ui.loading.entities", "Loading entities...");
    public static readonly LocString LoadingShop = new("ui.loading.shop", "Reopening shop...");
    public static readonly LocString ControlsPressKey = new("ui.controls.press_key", "Press a key or mouse button.\nEsc cancels.");
    public static readonly LocString ControlsPressButton = new("ui.controls.press_button", "Press a controller button.\nEsc cancels.");

    // Resumo da run (tela reserva, criada por código quando a cena não tem a própria)
    public static readonly LocString SummaryVictory = new("ui.summary.victory", "Victory");
    public static readonly LocString SummaryDefeat = new("ui.summary.defeat", "Defeat");
    public static readonly LocString SummaryTime = new("ui.summary.time", "Time: {0}");
    public static readonly LocString SummaryBosses = new("ui.summary.bosses", "Bosses: {0} / {1}");
    public static readonly LocString SummaryContinue = new("ui.summary.continue", "Continue");

    // Tutor (docs/superpowers/specs/2026-12-09-tutor-design.md): falas curtas do líder da guild.
    public static readonly LocString TutorIntro = new("ui.tutor.intro", "These portal trips always make people queasy... You okay? Hi, I'm the Tutor. You can turn my tips off now, or put up with me explaining everything all run. Want the tips?");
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
    public static readonly LocString TutorSkip = new("ui.tutor.skip", "Press any key to skip ->");
}
