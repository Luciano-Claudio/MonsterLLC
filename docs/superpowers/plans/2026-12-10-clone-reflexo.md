# Clone = reflexo do herói — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** o Clone (carta `item_clone`) vira o reflexo do herói naquele momento: mesmas contas de dano, cartas, especialização,
velocidades, ultimate (energia própria começando em 0) e Shift ofensivo — continuando a ser um pet com a cara do herói.

**Architecture:** o clone continua um `PetController` (prefabs `Clone_*` da leva 1). Cada ação dele (golpe, ult, Shift,
efeitos de carta) é pedida ao herói dono pela interface `ICloneHero`, que roda o MESMO código do herói com origem/direção
do clone. Um objeto `CloneSource` (estado do clone: energia, Shift, Avatar, relógios) fica "ativo" durante cada ação
(`HeroDamage.EnterSource`) e é carregado pelos projéteis; o `HeroDamage.Direct` marca o acerto com a fonte, e assim as
cartas sabem que o acerto é do clone (energia e abates para o clone, nada de estado próprio do herói).

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode (`bash .superpowers/tools/edittest-filter.sh <filtro>`,
suíte `bash .superpowers/tools/edittests.sh`), evals `bash .superpowers/tools/eval.sh`.

**Spec:** `docs/superpowers/specs/2026-12-10-clone-reflexo-design.md`

## Global Constraints

- Tudo em pt-BR (comentários, textos provisórios); nunca `git stash`; commit com caminhos explícitos; Co-Authored-By no fim.
- Duração do clone: **8 s no nível 1, +2 s por nível → 16 s no nível 5**. Recarga: **40 s no nível 1, −1 s por nível → 36 s no 5**.
- Clone: translúcido (alfa 0,6), invulnerável, sem pets/armas do herói, sem coleta (ímã/raio/ouro/XP), sem clone do clone.
- Energia do clone começa em **0**; máximo = o do herói com os mesmos multiplicadores de carga necessária.
- Shift do clone só para Shift ofensivo: **Barbarian (Fúria) e Druid Feral (Rugido)**; nunca camuflagem, teleporte, Coruja.
- Cartas que dependem de **vida** usam a **vida do herói** (máxima e atual) — `HeroDamage.BuildSelf` já lê o herói; não mudar.
- Cartas "ao tomar dano" disparam sozinhas no clone pela recarga da carta: Espinhos `thornCooldown` (0,5 s), Adrenalina
  `adrenalineCooldown` (20 s).
- Acertos do clone **não** mexem em estado próprio do herói: roubo de vida, Fever, Predator's Focus, Crowd Breaker,
  Relentless Casting, contadores "a cada N ataques", energia do herói por acerto.
- Tudo do clone para na pausa (`GameplayGate.IsActive`); nenhum estático vaza entre runs (domain reload desligado:
  zerar em `CardRunState.Reset`/`[RuntimeInitializeOnLoadMethod]`).
- Sem arte nova: animações do clone pelo `CloneAnimatorBuilder` (clipes do herói).
- Números redondos.

## Review Focus

1. Clone some (tempo acabou) com projétil dele ainda voando ou poça no chão → o projétil termina normalmente, o abate
   não dá erro e não credita energia a um clone destruído (Task 2 testa `CloneSource.Alive`/crédito nulo).
2. Herói morre / run acaba com clone vivo → `HeroDamage.CurrentSource` volta a nulo e nada do clone sobra na próxima run
   (Task 2 testa o reset do escopo).
3. Acerto do clone nunca cura o herói, nunca reduz o Shift do herói e nunca enche a energia do herói por acerto
   (Task 2 testa `HitAffectsHeroSelf(source)`).
4. Jogo pausado → energia, Shift, Avatar e relógios das cartas do clone não andam (Task 6 testa `CloneCardTimers`
   com dt = 0).
5. Druid troca de forma com o clone vivo → o clone usa a ult/Shift da forma em que nasceu (Task 4 testa
   `CloneRules.UsesShift`/forma guardada no `CloneSource`).

---

### Task 1: Duração e recarga novas

**Files:**
- Modify: `Assets/Scripts/Core/Heroes/CompanionRules.cs` (`CloneCooldown`, `CloneDuration` vira função), `Assets/Scripts/Core/Cards/CardText.cs`,
  `Assets/Scripts/Player/CompanionSummoner.cs`, `Assets/Settings/Cards/Items/V0.3/item_clone.asset` (descrição), tabela Content (EN + pt-BR)
