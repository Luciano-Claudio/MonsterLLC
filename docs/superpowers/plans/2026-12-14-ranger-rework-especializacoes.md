# Ranger — rework das especializações: plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: superpowers:executing-plans (execução nativa) ou
> superpowers:subagent-driven-development. Passos com caixinha (`- [ ]`).

**Objetivo:** Crimson Arrow vira "acumula e explode" (sangramento em pilhas + Sangria que estoura e cura) e
Beastmaster vira "comandante" (marca, Rugido pelo assobio, Matilha de lobos), cada um com cor própria e sem a
Camuflagem.

**Arquitetura:** números numa classe pura `RangerSpecRules` (EditMode). Peças genéricas pequenas e testáveis nos
sistemas que já existem: pilhas próprias e "estourar" no `StatusEffectController`/`DotStackRules`, tingimento
externo no `JuiceRules`/`EnemyController`, raio de isca no `HeroDecoys`, alvo marcado no `PetTargetRules`. O
`Ranger.cs` liga tudo por spec. Lobo e clone do Beastmaster montados por scripts de Editor no molde do
`CloneAnimatorBuilder`. Cartas, etiquetas e textos por eval na API do Unity, nunca YAML à mão.

**Stack:** Unity 6000.3.8f1 (domain reload OFF), C#, NUnit EditMode, ferramentas em `.superpowers/tools/`
(`rc.sh`, `edittest-filter.sh <Classe>`, `edittests.sh`, `play-from-menu.sh`).

**Spec:** `docs/superpowers/specs/2026-12-14-ranger-rework-especializacoes-design.md`

## Restrições globais

- Conversa em pt-BR; textos do jogo em EN + pt-BR, pt-BR revisado pelo usuário em `Traducao/textos-ptbr.csv`.
- Ids `ranger_crimson_arrow` e `ranger_beastmaster` **não mudam**.
- Valores de carta redondos e por nível (tabela da spec).
- Cura sempre em % da vida máxima (orb = 1%, teto 20 orbs por Sangria).
- Branch `rebalanceamento`. Commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  Nunca `git stash`. Nunca commitar edições do usuário: monster prefabs/anims, `Clone_Rogue*`, `Rogue.prefab`,
  `Goblin_King.prefab`, `ChakraPetch*`, `RunSettings.asset`, a posição no `Slug.prefab`.
- Prefab/controller: backup em `.superpowers/backup/` e `git diff` antes e depois de salvar por eval.
- Evals com objeto criado: `NewPreviewScene` (nunca na cena aberta). Evals em Play: perfil de teste
  (`PermanentGold.UseFileForTests`) e limpar estáticos no fim (`HeroDecoys.Clear`, `RangerMark.Clear`).
- `testAlwaysOfferCards` vazio antes de qualquer merge/push/build. Perguntar antes de cada push/merge.
- Suíte completa só quando código mudou; Play só na Task 8.

## Foco da revisão

1. Trocar de spec no meio da run: sem marca/tinta presa nos monstros, sem lobos sobrando, sem pilha máxima de 5 no
   Beastmaster, `HeroDecoys` sem o urso registrado.
2. Monstro morrendo durante a Sangria (estouro mata) e orb chegando com o Ranger morto: sem exceção, sem cura.
3. Boss ou mini boss nunca provocados pelo urso (isca `commonsOnly`) e marca em boss: o urso pode ir nele (marca
   ganha da prioridade de boss).
4. Blight Crucible (cartas gerais de DoT) com o Crimson: pilhas = **maior** entre as do Crimson e as da carta; o
   multiplicador de dano da carta continua valendo.
5. Clone da carta Clone e clone da Ultimate do Crimson: as flechas e facas do clone também aplicam as pilhas.

---

### Task 1: Regras puras do Ranger + CardStats

**Arquivos:**
- Criar `Assets/Scripts/Core/Heroes/RangerSpecRules.cs` e `Assets/Tests/EditMode/RangerSpecRulesTests.cs`
- Modificar `Assets/Scripts/Core/Cards/CardDefinition.cs`: acrescentar **no fim** de `CardStat`:
  `BleedStacks, SangriaHeal, WolfCount, MarkDamage`.

