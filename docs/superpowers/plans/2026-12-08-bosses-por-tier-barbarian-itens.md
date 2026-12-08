# Bosses por tier, Barbarian, cooldown, itens raros, projéteis, Q e save — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** aplicar o pacote de feedback da alpha: 10 bosses sorteados a cada 2:30, mini bosses limitados, bosses mais rápidos com área isolada e enrage forte, Barbarian buffado, cooldown -20%/nível, ímã e congelar raros, projéteis visíveis, ultimate no Q e save que sobrevive à build no WebGL.

**Architecture:** regras puras e testáveis em `Assets/Scripts/Core/...` (sem MonoBehaviour), ligadas nos componentes que já existem (`DayTimer`, `WorldBossSpawnManager`, `WorldPopulationManager`, `EnemyController`, `Barbarian`, `XpGemPool`, `PermanentGold`). Assets (cartas, prefabs, RunSettings, inputactions) mudam pela API do Unity via `unity command script eval`, com backup.

**Tech Stack:** Unity 6000.3.8f1, URP 2D, Input System, A* Pathfinding (AIPath), Unity Localization, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-12-08-bosses-por-tier-barbarian-itens-design.md`

## Global Constraints

- Toda prosa (comentários novos, commits, relatos) em pt-BR.
- Números redondos; nunca valores quebrados.
- Assets/cenas/prefabs só pela API do Unity (`unity command script eval --caller plugin --skill unity-cli -- --file <cs> --timeout N`), com backup antes e `git diff` depois; nunca salvar cena com edições desconhecidas sem perguntar.
- Antes de `SaveAsPrefabAsset`: `git diff` do prefab, backup, `ImportAsset ForceUpdate`, conferir depois.
- Nunca `git stash`. Commits com caminhos explícitos, terminando com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Sem push sem perguntar.
- Compilar: `/c/Users/Luciano/AppData/Local/Unity/bin/unity.exe recompile --project-path "$PWD"`. Suíte: `bash .superpowers/tools/edittests.sh` (esperado: tudo verde fora os 3 BagTests conhecidos).
- Evals que criam objetos usam preview scene; limpar estáticos (domain reload OFF).
- Testar em Play sempre pelo Main_Menu.
- Textos novos de carta passam por `Tools/Localization/Sync Content Table` e a planilha é reexportada (`L10nSpreadsheet.Export()`).

Valores do spec (verbatim):
- Bosses: 10, um por tier 1–10, **a cada 150 s** fixos (1º aos 2:30, Divine God aos 25:00); tier 8 e 10 sem sorteio.
- Mini bosses: como hoje, **no máximo 2 vivos**; bosses não sorteados entram no sorteio; `MiniBossDamageFactor` **1,5 → 1**.
- Boss: velocidade base **+25%**; a mais de **10** do herói anda **2×**. Área isolada raio **4**, desliga a até **3** do herói.
- Enrage: velocidade a partir de **30 s**, **+10% / 15 s**, sem limite; dano a partir de **60 s**, **+25% / 15 s**, sem limite; velocidade de ataque a partir de **60 s**, **+10% / 15 s**, teto **2×**; tom avermelhado crescendo.
- Barbarian: vida **42 → 60**; Shift: **5% da vida máxima por inimigo** atingido por golpe direto, **até 5 inimigos por golpe**, sem terremoto/sangramento; sai `barbarian_primary_area`; entra upgrade Tamanho **+10%/nível até 10**; terremoto usa o tamanho total (`CardSizeFactor`).
- Cooldown: toda carta com `stat: Cooldown` → **0,2 por nível**; `perm_cooldown` → **0,2 por nível**.
- Ímã **0,05%**; Congelar **0,01%**, **5 s** (mini bosses incluídos), bosses **2,5 s**.
- Projéteis: por cima dos monstros, contorno `Danger` **magenta** piscando, rastro curto.
- Ultimate: teclado `<Keyboard>/q` no lugar de `<Mouse>/rightButton`.
- Save WebGL: `localStorage` com chaves `HeroShatter.profile` e `HeroShatter.prefs.<chave>`; migra o arquivo da build atual se o `localStorage` estiver vazio.

## Review Focus

1. Boss que nasce enquanto o anterior ainda vive (horário fixo): os dois têm enrage e multiplicadores próprios; o fim da partida continua sendo matar o Divine God.
2. Sorteio com um tier sem boss na lista (asset editado errado): a partida não trava; o espaço fica sem boss e a validação avisa.
3. Herói parado colado no boss: a horda continua chegando nele (desvio desligado a até 3 do herói).
4. Ímã pego com centenas de gemas no chão: sem travar (coleta espalhada pelos frames ou instantânea sem alocar por item).
5. Jogador que já tem progresso na build atual: primeira abertura com o conserto mantém ouro e loja (migração), e a segunda build não perde nada.

---

### Task 0: Badlands com espaço (monstros presos)

Pedido 2026-12-08: no mapa 2 (Badlands, grupo de tier 1 = Tier2-3 Desert) vários monstros ficam presos entre
objetos com collider e a água. Hoje a folga entre props é global (`WorldGenerationSettings.minPropSpacing = 1.5`)
e nenhum prop do deserto evita a borda da água (`avoidTerrainEdges = false`, só olha 1 célula).

**Files:**
- Create: `Assets/Scripts/Core/WorldGeneration/PropClearanceRules.cs`
- Modify: `Assets/Scripts/Core/WorldGeneration/WorldGenerationSettings.cs` (por grupo de tier: `colliderPropGapByGroup = {1.5, 4, 1.5, 1.5, 1.5}`, `colliderPropWaterClearanceByGroup = {0, 3, 0, 0, 0}`)
- Modify: `Assets/Scripts/World/Generation/ChunkTerrainGenerator.cs` (`TooCloseToPlacedProp` usa a folga do grupo para props com collider; checagem de anel de terreno proibido com o raio do grupo)
- Test: `PropClearanceRulesTests.cs`

**Interfaces:**
- Produces: `public static float PropClearanceRules.Gap(float[] byGroup, int group, float fallback)` e `public static bool PropClearanceRules.RingClear(int cx, int cy, int radius, System.Func<int,int,bool> isForbidden)` (verdadeiro se nenhuma célula a até `radius` (Chebyshev) é proibida; `radius = 0` só olha a própria célula).

- [ ] **Step 1: testes:** `Gap({1.5,4},1,1.5) == 4`; grupo fora do array → fallback; `RingClear` com água a 3 células e raio 3 → falso; a 4 células → verdadeiro; raio 0 ignora vizinhos.
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** Prop "com collider" = prefab com `Collider2D` em qualquer filho (cachear por `EnvironmentPropSO`). Props sem collider (vegetação, fogueira) mantêm a regra de hoje. A folga vale entre dois props quando pelo menos um tem collider. O anel usa os `forbiddenTerrains` do próprio prop (onde já está a água).
- [ ] **Step 4:** suíte verde. Play no Badlands pelo Main_Menu (2 seeds): screenshot mostrando corredores largos entre pedras e margem na água; Auto Play por 5 min com a telemetria de monstros presos (`ChaseProgress`/reposicionamento) comparada com uma partida antes da mudança.
- [ ] **Step 5: commit** `fix(badlands): mais espaço entre obstáculos e água`.

### Task 1: Sorteio de 1 boss por tier e cronograma de 150 s

**Files:**
- Create: `Assets/Scripts/Core/Run/BossDraw.cs`
- Modify: `Assets/Scripts/Core/Run/RunSettings.cs` (`Validate`, novo `DrawRunBosses`)
- Modify: `Assets/Scripts/DayCycle/DayTimer.cs` (`StartRun`)
- Modify: `Assets/Scripts/World/WorldBossSpawnManager.cs` (`SpawnDueBosses` usa a lista da partida)
- Modify asset: `Assets/Resources/RunSettings.asset` (`bossIntervalSeconds: 150`)
- Test: `Assets/Tests/EditMode/BossDrawTests.cs`, atualizar `RunScheduleTests.cs`

**Interfaces:**
- Produces: `public static int[] BossDraw.PickPerTier(int[] tiers, System.Func<int, int> randomBelow)` — recebe o tier de cada item de `bossOrder`, devolve 10 índices (tier 1..10, em ordem) para `bossOrder`; `-1` se o tier não tem boss. `randomBelow(n)` devolve 0..n-1.
- Produces: `public List<BossDefinitionSO> RunSettings.DrawRunBosses(System.Func<int,int> randomBelow)` (nulos onde o tier não tem boss).
- Produces: `public IReadOnlyList<BossDefinitionSO> DayTimer.RunBosses` (lista sorteada da partida) e `public IReadOnlyList<BossDefinitionSO> DayTimer.UndrawnBosses` (os não sorteados, usados na Task 2).

- [ ] **Step 1: testes que falham** (`BossDrawTests`)

```csharp
[Test] public void UmPorTierEmOrdem() {
    int[] tiers = {1,1,1,2,2,2,3,3,3,4,4,4,5,5,5,6,6,6,7,7,8,9,9,9,10};
    var idx = BossDraw.PickPerTier(tiers, n => 0);
    Assert.AreEqual(10, idx.Length);
    for (int t = 1; t <= 10; t++) Assert.AreEqual(t, tiers[idx[t-1]]);
}
[Test] public void SorteiaDentroDoTier() {
    int[] tiers = {1,1,1,2,2,2,3,3,3,4,4,4,5,5,5,6,6,6,7,7,8,9,9,9,10};
    var idx = BossDraw.PickPerTier(tiers, n => n - 1);
    Assert.AreEqual(2, idx[0]); Assert.AreEqual(19, idx[6]); Assert.AreEqual(20, idx[7]); Assert.AreEqual(24, idx[9]);
}
[Test] public void TierSemBossViraMenosUm() {
    var idx = BossDraw.PickPerTier(new[] {1, 10}, n => 0);
    Assert.AreEqual(0, idx[0]); Assert.AreEqual(-1, idx[1]); Assert.AreEqual(1, idx[9]);
}
```
E em `RunScheduleTests`: com 10 tiers `{1..10}` e `bossIntervalSeconds = 150`, `BossSpawnSecond(0) == 150`, `BossSpawnSecond(9) == 1500`, `FinalBossSecond == 1500`, `SlotsDueBy(299) == 1`, `SlotsDueBy(300) == 2`.

- [ ] **Step 2:** rodar a suíte; os novos falham (BossDraw não existe).
- [ ] **Step 3: implementar.** `DayTimer.StartRun` sorteia com `UnityEngine.Random.Range(0, n)`, guarda `RunBosses`/`UndrawnBosses` e monta `Schedule = new RunSchedule(tiersDaListaSorteada, Settings)` (tier 0 onde for nulo). `WorldBossSpawnManager.SpawnDueBosses` lê `timer.RunBosses[spawnedSlots]` em vez de `Settings.bossOrder`. `Validate`: avisa se algum tier 1–10 não tem boss ou se nenhum tier 10 existe; remove "esperado 25" e "último espaço". `BossSignTimelineUI` já usa o `Schedule`: conferir que mostra os 10 sinais certos. Atualizar os comentários de cabeçalho ("1 boss por minuto") desses arquivos.
- [ ] **Step 4:** asset `RunSettings.asset` → `bossIntervalSeconds = 150` pela API (SerializedObject). Rodar a suíte: verde.
- [ ] **Step 5: commit** `feat(bosses): 1 boss sorteado por tier a cada 2:30`.

### Task 2: Mini bosses — no máximo 2 vivos, bosses não sorteados, dano 1×

**Files:**
- Modify: `Assets/Scripts/Core/AI/MiniBossRules.cs` (`CanSpawn`)
- Modify: `Assets/Scripts/Core/AI/MonsterScaling.cs` (`MiniBossDamageFactor = 1f`)
- Modify: `Assets/Scripts/World/WorldPopulationManager.cs` (`UpdateMiniBosses`, pool da partida)
- Test: `MiniBossRulesTests.cs`, `MonsterScalingTests.cs`

**Interfaces:**
- Consumes: `DayTimer.UndrawnBosses` (Task 1).
- Produces: `public const int MiniBossRules.MaxAlive = 2;` `public static bool MiniBossRules.CanSpawn(int alive) => alive < MaxAlive;`

- [ ] **Step 1: testes:** `CanSpawn(0)`, `CanSpawn(1)` verdadeiros, `CanSpawn(2)` falso; `MonsterScaling.TargetDamage(3, MonsterKind.MiniBoss, 1f) == TierDamage[3]`.
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** Em `UpdateMiniBosses`, quando chega a hora e `!CanSpawn(aliveMiniBosses.Count)`, **retorna sem avançar o intervalo** (o próximo espera). O sorteio passa a usar uma lista da partida de entradas `(GameObject prefab, int tier)` = `spawnSettings.miniBossRoster` + `DayTimer.UndrawnBosses` (montada no reset da horda). Bosses entram pelo mesmo `PrepareMiniBoss` (tira `isBoss`). Tier 10 nunca entra. Atualizar o comentário "Nasce mesmo com outro vivo (quem não mata, acumula)".
- [ ] **Step 4:** suíte verde. **Play (Main_Menu):** forçar via eval um boss de cada tipo especial como mini boss (Mother Slime, Dark_Channeler, Dragon) e conferir que nasce, anda, ataca, morre e solta loot de mini boss sem erro no console. Anotar no commit qualquer um que precise ser excluído do sorteio.
- [ ] **Step 5: commit** `feat(mini-boss): no máximo 2 vivos e bosses não sorteados no sorteio`.

### Task 3: Boss mais rápido e enrage sem limite

**Files:**
- Create: `Assets/Scripts/Core/AI/BossSpeedRules.cs`
- Modify: `Assets/Scripts/Core/Run/RunSchedule.cs` (enrage)
- Modify: `Assets/Scripts/Core/Run/RunSettings.cs` + asset (valores novos do enrage)
- Modify: `Assets/Scripts/Enemies/EnemyController.cs` (`SetRunMultipliers` com velocidade de ataque e tom de enrage)
- Modify: `Assets/Scripts/World/WorldBossSpawnManager.cs` (`ApplyRunMultipliers`)
- Test: `BossSpeedRulesTests.cs`, `RunScheduleTests.cs`

**Interfaces:**
- Produces: `public static float BossSpeedRules.Multiplier(float distanceToHero) => 1.25f * (distanceToHero > 10f ? 2f : 1f);`
- Produces em `RunSchedule`: `float EnrageSpeedMultiplier(float aliveSeconds)`, `float EnrageDamageMultiplier(float aliveSeconds)`, `float EnrageAttackSpeedMultiplier(float aliveSeconds)` (teto 2), `float EnrageTint01(float aliveSeconds)` (0 antes de 30 s, sobe até 1 em 120 s).
- Produces: `public void EnemyController.SetRunMultipliers(float speed, float damage, float attackSpeed = 1f)` e `public void EnemyController.SetEnrageTint(float amount01)`.

- [ ] **Step 1: testes** (degraus inteiros de 15 s):
  - `EnrageSpeedMultiplier(29) == 1`, `(30) == 1.1f`, `(45) == 1.2f`, `(300)` ≈ `1 + 0.1f*19`.
  - `EnrageDamageMultiplier(59) == 1`, `(60) == 1.25f`, `(75) == 1.5f`.
  - `EnrageAttackSpeedMultiplier(59) == 1`, `(60) == 1.1f`, `(600) == 2f`.
  - `BossSpeedRules.Multiplier(5) == 1.25f`, `(11) == 2.5f`.
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** Campos em `RunSettings` (`enrageSpeedAfter = 30`, `enrageSpeedStepPercent = 10`, `enrageDamageAfter = 60`, `enrageDamageStepPercent = 25`, `enrageAttackSpeedAfter = 60`, `enrageAttackSpeedStepPercent = 10`, `enrageAttackSpeedMax = 2`, `enrageStepSeconds = 15`), removendo os antigos que ficarem sem uso. O multiplicador de velocidade de ataque reduz o cooldown entre ataques e acelera o `animator.speed` só durante o ataque, sem passar de 2×. `ApplyRunMultipliers`: `speed = BossSpeedRules.Multiplier(dist) * EnrageSpeed * noite`. O tom avermelhado usa a cor base do sprite (mesmo caminho do `BaseSpriteColor`/`JuiceRules`), sem contorno novo. Mini bosses não usam enrage.
- [ ] **Step 4:** suíte verde; Play: boss vivo por 2 min fica visivelmente vermelho e mais rápido, ataques não "pulam" animação.
- [ ] **Step 5: commit** `feat(bosses): mais rápidos e enrage sem limite`.

### Task 4: Área isolada do boss (monstros contornam)

**Files:**
- Create: `Assets/Scripts/Core/AI/BossAvoidanceRules.cs`
- Create: `Assets/Scripts/Enemies/BossAvoidanceZones.cs` (registro estático das posições de boss/mini boss vivos)
- Modify: `Assets/Scripts/Enemies/EnemyController.cs` (`MoveInDirection`, só comuns e fora da rota completa)
- Test: `BossAvoidanceRulesTests.cs`

**Interfaces:**
- Produces: `public static Vector2 BossAvoidanceRules.Steer(Vector2 position, Vector2 desired, Vector2 hero, Vector2 zoneCenter, float zoneRadius = 4f, float heroDisableRadius = 3f)` — devolve direção normalizada.
- Produces: `public static class BossAvoidanceZones { public static void Register(Transform t); public static void Unregister(Transform t); public static int Count; public static Vector2 Get(int i); public static void Clear(); }` (sem alocação por frame; `Clear` no início da partida).

- [ ] **Step 1: testes:**
  - Longe da zona (posição a 10 da zona, indo reto): devolve `desired`.
  - Indo reto para o centro da zona a 5 de distância: o resultado tem componente tangente (ângulo com `desired` > 30°) e não aponta para dentro.
  - Dentro da zona (a 2 do centro): aponta para fora (`Dot(result, position - center) > 0`).
  - Herói a 2 da posição, dentro da zona: devolve `desired` (desvio desligado).
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** Bosses/mini bosses se registram ao nascer e saem ao morrer/destruir. Em `MoveInDirection`, para monstro não boss e não mini boss, quando não está em rota completa, aplicar `Steer` para cada zona antes de calcular o destino. Testar contra parede: se o monstro não avança (ChaseProgress), a rota completa de hoje assume.
- [ ] **Step 4:** suíte verde; Play: com boss vivo e horda densa, fica um vão visível em volta do boss; herói encostado no boss continua cercado; nenhum monstro preso.
- [ ] **Step 5: commit** `feat(ia): monstros contornam a área do boss`.

### Task 5: Barbarian — vida 60, cura no Shift, tamanho e terremoto

**Files:**
- Create: `Assets/Scripts/Core/Cards/ShiftHealRules.cs`
- Modify: `Assets/Scripts/Player/Heroes/Barbarian.cs` (laço de alvos do golpe; linha do `crack.Initialize` usa `HeroController.CardSizeFactor`)
- Modify assets: `Assets/Prefabs/Heros/Barbarian/Barbarian.prefab` (`health`/`maxHealth` 60), `Assets/Resources/CardCatalog.asset` (tira `barbarian_primary_area`, põe a carta nova)
- Create asset: `Assets/Settings/Cards/Upgrades/Barbarian/barbarian_size.asset` (`kind: Upgrade`, `heroId: Barbarian`, `ability: None`, `stat: HeroSize`, `valuePerLevel: 0.1`, `maxLevel: 10`, título "Giant's Build", descrição "+{0} Size (body, swing and Ground Crack)", ícone do `barbarian_ultimate_area`)
- Delete asset: `barbarian_primary_area.asset`
- Test: `ShiftHealRulesTests.cs`

**Interfaces:**
- Produces: `public const float ShiftHealRules.PercentPerEnemy = 0.05f; public const int ShiftHealRules.MaxEnemies = 5; public static float ShiftHealRules.Amount(float maxHealth, int enemiesHit)`.

- [ ] **Step 1: testes:** `Amount(60, 0) == 0`, `Amount(60, 1) == 3`, `Amount(60, 5) == 15`, `Amount(60, 12) == 15`.
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** No golpe (`AnimationAttackHitEvent`, laço de `hitTargets`), se `secondaryAbilityRemaining > 0`: `Heal(ShiftHealRules.Amount(EffectiveMaxHealth, hitTargets.Count))`. Nada no Ground Crack nem no Bleeding. Fenda: trocar `HeroController.CardAttackSizeFactor` por `HeroController.CardSizeFactor` na chamada de `crack.Initialize` (o eco do impacto continua com o tamanho próprio). Conferir que `CardSizeFactor` soma a carta nova (ability `None` + `HeroSize`) e que o corpo do herói cresce com ela (`HeroStateCardEffects`). Prefab e catálogo pela API, com backup.
- [ ] **Step 4:** suíte verde; Play com Barbarian: 60 de vida; no Shift a vida sobe ao acertar monstros e não sobe com a fenda; comprar Size da loja e a carta nova aumenta a fenda.
- [ ] **Step 5: commit** `feat(barbarian): vida 60, cura no Shift e upgrade de tamanho`.

### Task 6: Cooldown -20% por nível

**Files:**
- Modify assets: toda `CardDefinition` com `stat: Cooldown` (`valuePerLevel: 0.2`); `perm_cooldown` (`valuePerLevel: 0.2`, descrição "...by 20% per level (up to 60%).")
- Test: testes existentes que fixem os valores antigos (buscar `0.1f`/`0.05f` de cooldown em `Assets/Tests/EditMode`).

- [ ] **Step 1:** eval que lista e altera (com backup) todas as cartas com `stat == CardStat.Cooldown` e o `perm_cooldown`; imprime antes/depois.
- [ ] **Step 2:** sync de conteúdo e reexport da planilha (descrição do perm mudou).
- [ ] **Step 3:** suíte verde (ajustar testes que dependiam dos valores antigos).
- [ ] **Step 4: commit** `balance(cooldown): -20% por nível nas cartas e na loja`.

### Task 7: Ímã e Congelar

**Files:**
- Modify: `Assets/Scripts/Core/Run/LootDropRules.cs` (`LootKind.Magnet`, `LootKind.Freeze` no FIM do enum; chances)
- Modify: `Assets/Scripts/Core/Run/RunSettings.cs` + asset (`magnetDropChance = 0.0005f`, `freezeDropChance = 0.0001f`, prefabs, `freezeSeconds = 5`, `freezeBossSeconds = 2.5f`)
- Modify: `Assets/Scripts/World/XpGemPool.cs` (spawn/coleta dos dois; `CollectAll`)
- Modify: `Assets/Scripts/Enemies/EnemyController.cs` (sorteio do drop na morte, junto do ouro/carne)
- Create prefabs: `Assets/Prefabs/Loot/Magnet.prefab`, `Assets/Prefabs/Loot/Freeze.prefab` (cópias do prefab de moeda com sprite do ícone `perm_magnet` e do Frostbite Charm)
- Test: `LootDropRulesTests.cs`

**Interfaces:**
- Produces: `public static bool LootDropRules.RollsMagnet(double roll, float chance = 0.0005f)`, `RollsFreeze(double roll, float chance = 0.0001f)`, `public static float LootDropRules.FreezeSeconds(bool isBoss, float seconds = 5f) => isBoss ? seconds * 0.5f : seconds;`
- Produces: `public void XpGemPool.CollectAll()` (puxa todo loot ativo para o herói pelo mesmo caminho do ímã de hoje).

- [ ] **Step 1: testes:** `RollsMagnet(0.0004)` verdadeiro, `(0.0005)` falso; `RollsFreeze(0.00009)` verdadeiro, `(0.0001)` falso; `FreezeSeconds(false) == 5`, `FreezeSeconds(true) == 2.5f`.
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** Na coleta: Ímã → `CollectAll()`; Congelar → `StatusEffectType.Ice` em todos os monstros vivos (comuns, mini bosses: 5 s; bosses: 2,5 s), pelo mesmo `ApplyStatusEffect` da Frostbite. Ímã e Congelar não entram em `CountOf`/ouro/XP. Os dois com contorno piscando dourado (`OutlineKind.MiniBoss`) para se destacarem no chão. Som: reaproveitar o de coleta de item raro existente.
- [ ] **Step 4:** suíte verde; Play: forçar o drop via eval e conferir as duas coletas. Ler a telemetria de uma partida (abates por partida) e anotar no commit quantos de cada aparecem em média.
- [ ] **Step 5: commit** `feat(loot): ímã e congelar raros`.

### Task 8: Projéteis visíveis

**Files:**
- Modify: `Assets/Scripts/Core/Visual/OutlineRules.cs` (`OutlineKind.Danger`, magenta `new Color(1f, 0.2f, 1f, 1f)`)
- Create: `Assets/Scripts/Enemies/DangerVisuals.cs` (aplica ordem de desenho, contorno e rastro num objeto)
- Modify: `EnemyProjectile.cs`, `GoblinSapperBomb.cs`, `SpiderWebProjectile.cs`, `RatPeopleThrowProjectile.cs`, `GroundTargetHazard.cs` (chamar `DangerVisuals.Apply` ao ativar; área no chão só contorno, sem rastro)
- Test: `OutlineRulesTests` (cor e pulso do Danger)

**Interfaces:**
- Produces: `public static class DangerVisuals { public const int SortingOrderAboveMonsters = 1000; public static void Apply(GameObject go, bool trail); }`

- [ ] **Step 1: teste:** `OutlineRules.ColorFor(OutlineKind.Danger)` é magenta e `Pulses(Danger)` verdadeiro.
- [ ] **Step 2:** rodar; falha.
- [ ] **Step 3: implementar.** `Apply`: todos os `SpriteRenderer` do objeto vão para `sortingOrder = SortingOrderAboveMonsters` na mesma camada; `SpriteOutline.Apply(renderer, OutlineKind.Danger)`; com `trail`, adiciona (uma vez, reaproveitando no pool) um `TrailRenderer` de 0,15 s, largura do sprite → 0, magenta com alfa 0,6, material sprite padrão. Conferir antes qual camada/ordem os monstros usam para o número ficar acima de todos.
- [ ] **Step 4:** suíte verde; Play: screenshot com horda densa e ranged atirando, projéteis aparecem por cima, piscando e com rastro.
- [ ] **Step 5: commit** `feat(visual): projéteis de monstro visíveis`.

### Task 9: Ultimate no Q

**Files:**
- Modify: `Assets/PlayerControls.inputactions` (binding `076c64cb-8026-40eb-a400-96027cca8da4`: `<Mouse>/rightButton` → `<Keyboard>/q`)
- Regenerar: `Assets/PlayerControls.cs` (gerado pelo importador; reimportar o `.inputactions` pela API, não editar à mão)
- Conferir: `Assets/Scripts/Core/Input/KeyIconRules.cs`, textos de controles/tutorial que citem o botão direito

- [ ] **Step 1:** editar o path no `.inputactions`, `AssetDatabase.ImportAsset(..., ForceUpdate)` e conferir que `PlayerControls.cs` mudou para `<Keyboard>/q`.
- [ ] **Step 2:** teste: `KeyIconRules.Resolve("<Keyboard>/q", "Q")` devolve `SmallKey` com texto "Q" (adicionar se não existir).
- [ ] **Step 3:** suíte verde; Play: Q solta a ultimate; o HUD mostra "Q"; "Restaurar padrão" nos controles volta para Q.
- [ ] **Step 4: commit** `feat(input): ultimate no Q`.

### Task 10: Save que sobrevive à build (WebGL)

**Files:**
- Create: `Assets/Plugins/WebGL/HeroShatterStorage.jslib` (`HS_Get`, `HS_Set`, `HS_Delete` em `localStorage`)
- Create: `Assets/Scripts/Core/Save/KeyValueStore.cs` (WebGL: `[DllImport("__Internal")]`; fora dele: arquivo/PlayerPrefs de hoje)
- Create: `Assets/Scripts/Core/Save/SaveMigrationRules.cs`
- Modify: `PermanentGold.cs` (ler/gravar o perfil pelo `KeyValueStore`), e os usuários de `PlayerPrefs`: `AudioVolumeSettings.cs`, `DisplaySettings.cs`, `PlayerControlsFactory.cs`, `LanguageSelector.cs`, `UITheme.cs`
- Test: `SaveMigrationRulesTests.cs`

**Interfaces:**
- Produces: `public static class KeyValueStore { string GetString(string key, string fallback); void SetString(string key, string value); void Delete(string key); }` com prefixo `HeroShatter.` no WebGL.
- Produces: `public static string SaveMigrationRules.Choose(string fromStore, string fromLegacyFile)` — devolve `fromStore` se não vazio; senão `fromLegacyFile`; senão `null`.

- [ ] **Step 1: testes:** `Choose("a","b") == "a"`, `Choose("", "b") == "b"`, `Choose(null, null) == null`.
- [ ] **Step 2:** rodar; falham.
- [ ] **Step 3: implementar.** Perfil: no WebGL, chave `HeroShatter.profile`; na primeira leitura, `Choose(store, arquivoAtual)` e, se veio do arquivo, grava no store. PlayerPrefs: trocar `PlayerPrefs.GetX/SetX` por `KeyValueStore` com chave `HeroShatter.prefs.<chave antiga>` (no WebGL); no PC/Editor nada muda. Os testes de `PermanentGold` que usam `overridePath` continuam valendo.
- [ ] **Step 4:** suíte verde. Build WebGL local (ou o fluxo de build do projeto), abrir, comprar algo na loja, gerar outra build com outro nome de pasta, abrir: o progresso continua.
- [ ] **Step 5: commit** `fix(save): progresso sobrevive a builds novas no navegador`.

### Task 11: Versão no canto do menu

**Files:**
- Create: `Assets/Scripts/UI/VersionLabelUI.cs` (escreve `Application.version` num TMP)
- Modify cena: `Assets/Scenes/Main_Menu.unity` (texto no canto inferior direito, fonte ChakraPetch com contorno claro; pela API, com backup; NÃO rodar o restyle do menu)
- Modify: `ProjectSettings/ProjectSettings.asset` (`bundleVersion: 0.2`; texto "Alpha 0.2", decidido pelo usuário em 2026-12-08)

- [ ] **Step 1:** componente + objeto na cena; o texto mostra "Alpha " + `Application.version` → "Alpha 0.2".
- [ ] **Step 2:** screenshot do Main_Menu em preview scene: legível, sem cobrir botões.
- [ ] **Step 3: commit** `feat(menu): versão no canto inferior direito`. A cada build nova, subir o `bundleVersion`.

### Task 12: Fechamento

- [ ] Sync de conteúdo e reexport da planilha (cartas novas/alteradas).
- [ ] Suíte completa verde.
- [ ] Play pelo Main_Menu com Barbarian até o boss do tier 3 (2:30, 5:00, 7:30): bosses sorteados, mini bosses ≤ 2, vão em volta do boss, enrage visível, projéteis visíveis, Q.
- [ ] Atualizar a memória do projeto e relatar ao usuário; perguntar antes de qualquer push.
