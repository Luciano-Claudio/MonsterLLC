# Mapas-desafio — Entrega 1 (Badlands, Dreadwood, Random, recarga 15%) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Badlands e Dreadwood começam a run com uma escolha de carta própria (9 cartas mega no Badlands, Stats no Dreadwood), cada mapa só com o seu preço, o card Random sorteia o mapa e paga +50% de gold, e as cartas de recarga caem para 15%/nível.

**Architecture:** `MapCatalog` continua a fonte única das regras do mapa (modificadores, oferta inicial, Random, gold) — funções puras testadas. Cartas ganham uma lista opcional de bônus (`CardDefinition.bonuses`) e um `exclusiveMap`; `CardBonuses.Recompute` soma os bônus e `CardRules` nunca oferece carta exclusiva fora da nova `OfferSource.MapStart`. `HeroCards` enfileira a oferta inicial uma vez por run, assim que a especialização se resolve.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity Localization (tabelas "UI Text" e "Content").

**Spec:** docs/superpowers/specs/2026-12-08-mapas-desafios-design.md

## Global Constraints

- Tudo que o jogador lê em EN + pt-BR: `UiStrings` → `L10nCodeStringsSync.Run()`; cartas → `L10nContentSync.Run()`; pt-BR via `StringTable` da tabela; depois `L10nSpreadsheet.Export()` e conferir a linha no `Traducao/textos-ptbr.csv` (o Export preserva o pt antigo do CSV — corrigir a linha à mão se ficar velha).
- Números redondos. Badlands: monstros e bosses +50% vida. Dreadwood: cura ×0,5, monstros e bosses +25% velocidade. The Void: sempre noite. Heartlands e Ashlands: nada (Ashlands ganha regra na entrega 2). Random: gold ×1,5 arredondado pra cima.
- `CardStat`/`OfferSource`: só ACRESCENTAR no fim (assets serializam o número).
- Assets e catálogo pelo Unity API (eval), com backup em `Temp/bak_mapas`. `Main_Menu.unity` tem edições do usuário (inclui o `Random_Card`): NÃO salvar nem commitar essa cena.
- Testar em Play sempre pelo Main_Menu. Suíte: `bash .superpowers/tools/edittests.sh` (3 BagTests conhecidos).
- Commits com caminhos explícitos e a linha `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push só com pergunta.

## Review Focus

1. Carta mega vazando em oferta normal (level up, baú, vendedor, Stat Item, reroll, `testAlwaysOfferCards`) — nunca pode aparecer fora do começo do Badlands. Teste em T4.
2. Reroll na oferta inicial: no Badlands só existem 3 cartas, o reroll abriria uma tela vazia — reroll desligado na `MapStart`. Teste em T4.
3. Oferta inicial aparecendo 2× (especialização escolhida + herói sem especialização, ou run nova na mesma sessão) — uma vez por run. Teste em T5 (regra pura).
4. Random "grudando": run escolhida depois de uma Random não pode continuar com +50% de gold. Teste em T3.
5. Gold pequeno no Random: 1 de gold vira 2 (pra cima), 0 continua 0. Teste em T1.

---

### Task 1: Regras do mapa no MapCatalog

**Files:**
- Modify: `Assets/Scripts/Core/WorldGeneration/MapCatalog.cs`
- Test: `Assets/Tests/EditMode/MapCatalogTests.cs`

**Interfaces:**
- Produces:
  - `public enum MapStartOffer { None, MegaUpgrades, Stats }` (mesmo arquivo)
  - `MapCatalog.StartOfferOf(string map) -> MapStartOffer` (Badlands → MegaUpgrades, Dreadwood → Stats, resto → None)
  - `MapCatalog.RandomMap = "Random"`, `MapCatalog.IsRandom(string key) -> bool`
  - `MapCatalog.PickRandom(float random01) -> string` (um dos 5 de `Maps`, Heartlands incluído; `random01` em [0,1))
  - `MapCatalog.RandomGoldFactor = 1.5f`, `MapCatalog.GoldFor(long gold, bool randomRun) -> long`
  - `ModifiersOf` novo (sem acumular)

- [ ] **Step 1: Reescrever os testes de modificadores e somar os novos**

Trocar `Badlands_makes_monsters_stronger_and_faster`, `Dreadwood_also_halves_healing`, `Ashlands_also_makes_loot_vanish_after_10s`, `The_Void_has_everything_and_is_always_night` e ajustar `Popup_text_lists_each_map_debuffs` por:

```csharp
[Test] public void Badlands_only_adds_monster_health()
{ var m = MapCatalog.ModifiersOf("Badlands");
  Assert.AreEqual(1.5f, m.monsterHealth); Assert.AreEqual(1f, m.monsterDamage); Assert.AreEqual(1f, m.monsterSpeed);
  Assert.AreEqual(1f, m.healMultiplier); Assert.AreEqual(0f, m.lootLifetime); Assert.IsFalse(m.alwaysNight); }
