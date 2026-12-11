# Ativação do Paladin — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Paladin jogável com 2 especializações — Divine Aegis (bolha de 1/4 da vida atual) e Judgment (ataques dão Stun) —, dano pelo sistema da alpha, cartas, loja (Martelos), clone, Auto Play, sons e visual.

**Architecture:** Regras puras em `Assets/Scripts/Core/Heroes/PaladinRules.cs` (testadas). `Paladin.cs` decide por `isAegis` (setado em `ApplySpecialization`, como `isPenance` do Cleric). A passiva de escudo vira exclusiva da Aegis (mesmo código de bolha, valor = 25% da vida atual). Martelo e espadas acertam por `HeroDamage.Direct` (precedente `RogueBomb`). Resto (cartas, loja, sons, visual) por eval do Unity, como no Cleric.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-11-paladin-ativacao-design.md` · Precedente: `docs/superpowers/plans/2026-12-11-cleric-ativacao.md` (seguir o commit equivalente do Cleric em cada tarefa).

## Global Constraints

- Prosa ao usuário em pt-BR; textos de jogo EN (asset) + PT-BR (tabela + `Traducao/textos-ptbr.csv`: linhas novas via `L10nSpreadsheet.Export()`; linhas EXISTENTES mudadas → replace cirúrgico no CSV antes do Export, nunca `csv.writer`).
- Divine Aegis: id `paladin_divine_aegis`, slot 0, tags `Tank | Shield`. Judgment: id `paladin_judgment`, slot 1, tags `Tank`.
- Atributos: dano 40, vida 500 (prefab + `HeroDisplayTable`).
- Bolha (Aegis): 25% da vida atual (mínimo 5% da máxima), a cada 30 s, 1ª após 30 s; × (1 + 0,25 × nível da carta +Tamanho da bolha). Judgment: sem bolha.
- Shield Battery: bolha quebra → +20% da energia máxima da Ultimate.
- Stun do Judgment: 1 s (+ cartas) em todo acerto do martelo (impacto e explosão) e das espadas, `ApplyStatusEffectAtLeast`.
- Loja: "Martelos"/"Hammers" (`perm_paladin_hammers`, `PermanentStat.PaladinHammers` no FIM do enum), 5 níveis, preços {50,100,300,500,1000}, +1 martelo/nível, botão `Hammer_Button` (já existe em `Content/Paladin` do Main_Menu, edição do usuário não commitada).
- Valores redondos. Heróis prontos não mudam. Prefab/cena só com backup + `git diff` antes/depois. Nada de `git stash`. Nunca commitar `Icons.png`(.meta), `ChakraPetch*.asset`, `RunSettings.asset`, `Rogue.prefab`, `cleric_penance.asset`, `.anim` do `Clone_RogueBloodletter`.
- Commit por tarefa, caminhos explícitos, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push/merge só com aprovação.
- Compilar: `bash .superpowers/tools/rc.sh` (→ `compilationFailed: false`); filtro: `bash .superpowers/tools/edittest-filter.sh <Classe>`; suíte: `bash .superpowers/tools/edittests.sh` (→ só as 3 BagTests conhecidas).
- Play liberado: sempre pelo Main_Menu, `bash .superpowers/tools/play-from-menu.sh <eval> <saída>`; evals em `.superpowers/tools/evals/` (git-ignored).
- `testAlwaysOfferCards` vazio antes de merge/push/build.

## Review Focus

- Trocar de spec entre runs (Aegis → Judgment): bolha não fica ativa no Judgment (domain reload OFF; `isAegis` só de `ApplySpecialization`; Awake/ApplySpecialization zeram a bolha). Teste `PaladinRules.AegisFor`.
- Bolha com o herói quase morto: nunca nasce com 0 (mínimo 5%). Teste `BubbleHealth`.
- Golpe do Divine God ignora a bolha (já existe — manter).
- Stun em chefe: imunidade de controle existente vale (não mexer).
- Clone ultando: 8 martelos em círculo, com `from` = fonte do clone (dano credita ao clone).

---

### Task 1: Regras puras do Paladin

**Files:** Create `Assets/Scripts/Core/Heroes/PaladinRules.cs`; Test `Assets/Tests/EditMode/PaladinRulesTests.cs`

**Interfaces — Produces (`public static class PaladinRules`):**
- `bool? AegisFor(string specId)` → `paladin_divine_aegis` true, `paladin_judgment` false, outro null
- `const float BubbleCurrentFraction = 0.25f, BubbleMinMaxFraction = 0.05f, BubbleCardPerLevel = 0.25f, BubbleInterval = 30f, BatteryEnergyPercent = 20f, JudgmentStunSeconds = 1f`
- `float BubbleHealth(float currentHealth, float maxHealth, int cardLevel)` → `max(cur×0,25, max×0,05) × (1 + 0,25×nível)`
- `int HammerCount(float cardHammers, int shopLevel)` → `1 + round(cardHammers) + shopLevel`
- `int BladeCount(int cardLevel)` → 0 → 2, 1 → 4, ≥2 → 8
- `float JudgmentStun(float cardSeconds)` → `1 + cardSeconds`

- [ ] **Step 1: testes**
```csharp
[Test] public void Spec_ids() { Assert.AreEqual(true, PaladinRules.AegisFor("paladin_divine_aegis")); Assert.AreEqual(false, PaladinRules.AegisFor("paladin_judgment")); Assert.IsNull(PaladinRules.AegisFor("x")); }
[Test] public void Bubble_is_quarter_of_current() { Assert.AreEqual(100f, PaladinRules.BubbleHealth(400f, 500f, 0), 1e-4f); Assert.AreEqual(150f, PaladinRules.BubbleHealth(400f, 500f, 2), 1e-4f); }
[Test] public void Bubble_never_empty() { Assert.AreEqual(25f, PaladinRules.BubbleHealth(1f, 500f, 0), 1e-4f); }
[Test] public void Hammers() { Assert.AreEqual(1, PaladinRules.HammerCount(0f, 0)); Assert.AreEqual(16, PaladinRules.HammerCount(10f, 5)); }
[Test] public void Blades() { Assert.AreEqual(2, PaladinRules.BladeCount(0)); Assert.AreEqual(4, PaladinRules.BladeCount(1)); Assert.AreEqual(8, PaladinRules.BladeCount(2)); Assert.AreEqual(8, PaladinRules.BladeCount(5)); }
[Test] public void Stun() { Assert.AreEqual(1f, PaladinRules.JudgmentStun(0f)); Assert.AreEqual(3f, PaladinRules.JudgmentStun(2f)); }
```
- [ ] **Step 2:** `rc.sh` → não compila (RED).
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh PaladinRulesTests` → `passed= 6 failed= 0`.
- [ ] **Step 5: commit** `feat(paladin): regras puras (spec, bolha, martelos, espadas, Stun)`.

