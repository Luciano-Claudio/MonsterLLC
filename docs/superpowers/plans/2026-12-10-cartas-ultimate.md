# Cartas de Ultimate (2ª leva) — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 3 cartas novas de Ultimate — Automática (item, todos), em Leque (Ranger/Mage), Estilhaçada (Barbarian/Ranger/Mage).

**Architecture:** Regras puras em `Assets/Scripts/Core/Cards/UltimateCardRules.cs` (testadas em EditMode). Runtime: relógio da Automática em `HeroStateCardEffects` chamando um lançamento grátis novo em `HeroController`; Leque dentro de `Mage.FireUltimateFrom` / `Ranger.ThrowKnifeFrom`; Estilhaçada dentro dos 3 projéteis (`HeroProjectile`, `RangerKnife`, `MageFireball`), ligada por `SetShatter` na hora do lançamento. Assets criados pela API do Unity (eval), catálogo + localização EN/PT-BR.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI (`script eval`, `script recompile`).

**Spec:** `docs/superpowers/specs/2026-12-10-cartas-ultimate-design.md`

## Global Constraints

- Todo texto ao usuário em pt-BR; cartas com texto EN (asset) + PT-BR (tabela `pt-BR` + `Traducao/textos-ptbr.csv`).
- Valores redondos: intervalo 40/35/30/25/20 s; leque 15° (Mage) e 10° (Ranger); estilhaço 25/30/35/40/50%, metade do tamanho, ângulos −30°/0°/+30°.
- Níveis 1–5 nas 6 cartas novas; item da Automática com `healthPerLevel` 0.1.
- `CardStat` só cresce no fim: `AutoUltimate` = 89, `UltimateShatter` = 90 (depois de `Lodestone` = 88).
- Domain reload OFF: estado novo vai em `CardRunState` (já zerado por run) ou em campos de instância zerados em `ResetForReuse`.
- Teste em Play sempre a partir do Main_Menu; assets via SerializedObject/AssetDatabase; nada de `git stash`; commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; push/merge só com aprovação.
- `testAlwaysOfferCards` vazio antes do commit final.

## Review Focus

- Automática com o Alce do Druid ativo (`IsUltimateActive`): o lançamento grátis NUNCA chama `CancelUltimate` — só espera.
- Automática com a barra de energia cheia: o lançamento grátis não mexe em `stats.energy` nem no lockout.
- Estilhaço reaproveitado da fila (`HeroProjectilePool`): `ResetForReuse` zera `shatterPercent`/`isShard`/`ignoreTarget`/`shattered`, senão uma lâmina comum sai estilhaçando.
- Projétil que perfura (lâmina, faca): estilhaça só no 1º acerto, senão uma lâmina que atravessa 10 monstros vira 30 estilhaços.
- Estilhaço da faca é filho (`isChild`): não dispara Split/Ricochet nem estilhaça de novo.

---

### Task 1: Regras puras + stats novos + texto da carta

**Files:**
- Create: `Assets/Scripts/Core/Cards/UltimateCardRules.cs`
- Modify: `Assets/Scripts/Core/Cards/CardDefinition.cs:31-32` (enum `CardStat`), `Assets/Scripts/Core/Cards/CardText.cs`
- Test: `Assets/Tests/EditMode/UltimateCardRulesTests.cs`, `Assets/Tests/EditMode/CardTextTests.cs`

**Interfaces:**
- Produces:
  - `CardStat.AutoUltimate` (89), `CardStat.UltimateShatter` (90)
  - `UltimateCardRules.AutoInterval(int level) : float` → 0 (nível ≤ 0), 40/35/30/25/20, nível > 5 = 20
  - `UltimateCardRules.AutoDue(float elapsed, int level) : bool` → `level > 0 && elapsed >= AutoInterval(level)`
  - `UltimateCardRules.FanOffsets(int count, float spacingDegrees) : float[]` → ângulos centrados na mira
  - `const float MageFanSpacing = 15f`, `RangerFanSpacing = 10f`
  - `UltimateCardRules.ShatterPercent(int level) : float` → 0 / 0.25 / 0.30 / 0.35 / 0.40 / 0.50 (nível > 5 = 0.50)
  - `static readonly float[] ShardAngles = { -30f, 0f, 30f }`, `const float ShardScale = 0.5f`