[Test] public void Dreadwood_halves_healing_and_speeds_monsters()
{ var m = MapCatalog.ModifiersOf("Dreadwood");
  Assert.AreEqual(0.5f, m.healMultiplier); Assert.AreEqual(1.25f, m.monsterSpeed); Assert.AreEqual(1f, m.monsterHealth); }
[Test] public void Ashlands_has_no_modifiers_yet()
{ var m = MapCatalog.ModifiersOf("Ashlands"); Assert.AreEqual(MapModifiers.None.monsterHealth, m.monsterHealth);
  Assert.AreEqual(0f, m.lootLifetime); Assert.AreEqual(1f, m.healMultiplier); }
[Test] public void The_Void_is_only_always_night()
{ var m = MapCatalog.ModifiersOf("TheVoid"); Assert.IsTrue(m.alwaysNight); Assert.AreEqual(1f, m.monsterHealth); Assert.AreEqual(1f, m.healMultiplier); }
[Test] public void Start_offer_per_map()
{ Assert.AreEqual(MapStartOffer.MegaUpgrades, MapCatalog.StartOfferOf("Badlands"));
  Assert.AreEqual(MapStartOffer.Stats, MapCatalog.StartOfferOf("Dreadwood"));
  Assert.AreEqual(MapStartOffer.None, MapCatalog.StartOfferOf("Heartlands"));
  Assert.AreEqual(MapStartOffer.None, MapCatalog.StartOfferOf(null)); }
[Test] public void Random_picks_each_of_the_5_maps()
{ Assert.AreEqual("Heartlands", MapCatalog.PickRandom(0f)); Assert.AreEqual("TheVoid", MapCatalog.PickRandom(0.999f));
  Assert.AreEqual("Dreadwood", MapCatalog.PickRandom(0.5f)); Assert.IsTrue(MapCatalog.IsRandom("Random")); Assert.IsFalse(MapCatalog.IsRandom("Badlands")); }
[Test] public void Random_gold_is_50_percent_more_rounded_up()
{ Assert.AreEqual(15, MapCatalog.GoldFor(10, true)); Assert.AreEqual(2, MapCatalog.GoldFor(1, true));
  Assert.AreEqual(0, MapCatalog.GoldFor(0, true)); Assert.AreEqual(10, MapCatalog.GoldFor(10, false)); }
