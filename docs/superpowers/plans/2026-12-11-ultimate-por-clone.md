# Ultimate por clone — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Usar a Ultimate solta um clone parado que faz a animação e o efeito da Ultimate; o herói não para.

**Architecture:** Reaproveita o clone da carta (`PetController` + `Clone_<Herói>` + `ICloneHero.CloneUltimate`). Um modo
novo "só Ultimate" no `PetController` nasce, toca o estado Ultimate uma vez e some. O `HeroController` troca
`UseUltimate()` por esse clone nos heróis que pedem (`UltimateByClone`). Regras puras de onde nascer e para onde mirar
ficam em `UltimateCloneRules` (Core, testável).

**Tech Stack:** Unity 6000.3, C#, NUnit (EditMode), evals do Unity CLI em Play.

**Spec:** `docs/superpowers/specs/2026-12-11-ultimate-por-clone-design.md`

## Global Constraints
- Tudo em pt-BR (comentários e textos).
- O herói **nunca** entra no estado de Ultimate nem para o primário por causa da Ultimate por clone.
- Rogue Bombardeiro fica como hoje (o herói faz a Ultimate). Heróis inativos (Paladin, Assassin, Gunslinger,
  Blood Mage) ficam como hoje (`UltimateByClone` padrão = false).
- O acerto do clone da Ultimate conta como Ultimate do herói: **sem** `CloneSource.Enter` (fonte nula), então
  `HeroDamage` atribui a `skill:2`, energia/abates/roubo de vida são do herói.
- Assets só pela API do Unity (evals); nunca editar YAML à mão.
- Números redondos.

## Review Focus
1. Ultimate usada no meio do primário: o primário continua e termina normalmente (nada de `isAttacking` mexido).
2. Herói morre com o clone da Ultimate em campo: o clone some (`DespawnClones`).
3. Herói sem `CompanionSummoner` ou sem prefab de clone: cai no `UseUltimate()` antigo, sem erro.
4. Druid na Coruja (Shift da Floresta) ou trocando de forma: continua sem poder usar a Ultimate.
5. Ultimate Automática (carta) com Auto Play desligado: o clone nasce e mira sem depender do scan do Auto Play.

---

### Task 1: Regras puras (`UltimateCloneRules`)

**Files:**
- Create: `Assets/Scripts/Core/Heroes/UltimateCloneRules.cs`
- Test: `Assets/Tests/EditMode/UltimateCloneRulesTests.cs`

**Interfaces:**
- Produces:
  - `public const float MaxDistance = 6f;` (até onde o clone de área pode nascer, a partir do herói)
  - `public const float SideOffset = 0.8f;` (clone ao lado do herói, na direção da mira)
  - `public const float Timeout = 5f;` (trava de segurança: some mesmo sem o evento de fim)
  - `public static Vector2 SpawnPoint(Vector2 hero, Vector2 aim, bool auto, bool area, IReadOnlyList<Vector2> enemies, float radius)`
  - `public static int NearestIndex(IReadOnlyList<Vector2> enemies, Vector2 from)` (-1 = nenhum)

- [ ] **Step 1: testes**
  - `Player_spawns_beside_hero_toward_aim`: `SpawnPoint((0,0), (1,0), auto:false, area:true, [(3,0),(3,1)], 4)` == `(0.8,0)`.
  - `Auto_area_spawns_on_biggest_group`: inimigos `[(1,0),(4,1),(4,1.5),(4.5,1)]`, raio 2, auto+área → `(4,1)`
    (3 juntos; empate = o mais perto do herói).
  - `Auto_area_ignores_group_beyond_max_distance`: inimigos `[(1,0),(9,0),(9,0.5),(9.5,0)]`, raio 2 → `(1,0)`.
  - `Auto_area_without_enemies_falls_back_beside_hero`: lista vazia → `(0.8,0)` com mira (1,0).
  - `Aimed_ult_never_moves_to_group`: auto + `area:false` → ao lado do herói.
  - `Zero_aim_uses_down`: mira (0,0) → `(0,-0.8)`.
  - `Nearest_index`: `[(5,0),(1,1),(-3,0)]` de (0,0) → 1; vazio → -1.
- [ ] **Step 2: rodar e ver falhar** (`edittest-filter.sh UltimateCloneRulesTests` → erro de compilação)
- [ ] **Step 3: implementar** (área+auto usa `AutoPlayRules.BestClusterIndex(enemies, hero, MaxDistance, radius)`)
- [ ] **Step 4: rodar e ver passar**
- [ ] **Step 5: commit** `feat(ult-clone): regras de onde o clone nasce`

### Task 2: Modo "só Ultimate" no clone

**Files:**
- Modify: `Assets/Scripts/Enemies/PetController.cs`
- Modify: `Assets/Scripts/Player/CompanionSummoner.cs`
- Modify: `Assets/Editor/CloneAnimatorBuilder.cs` (estado Ultimate com `speedParameter = "ActionSpeedMultiplier"`) e
  rodar `CloneAnimatorBuilder.BuildAll()` por eval.

**Interfaces:**
- Consumes: `UltimateCloneRules.Timeout`.
- Produces:
  - `PetController.InitUltimateClone(CloneSource source, Vector2 aim, EnemyController target, float animSpeed)`
  - `PetController.IsUltimateClone` (bool)
  - `CompanionSummoner.SpawnUltimateClone(Vector2 position, Vector2 aim, EnemyController target) : bool` (false =
    sem prefab; o herói cai no caminho antigo)
  - `HeroController.UltimateAnimSpeed` (public float = `AbilityAnimSpeedFactor(CardAbility.Ultimate)`) — criado aqui
    porque o summoner usa.