- Test: `Assets/Tests/EditMode/CompanionRulesTests.cs`, `Assets/Tests/EditMode/CardTextTests.cs`

**Interfaces:**
- Produces: `CompanionRules.CloneCooldown(int level) -> float` (0 se level ≤ 0), `CompanionRules.CloneDuration(int level) -> float` (0 se level ≤ 0).

- [ ] **Step 1: testes que falham** — em `CompanionRulesTests` trocar `Clone_cooldown_by_level` por:
  `Assert.AreEqual(40f, CloneCooldown(1)); Assert.AreEqual(36f, CloneCooldown(5)); Assert.AreEqual(36f, CloneCooldown(9)); Assert.AreEqual(0f, CloneCooldown(0));`
  e `Clone_duration_by_level`: `8f@1, 10f@2, 16f@5, 16f@9, 0f@0`. Em `CardTextTests`: `Clone_text_is_cooldown` → "40",
  `Clone_next_level_is_cooldown` → "39".
- [ ] **Step 2:** `edittest-filter.sh Clone_` → falha (valores antigos / não compila).
- [ ] **Step 3:** `CloneCooldown(l) = l<=0 ? 0 : 41 - min(l,5)`; `CloneDuration(l) = l<=0 ? 0 : 6 + 2*min(l,5)`;
  `CompanionSummoner` usa `CloneDuration(nível)` no `Lifetime`. Descrição EN: "Every {0}s, a smoke clone of you appears
  for 8s (+2s per level) with your attacks, cards and Ultimate / +{1} max HP"; `L10nContentSync.Run()` e pt-BR provisório
  "A cada {0}s, um clone de fumaça seu aparece por 8s (+2s por nível) com seus ataques, cartas e Ultimate / +{1} de vida máx.";
  exportar a planilha (`L10nSpreadsheet.Export`).
- [ ] **Step 4:** `edittest-filter.sh Clone_` e `edittest-filter.sh L10n` verdes.
- [ ] **Step 5:** commit `feat(clone): dura 8→16 s e volta a cada 40→36 s`.

### Task 2: Fonte do acerto (herói ou clone)

**Files:**
- Create: `Assets/Scripts/Player/Cards/CloneSource.cs`
- Modify: `Assets/Scripts/Player/HeroDamage.cs` (`HeroHit.source`, escopo, `BuildSelf`), `Assets/Scripts/Player/Cards/HitCardEffects.cs`,
  `Assets/Scripts/Enemies/EnemyController.cs` (último acertador + crédito do abate),
  `HeroProjectile.cs`, `RangerArrow.cs`, `RangerKnife.cs`, `MageFireball.cs`, `MageAttackHitbox.cs`, `Heroes/Vine.cs`,
  `Assets/Scripts/Player/Cards/CardRunStateReset.cs`
- Test: `Assets/Tests/EditMode/CloneSourceTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class CloneSource` com `PetController Pet`, `bool Alive => Pet != null && !Pet.IsDead`,
    `bool Feral` (forma ao nascer), `float Energy`, `float EnergyMax`, `float ShiftRemaining`, `float AvatarScale = 1`,
    `void AddKillEnergy(int energyValue)` (mesma conta de `HeroController.HandleEnemyKilled`: × `UltimateEnergyMultiplier`
    × `EnergyGainMultiplier` × `CardKillEnergyFactor` do herói, respeitando a janela pós-ult do clone; ignora se `!Alive`),
    `void AddEnergyPercent(float percent)`.
  - `HeroDamage.CurrentSource` (CloneSource, nulo = herói), `HeroDamage.EnterSource(CloneSource s) -> SourceScope`
    (struct `IDisposable` que restaura a fonte anterior), `HeroHit.source`.
  - `CloneSourceRules.HitAffectsHeroSelf(CloneSource source) -> bool` (`source == null`).
  - Projéteis: guardam `HeroDamage.CurrentSource` no `Launch` e chamam `Direct` dentro de `EnterSource(guardada)`.
  - `EnemyController.LastHitSource` (setado no `Direct`); no abate, `LastHitSource?.AddKillEnergy(energyReward)`.
    O herói continua ganhando energia de todos os abates, como hoje com os pets.