- [ ] **Step 1: Testes que falham**

```csharp
[Test] public void Auto_interval_by_level() { Assert.AreEqual(0f, UltimateCardRules.AutoInterval(0)); Assert.AreEqual(40f, UltimateCardRules.AutoInterval(1)); Assert.AreEqual(30f, UltimateCardRules.AutoInterval(3)); Assert.AreEqual(20f, UltimateCardRules.AutoInterval(5)); Assert.AreEqual(20f, UltimateCardRules.AutoInterval(9)); }
[Test] public void Auto_due_only_after_interval() { Assert.IsFalse(UltimateCardRules.AutoDue(39.9f, 1)); Assert.IsTrue(UltimateCardRules.AutoDue(40f, 1)); Assert.IsFalse(UltimateCardRules.AutoDue(999f, 0)); }
[Test] public void Fan_offsets_are_centered() { CollectionAssert.AreEqual(new[] { 0f }, UltimateCardRules.FanOffsets(1, 15f)); CollectionAssert.AreEqual(new[] { -7.5f, 7.5f }, UltimateCardRules.FanOffsets(2, 15f)); CollectionAssert.AreEqual(new[] { -15f, 0f, 15f }, UltimateCardRules.FanOffsets(3, 15f)); }
[Test] public void Shatter_percent_by_level() { Assert.AreEqual(0f, UltimateCardRules.ShatterPercent(0)); Assert.AreEqual(0.25f, UltimateCardRules.ShatterPercent(1), 1e-6f); Assert.AreEqual(0.40f, UltimateCardRules.ShatterPercent(4), 1e-6f); Assert.AreEqual(0.50f, UltimateCardRules.ShatterPercent(5), 1e-6f); Assert.AreEqual(0.50f, UltimateCardRules.ShatterPercent(8), 1e-6f); }
// CardTextTests (mesmo helper Card(stat, valuePerLevel)):
[Test] public void AutoUltimate_text_is_interval() => Assert.AreEqual("35", CardText.CurrentValue(Card(CardStat.AutoUltimate, 1f), 2, Frost, Cinder));
[Test] public void AutoUltimate_next_level_is_interval() => Assert.AreEqual("35", CardText.NextLevelValue(Card(CardStat.AutoUltimate, 1f), 1, Frost, Cinder));
[Test] public void Shatter_text_is_percent() => Assert.AreEqual("30%", CardText.CurrentValue(Card(CardStat.UltimateShatter, 1f), 2, Frost, Cinder));
[Test] public void Shatter_next_level_is_percent() => Assert.AreEqual("30%", CardText.NextLevelValue(Card(CardStat.UltimateShatter, 1f), 1, Frost, Cinder));
```

- [ ] **Step 2: Rodar e ver falhar** — `bash Temp/rc.sh && bash .superpowers/tools/edittest-filter.sh UltimateCardRulesTests` → erro de compilação / FAIL (`UltimateCardRules` não existe).
- [ ] **Step 3: Implementar** `UltimateCardRules` (assinaturas acima); `CardStat` ganha `AutoUltimate, UltimateShatter` no fim; `CardText.NextLevelValue`/`CurrentValue` ganham os 2 casos (intervalo `:0` em segundos; percentual via `Percent`).
- [ ] **Step 4: Rodar e ver passar** — mesmo filtro + `CardTextTests` → PASS.
- [ ] **Step 5: Commit** — `git add` dos 4 arquivos (+ .meta novos) → `feat(cartas): regras das cartas de Ultimate (automática, leque, estilhaço)`.

---

### Task 2: Ultimate Automática (runtime + item)

**Files:**
- Modify: `Assets/Scripts/Player/Heroes/HeroController.cs:1286-1310` (`TryUseUltimate`), `Assets/Scripts/Player/Cards/HeroStateCardEffects.cs:109-114`, `CardRunState` (campo novo + reset)
- Create (via eval Unity): `Assets/Settings/Cards/Items/V0.3/item_auto_ultimate.asset`; entrada no `Assets/Resources/CardCatalog.asset`

