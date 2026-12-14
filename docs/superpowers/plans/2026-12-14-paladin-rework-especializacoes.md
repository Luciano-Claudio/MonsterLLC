# Paladin — rework das especializações — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Divine Aegis ganha escudo por cargas (Shift +1, Ultimate +2, somando na mesma bolha) e o Judgment ganha a Ultimate "Martelo do Céu" pelo clone (puxa a tela, impacto 400%, atordoa).

**Architecture:** Regras puras em `PaladinRules` (testes EditMode). Bolha por cargas dentro de `Paladin.cs` (sai o timer). Martelo do Céu = componente novo `PaladinSkyHammer` (queda + impacto por troca de sprite em código), prefab montado por `PaladinArtBuilder` (Editor), disparado em `Paladin.CloneUltimate` no Judgment via o caminho da Ultimate por clone. Cartas/textos por evals de Editor (API do Unity, nunca YAML à mão).

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, evals `unity.exe command script eval`, helpers `.superpowers/tools/` (rc.sh, edittest-filter.sh, edittests.sh, play-from-menu.sh).

**Spec:** `docs/superpowers/specs/2026-12-14-paladin-rework-especializacoes-design.md`

## Global Constraints

- Todo texto ao usuário em pt-BR. Valores de carta redondos.
- Carga = `PaladinRules.BubbleHealth(current, max, nível Greater Aegis)` (1/4 da vida atual, mín. 5% da máxima, ×(1+25%/nível)); Shift +1, Ultimate +2; teto = vida máxima.
- Martelo do Céu: queda/puxão 1 s, dano 400%, raio 6 (× `Cards.Get(Ultimate, Area)`), Stun 2 s; chefes/mini-chefes não são puxados; clone ao lado do herói; alvo = chefe vivo na tela mais perto do herói > ponto com mais monstros na tela > frente do clone.
- O Aegis continua com as Espadas e Ultimate SEM clone.
- Assets por eval com backup em `.superpowers/backup/` e `git diff` antes/depois de salvar prefab. Evals que criam objetos usam `NewPreviewScene`.
- Nunca commitar edições do usuário fora do escopo (lista da memória); commit com caminhos explícitos e rodapé `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Save real protegido: Play eval com `PermanentGold.UseFileForTests`; `cmp` contra `.superpowers/backup/profile.json.before-cleric`.
- `testAlwaysOfferCards` vazio no fim.

## Review Focus

- Trocar Aegis → Judgment com escudo ativo: escudo some (DomeEnd/None) e não volta sozinho. (Task 2, eval)
- Shift com escudo já cheio (teto): não passa da vida máxima e não reinicia a animação do domo. (Task 1 teste + Task 2 eval)
- Martelo do Céu sem nenhum monstro na tela: cai na frente do clone sem exceção e some. (Task 3 eval)
- Alvo morre/chefe some durante a queda: o impacto acontece no ponto travado, sem NullReference. (Task 3 eval)
- Troca de spec / morte com martelo caindo: o martelo some (ClearAll). (Task 3 eval)

---

### Task 1: Regras puras (cargas e alvo do martelo)

**Files:**
- Modify: `Assets/Scripts/Core/Heroes/PaladinRules.cs`
- Test: `Assets/Tests/EditMode/PaladinRulesTests.cs`

**Interfaces:**
- Produces: `PaladinRules.ShiftCharges = 1`, `UltimateCharges = 2`; `static float AddCharges(float shield, int charges, float current, float max, int cardLevel)`; `SkyHammerFallSeconds = 1f`, `SkyHammerDamageMultiplier = 4f`, `SkyHammerRadius = 6f`, `SkyHammerStun = 2f`; `static int PickBoss(IReadOnlyList<Vector2> bossPositions, Vector2 hero)` (índice do mais perto, -1 se vazio). Sai `BubbleInterval`.

- [ ] **Step 1: Testes que falham** em `PaladinRulesTests`:
  - `Charges_add_quarter_each`: `AddCharges(0, 1, 400, 500, 0) == 100`; `AddCharges(100, 2, 400, 500, 0) == 300`.
  - `Charges_cap_at_max`: `AddCharges(450, 2, 400, 500, 0) == 500`.
  - `Charges_use_greater_aegis`: `AddCharges(0, 1, 400, 500, 2) == 150`.
  - `Boss_pick_nearest`: posições `(10,0),(3,0)` com herói em `(0,0)` → 1; lista vazia → -1.
- [ ] **Step 2:** `bash .superpowers/tools/rc.sh` → Expected: CS0117 (não existe `AddCharges`).
- [ ] **Step 3:** Implementar; remover `BubbleInterval` (Paladin.cs ainda usa: trocar a leitura na Task 2 — nesta task, manter compilando deixando `shieldRecoverInterval` só até a Task 2, ou fazer as duas tasks seguidas).
- [ ] **Step 4:** `bash .superpowers/tools/edittest-filter.sh PaladinRulesTests` → Expected: todos passam.

### Task 2: Divine Aegis por cargas

**Files:**
- Modify: `Assets/Scripts/Player/Heroes/Paladin.cs`
- Create: `.superpowers/evals-tmp/paladin-charges-check.cs`

**Interfaces:**
- Consumes: `PaladinRules.AddCharges`, `ShiftCharges`, `UltimateCharges`.
- Produces: `internal void AddShieldCharges(int charges)` (Aegis só; no-op no Judgment).

- [ ] **Step 1:** Sai o timer (`shieldCooldownRemaining`, `shieldRecoverInterval`, bloco do Update). `ResetBubble` zera o escudo e toca `None`.
- [ ] **Step 2:** `AddShieldCharges(n)`: se `!isAegis` sai; `wasEmpty = !shieldActive`; `shieldCurrentHealth = AddCharges(shieldCurrentHealth, n, stats.health, EffectiveMaxHealth, nível BubbleSize)`; `shieldActive = true`; se `wasEmpty` → som BubbleUp + `DomeStart` nos dois animators. `ActivateShield` antigo sai.
- [ ] **Step 3:** Chamar `AddShieldCharges(PaladinRules.ShiftCharges)` no começo de `UseSecondaryAbility` e `AddShieldCharges(PaladinRules.UltimateCharges)` em `UseUltimate` (Aegis). `BreakShield` sem rearmar timer (Shield Battery fica).
- [ ] **Step 4:** Eval preview-free (herói real não precisa de cena: usar `AddShieldCharges` via reflexão num Paladin instanciado em preview scene com `Awake` manual se preciso) — conferir: 0 → +1 = 1/4 da vida; +2 soma; teto na máxima; Judgment não ganha nada. Se instanciar o herói em edit mode der trabalho demais, cobrir na Play eval da Task 5 (ruling).
- [ ] **Step 5:** `rc.sh` limpo; commit `feat(paladin): Divine Aegis com cargas de escudo (Shift +1, Ultimate +2)`.

### Task 3: Martelo do Céu (componente, prefab, Ultimate por clone no Judgment, ícone)

**Files:**
- Create: `Assets/Scripts/Player/PaladinSkyHammer.cs`, `Assets/Editor/PaladinArtBuilder.cs`, `Assets/Prefabs/Heros/Paladin/SkyHammer.prefab` (pelo builder), `.superpowers/evals-tmp/paladin-skyhammer-check.cs`
- Modify: `Assets/Scripts/Player/Heroes/Paladin.cs`, `Assets/Prefabs/Heros/Paladin/Paladin.prefab` (campos `skyHammerPrefab`, `skyHammerUltIcon`)

**Interfaces:**
- Produces: `PaladinSkyHammer.Active` (static List), `ClearAll()`, `internal static System.Action<EnemyController,float> HitOverride`, `static PaladinSkyHammer Drop(GameObject prefab, Vector2 at, float damage, float radius, float stun, LayerMask enemies, Transform parent = null)`, `internal void Tick(float dt)`, `bool Impacted`.
- Consumes: `HeroStateCardEffects.PullAround(center, targets, seconds)`, `PetController.EnemiesOnScreen()`, `UltimateCloneRules.SpawnPoint`, `PaladinRules.PickBoss`.

- [ ] **Step 1:** `PaladinArtBuilder.Build()` (menu Tools/Paladin/Build Sky Hammer): prefab com SpriteRenderer (camada/ordem do Sanctuary do Cleric), `PaladinSkyHammer` com `fallFrames` (Fall_Hammer_0..5) e `impactFrames` (Impact_Hammer_0..15 **pulando sprites 100% transparentes**), fps de queda casado com 1 s; sem Animator. Gerar via eval que invoca o builder.
- [ ] **Step 2:** `PaladinSkyHammer`: `Drop` puxa `EnemiesOnScreen()` com `PullAround(at, lista, SkyHammerFallSeconds)`; queda = sprite desce de `at + (0, 12)` até `at` em 1 s; impacto: `Physics` da cena do objeto (`gameObject.scene.GetPhysicsScene2D().OverlapCircle`), `HeroDamage.Direct(e, damage, CardAbility.Ultimate, from: CloneSource)` + `Stun` de `stun` s; flash de luz; troca frames de impacto e se destrói no fim. Fonte/StatSource guardados no `Drop` como no `ClericFireSnake`. Edit mode: `Tick` via reflexão e `DestroyImmediate`.
- [ ] **Step 3:** `Paladin`: `UltimateByClone => !isAegis`; `UltimateCloneIsArea => false`; `CloneUltimate` no Judgment calcula o alvo (chefe vivo na tela mais perto do herói → `SpawnPoint(hero, aim, true, true, posições na tela, raio)` → frente do clone) e chama `Drop(skyHammerPrefab, alvo, stats.damage × 4 × UltimateDamageMultiplier × CentralDamageMultiplier × Cards.Get(Ultimate, Damage), 6 × Cards.Get(Ultimate, Area), 2, enemyLayerMask)`; no Aegis mantém os 8 martelos. `ApplySpecialization`/`OnHeroDeath`/`OnDisable` → `PaladinSkyHammer.ClearAll()`. Ícone: `skyHammerUltIcon` por `GameEvents.ActionIconOverrideChanged(2, …)` como o Cleric (`UpdateHudIcons` + `OnHeroSpawned`).
- [ ] **Step 4:** Eval preview: 6 monstros espalhados + 1 "chefe" → depois de 1 s os não-chefes estão perto do centro (puxão; em edit mode conferir só que `PullTo` foi chamado se o movimento depender de Update — aceitar ruling), impacto conta acertos via `HitOverride` dentro do raio com 400; Stun ativo; `Active` vazio no fim; sem monstros → sem exceção; `ClearAll` no meio → some.
- [ ] **Step 5:** Ligar `skyHammerPrefab` e `skyHammerUltIcon` no `Paladin.prefab` por eval (backup + `git diff` só com essas 2 linhas). `rc.sh`; commit `feat(paladin): Martelo do Céu do Judgment pelo clone`.

### Task 4: Cartas, textos e nome do Cleric

**Files:**
- Modify: `Assets/Settings/Cards/Upgrades/Paladin/{paladin_blades,paladin_blade_speed,paladin_blade_duration,paladin_blade_damage}.asset` (requiredTags 32), specs `paladin_*.asset`, `cleric_penance.asset`, catálogo, localização, `Traducao/textos-ptbr.csv`
- Create: `Assets/Settings/Cards/Upgrades/Paladin/paladin_sky_hammer_damage.asset`, `paladin_sky_hammer_area.asset`; `.superpowers/tools/evals/paladin-cards.cs`, `paladin-cards-check.cs`

- [ ] **Step 1:** Eval de cartas: espadas → `requiredTags = Shield`; criar `paladin_sky_hammer_damage` ("Heavier Hammer", cópia dos valores/ícone-base da `paladin_blade_damage`, req 16 exc 32) e `paladin_sky_hammer_area` ("Wider Impact", Ultimate/Area 0,15 × 5, req 16 exc 32), ícone `Ult_Hammer`; registrar no catálogo como as cartas do Cleric foram.
- [ ] **Step 2:** Textos EN + pt-BR: spec Aegis (cargas), skill 1/2 do Aegis (+1/+2 cargas), spec Judgment e skill 2 (Martelo do Céu / Sky Hammer), Greater Aegis, Badlands Tribunal, as 2 cartas novas; `cleric_penance` displayName "Penance" / "Penitência". Fluxo da planilha: `L10nContentSync.Run`, export; se o guarda recusar, conferir que as chaves divergentes são só as trocadas e limpar só essas células pt-BR (precedente `cleric-snake-sheet-clear.cs`).
- [ ] **Step 3:** `paladin-cards-check.cs`: Aegis vê as 4 de espadas e nenhuma do martelo; Judgment vê as 2 novas e nenhuma de espada; `testAlwaysOfferCards` vazio → Expected `PASS`.
- [ ] **Step 4:** Commit `feat(paladin): cartas e textos do rework; Cleric volta a Penitência`.

### Task 5: Verificação em jogo

**Files:**
- Create: `.superpowers/tools/evals/paladin-rework.cs` (molde `cleric-rework.cs`)

- [ ] **Step 1:** Play pelo menu, Heartlands, slot 0 (Aegis): começa sem escudo; espera 35 s → ainda sem escudo; Shift → escudo ≈ 1/4 da vida; Ultimate → soma +2 e espadas saem; troca para Judgment → escudo some.
- [ ] **Step 2:** Slot 1 (Judgment): Ultimate → clone ao lado do herói (distância < 3), martelo cai no maior grupo, monstros da tela puxados (distância média ao centro cai), impacto fere e atordoa; HUD mostra `Ult_Hammer`; Shift/martelo seguem atordoando; zero erros/avisos.
- [ ] **Step 3:** `bash .superpowers/tools/edittests.sh` → Expected: `failed=0` (fora os 3 BagTests conhecidos); `cmp` do save → igual.
- [ ] **Step 4:** Atualizar memória (`project_paladin_rework.md` + MEMORY.md); commit do eval; relatar ao usuário em pt-BR; perguntar antes de qualquer merge/push.