- [ ] **Step 1: testes que falham** (`CloneSourceTests`):
  - `Scope_restores_previous_source`: `using (EnterSource(a)) { using (EnterSource(b)) Assert.AreSame(b, CurrentSource); Assert.AreSame(a, CurrentSource); } Assert.IsNull(CurrentSource);`
  - `Hero_hit_affects_hero_self`: `Assert.IsTrue(HitAffectsHeroSelf(null)); Assert.IsFalse(HitAffectsHeroSelf(new CloneSource()));`
  - `Dead_clone_gets_no_energy`: `var s = new CloneSource { EnergyMax = 100 }; s.AddKillEnergy(10); Assert.AreEqual(0f, s.Energy);` (sem Pet = não vivo).
  - `Energy_percent_caps_at_max`: com `CloneSource.ForTests(alive: true, max: 100)`: `AddEnergyPercent(60)` duas vezes → `100`.
- [ ] **Step 2:** `edittest-filter.sh CloneSource` → não compila.
- [ ] **Step 3:** implementar; em `BuildSelf`, `avatar = (CurrentSource != null ? CurrentSource.AvatarScale : CardRunState.AvatarScale) > 1f`;
  em `HitCardEffects.HandleHit`, os ramos de roubo de vida, Fever, Relentless Casting, Crowd Breaker e Predator's Focus
  só rodam se `HitAffectsHeroSelf(hit.source)`; `CardRunStateReset` zera `HeroDamage.CurrentSource`.
- [ ] **Step 4:** `edittest-filter.sh CloneSource` verde; suíte inteira verde (o herói não pode mudar em nada).
- [ ] **Step 5:** commit `feat(clone): acerto sabe se veio do herói ou do clone`.

### Task 3: Golpe do clone = golpe do herói (com velocidades do herói)

**Files:**
- Delete: `Assets/Scripts/Player/ICloneRangedAttack.cs` → Create: `Assets/Scripts/Player/ICloneHero.cs`
- Modify: `PetController.cs` (modo clone), `CompanionSummoner.cs`, `Barbarian.cs`, `Druid.cs`, `Ranger.cs`, `Mage.cs`
- Test: `Assets/Tests/EditMode/CompanionRulesTests.cs`

**Interfaces:**
- Consumes: Task 2 (`CloneSource`, `EnterSource`).
- Produces:
  - `public interface ICloneHero { void CloneAttack(CloneSource s, EnemyController target); void CloneUltimate(CloneSource s, EnemyController target); bool CloneShift(CloneSource s); }`
    (`CloneShift` devolve se usou; Task 5).
  - `PetController.CloneSource Source` (não nulo = modo clone): recarga do ataque = recarga do primário do herói agora,
    `ActionSpeedMultiplier` do herói no Animator, velocidade = `ownerHero.CurrentMoveSpeed`; no quadro do acerto chama
    `ICloneHero.CloneAttack` dentro de `EnterSource(Source)` (corpo a corpo também — sem os hitboxes próprios).
  - `CompanionRules.CloneAttackInterval(float heroCooldownSeconds) -> float` (= o do herói, piso 0,1 s).
  - Barbarian: extrair a aplicação do golpe de `AnimationAttackHitEvent` para `ApplyPrimaryHits(Vector2 origin, Vector2 facing)`
    (mesmo dano/`Direct`/knockback/sangramento/rachadura); Druid: idem para a garra (`ApplyClawHits`) e as vinhas
    (`EnemiesNear` + `SpawnVinesOn`, já existe); Ranger: `FireCloneArrow` passa a disparar a **mesma quantidade de flechas**
    do primário (formação `ArrowFormation`); Mage: `CloneFlameBurst` (já existe).
  - Remover `Barbarian.ApplyCompanionHit` para o clone (a Arma Desperta continua usando).
  - Tamanho do clone a cada quadro = `hero.BaseScale × CardSizeFactor ÷ CardRunState.AvatarScale × Source.AvatarScale`
    (segue Colossus/Titan do herói, mas o Avatar é o do clone — resolve o "clone 4× nascendo no Avatar do herói").
    `CompanionRules.CloneScale(float heroScale, float heroAvatar, float cloneAvatar) -> float`;
    teste `Clone_scale_ignores_hero_avatar`: `AreEqual(1f, CloneScale(4f, 4f, 1f)); AreEqual(8f, CloneScale(2f, 1f, 4f));`.