**Interfaces produzidas (`RangerSpecRules`):**
- `const string CrimsonId = "ranger_crimson_arrow", BeastmasterId = "ranger_beastmaster"`
- `const float CrimsonHitShare = 0.4f, BleedSeconds = 4f, BleedPerSecondOfHit = 1f; const int CrimsonPierce = 2`
- `const int BaseBleedStacks = 5, MaxOrbs = 20; const float OrbHealFraction = 0.01f, SangriaCooldown = 8f`
- `const float MarkSeconds = 5f, MarkBonus = 0.5f, RoarRadius = 5f, RoarSeconds = 4f, RoarCooldown = 10f`
- `const int BaseWolves = 3; const float WolfSeconds = 10f, WolfShare = 0.5f`
- `int BleedStacks(float cardSum)` = 5 + nível (carta vale 1/nível)
- `float OrbHeal(float cardSum)` = 0,01 + cartas (carta vale 0,01/nível)
- `int Orbs(int detonated)` = `min(detonated, 20)`
- `int Wolves(float cardSum)` = 3 + nível
- `float MarkMultiplier(float cardSum)` = 1 + 0,5 + cartas (carta vale 0,2/nível)
- `float DetonateDamage(float dps, float remaining)` = `dps × max(0, remaining)`

- [ ] **Step 1: testes (vermelho):** `BleedStacks(0)=5`, `(5)=10`; `OrbHeal(0)=0.01`, `(0.03f)=0.04`;
  `Orbs(7)=7`, `(35)=20`; `Wolves(0)=3`, `(3)=6`; `MarkMultiplier(0)=1.5`, `(1f)=2.5`;
  `DetonateDamage(10,2.5f)=25`, `(10,-1)=0`.
- [ ] **Step 2:** `rc.sh` → falha por símbolos ausentes.
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh RangerSpecRulesTests` → verde.
- [ ] **Step 5:** commit `feat(ranger): regras das especializações novas`.

### Task 2: Peças genéricas (pilhas próprias, estouro, tinta, raio de isca, alvo marcado)

**Arquivos:** `Core/Cards/DotStackRules.cs`, `Core/StatusEffectController.cs`, `Core/Visual/JuiceRules.cs`,
`Enemies/EnemyController.cs`, `Core/Heroes/HeroDecoys.cs`, `Core/Heroes/PetTargetRules.cs`,
`Enemies/PetController.cs`, `Core/Heroes/AutoPlayRules.cs` + os testes existentes de cada um
(`DotStackRulesTests`, `JuiceRulesTests`, `HeroDecoysTests`, `PetTargetRulesTests`, `AutoPlayRulesTests`).

**Interfaces produzidas:**
- `DotStackRules.RemainingDamage(List<StatusStack> stacks, StatusEffectType type) -> float` (Σ dps × remaining
  do tipo) e `DotStackRules.RemoveType(List<StatusStack>, StatusEffectType)`.
- `StatusEffectController.ApplyStatusEffect(StatusEffectType type, float duration, float dps, int ownMaxStacks)`:
  igual ao atual, com `maxStacks = max(ownMaxStacks, DotModifiers.MaxStacks)` quando é DoT de herói.
- `StatusEffectController.Detonate(StatusEffectType type) -> float`: devolve `RemainingDamage`, remove as pilhas e
  atualiza o visual. Quem chama aplica o dano.
- `JuiceRules.BaseColor(Color original, bool frozen, float enrage01, Color? extra)`: multiplica `extra` por cima.
  `EnemyController.ExternalTint` (`Color?`, público) entra em `BaseSpriteColor()`.
- `HeroDecoys.Register(Transform decoy, bool commonsOnly = false, float radius = 0f)`; `PickNearest` ignora isca
  com `radius > 0` mais longe que o raio.
- `PetTargetCandidate.marked` (bool). `PetTargetRules.Pick`: marcado vivo e no raio ganha de tudo, inclusive boss.
- `RangerMark` (static, `Core/Heroes/RangerMark.cs`): `Current` (EnemyController), `Set(EnemyController, float
  seconds)`, `IsMarked(EnemyController)`, `Clear()`; ao trocar/expirar, limpa o `ExternalTint` do antigo.
  `PetController` preenche `marked` e multiplica o golpe no marcado por `RangerMark.DamageMultiplier` (o Ranger
  ajusta com `MarkMultiplier`).
- `AutoPlayRules.RangerWantsSangria(int bleeding, float healthFraction)` = `bleeding >= 8 || (healthFraction <
  0.5f && bleeding >= 1)`; `AutoPlayRules.RangerWantsRoar(int near, bool bearAlive)` = `!bearAlive || near >= 3`.
  `RangerWantsCamouflage` sai (e o teste dela).

- [ ] **Step 1: testes (vermelho):**
  - `RemainingDamage`: 2 pilhas de Bleeding (dps 10 rem 2; dps 5 rem 1) + 1 Fire → 25; `RemoveType` deixa só Fire.
  - `Apply` com `maxStacks = 5`: 6 aplicações → 5 pilhas.
  - `BaseColor(white, false, 0, amber)` = amber; `(white, false, 0, null)` = white.
  - `HeroDecoys`: isca de raio 5 a 6 de distância → `PickNearest` null; a 4 → a isca.
  - `PetTargetRules.Pick`: marcado comum longe + boss perto → marcado; marcado fora do raio → boss.
  - `RangerWantsSangria(8,1)=true`, `(3,0.4f)=true`, `(3,0.9f)=false`, `(0,0.1f)=false`;
    `RangerWantsRoar(0,false)=true`, `(3,true)=true`, `(2,true)=false`.
- [ ] **Step 2:** `rc.sh`; testes falham.
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh` em cada classe de teste tocada → verde.
- [ ] **Step 5:** commit `feat(core): pilhas próprias, estouro de DoT, tinta externa, isca com raio e alvo marcado`.