Comportamento:
- Clone da Ultimate: sem IA (não anda, não ataca, não usa Shift), sem `CloneCardEffects`, `facing = aim`.
- Quando sai do estado "Summon": `UltimateTrigger` uma vez.
- `AnimationCloneUltimateEvent`: chama `CloneUltimate(Source, this, alvo)` **sem** `CloneSource.Enter`; não mexe em
  `Source.Energy`.
- `AnimationAttackEndEvent` → `Disappear()`. Passou `Timeout` → `Disappear()`.
- Summoner: escolhe o prefab como o clone da carta (Druid urso = `clonePrefabFeral`), `StatSourceId = StatSource.Skill(2)`,
  guarda na lista de `DespawnClones`.

- [ ] **Step 1:** construtor: estado Ultimate com o parâmetro de velocidade; eval roda `BuildAll()`; conferir que os
  7 controllers `Clone_*` têm o estado Ultimate com `speedParameterActive`.
- [ ] **Step 2:** PetController + CompanionSummoner + `UltimateAnimSpeed`; compilar.
- [ ] **Step 3:** suíte do clone (`edittest-filter.sh CompanionRulesTests`) verde.
- [ ] **Step 4: commit** `feat(ult-clone): clone que só faz a Ultimate`

### Task 3: HeroController solta o clone

**Files:**
- Create: `Assets/Scripts/Player/Heroes/HeroController.UltimateClone.cs` (partial)
- Modify: `Assets/Scripts/Player/Heroes/HeroController.cs` (`TryUseUltimate`, `TryFreeUltimate`)
- Modify: `Assets/Scripts/Player/Heroes/HeroController.AutoPlay.cs` (`RunAutoPlayAbilities`: Ultimate por clone não espera
  o golpe acabar)

**Interfaces:**
- Consumes: `UltimateCloneRules.SpawnPoint/NearestIndex/MaxDistance`, `CompanionSummoner.SpawnUltimateClone`.
- Produces (virtuais para a Task 4):
  - `protected virtual bool UltimateByClone => false;`
  - `protected virtual bool UltimateCloneIsArea => true;`
  - `protected virtual float UltimateCloneAreaRadius => AutoPlayRules.UltCrowdRadius;`
  - `protected virtual bool CanCastUltimateClone() => true;`
  - `protected virtual void OnUltimateCloneCast() { }`

Comportamento:
- `TryUseUltimate`: se `UltimateByClone` e há summoner com prefab → checa `CanCastUltimateClone()` (não
  `CanUseUltimate()`, que trava em `isAttacking`), não lê/aplica mira no herói, solta o clone; energia, lockout e
  `GameEvents.UltimateUsed` como hoje.
- Mira do jogador: vetor do herói até o mouse no mundo (ou controle), calculado sem `ApplyAim`.
- Auto (Auto Play ou Ultimate Automática): scan próprio (`OverlapCircle` raio `MaxDistance`, monstros vivos),
  área → `SpawnPoint` no maior grupo; mirada → alvo = monstro mais perto.
- `TryFreeUltimate`: mesmo caminho, sem a trava de `isAttacking`.

- [ ] **Step 1:** implementar; compilar; suíte `AutoPlayRulesTests` verde.
- [ ] **Step 2: commit** `feat(ult-clone): herói solta o clone em vez de ultar`

### Task 4: Heróis

**Files:** `Barbarian.cs`, `Ranger.cs`, `Mage.cs`, `Druid.cs`, `Rogue.cs`, `Cleric.cs`

| Herói | `UltimateByClone` | `UltimateCloneIsArea` | raio | extra |
|---|---|---|---|---|
| Barbarian | true | true | padrão | `OnUltimateCloneCast`: `ultimateUseCount++` |
| Ranger | true | true | padrão | — |
| Mage | true | false | — | `OnUltimateCloneCast`: `ultimateUseCount++` |
| Druid | true | true | padrão | `CanCastUltimateClone` = `!isTransformImmune && !(isUsingSecondaryAbility && !isElkForm)` |
| Rogue | `!isBombardier` | false | — | — |
| Cleric | true | true | `PrayerRadius` | — |

- [ ] **Step 1:** overrides; compilar.
- [ ] **Step 2: commit** `feat(ult-clone): Ultimate por clone nos 6 heróis ativos`

### Task 5: Teste em jogo e fechamento

- [ ] **Step 1:** eval Play pelo Main_Menu, para cada herói/forma (Barbarian, Ranger, Mage, Druid Floresta e Urso,
  Rogue Sangramento e Bombardeiro, Cleric Penitência), com energia cheia e monstros perto:
  - jogador usa a Ultimate durante o primário → o herói **nunca** entra em `Ultimate`/`Prayer`/estado de ult; o
    primário termina; nasce 1 clone `Clone_*`; o dano da Ultimate aparece em `skill:2`; o clone some em ≤ 5 s.
  - Bombardeiro: herói entra no pulso como hoje, sem clone.
  - Auto Play ligado: clone de área nasce perto do maior grupo.
  - 0 erros no console.
- [ ] **Step 2:** suíte completa verde.
- [ ] **Step 3:** atualizar memória de status; commit.