### Task 2: Atributos, especializações, bolha só na Aegis

**Files:** Modify `Paladin.cs`, `Assets/Tests/EditMode/HeroBaseStatsTests.cs` (Paladin 30 → 40). Eval: `Paladin.prefab` dano 40; `HeroDisplayTable` Paladin baseDamage 40 + story; specs `paladin_divine_aegis.asset`/`paladin_judgment.asset` + `SpecializationCatalog` + loc `spec.<id>.name/desc` + `hero.Paladin.story`.

Textos: Divine Aegis — "Every 30 seconds you gain a bubble worth 1/4 of your current HP that absorbs damage." / "A cada 30 segundos você ganha uma bolha de 1/4 da sua vida atual que absorve dano." (nome PT-BR "Égide Divina"). Judgment — "Your attacks stun enemies." / "Seus ataques atordoam os inimigos." (nome PT-BR "Julgamento").

- [ ] **Step 1:** teste Paladin 40 → RED.
- [ ] **Step 2:** eval prefab (backup + diff) + `HeroDisplayTable` → verde.
- [ ] **Step 3:** `Paladin.cs`: `isAegis` em `ApplySpecialization` (zera bolha/cooldown ao trocar); bolha só se `isAegis`; valor `PaladinRules.BubbleHealth(health atual, max, Cards.Level(Shift, BubbleSize))`; `BreakShield` com `Cards.Has(ShieldBattery)` → `AddUltimateEnergyPercent(20)`; `OnHeroDeath` só esconde a bolha (não reativa); remove `shieldMaxHealth`.
- [ ] **Step 4:** eval specs/catálogo/loc/história; `rc.sh`.
- [ ] **Step 5: commit** `feat(paladin): dano 40, especializações Divine Aegis e Judgment, bolha só na Aegis`.