```

- [ ] **Step 2: Rodar e ver falhar** — `command test run --mode editor --filter MapCatalogTests`. Expected: erro de compilação (`MapStartOffer`/`StartOfferOf`/`PickRandom`/`GoldFor` não existem).

- [ ] **Step 3: Implementar em `MapCatalog.cs`** — `ModifiersOf` por `switch` no nome (sem acumular tiers); atualizar o comentário do topo com as regras novas. `TierGroupOf("Random")` continua caindo em Heartlands (a run nunca guarda "Random" como mapa — ver T3).

- [ ] **Step 4: Rodar e ver passar** — mesmo comando. Expected: todos os MapCatalogTests PASS.

- [ ] **Step 5: Commit** — `git add` dos 2 arquivos; `feat(mapas): cada mapa com a sua regra, Random e gold`.

### Task 2: Popup dos mapas (vantagem + preço + Random)

**Files:**
- Modify: `Assets/Scripts/Core/WorldGeneration/MapCatalog.cs` (`DebuffLines` → também linhas de vantagem), `Assets/Scripts/Core/UI/PopupRichText.cs`, `Assets/Scripts/Core/Localization/UiStrings.cs`, `Assets/Scripts/UI/WorldCardHoverUI.cs`
- Modify (dados): tabela "UI Text" (EN + pt-BR), `Traducao/textos-ptbr.csv`
- Test: `Assets/Tests/EditMode/MapCatalogTests.cs`

**Interfaces:**
- Consumes: T1 (`StartOfferOf`, `IsRandom`, `RandomGoldFactor`)
- Produces: `MapCatalog.BonusLines(string map) -> List<DebuffLine>`; `PopupRichText.MapDebuffs` passa a mostrar "Bonus:" (cor segura) antes de "Debuffs:" (cor de perigo); `UiStrings.MapBonuses`, `MapBonusMegaCard`, `MapBonusStatCard`, `MapRandom`.

- [ ] **Step 1: Teste**

```csharp
[Test] public void Popup_lists_bonus_and_price()
{ Assert.AreEqual(1, MapCatalog.BonusLines("Badlands").Count); Assert.AreEqual(1, MapCatalog.DebuffLines("Badlands").Count);
  Assert.AreEqual(1, MapCatalog.BonusLines("Dreadwood").Count); Assert.AreEqual(2, MapCatalog.DebuffLines("Dreadwood").Count);
  Assert.AreEqual(0, MapCatalog.BonusLines("Heartlands").Count); Assert.AreEqual(0, MapCatalog.DebuffLines("Heartlands").Count);
  StringAssert.Contains("50%", MapCatalog.RandomText()); }
```

`MapCatalog.RandomText(Func<LocString,string> tr = null) -> string` = `MapRandom` formatado com "+50%".

- [ ] **Step 2: Ver falhar** (BonusLines/RandomText não existem).

- [ ] **Step 3: Implementar.** Textos EN (pt-BR entre parênteses, gravar na tabela):
  - `ui.map.bonuses` "Bonus:" ("Bônus:")
  - `ui.map.bonus_mega_card` "Start the run choosing 1 of 3 exclusive mega cards" ("Comece a run escolhendo 1 de 3 cartas mega exclusivas")
  - `ui.map.bonus_stat_card` "Start the run choosing a stat card" ("Comece a run escolhendo uma carta de atributo")
  - `ui.map.random` "Plays a random map. Gold earned is {0}" ("Joga um mapa sorteado. O gold ganho é {0}") com valor "+50%"
  - Debuffs reaproveitam as chaves existentes (`debuff_hp_and_damage` não serve para "só vida": criar `ui.map.debuff_hp` "Monsters and bosses have {0} HP" / "Monstros e bosses têm {0} de vida"; `debuff_speed` passa a valer para bosses também — trocar o texto EN para "Monsters and bosses are {0} faster" / "Monstros e bosses são {0} mais rápidos").
  - `WorldCardHoverUI`: se `MapCatalog.IsRandom(worldKey)`, título "Random" (pt "Aleatório", chave `ui.map.random_title`) e corpo `RandomText`.
  - Rodar `L10nCodeStringsSync.Run()`, gravar pt-BR, `L10nSpreadsheet.Export()`, conferir CSV.

- [ ] **Step 4: Ver passar** + `--filter MapCatalogTests`.

- [ ] **Step 5: Commit** — código + tabelas "UI Text" + CSV; `feat(mapas): popup com bônus, preço e Random`.

### Task 3: Run Random (sorteio, gold, aviso do mapa)

**Files:**
- Modify: `Assets/Scripts/Core/Save/RunState.cs` (`public bool randomMap;`), `Assets/Scripts/UI/MainMenuUI.cs` (`StartRun`), `Assets/Scripts/World/XpGemPool.cs` (gold), `Assets/Scripts/World/MapRun.cs`
- Create: `Assets/Scripts/UI/MapRevealUI.cs`
- Test: `Assets/Tests/EditMode/MapCatalogTests.cs`

**Interfaces:**
- Consumes: T1 (`IsRandom`, `PickRandom`, `GoldFor`)
- Produces: `MapCatalog.ResolveRunMap(string chosen, float random01, out bool random) -> string`; `MapRun.IsRandom -> bool` (lê `MainMenuUI.CurrentRun?.randomMap`).

- [ ] **Step 1: Teste**

```csharp
[Test] public void Resolving_run_map()
{ Assert.AreEqual("Badlands", MapCatalog.ResolveRunMap("Badlands", 0.9f, out bool r1)); Assert.IsFalse(r1, "mapa escolhido nunca é Random");
  Assert.AreEqual("Heartlands", MapCatalog.ResolveRunMap("Random", 0f, out bool r2)); Assert.IsTrue(r2);
  Assert.AreEqual("Heartlands", MapCatalog.ResolveRunMap(null, 0.5f, out bool r3)); Assert.IsFalse(r3); }