### Task 3: Crimson Arrow — flechas, pilhas e Sangria

**Arquivos:** `Player/Heroes/Ranger.cs`, `Player/RangerArrow.cs`, `Player/RangerKnife.cs`.

- `ApplySpecialization`: guarda `isCrimson`/`isBeastmaster`. Crimson: `arrowBleedChancePercent = 100`.
- Crimson: `ArrowReserve` × `CrimsonHitShare`; sangramento por segundo = `BleedPerSecondOfHit` × dano da flecha
  (já com o 0,4); duração `BleedSeconds`; aplicar com `ApplyStatusEffect(Bleeding, 4, dps, BleedStacks(...))`
  (`RangerArrow` e `RangerKnife` recebem `int bleedStacks` no `Launch`). Flecha atravessa `CrimsonPierce` monstros.
- Ao chegar na pilha máxima: `ExternalTint` vermelho pulsando (o pulso pode ser `FlashStatus(Bleeding, 0.3f,
  vermelho)` a cada nova pilha no máximo — decidir pelo mais simples que se veja).
- Flecha carmesim + rastro vermelho: cor no `SpriteRenderer` da flecha e cor do rastro da etapa 4.
- **Shift (Sangria)**, `UseSecondaryAbility` no Crimson: sem animação, `isUsingSecondaryAbility = false` no mesmo
  quadro. Monstros vivos na tela com Bleeding (`CameraBounds`/`Physics2D.OverlapArea` da tela): `Detonate`, dano
  aplicado com `StatSource.Skill(1)`, clarão vermelho (`LightFlashPool.Flash`), 1 `BloodOrb` por monstro até
  `Orbs(n)`; cada orb cura `OrbHeal × EffectiveMaxHealth` e pisca "Heal" no Ranger. Sem nenhum sangrando: não
  arma a recarga (não chamar o caminho de recarga). Recarga base `SangriaCooldown`.
- `AutoPlayWantsShift`: Crimson → `RangerWantsSangria`; `ShiftUsesAim = false`.
- **Camuflagem sai:** ramo da Camuflagem e do Veterano no `UseSecondaryAbility`, campos e handlers só dela
  (`AnimationCamouflage*`, `BeginCamouflageEffects`, cura por tick, imunidade, perks que só alimentam a
  Camuflagem). Os estados do Animator ficam (nunca mais disparados). Perks do `PerkState` que não tocam a
  Camuflagem ficam (limpar a árvore antiga está fora do escopo).
- [ ] **Step 1:** `rc.sh` sem erros; `edittest-filter.sh AutoPlayRulesTests` verde.
- [ ] **Step 2:** commit `feat(ranger): Crimson Arrow — pilhas de sangramento e Sangria`.

### Task 4: Beastmaster — marca e Rugido

**Arquivos:** `Player/Heroes/Ranger.cs`, `Player/RangerArrow.cs`, `Enemies/PetController.cs`.