### Task 3: Dano pelo HeroDamage, Stun do Judgment, cartas do martelo

**Files:** Modify `PaladinHammer.cs`, `PaladinOrbitingBlades.cs`, `Paladin.cs`, `CardDefinition.cs` (append `BubbleSize, StunDuration, Knockback, OrbitSpeed, UltimateDuration` = 94–98).

**Interfaces:** `PaladinHammer.Launch(Vector2 dir, float damage, LayerMask mask, float speed, float maxRange, float radius, float stunSeconds, CloneSource from = null)` (stun 0 = sem Stun). `PaladinOrbitingBlades.Activate(duration, damage, count, speed, float stunSeconds)`.

- [ ] **Step 1:** martelo: acerto e explosão por `HeroDamage.Direct(enemy, dano, Primary, from: cloneSource)` sob `StatSource.Push(StatSource.Skill(0))` se fora de clone; Stun `ApplyStatusEffectAtLeast(Stun, s)` se `s > 0`. Espadas: `Direct(..., Ultimate)` + Stun. Golpe de escudo: `Direct(..., Shift)`, empurrão × `Cards.Get(Shift, Knockback)`, Stun `2 + Cards.Sum(Shift, StunDuration)`.
- [ ] **Step 2:** `Paladin.cs`: `BeginPrimaryAttack()` no lançamento; quantidade `PaladinRules.HammerCount(Cards.Sum(Primary, ProjectileCount), PermanentBonuses.PaladinHammerLevel)` (campo da Task 5; até lá 0); velocidade × `Cards.GetOwn(Primary, ProjectileSpeed)`, raio × `Cards.Get(Primary, Area)`; recarga pelo padrão. Espadas: `BladeCount(Cards.Level(Ultimate, ProjectileCount))`, giro × `GetOwn(Ultimate, OrbitSpeed)`, duração × `GetOwn(Ultimate, UltimateDuration)`, dano × `Get(Ultimate, Damage)`. Judgment → stun `JudgmentStun(Cards.Sum(Primary, StunDuration))`; Aegis → 0. Remove o clamp 1–5 do `OnValidate` (leque continua de 15° em 15°).
- [ ] **Step 3:** Play (Judgment e Aegis): dano aparece no resumo como Primário/Ultimate/Sobrevivência; Judgment → monstro com Stun depois do martelo; Aegis → sem Stun no martelo, bolha surge em 30 s; 0 erros.
- [ ] **Step 4: commit** `feat(paladin): dano pelo HeroDamage, Stun do Judgment e cartas`.

### Task 4: Cartas próprias

**Files:** Create (eval, copiando o equivalente do Cleric; ícones copiados) em `Assets/Settings/Cards/Upgrades/Paladin/` e `.../Badlands/`; catálogo; loc + CSV.

| id | ability/stat | requiredTags / excludedTags |
|---|---|---|
| `badlands_paladin_aegis_primary` / `_shift` / `_ultimate` | Primary Damage ×1,5 / Shift Cooldown 0,4 / Ultimate Damage ×1,5 | Shield / — |
| `badlands_paladin_judgment_primary` / `_shift` / `_ultimate` | idem | Tank / Shield |
| `paladin_hammers` (maxLevel 10), `paladin_cooldown`, `paladin_hammer_area`, `paladin_hammer_speed` | Primary ProjectileCount / Cooldown / Area / ProjectileSpeed | — |
| `paladin_bash_cooldown`, `paladin_bash_knockback`, `paladin_bash_stun` | Shift Cooldown / Knockback / StunDuration (+1 s) | — |
| `paladin_blades` (maxLevel 2), `paladin_blade_speed`, `paladin_blade_duration` | Ultimate ProjectileCount / OrbitSpeed / UltimateDuration | — |
| `paladin_ult_cost_aegis`, `paladin_ult_cost_judgment` | Ultimate Cooldown, texto padrão de custo de energia, ícone da Ult de cada spec | Shield / Tank + excl. Shield |
| `paladin_bubble_size` | Shift BubbleSize, +25%/nível | Shield |
| `paladin_judgment_stun` | Primary StunDuration, +0,5 s/nível | Tank / Shield |

