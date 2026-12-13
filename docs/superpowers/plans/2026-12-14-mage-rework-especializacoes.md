# Mage — rework das especializações: plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: superpowers:executing-plans (execução nativa) ou
> superpowers:subagent-driven-development. Passos com caixinha (`- [ ]`).

**Objetivo:** Immolation vira "a queima estoura" (golpe 40%, queima 100%/4 s, Combustão no fim do teleporte, Brasas
orbitando) e Phoenix Pact vira "a Fênix é o dano" (Fênix 250%, Renascer no teleporte com explosões, Revoada na
Ultimate).

**Arquitetura:** números numa classe pura `MageSpecRules` (EditMode). Peças pequenas e genéricas onde já existem:
`PetController.Hide/Reappear` (sumir e voltar com o clipe `Summon`), um VFX `Vfx_MageExplosion` montado por Editor a
partir do `Vfx_DotExplosion` com o clipe de explosão da bola de fogo, `StatusEffectController.Detonate` (já existe,
do Ranger) para a Combustão, `OrbitingEffects` + `HeroStateCardEffects.CinderHaloBurn` (já existem, Cinder Halo)
para as Brasas, `PetSummoner.SpawnTemporary(prefab, …)` + `clonePrefabFeral` (já existem, Matilha) para a Revoada.
O `Mage.cs` liga tudo por spec. Cartas, etiquetas e textos por eval na API do Unity, nunca YAML à mão.

**Stack:** Unity 6000.3.8f1 (domain reload OFF), C#, NUnit EditMode, ferramentas em `.superpowers/tools/`
(`rc.sh`, `edittest-filter.sh <Classe>`, `edittests.sh`, `play-from-menu.sh`).

**Spec:** `docs/superpowers/specs/2026-12-14-mage-rework-especializacoes-design.md`

## Restrições globais

- Conversa em pt-BR; textos do jogo em EN + pt-BR, pt-BR revisado pelo usuário em `Traducao/textos-ptbr.csv`.
- Ids `mage_immolation` e `mage_phoenix_pact` **não mudam**.
- Dano da chama continua **por animação** (3 pedaços, `PrimaryDuration.PiecesPerCycle`), nunca por segundo.
- Explosões das 2 specs = clipe `Assets/Animation/Heros/Mage/Ultimate/Projectile/Explosion.anim`.
- Valores de carta redondos e por nível (tabela da Task 6).
- Branch `rebalanceamento`. Commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  Nunca `git stash`. Nunca commitar edições do usuário: monster prefabs/anims, `Clone_Rogue*`, `Rogue.prefab`,
  `Goblin_King.prefab`, `ChakraPetch*`, `RunSettings.asset`, a posição no `Slug.prefab`, ícones que o usuário pôs
  no `Ranger.prefab`.
- Prefab/controller: backup em `.superpowers/backup/` e `git diff` antes e depois de salvar por eval.
- Evals com objeto criado: `NewPreviewScene`. Evals em Play: perfil de teste (`PermanentGold.UseFileForTests`) e
  limpar estáticos no fim.
- `testAlwaysOfferCards` vazio antes de qualquer merge/push/build. Perguntar antes de cada push/merge.
- Suíte completa só quando código mudou; Play só na Task 8. Perks antigos (`MagePerkIds`) ficam como estão.

## Foco da revisão

1. Teleporte interrompido (preso no voo, morte, troca de spec, fim da run) no Pacto: toda Fênix escondida volta
   visível e com IA, **sem** explosão; nenhuma fica invisível parada.
2. Fênix destruída enquanto escondida (troca de dia, `PetController.DestroyAll`): sem exceção na chegada.
3. Monstro morto **pela** Combustão conta como "morreu queimando" e solta brasa (a Combustão tira a queima antes do
   dano, então o evento genérico não vê a queima).
4. Troca de spec no meio da run: Immolation → Pacto apaga as brasas; Pacto → Immolation some com as Fênix fixas e
   temporárias e devolve os ícones padrão do HUD.
5. Clone da carta Clone: no Pacto a chama do clone não queima; na Immolation queima com os valores novos.

---

### Task 1: Regras puras do Mage + CardStats + AutoPlay

**Arquivos:**
- Criar `Assets/Scripts/Core/Heroes/MageSpecRules.cs` e `Assets/Tests/EditMode/MageSpecRulesTests.cs`
- Modificar `Assets/Scripts/Core/Cards/CardDefinition.cs`: acrescentar **no fim** de `CardStat`:
  `CombustionDamage, EmberCap, PhoenixCount, FlockCount`.