```

- [ ] **Step 2: Ver falhar.**

- [ ] **Step 3: Implementar.**
  - `StartRun`: `string map = MapCatalog.ResolveRunMap(chosen, Random.value, out bool random)`; cria a run com `map` e grava `CurrentRun.randomMap = random` (run nova = flag nova; RunCreation não muda).
  - `XpGemPool.Collect` (Gold/GoldBag): `long gold = MapCatalog.GoldFor(PermanentBonuses.ScaleGold(value), MapRun.IsRandom);`.
  - `MapRevealUI`: só em run Random, no começo da run mostra no topo central da tela "Random: <nome do mapa>" (pt "Aleatório: <nome>", chave `ui.map.random_reveal` "Random: {0}") por 3 s e some em 0,5 s. Canvas e `TextMeshProUGUI` criados por código (sem mexer em cena), fonte ChakraPetch com o material "ChakraPetch - Light Outline" (mesma do HUD); gatilho: evento de início de run que `HeroCards.HandleRunStart` já escuta.

- [ ] **Step 4: Ver passar** + Play: Main_Menu → herói → `Random_Card` 3×: mapa varia, aviso aparece, gold coletado = 1,5× (comparar `RunGold.Amount` com o valor da moeda). Depois uma run no Heartlands: gold normal.

- [ ] **Step 5: Commit** — `feat(mapas): card Random sorteia o mapa e paga +50% de gold`.

### Task 4: Cartas com vários bônus e oferta exclusiva

**Files:**
- Modify: `Assets/Scripts/Core/Cards/CardDefinition.cs`, `Assets/Scripts/Core/Cards/CardBonuses.cs`, `Assets/Scripts/Core/Cards/CardRules.cs`, `Assets/Scripts/Player/HeroCards.cs` (reroll)
- Test: `Assets/Tests/EditMode/CardRulesTests.cs`

**Interfaces:**
- Produces:
  - `[System.Serializable] public struct CardBonus { public CardAbility ability; public CardStat stat; public float value; }`
  - `CardDefinition.bonuses : CardBonus[]` (vazio = carta normal) e `CardDefinition.exclusiveMap : string` (vazio = qualquer oferta)
  - `OfferSource.MapStart` (no fim do enum); `OfferRules.map : string` e `OfferRules.mapStartOffer : MapStartOffer` (preenchidos em `HeroCards.Rules` a partir de `MainMenuUI.CurrentRun?.map`)
  - `CardRules.AllowsReroll(OfferSource source) -> bool` (false só para MapStart)

- [ ] **Step 1: Testes** (criar cartas com `ScriptableObject.CreateInstance`, como os testes atuais do arquivo)

```csharp
[Test] public void Multi_bonus_card_adds_every_bonus()
{ // mega: Primary Damage 1.5 (multiplica), Primary Cooldown 0.4, None HeroSize 0.3; nível 1
  // Expected: Get(Primary, Damage) == 1.5 (sem outras cartas, PermanentBonuses neutro); Get(Primary, Cooldown) == 0.6; Sum(None, HeroSize) == 0.3
  // e o stat "principal" da carta NÃO entra quando bonuses não está vazio
}
[Test] public void Exclusive_cards_never_in_normal_offers()
{ // pool: 1 mega (exclusiveMap "Badlands", Upgrade, heroId Barbarian) + upgrades normais
  // RollOffer com LevelUp, Chest, Vendor, StatItem (100 sorteios cada, rng fixo): nunca contém a mega
}
[Test] public void Badlands_start_offer_is_the_3_megas_of_the_hero()
{ // pool: 3 megas Barbarian + 3 megas Ranger (exclusiveMap Badlands) + normais; rules.mapStartOffer = MegaUpgrades, map "Badlands"
  // RollOffer(MapStart, heroId "Barbarian") == exatamente as 3 megas do Barbarian
}
[Test] public void Dreadwood_start_offer_is_3_stats()
{ // rules.mapStartOffer = Stats → 3 cartas, todas CardKind.Stat
}
[Test] public void No_reroll_on_map_start() { Assert.IsFalse(CardRules.AllowsReroll(OfferSource.MapStart)); Assert.IsTrue(CardRules.AllowsReroll(OfferSource.LevelUp)); }
```

Também garantir que `ApplyTestAlwaysOffer` pula carta com `exclusiveMap` em oferta que não seja MapStart.

- [ ] **Step 2: Ver falhar.**
- [ ] **Step 3: Implementar.** `Recompute`: se `bonuses.Length > 0`, para cada bônus: `Damage` multiplica `damageMultiplier[ability]` por `value^level`; o resto soma `value*level` em `additive`; ignora `stat/valuePerLevel/baseValue` da carta (mantém `healthPerLevel` e `levels`). `Collect`: pula `exclusiveMap` não vazio. Caso `MapStart` em `RollOfferCore`: MegaUpgrades → cartas com `exclusiveMap == rules.map` e herói certo (ignora `requiredTags`); Stats → `Collect` de Stat + `TakeRandom`. `HeroCards.RerollAvailable` também exige `CardRules.AllowsReroll(CurrentSource)`.
- [ ] **Step 4: Ver passar** (`--filter CardRulesTests`) e a suíte inteira.
- [ ] **Step 5: Commit** — `feat(cartas): cartas com vários bônus e oferta exclusiva do mapa`.

### Task 5: Oferta no começo da run

**Files:**
- Modify: `Assets/Scripts/Player/HeroCards.cs`
- Create: `Assets/Scripts/Core/Cards/MapStartOfferRules.cs`
- Test: `Assets/Tests/EditMode/MapStartOfferRulesTests.cs`

**Interfaces:**
- Consumes: T1 `StartOfferOf`, T4 `OfferSource.MapStart`
- Produces: `MapStartOfferRules.ShouldEnqueue(MapStartOffer offer, bool specSettled, bool alreadyGiven) -> bool`

- [ ] **Step 1: Teste**

```csharp
[Test] public void Enqueues_once_after_specialization()
{ Assert.IsFalse(MapStartOfferRules.ShouldEnqueue(MapStartOffer.Stats, specSettled: false, alreadyGiven: false), "espera a especialização");
  Assert.IsTrue(MapStartOfferRules.ShouldEnqueue(MapStartOffer.Stats, true, false));
  Assert.IsFalse(MapStartOfferRules.ShouldEnqueue(MapStartOffer.Stats, true, true), "uma vez por run");
  Assert.IsFalse(MapStartOfferRules.ShouldEnqueue(MapStartOffer.None, true, false)); }