- [ ] **Step 1:** eval cria as 22 cartas; contar `heroId == "Paladin"` = 22.
- [ ] **Step 2:** Play Badlands: Aegis vê só `badlands_paladin_aegis_*`; Judgment só `_judgment_*`; `paladin_bubble_size` nunca no Judgment.
- [ ] **Step 3:** suíte; **commit** `feat(paladin): cartas próprias por especialização`.

### Task 5: Loja permanente (Martelos)

**Files:** `PermanentUpgradeDefinition.cs` (`PaladinHammers` no fim), `PermanentBonuses.cs` (`PaladinHammerLevel`), `Paladin.cs`. Eval: `perm_paladin_hammers.asset` (buttonName `Hammer_Button`); `PermanentUpgradeCatalog` entrada `Paladin` = 15 comuns na ordem do Cleric + Martelos. Test `PermanentBonusesTests`.

- [ ] **Step 1:** teste `BuildFrom({PaladinHammers: 3}) → PaladinHammerLevel == 3`; RED; implementar; verde.
- [ ] **Step 2:** eval + Play no Main_Menu: botão do Paladin ativo; aba com 16 itens, Martelos no `Hammer_Button`. `Main_Menu.unity` (loja do usuário) entra neste commit; conferir `git diff --stat`.
- [ ] **Step 3: commit** `feat(paladin): loja permanente (15 comuns + Martelos)`.

### Task 6: Auto Play + clone

**Files:** `Paladin.cs` (`ICloneHero`), `AutoPlayRules.cs` + testes, `Assets/Editor/CloneAnimatorBuilder.cs` (`BuildPaladin`), prefab (`CompanionSummoner` + `clonePrefab` = `Clone_Paladin`, seguir Cleric).

**Interfaces:** `AutoPlayRules.PaladinWantsBash(int surround)` → `surround >= 3`.

- [ ] **Step 1:** teste `PaladinWantsBash(3)` true, `(2)` false; RED; verde.
- [ ] **Step 2:** `AutoPlayPrimaryRange` = alcance do martelo (`CapRange`); `AutoPlayWantsShift() => PaladinWantsBash(autoScan.SurroundCount)`. Clone: `CloneAttack` = martelos da posição do clone mirando o alvo (com `from`); `CloneUltimate` = 8 martelos em círculo; `CloneShift` false.
- [ ] **Step 3:** Play: Auto Play 30 s por spec → martelo, golpe e espadas sozinhos; `item_clone` → clone joga martelos; 0 erros.
- [ ] **Step 4: commit** `feat(paladin): Auto Play e clone`.

### Task 7: Sons provisórios + polimento visual

**Files:** `SoundId.cs` (append `PaladinHammerThrow, PaladinHammerImpact, PaladinShieldBash, PaladinBlades, PaladinBubbleUp, PaladinBubbleBreak`), `SoundLibrary.asset` (arquivos não usados de `Assets/Sound`), ganchos; `docs/som/2026-12-09-sons-que-faltam.md`. Visual: martelo com luz quente fraca no voo + clarão `HotWhite` no impacto; atualizar a nota do Paladin em `2026-12-05-pendencias-polimento-outros-herois.md`.

- [ ] **Step 1:** ids + entradas + ganchos; Play grava os 6 (`Sfx.OnPlayedForTests`).
- [ ] **Step 2: commit** `feat(paladin): sons provisórios e polimento visual`.

### Task 8: Teste completo

- [ ] **Step 1:** Paladin × 5 mapas × 2 specs pelo Main_Menu, 0 erros.
- [ ] **Step 2:** `testAlwaysOfferCards` vazio; suíte completa.
- [ ] **Step 3:** memória `project_hero_perk_wiring_status` → Paladin; relatar com artefatos concretos.