- Flecha do Beastmaster: sem sangramento; ao acertar, `RangerMark.Set(alvo, MarkSeconds)` e
  `ExternalTint` âmbar no marcado. `RangerMark.DamageMultiplier = MarkMultiplier(Cards.Sum(None, MarkDamage))`.
- **Shift (Rugido):** toca o assobio (`SummonPetTrigger` + `SoundId.RangerSummon`) com um modo
  `whistleForShift`. No `AnimationSummonPetEvent`:
  - urso vivo → `HeroDecoys.Register(urso, commonsOnly: true, radius: RoarRadius)` por `RoarSeconds`, fantasmas
    (`HeroActionFx`), clarão laranja pequeno e tom âmbar no `SpriteRenderer` do urso enquanto dura;
  - sem urso → `SpawnOne` e a provocação começa nele.
  - `AnimationSummonPetEndEvent` fecha o Shift (`isUsingSecondaryAbility = false`). Recarga base `RoarCooldown`.
- `AutoPlayWantsShift`: Beastmaster → `RangerWantsRoar(autoScan.CloseCount, urso vivo)`.
- Trocar de spec / morrer: `RangerMark.Clear()`, `HeroDecoys.Unregister(urso)`.
- [ ] **Step 1:** `rc.sh`; `edittest-filter.sh PetTargetRulesTests` verde.
- [ ] **Step 2:** commit `feat(ranger): Beastmaster — marca e Rugido`.

### Task 5: Lobo pet + clone do Beastmaster + Matilha

**Arquivos:**
- Criar `Assets/Editor/RangerWolfPetBuilder.cs` (menu `Tools/Cards/Build Ranger Wolf Pet`): copia os clipes do
  Wolf (`Assets/Animation/Monsters/Floor1/Wolf`: idle, walk, attack, die) para
  `Assets/Animation/Heros/Ranger/Passiva/Wolf/`, troca o evento de golpe pelos do pet
  (`AnimationAttackHitEvent`, `AnimationAttackEndEvent`, `AnimationDieEndEvent`), monta `Wolf.controller` no
  molde do `Bear.controller` (estado inicial Idle, sem Summon) e cria `Assets/Prefabs/Heros/Ranger/Wolf.prefab`
  a partir do `Bear.prefab` (sprite e controller do lobo).
- `Assets/Editor/CloneAnimatorBuilder.cs`: novo parâmetro `Dictionary<string,string> ultDirMap = null` (como o
  `attackDirMap`) e `BuildRangerBeastmaster()` com Ultimate = `summonpet` nas 4 direções e evento
  `AnimationSummonPetEvent` → `AnimationCloneUltimateEvent`. Prefab `Clone_RangerBeastmaster.prefab` copiado do
  `Clone_Ranger.prefab`.
- `Player/PetSummoner.cs`: `SpawnTemporary(GameObject prefab, ..., float lifetime, int maxAlive)` (sobrecarga; a
  atual chama esta com `petPrefab` e `BloodMageRules.MaxTemps`).
- `Player/CompanionSummoner.cs`: `feral` também vale para `hero is Ranger r && r.IsBeastmaster`.
- `Ranger.cs`: `[SerializeField] GameObject wolfPrefab`; `CloneUltimate` no Beastmaster: clarão verde grande +
  `Wolves(...)` lobos com `SpawnTemporary(wolfPrefab, …, damage × WolfShare, lifetime WolfSeconds, max Wolves)`
  em volta do clone, com o "puf" (`SoundId.PetVanish` + nuvem do `HeroActionFx`). Crimson continua com as facas.
- Prefab `Ranger.prefab`: `wolfPrefab` e `CompanionSummoner.clonePrefabFeral` ligados por eval (backup + diff).
- [ ] **Step 1:** rodar os 2 builders por eval; conferir os clipes por screenshot em preview scene (lobo andando
  e atacando nas 4 direções).
- [ ] **Step 2:** `rc.sh`; commit `feat(ranger): Matilha — lobos e clone do Beastmaster`.

### Task 6: Especializações, cartas e textos

**Por eval** `.superpowers/tools/evals/ranger-rework-assets.cs` (no padrão de `bloodmage-cards.cs`):

- **Etiquetas:** `ranger_crimson_arrow.tags = Dot|Projectile|UltProjectile` (2051);
  `ranger_beastmaster.tags = Pet|Projectile` (10).