```

- [ ] **Step 2: Ver falhar.**
- [ ] **Step 3: Implementar.** `HeroCards`: campo `mapStartGiven` zerado em `HandleRunStart`; checa em `Update` (barato: só enquanto `!mapStartGiven`) `ShouldEnqueue(MapCatalog.StartOfferOf(run.map), RunSpecialization.IsSettled, mapStartGiven)` → `EnqueueOffer(OfferSource.MapStart)` e marca dado. `IsSettled` cobre herói sem especialização (`NoneAvailable`).
- [ ] **Step 4: Ver passar** + Play: Dreadwood com Mage → depois da especialização abre 3 Stats; escolher; não reabre. Heartlands → nada.
- [ ] **Step 5: Commit** — `feat(mapas): Badlands e Dreadwood começam com uma escolha de carta`.

### Task 6: As 9 cartas mega do Badlands

**Files:**
- Create: `Assets/Settings/Cards/Upgrades/Badlands/badlands_<hero>_<ability>.asset` (9) + `.meta`
- Modify: `Assets/Resources/CardCatalog.asset`, tabelas "Content" (EN + pt-BR), `Traducao/textos-ptbr.csv`

**Interfaces:**
- Consumes: T4 (`bonuses`, `exclusiveMap`), T5 (oferta)

- [ ] **Step 1: Conferir o Shift do Barbarian** — ler `Barbarian.cs`: se o Shift não lê `Cards.Get(CardAbility.Shift, CardStat.Damage)` (nem soma dano), a mega do Shift do Barbarian fica sem o bônus de dano (spec). Registrar no ledger.
- [ ] **Step 2: Criar os 9 assets por eval** (`kind` Upgrade, `maxLevel` 1, `heroId`, `ability` da habilidade, `exclusiveMap` "Badlands", ícone provisório = o ícone da carta `<hero>_<ability>_cooldown`). Bônus (spec):

| id | bonuses |
|---|---|
| badlands_barbarian_primary | Primary Damage 1.5; Primary Cooldown 0.4; None HeroSize 0.3 |
| badlands_barbarian_shift | Shift Damage 1.5 (ver Step 1); Shift Cooldown 0.4; Shift AnimSpeed 0.3; None HeroSize 0.3 |
| badlands_barbarian_ultimate | Ultimate Damage 1.5; Ultimate Cooldown 0.4; Ultimate Area 0.3; Ultimate ProjectileCount 2; None HeroSize 0.3 |
| badlands_ranger_primary | Primary Damage 1.5; Primary Cooldown 0.4; Primary Area 0.3; Primary ProjectileCount 2 |
| badlands_ranger_shift | Shift Cooldown 0.4; Shift AnimSpeed 0.3 |
| badlands_ranger_ultimate | Ultimate Damage 1.5; Ultimate Cooldown 0.4; Ultimate Area 0.3 |
| badlands_mage_primary | Primary Damage 1.5; Primary Cooldown 0.4; Primary Area 0.3; Primary FlameDuration 1 |
| badlands_mage_shift | Shift Cooldown 0.4; Shift AnimSpeed 0.3 |
| badlands_mage_ultimate | Ultimate Damage 1.5; Ultimate Cooldown 0.4; Ultimate Area 0.3 |

  Nomes provisórios (o usuário renomeia pela planilha): EN "Badlands Swing/Fury/Wrath" etc. no padrão "Badlands <nome da habilidade do herói>", pt "<habilidade> das Badlands". Descrição = lista literal dos bônus, uma por linha (ex.: "+50% Swing damage\n-40% Swing cooldown\n+30% size"), sem `{0}`.
- [ ] **Step 3: Catálogo + textos** — somar os 9 no `CardCatalog`, `L10nContentSync.Run()`, pt-BR, Export, conferir CSV.
- [ ] **Step 4: Verificar** — suíte inteira; Play no Badlands com os 3 heróis: as 3 megas aparecem, sem reroll; pegar a do primário e conferir `HeroController.Cards.Get(Primary, Damage) == 1.5` e o efeito visível (tamanho no Barbarian); monstros com 1,5× vida; level up seguinte nunca mostra mega.
- [ ] **Step 5: Commit** — assets + metas + catálogo + Content + CSV; `feat(cartas): 9 cartas mega do Badlands`.

### Task 7: Recarga das cartas 15%

**Files:**
- Modify: os 9 `Assets/Settings/Cards/Upgrades/{barbarian,ranger,mage}_{primary,shift,ultimate}_cooldown.asset`

- [ ] **Step 1:** Por eval, `valuePerLevel` 0.2 → 0.15 (maxLevel continua 4); backup antes.
- [ ] **Step 2:** `CardText.NextLevelValue` de uma delas no nível 0 = "15%", no nível 3 = "15%" (próximo) e `CurrentValue` nível 4 = "60%".
- [ ] **Step 3:** Suíte inteira (só asset mudou: se a última suíte foi verde e nenhum teste lê esses assets, pode ir direto — regra do projeto).
- [ ] **Step 4: Commit** — `balance(cartas): recarga 15% por nível`.