- [ ] **Step 1: teste que falha:** `Clone_attack_interval_follows_hero`: `AreEqual(0.8f, CloneAttackInterval(0.8f)); AreEqual(0.1f, CloneAttackInterval(0f));`
- [ ] **Step 2:** filtro `Clone_attack` → não compila.
- [ ] **Step 3:** implementar; ligar `CompanionSummoner` para criar o `CloneSource` (Feral = `druid.IsFeral` ao nascer,
  `EnergyMax` do herói) e passar ao pet; o clone deixa de usar `heroDamageShare`/`attackRange` fixos (alcance = o do Auto Play
  do herói: `AutoPlayPrimaryRange`, exposto como `public float ClonePrimaryRange`).
- [ ] **Step 4:** filtro verde + suíte inteira verde.
- [ ] **Step 5:** commit `feat(clone): golpe, projéteis e velocidades do herói`.

### Task 4: Energia e ultimate do clone

**Files:**
- Modify: `Assets/Editor/CloneAnimatorBuilder.cs` (estado `Ultimate` + trigger `UltimateTrigger`; evento do impacto da ult do
  herói → `AnimationCloneUltimateEvent`), `PetController.cs`, `CompanionRules.cs`, `Barbarian.cs`, `Ranger.cs`, `Mage.cs`, `Druid.cs`,
  clones regerados (`Tools/Cards/Build Clone Animators`)
- Test: `CompanionRulesTests.cs`

**Interfaces:**
- Consumes: Tasks 2–3.
- Produces:
  - `CompanionRules.CloneReadyToUlt(float energy, float max, bool hasTarget) -> bool` (`max > 0 && energy >= max && hasTarget`).
  - `CompanionRules.UsesShift(bool barbarian, bool feral) -> bool` (Task 5 usa).
  - Clone cheio → `AttackTrigger` não, `UltimateTrigger` sim; no evento, `CloneUltimate` dentro de `EnterSource`; energia volta a 0.
  - Clipes da ult no builder (prefixo → evento do impacto): Barbarian `ultimate_` → `AnimationUltimateLandEvent`;
    Ranger `ultimate_` → 1º `AnimationThrowKnife_*`; Mage `ultimate_` → `AnimationUltimateLaunchEvent`;
    Druid Floresta `ult_leaves_` → `AnimationLeavesSpellEvent`; Feral `elk_headbutt_` → `AnimationElkHeadbuttHitEvent`
    (conferir os nomes reais dos clipes no controller e ledgerar se diferirem).
  - Ult a partir do clone (mesma conta de dano do herói, sem contadores de uso do herói como "a cada 5 usos"):
    Barbarian `FireUltimateVolley(origin, reserve, count)` + pouso sísmico na origem; Ranger 8 facas `LaunchKnife(origin, …)`
    nas 8 direções; Mage `SpawnUltimateFireball(origin, dir, …)`; Druid Floresta folhas (igual ao herói, tela inteira);
    Feral: área da Cabeçada na frente do clone (raio do hitbox do herói) + `SpawnUltimateGroundCrack(origin)`.

- [ ] **Step 1: testes que falham:** `Clone_ult_needs_full_energy_and_target` (`false@(99,100,true)`, `true@(100,100,true)`,
  `false@(100,100,false)`, `false@(0,0,true)`); `Clone_shift_only_offensive` (`true@(barbarian:true,feral:false)`,
  `true@(false,true)`, `false@(false,false)`).
- [ ] **Step 2:** filtro `Clone_` → não compila.
- [ ] **Step 3:** implementar (extrair origem como parâmetro nos métodos acima, herói passa `transform.position`).
- [ ] **Step 4:** filtro verde + suíte inteira verde.
- [ ] **Step 5:** commit `feat(clone): energia própria e ultimate do herói`.

### Task 5: Shift ofensivo do clone (+ cartas de Shift)

**Files:**
- Modify: `Barbarian.cs` (Fúria do clone: `CloneSource.ShiftRemaining`, bônus da Fúria nos golpes do clone),
  `Druid.cs` (Rugido em volta do clone: `RoarPullAndStun(origin)`, bônus/veneno do Rugido nos golpes do clone),
  `HeroStateCardEffects.cs` (extrair `SpiritLinkAt(Vector2 center, CloneSource source)`; energia vai para a fonte),
  `PetController.cs`