- **Textos das specs** (`spec.<id>.desc`, nomes de habilidade):
  - Crimson: "Your arrows stack Bleeding. Shift detonates every bleed on screen and the blood heals you." /
    "Suas flechas acumulam Sangramento. O Shift estoura todo sangramento da tela e o sangue cura você."
    Habilidades: Crimson Arrow / Bloodletting ("Sangria") / Knife Spin.
  - Beastmaster: "Your arrow marks the prey and your bear hunts it. Whistle to make the bear taunt, or call the
    pack." / "Sua flecha marca a presa e o urso caça. Assobie para o urso provocar, ou chame a matilha."
    Habilidades: Arrow / Roar ("Rugido") / Pack ("Matilha").
- **Cartas atuais:** `ranger_ultimate_area` → `requiredTags = Dot`; `ranger_shift_anim_speed` → `requiredTags = Pet`.
- **Cartas novas** em `Assets/Settings/Cards/Upgrades/Ranger/`, `heroId` "Ranger":

  | id | EN | pt-BR | ability / stat | valor/nível | níveis | etiquetas |
  |---|---|---|---|---|---|---|
  | `ranger_primary_damage` | "Sharp Arrows" / "+{0} Primary Damage" | "Flechas Afiadas" / "+{0} de Dano do Primário" | Primary / Damage | 1.2 | 5 | — |
  | `ranger_hemorrhage` | "Hemorrhage" / "+{0} Max Bleed Stacks" | "Hemorragia" / "+{0} Pilhas de Sangramento" | None / BleedStacks | 1 | 5 | requer `Dot` |
  | `ranger_voracious_bloodletting` | "Voracious Bloodletting" / "+{0} Heal per Orb" | "Sangria Voraz" / "+{0} de Cura por Orb" | None / SangriaHeal | 0.01 | 3 | requer `Dot` |
  | `ranger_bigger_pack` | "Bigger Pack" / "+{0} Wolves" | "Matilha Maior" / "+{0} Lobos" | None / WolfCount | 1 | 3 | requer `Pet` |
  | `ranger_marked_prey` | "Marked Prey" / "+{0} Damage on Marked" | "Presa Marcada" / "+{0} de Dano no Marcado" | None / MarkDamage | 0.2 | 5 | requer `Pet` |

- Catálogo, `L10nContentSync`, pt-BR e `L10nSpreadsheet.Export()`; linhas de CSV existentes trocadas no lugar.
  Ícones provisórios dos ícones de habilidade do Ranger.
- [ ] **Step 1:** rodar; checar por eval (padrão `bloodmage-cards-check.cs`): o Beastmaster nunca vê carta `Dot`,
  `UltProjectile`, `ranger_ultimate_area`, Hemorragia ou Sangria Voraz; o Crimson nunca vê carta `Pet`.
- [ ] **Step 2:** commit `feat(ranger): cartas, etiquetas e textos do rework`.

### Task 7: Tooltips das habilidades

- Tooltip das 3 habilidades no `Ranger.cs` (onde hoje descreve a Camuflagem): mostrar Sangria (orbs, cura) no
  Crimson; Rugido (raio, duração) e Matilha (lobos, duração) no Beastmaster.
- [ ] **Step 1:** `rc.sh`; commit junto com a Task 8 se for pequeno.

### Task 8: Teste em jogo + suíte

Eval `.superpowers/tools/evals/ranger-rework.cs` pelo Main_Menu, Heartlands, Auto Play, primeiro Crimson depois
Beastmaster:

- **Crimson:** golpe da flecha = 40% do antigo; monstro chega a 5 pilhas (e a 6 com Hemorragia 1); Sangria com
  N sangrando → N orbs (máx. 20), cura = N × 1% da vida máxima; sem sangrando → recarga não armada; clone da carta
  Clone aplica pilhas.
- **Beastmaster:** flecha marca (tinta âmbar), o urso troca para o marcado; Rugido registra a isca com raio 5 por
  4 s e boss não a segue; sem urso, o assobio chama o urso; Ultimate → 3 lobos que somem em 10 s; 0 sangramento.
- **Troca de spec no meio da run:** sem marca, sem isca, sem lobos, pilha máxima de volta.
- 0 erros no console.
- [ ] **Step 1:** rodar e ler o resultado.
- [ ] **Step 2:** `edittests.sh` completo (só os 3 BagTests conhecidos falhando).
- [ ] **Step 3:** commit; memória do rework do Ranger; relatório em pt-BR com clipes, cartas e números concretos.