**Interfaces:**
- Consumes: `UltimateCardRules.AutoDue`, `CardStat.AutoUltimate`
- Produces: `public bool HeroController.TryFreeUltimate()` — true se a Ultimate saiu; `CardRunState.AutoUltimateElapsed : float`

- [ ] **Step 1:** `TryFreeUltimate()`: retorna false se `isDead`, `isTrapped`, `isAttacking`, `IsUltimateActive`, `!CanUseUltimate()`; senão `ApplyAim(AutoPlayUltimateAim())`, `UseUltimate()`, `GameEvents.UltimateUsed()`, true. Não toca energia nem `ultimateEnergyLockoutRemaining`, nunca chama `CancelUltimate`.
- [ ] **Step 2:** `HeroStateCardEffects.UpdateAutoUltimate(hero, dt)` depois de `UpdateAbyss`: nível = `Cards.Level(CardAbility.None, CardStat.AutoUltimate)`; nível 0 → zera o relógio; senão soma `dt`, e se `AutoDue` e `hero.TryFreeUltimate()` → relógio = 0. `CardRunState.AutoUltimateElapsed` zerado no reset da run.
- [ ] **Step 3:** Recompilar — `bash Temp/rc.sh` → `status: completed`, sem erros no console.
- [ ] **Step 4:** Asset pelo eval: cópia de `item_lodestone.asset` → id/nome `item_auto_ultimate`, título "Auto Ultimate", descrição `Casts your Ultimate for free every {0}s`, `ability` 0, `stat` 89, `maxLevel` 5, `requiredTags` 0, `healthPerLevel` 0.1, ícone = o da carta de Ultimate do Barbarian; adicionar ao catálogo; `L10nContentSync.Run()`; pt-BR "Ultimate Automática" / `Solta a Ultimate de graça a cada {0}s`; linhas no CSV; `L10nSpreadsheet.Export()`.
- [ ] **Step 5:** Play pelo Main_Menu (eval com `testAlwaysOfferCards` = `item_auto_ultimate` só durante o teste, nível 5): log mostra a Ultimate saindo a cada ~20 s com energia intacta. Esperado: ≥2 disparos em 45 s, energia não zerada por eles.
- [ ] **Step 6: Commit** — `feat(cartas): Ultimate Automática`.

---

### Task 3: Ultimate em Leque (Mage + Ranger)

**Files:**
- Modify: `Assets/Scripts/Player/Heroes/Mage.cs:515-550`, `Assets/Scripts/Player/Heroes/Ranger.cs:549-575`
- Create (eval): `Assets/Settings/Cards/Upgrades/Mage/mage_ultimate_fan.asset`, `Assets/Settings/Cards/Upgrades/Ranger/ranger_ultimate_fan.asset`; catálogo

**Interfaces:**
- Consumes: `UltimateCardRules.FanOffsets`, `MageFanSpacing`, `RangerFanSpacing`; extra = `Mathf.RoundToInt(HeroController.Cards.Sum(CardAbility.Ultimate, CardStat.ProjectileCount))` (igual Barbarian.cs:626)

- [ ] **Step 1 (Mage):** sem extra → código de hoje. Com extra: quantidade = 1 + extra (+2 quando a Trindade dispara), todas a 15° (`FanOffsets`), dano cheio; `trackForTrail` só na bola de índice `count / 2` e só se `self`.
- [ ] **Step 2 (Ranger):** sem extra → código de hoje (com ou sem Chuva de Lâminas). Com extra: facas por direção = (Chuva ? 2 : 1) + extra, a 10° (`FanOffsets`), cada uma via `LaunchKnife`.
- [ ] **Step 3:** `bash Temp/rc.sh` → completed, sem erros.
- [ ] **Step 4:** Assets pelo eval, cópia de `barbarian_ultimate_projectiles` (stat 12, ability 3, `valuePerLevel` 1) com `heroId` Mage/Ranger, `maxLevel` 5, ícone = o de uma carta de Ultimate do próprio herói. EN: "Fireball Fan" / `+{0} Ultimate fireball in a fan`; "Knife Fan" / `+{0} knife per direction in a fan`. PT: "Leque de Fogo" / `+{0} bola de fogo da Ultimate em leque`; "Leque de Facas" / `+{0} faca por direção em leque`. Catálogo + localização + CSV.
- [ ] **Step 5:** Play pelo Main_Menu, nível 2 em cada: Mage solta 3 bolas abertas; Ranger 3 facas por direção (24 no total). Conferir por contagem de `MageFireball`/`RangerKnife` ativos após a Ultimate.
- [ ] **Step 6: Commit** — `feat(cartas): Ultimate em Leque (Mage e Ranger)`.