- Test: `CompanionRulesTests.cs`

**Interfaces:**
- Consumes: Tasks 2–4 (`UsesShift`, `ICloneHero.CloneShift`).
- Produces: recarga do Shift do clone = `secondaryAbilityCooldownDuration` × multiplicadores atuais do herói;
  decisão = `AutoPlayRules.BarbarianWantsFury` / `DruidWantsRoar` contando monstros em volta do clone.
  `CompanionRules.CloneShiftReady(float sinceLast, float cooldown) -> bool` (`cooldown > 0 && sinceLast >= cooldown`).

- [ ] **Step 1: teste que falha:** `Clone_shift_waits_cooldown` (`false@(4,5)`, `true@(5,5)`, `false@(9,0)`).
- [ ] **Step 2:** filtro → não compila.
- [ ] **Step 3:** implementar; Spirit Link do herói passa a chamar `SpiritLinkAt(hero.position, null)` (energia do herói).
- [ ] **Step 4:** filtro + suíte verdes.
- [ ] **Step 5:** commit `feat(clone): Fúria e Rugido no clone`.

### Task 6: Cartas em volta do clone (relógio próprio)

**Files:**
- Create: `Assets/Scripts/Core/Cards/CloneCardTimers.cs` (relógios puros), `Assets/Scripts/Player/Cards/CloneCardEffects.cs`
  (componente no clone)
- Modify: `HeroStateCardEffects.cs` — extrair, com centro/estado como parâmetro e o herói chamando com os dele:
  `CinderHaloBurn(OrbitingEffects orbit, …)`, `MeteorStrikes(Vector2 center)`, `PullAround` (já existe),
  `DropFlamePatch(Vector2 at)`, `FireThorns(Vector2 center, int level)` (dano = % da vida máxima do **herói**),
  `AdrenalineShock(Vector2 center)`; Avatar do clone escala `Pet.transform` e põe o dourado no sprite do clone
- Test: `Assets/Tests/EditMode/CloneCardTimersTests.cs`

**Interfaces:**
- Consumes: Tasks 2–5.
- Produces: `public sealed class CloneCardTimers { float Meteor, Avatar, AvatarElapsed=-1, Abyss, Thorns, Adrenaline, TrailDistance; }`
  e `public static bool CloneCardTimers.Due(ref float timer, float dt, float interval)` (soma dt; se ≥ interval e interval > 0,
  zera e devolve true). Começam em 0 quando o clone nasce.

- [ ] **Step 1: testes que falham:**
  `Thorns_fire_every_half_second` (0,3+0,3 → 1 disparo; mais 0,3 → nenhum; mais 0,2 → 1);
  `Adrenaline_every_20s` (19,9 → nenhum; +0,1 → 1);
  `Paused_dt_zero_never_fires` (`Due(ref t, 0f, 0.5f)` 100× → nenhum);
  `Zero_interval_never_fires`.
- [ ] **Step 2:** filtro `CloneCardTimers` → não compila.
- [ ] **Step 3:** implementar; `CloneCardEffects.Update` (com `GameplayGate`) roda Cinder Halo, Meteoros, Abismo, Rastro,
  Avatar, Espinhos e Adrenalina em volta do clone, cada um só se o herói tem a carta, tudo dentro de `EnterSource`.
- [ ] **Step 4:** filtro + suíte verdes.
- [ ] **Step 5:** commit `feat(clone): cartas em volta do clone, Espinhos e Adrenalina sozinhos`.

### Task 7: Teste no jogo e textos

**Files:**
- Modify: `.superpowers/tools/evals/cards-smoke.cs` (local), prefabs `Clone_*` (se o builder pedir)

- [ ] **Step 1:** suíte inteira verde.
- [ ] **Step 2:** Play a partir do Main_Menu (auto tick antes) com `cards-smoke.cs`, um herói por vez, com Clone nv 5 +
  cartas de energia por abate (Soul Furnace) + Cinder Halo + Thornwake + Avatar: conferir no log
  "clone ultou", espinhos e chamas em volta do clone, clone some em 16 s, energia do herói não sobe por acerto do clone,
  zero erros, nada sobra no menu. Screenshot de cada herói.
- [ ] **Step 3:** commit dos ajustes de prefab/clipes que surgirem `fix(clone): ajustes do teste no jogo`.