- Modificar `Assets/Scripts/Core/Heroes/AutoPlayRules.cs` + `AutoPlayRulesTests`.

**Interfaces produzidas (`MageSpecRules`):**
- `const string ImmolationId = "mage_immolation", PactId = "mage_phoenix_pact"`
- `const float ImmolationHitShare = 0.4f, PactHitShare = 0.5f, BurnPerSecond = 1f, BurnSeconds = 4f`
- `const float CombustionRadius = 4f, SpreadRadius = 1.5f, EmberSeconds = 5f`
- `const float PhoenixShare = 2.5f, RebirthRing = 1.5f, RebirthRadius = 2f, RebirthShare = 3f, FlockSeconds = 10f`
- `const float SmallBlastScale = 0.5f, MediumBlastScale = 1f`
- `float HitShare(bool immolation, bool pact)` = 0,4 / 0,5 / 1 (sem spec)
- `float CombustionMultiplier(float cardSum)` = 1,5 + cartas (carta vale 0,5/nível)
- `float CombustionDamage(float remaining, float multiplier)` = `max(0, remaining) × multiplier`
- `int EmberCap(float cardSum)` = 8 + cartas (carta vale 4/nível)
- `int Phoenixes(float cardSum)` = 1 + nível; `int Flock(float cardSum)` = 2 + nível
- `Vector2 RingPoint(Vector2 center, int index, int count, float radius)`: ângulo `index × 2π / count`, começando
  em 90° (cima)
- `void AddEmber(List<float> expiries, float now, int cap)`: abaixo do teto acrescenta `now + EmberSeconds`; no
  teto troca o **menor** valor (a mais velha) por `now + EmberSeconds`
- `AutoPlayRules.MageWantsCombustion(int burningNear) => burningNear >= 5` 🔢

- [ ] **Step 1: testes (vermelho):** `HitShare(true,false)=0.4`, `(false,true)=0.5`, `(false,false)=1`;
  `CombustionMultiplier(0)=1.5`, `(1.5f)=3`; `CombustionDamage(20,1.5f)=30`, `(-1,1.5f)=0`; `EmberCap(0)=8`,
  `(12)=20`; `Phoenixes(0)=1`, `(2)=3`; `Flock(0)=2`, `(3)=5`; `RingPoint(0,0,4,1)≈(0,1)`, `(0,1,4,1)≈(-1,0)`;
  `AddEmber` com teto 2: 3 chamadas em t=0,1,2 → 2 itens `{7, 6}` (a de 5 trocada); `MageWantsCombustion(5)=true`,
  `(4)=false`.