---

### Task 4: Ultimate Estilhaçada (3 projéteis + 3 cartas)

**Files:**
- Modify: `Assets/Scripts/Player/HeroProjectile.cs`, `Assets/Scripts/Player/RangerKnife.cs`, `Assets/Scripts/Player/MageFireball.cs`, `Barbarian.FireUltimateVolley`, `Ranger.LaunchKnife`, `Mage.SpawnUltimateFireball`
- Create (eval): `barbarian_ultimate_shatter`, `ranger_ultimate_shatter`, `mage_ultimate_shatter` em `Assets/Settings/Cards/Upgrades/<Herói>/`; catálogo

**Interfaces:**
- Consumes: `UltimateCardRules.ShatterPercent`, `ShardAngles`, `ShardScale`; nível = `HeroController.Cards.Level(CardAbility.Ultimate, CardStat.UltimateShatter)`
- Produces: `public void SetShatter(float percent)` nos 3 projéteis (0 = desligado)

- [ ] **Step 1 (HeroProjectile):** campos `shatterPercent`, `isShard`, `shattered`, `ignoreTarget` (zerados em `ResetForReuse`). Acerto: pula `ignoreTarget`; no 1º acerto com `shatterPercent > 0 && !isShard` → 3 estilhaços (`SpawnLike`, escala × `ShardScale`, reserva = dano do acerto × percent, distância que sobra, `SetOwner`, `isShard = true`, `ignoreTarget = enemy`).
- [ ] **Step 2 (RangerKnife):** mesmo, reaproveitando `SpawnChild` com fator de escala (estilhaço = filho, então já não faz Split/Ricochet); só no 1º acerto em voo.
- [ ] **Step 3 (MageFireball):** guarda o monstro que fez explodir; em `AnimationExplosionHitEvent`, se `shatterPercent > 0 && !isShard` e explodiu por acerto → 3 bolas (`SpawnLike`, escala × 0,5, impacto/chão/queimadura × percent, raios × 0,5, `isShard`, `ignoreTarget`). `ignoreTarget` também fica fora do dano da explosão do estilhaço.
- [ ] **Step 4:** Lançadores chamam `SetShatter(UltimateCardRules.ShatterPercent(nível))` (vale pro clone também).
- [ ] **Step 5:** `bash Temp/rc.sh` → completed, sem erros.
- [ ] **Step 6:** Assets pelo eval: cópia de `barbarian_ultimate_projectiles`, `stat` 90, `valuePerLevel` 1, `maxLevel` 5, `heroId` de cada. EN "Shattering Ultimate" / `Ultimate hits burst into 3 shards with {0} of the damage`; PT "Ultimate Estilhaçada" / `Acertos da Ultimate soltam 3 estilhaços com {0} do dano`. Catálogo + localização + CSV.
- [ ] **Step 7:** Play pelo Main_Menu, nível 5, um herói por vez: no acerto aparecem 3 projéteis menores; nenhum estilhaço gera estilhaço (contagem estabiliza).
- [ ] **Step 8: Commit** — `feat(cartas): Ultimate Estilhaçada (Barbarian, Ranger, Mage)`.

---

### Task 5: Fechamento

- [ ] **Step 1:** `testAlwaysOfferCards` vazio; suíte cheia `bash .superpowers/tools/edittests.sh` → 0 falhas novas (só as 3 BagTests conhecidas).
- [ ] **Step 2:** Commit do spec + plano + memória (`project_cartas_impactantes_leva1.md` / MEMORY.md).