- [ ] **Step 2:** `rc.sh` → falha por símbolos ausentes.
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh MageSpecRulesTests` e `edittest-filter.sh AutoPlayRulesTests` → verde.
- [ ] **Step 5:** commit `feat(mage): regras das especializações novas`.

### Task 2: Peças genéricas — Fênix some/volta e VFX de explosão

**Arquivos:**
- `Assets/Scripts/Enemies/PetController.cs`:
  - `public bool IsHidden { get; }`
  - `public void Hide()`: desliga os `SpriteRenderer`/luzes filhos e os colliders, para a IA e o movimento (sair
    cedo no `Update`/`FixedUpdate` enquanto escondido), cancela ataque em andamento.
  - `public void Reappear(Vector2 at)`: posição = `at`, liga tudo de volta e toca o estado `Summon` do zero
    (`animator.Play("Summon", 0, 0f)`); sem `Summon` no Animator, só reaparece.
- Criar `Assets/Editor/MageExplosionVfxBuilder.cs` (menu `Tools/Cards/Build Mage Explosion Vfx`): copia
  `Assets/Prefabs/Effects/Cards/Vfx_DotExplosion.prefab` e o controller dele para `Vfx_MageExplosion.prefab` /
  `Assets/Animation/Effects/Cards/Vfx_MageExplosion.controller`, com o clipe
  `Assets/Animation/Heros/Mage/Ultimate/Projectile/Explosion.anim`. O VFX só mostra (sem dano, sem evento do
  `MageFireball`: copiar o clipe sem os eventos se ele tiver algum).
- `Mage.cs`: `[SerializeField] GameObject explosionVfxPrefab` e
  `private void Blast(Vector2 at, float radius, float damage, float scale, bool burn)`: `CardVfx.Play` do VFX com
  `localScale × scale`, `LightFlashPool.Flash(at, Fire, …)`, `Sfx.Play(SoundId.MageFireballExplode)`, dano
  `StatSource.Skill(1)` em `OverlapCircleAll(at, radius)` (`EnemyController.CollectDistinct`), `isDirectPlayerHit:
  false`; `burn` aplica a queima nova (só a Immolation usa `true`).
- `Mage.prefab`: `explosionVfxPrefab` ligado por eval (backup + diff).
- [ ] **Step 1:** rodar o builder por eval; screenshot em preview scene do VFX tocando (conferir que é a explosão da
  bola de fogo, nos tamanhos 0,5 e 1).
- [ ] **Step 2:** `rc.sh` sem erros; commit `feat(mage): Fênix some e volta, e VFX da explosão do Mage`.

### Task 3: Immolation — golpe, queima, Combustão e Brasas

**Arquivos:** `Player/Heroes/Mage.cs`; criar `Player/MageEmbers.cs`.

- `ApplySpecialization`: guarda `immolation` e `pact` (`MageSpecRules` ids).
- `FlameCycleDamage()` × `HitShare(immolation, pact)` (vale para o Mage e para o clone).
- Queima da Immolation (primário, `CloneFlameBurst` e rastro/Fire da bola de fogo): dps = `stats.damage ×
  BurnPerSecond × CentralDamageMultiplier × carta de dano do primário`; duração `BurnSeconds`. A duração da queima
  da Immolation fica num campo próprio; `fireballFireStatusDuration` continua para o que não é Immolation.
- **Combustão**, no fim de `OnTeleportProjectileArrived` (Immolation, não preso): monstros vivos em
  `OverlapCircleAll(chegada, CombustionRadius)` com `IsEffectActive(Fire)`:
  - `dano = CombustionDamage(status.Detonate(Fire), CombustionMultiplier(Cards.Sum(None, CombustionDamage)))`,
    aplicado com `StatSource.Skill(1)`; `Blast` visual pequeno (`SmallBlastScale`, sem dano extra) em cada um.
  - Se o monstro morreu com esse dano → brasa nova (Foco da revisão 3).
  - Espalha: monstros **sem** Fire num raio `SpreadRadius` de cada detonado recebem a queima nova (coletar antes,
    aplicar depois do laço: sem reação em cadeia).
  - Ninguém queimando: só o teleporte.
- **Brasas** (`MageEmbers`, componente num filho `MageEmbers` do Mage com o próprio `OrbitingEffects`, para não
  disputar o do Cinder Halo):
  - `GameEvents.OnEnemyDiedWithDot` (Immolation): se `status.IsEffectActive(Fire)` → `AddEmber`.
  - Cada quadro: tira as vencidas, `orbit.SetCount(vivas)`, `HeroStateCardEffects.CinderHaloBurn(orbit, toques,
    dps da queima nova)`.
  - `Clear()` ao sair da Immolation e na morte do Mage.
- `AutoPlayWantsShift`: Immolation → `MageWantsCombustion(queimando no alcance do teleporte)`; mira = centro dos
  monstros queimando (limitado a `secondaryAbilityMaxRange`). Pacto → `MageWantsTeleport` como hoje.
- [ ] **Step 1:** `rc.sh` sem erros; `edittest-filter.sh MageSpecRulesTests` verde.
- [ ] **Step 2:** commit `feat(mage): Immolation — queima forte, Combustão e Brasas`.

### Task 4: Phoenix Pact — Fênix como dano e Renascer

**Arquivos:** `Player/Heroes/Mage.cs`.

- Pacto: primário sem queima (como hoje) e `HitShare` 0,5; `PetDamage` × `PhoenixShare` só no Pacto;
  `petSummoner.PetCount = Phoenixes(Cards.Sum(None, PhoenixCount))` (no `ApplySpecialization` e no
  `OnCardsChanged`); fora do Pacto volta ao valor do prefab.
- **Renascer**:
  - `AnimationTeleportDisappearEvent` (Pacto): cada Fênix fixa viva → `HeroActionFx.Cloud(pos)` e `Hide()`;
    guarda a lista em `hiddenPhoenixes`.
  - `OnTeleportProjectileArrived` (Pacto, não preso): para cada escondida ainda viva (`!= null && !IsGone`),
    `Reappear(RingPoint(chegada, i, n, RebirthRing))` e agenda a explosão para a **metade do clipe `Summon`**
    (ler o tamanho do estado no quadro seguinte ao `Play`): `Blast(pos, RebirthRadius, dano da Fênix ×
    RebirthShare, MediumBlastScale, burn: false)`. Dano da Fênix = `stats.damage × CentralDamageMultiplier ×
    PetDamage`.
  - Nenhuma Fênix viva: `petSummoner.SpawnOne(...)` na chegada (como `AnimationSummonPetEvent`) e a mesma explosão
    no meio do `Summon` dela.
  - Rede de segurança — `InterruptSecondaryAbility`, `OnHeroDeath`, `ApplySpecialization` e `OnDisable`:
    `RevealPhoenixes()` = `Reappear` onde estão, **sem** explosão, e limpa a lista. Preso no voo: a chegada já
    acontece (`OnTeleportProjectileArrived`), então lá também reaparecem sem explosão quando `isTrapped`.
- [ ] **Step 1:** `rc.sh` sem erros.
- [ ] **Step 2:** commit `feat(mage): Phoenix Pact — Fênix como dano e Renascer`.

### Task 5: Revoada — clone do Pacto e Fênix temporárias + ícones

**Arquivos:**
- `Assets/Editor/CloneAnimatorBuilder.cs`: `BuildMagePhoenixPact()` (menu `Tools/Cards/Build Mage Phoenix Pact
  Clone`) = `Build(Mage.controller, "Clone_MagePhoenixPact", "idle_", "walk_", "attack_continuous_",
  "AnimationFireStartEvent", "summonpet_", "AnimationSummonPetEvent")` (o `summonpet` do Mage já tem 4 direções).
  Prefab `Assets/Prefabs/Heros/Clones/Clone_MagePhoenixPact.prefab` copiado do `Clone_Mage.prefab` com o
  controller novo (no molde do `Clone_RangerBeastmaster`).
- `Player/CompanionSummoner.cs`: `feral` também vale para `hero is Mage m && m.IsPhoenixPact` (as 2 linhas).
- `Mage.cs`:
  - `public bool IsPhoenixPact => pact;`
  - `CloneUltimate` no Pacto (`s.Feral`): clarão `Fire` grande em volta do clone, `Flock(Cards.Sum(None,
    FlockCount))` Fênix com `petSummoner.SpawnTemporary(petPrefab da Fênix, …, PetDamage, lifetime FlockSeconds,
    maxAlive = Flock(...))` em `RingPoint(clone, i, n, RebirthRing)`, cada uma com a explosão média no meio do
    `Summon` (mesmo caminho da Task 4). Immolation continua com a bola de fogo.
  - `ApplySpecialization` fora do Pacto: `petSummoner.ClearTemporaries()`.
  - Ícones: `[SerializeField] Sprite phoenixShiftIcon, phoenixUltIcon`; `UpdateHudIcons`/`ResetHudIcons` com
    `GameEvents.ActionIconOverrideChanged(1|2, sprite)` no molde do `Ranger.cs` (null = padrão).
- `Mage.prefab`: `CompanionSummoner.clonePrefabFeral` ligado por eval (backup + diff). Os sprites dos ícones o
  usuário escolhe no Inspector.
- [ ] **Step 1:** rodar o builder por eval; screenshot do clone tocando o `summonpet` em preview scene.
- [ ] **Step 2:** `rc.sh`; commit `feat(mage): Revoada — clone do Pacto e Fênix temporárias`.

### Task 6: Especializações, cartas e textos

**Por eval** `.superpowers/tools/evals/mage-rework-assets.cs` (no padrão de `ranger-rework-assets.cs`):

- **Etiquetas:** `mage_immolation.tags = Dot|UltProjectile` (2049, sem mudança); `mage_phoenix_pact.tags = Pet` (8).
- **Textos das specs** (`spec.<id>.desc`, nomes de habilidade):
  - Immolation: "Your flames burn hard. Teleport detonates every burn around you, and enemies that die burning
    leave embers orbiting you." / "Suas chamas queimam forte. O teleporte detona toda queima em volta, e quem morre
    queimando deixa brasas orbitando você." Habilidades: Flamethrower / Combustion ("Combustão") / Fireball.
  - Pacto: "Your phoenixes are your damage. Teleport makes them reborn in explosions, and your Ultimate calls a
    flock." / "Suas Fênix são o seu dano. O teleporte faz elas renascerem explodindo, e a Ultimate chama uma
    revoada." Habilidades: Flamethrower / Rebirth ("Renascer") / Flock ("Revoada").
  - Nomes de Flamethrower/Fireball: manter os textos pt-BR que já existem.
- **Cartas atuais:** `mage_ultimate_area` → `requiredTags = Dot`.
- **Cartas novas** em `Assets/Settings/Cards/Upgrades/Mage/`, `heroId` "Mage":

  | id | EN | pt-BR | ability / stat | valor/nível | níveis | etiquetas |
  |---|---|---|---|---|---|---|
  | `mage_primary_damage` | "Searing Flames" / "+{0} Primary Damage" | "Chamas Ardentes" / "+{0} de Dano do Primário" | Primary / Damage | 1.2 | 5 | — |
  | `mage_voracious_combustion` | "Voracious Combustion" / "+{0} Combustion Damage" | "Combustão Voraz" / "+{0} de Dano da Combustão" | None / CombustionDamage | 0.5 | 3 | requer `Dot` |
  | `mage_living_embers` | "Living Embers" / "+{0} Max Embers" | "Brasas Vivas" / "+{0} Brasas no Máximo" | None / EmberCap | 4 | 3 | requer `Dot` |
  | `mage_phoenix_nest` | "Phoenix Nest" / "+{0} Phoenixes" | "Ninho de Fênix" / "+{0} Fênix" | None / PhoenixCount | 1 | 2 | requer `Pet` |
  | `mage_bigger_flock` | "Bigger Flock" / "+{0} Flock Phoenixes" | "Revoada Maior" / "+{0} Fênix na Revoada" | None / FlockCount | 1 | 3 | requer `Pet` |

- `CardText.IsPlainNumber` inclui `EmberCap`, `PhoenixCount`, `FlockCount`; `CombustionDamage` sai em % ("+50%").
  Testes em `CardTextTests`: `Mage_embers_and_phoenixes_are_plain` (vermelho antes) e
  `Mage_combustion_is_percent`.
- Catálogo, `L10nContentSync`, pt-BR e `L10nSpreadsheet.Export()`; linhas de CSV existentes trocadas no lugar antes
  do export. Ícones provisórios dos ícones de habilidade do Mage.
- [ ] **Step 1:** `rc.sh`; `edittest-filter.sh CardTextTests` vermelho → implementar → verde.
- [ ] **Step 2:** rodar o eval; checar por eval (padrão `ranger-cards-check.cs`): o Pacto nunca vê carta `Dot`,
  `UltProjectile`, `mage_ultimate_area`, Combustão Voraz ou Brasas Vivas; a Immolation nunca vê carta `Pet`.
- [ ] **Step 3:** commit `feat(mage): cartas, etiquetas e textos do rework`.

### Task 7: Tooltips das habilidades

- `Mage.DescribeSkill`: Immolation → Combustão (raio, multiplicador) e queima (dps, duração) no primário; Pacto →
  Renascer (explosão por Fênix, raio) e Revoada (Fênix, duração).
- [ ] **Step 1:** `rc.sh`; commit `feat(mage): tooltips da Combustão, do Renascer e da Revoada`.

### Task 8: Teste em jogo + suíte

Eval `.superpowers/tools/evals/mage-rework.cs` pelo Main_Menu, Heartlands, Auto Play, primeiro Immolation depois
Pacto:

- **Immolation:** golpe da chama = 40% do antigo; queima = 100% do dano/s por 4 s; Combustão com N queimando no raio
  → N detonados, queima removida, dano = restante × 1,5; espalha para vizinhos sem reação em cadeia; brasa nasce
  quando monstro morre queimando (e quando a Combustão mata); teto 8; clone da carta Clone queima.
- **Pacto:** golpe 50% e 0 queima; Fênix bate 250%; no teleporte as Fênix somem e voltam em volta da chegada com
  explosão (1 por Fênix); sem Fênix, o Shift chama uma; teleporte interrompido → Fênix visíveis sem explosão;
  Ultimate → 2 Fênix temporárias que somem em 10 s.
- **Troca de spec no meio da run:** sem brasas, sem Fênix (fixas e temporárias), ícones padrão.
- 0 erros no console; save real intacto (`cmp`).
- [ ] **Step 1:** rodar e ler o resultado.
- [ ] **Step 2:** `edittests.sh` completo (só os 3 BagTests conhecidos falhando).
- [ ] **Step 3:** commit; memória do rework do Mage; relatório em pt-BR com clipes, cartas e números concretos.
