# Resumo final da run — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** No fim da run, 6 abas (Resumo, Dano, Defesa, Cura, Vida, Build) mostram por fonte o que carregou a build, nos painéis Game Over e Victory com fundo `Shop_Painel_1`.

**Architecture:** Etiqueta de fonte estática (`StatSourceScope`, padrão do `DamageTextFlags.Crit`) ligada em volta de cada ponto de dano/cura; o acumulador `RunStats` lê a etiqueta nos pontos centrais (`EnemyController.TakeDamage`, `HeroController.Heal`, `HeroController.TakeDamage`). Regras puras de divisão/porcentagem em `RunStatsRules`. A tela (`RunSummaryScreen`) monta as abas a partir de `RunStats`; os painéis são construídos por um builder de Editor só nos 2 painéis.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, TMP, Unity Localization, CLI eval.

**Spec:** `docs/superpowers/specs/2026-12-10-resumo-final-run-design.md`

## Global Constraints

- Sem etiqueta → fonte `"other"` ("Outros"); nunca descartar valor.
- Dano causado = vida realmente tirada (`min(amount, vida antes)`), não o golpe cheio (senão overkill infla).
- % de cada aba somam exatamente 100 (maior resto).
- Números pelo `LargeNumberFormatter.Format`; tempo `RunSummaryRules.FormatTime`.
- Estilo créditos: título 72 dourado, seção 46 dourado, corpo 38 branco, nota 28; fonte ChakraPetch; escala inteira de pixel art.
- Cena `_TestScene`: mexer SÓ em `GameOver_Painel` e `Victory_Painel` via builder (SerializedObject/Editor), `git diff` antes e depois; nunca rodar o restyle do menu.
- Textos: EN em `UiStrings`, pt-BR na tabela + planilha antes de Import+Export.
- Suíte só com código novo; commit com caminhos explícitos; nunca `git stash`; push/merge só com aprovação.

## Review Focus

- Run que termina sem nenhum dano/cura (morreu no segundo 5): abas vazias mostram "—", sem divisão por zero. Teste no Task 1.
- Duas runs seguidas (domain reload OFF): estatística da run anterior não vaza. Teste no Task 2 (reset) e eval do Task 9.
- Etiqueta presa: exceção dentro de um `using` não pode deixar a fonte ligada (struct `IDisposable` restaura a anterior). Teste no Task 2.
- Dano no herói durante imunidade (rolagem/Coruja/Fúria Final) conta como evitado, não como tankado. Teste no Task 5.
- Lista longa (30+ cartas) rola dentro da aba sem sair do painel. Conferido no screenshot do Task 8.

---

### Task 1: Regras puras

**Files:** Create `Assets/Scripts/Core/RunStats/RunStatsRules.cs`; Test `Assets/Tests/EditMode/RunStatsRulesTests.cs`

**Interfaces — Produces:**
- `RunStatsRules.SplitProportional(float total, IReadOnlyList<float> weights) -> float[]` (soma = total; pesos 0 ⇒ tudo 0).
- `RunStatsRules.SplitMultiplicative(float baseValue, IReadOnlyList<float> factors) -> float[]` (regra do log: ganho total `base·(Πf−1)` dividido por `ln f_i / Σ ln f`; fatores ≤ 1 contam 0 no ganho e viram perda à parte com a mesma regra).
- `RunStatsRules.Percents(IReadOnlyList<double> values) -> int[]` (maior resto, soma 100; tudo 0 ⇒ tudo 0).
- `RunStatsRules.Ranked(IReadOnlyDictionary<string,double>) -> List<KeyValuePair<string,double>>` (desc, empate por id).

- [ ] **Step 1: Testes** — `SplitProportional(90,[1,2]) == [30,60]`; `SplitProportional(10,[0,0]) == [0,0]`; `SplitMultiplicative(100,[2,2])` = `[150,150]` (ganho 300); `SplitMultiplicative(100,[1])==[0]`; `Percents([1,1,1])` soma 100 e = `[34,33,33]`; `Percents([0,0])==[0,0]`; `Ranked` ordena desc.
- [ ] **Step 2:** `bash .superpowers/tools/edittest-filter.sh RunStatsRulesTests` → erro de compilação.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** Mesmo comando → verde.
- [ ] **Step 5:** Commit `feat(resumo): regras puras do resumo da run`.

### Task 2: Acumulador + etiqueta + pontos centrais

**Files:** Create `Assets/Scripts/Core/RunStats/StatSource.cs`, `Assets/Scripts/Core/RunStats/RunStats.cs`; Modify `Enemies/EnemyController.cs` (TakeDamage), `Player/Heroes/HeroController.cs` (Heal), `Player/Cards/CardRunStateReset.cs` (reset); Test `Assets/Tests/EditMode/RunStatsTests.cs`

**Interfaces — Produces:**
- `StatSource` (static): ids `skill:<slot>`, `card:<cardId>`, `dot:<StatusEffectType>`, `pet`, `clone`, `shop:<stat>`, `perk`, `base`, `regen`, `pickup`, `other`; `StatSource.Current` (string, null = other); `StatSource.Push(string id) -> Scope` (`readonly struct Scope : IDisposable`, Dispose restaura o anterior).
- `RunStats` (static): `Reset()`; `AddDealt(string src, float amount, bool crit)`; `AddHeal(string src, float effective, float wasted)`; `AddTaken(string attacker, float amount)`; `AddAvoided(string src, float amount)`; `AddKill(bool miniBoss, bool boss)`; leitura: `Dealt/Healed/Avoided` (`IReadOnlyDictionary<string, SourceTotals>` com `Amount, Hits, Crits, Biggest`), `Taken`, `HitsTaken`, `BiggestTaken`, `TopAttacker`, `HealWasted`, `Kills/MiniBosses/Bosses`, `BiggestHit` (valor+fonte).
- `EnemyController.TakeDamage`: depois de aplicar, `RunStats.AddDealt(StatSource.Current ?? "other", vidaAntes - vidaDepois, DamageTextFlags.Crit)` — só quando o dano veio do herói (não de outro monstro/armadilha: monstro→monstro não existe; armadilha usa etiqueta `trap` ignorada).
- `HeroController.Heal`: `RunStats.AddHeal(src, efetivo, pedido - efetivo)`.
- Reset em `CardRunStateReset.HandleRunStart`.

- [ ] **Step 1: Testes** — Push/Dispose restaura (aninhado e com exceção); AddDealt acumula Hits/Crits/Biggest; Reset zera tudo; fonte null vira `other`.
- [ ] **Step 2:** filtro `RunStatsTests` → falha de compilação.
- [ ] **Step 3:** Implementar + ganchos centrais + abates via `GameEvents.OnEnemyKilledDetailed/OnMiniBossKilled/OnFinalBossKilled` (inscrição no `CardRunStateReset`).
- [ ] **Step 4:** filtro verde; `bash Temp/rc.sh` limpo.
- [ ] **Step 5:** Commit `feat(resumo): acumulador e etiqueta de fonte`.

### Task 3: Etiquetar o dano dos botões e dos DoTs

**Files:** Modify `Player/HeroDamage.cs` (Direct), `Core/StatusEffectController.cs`, `Player/Heroes/HeroController.cs` (`SkillSourceFor(CardAbility) -> string`: Primary→`skill:0`, Shift→`skill:1`, Ultimate→`skill:2`, com a troca do Bombardier: bomba do primário é slot 0 e pulso da Ultimate slot 2 — o slot do HUD, como no tooltip)
**Interfaces — Produces:** `HeroController.SkillSourceFor(CardAbility ability) -> string`; `StatusEffectController` guarda `string source` por tipo no `ApplyStatusEffect` (`StatSource.Current`, ou `dot:<tipo>` se nulo) e usa `Push("dot:<tipo>")` no tick.
Regra: o dano direto vai para quem etiquetou (carta/pet) se houver etiqueta; senão `HeroDamage.Direct` usa `SkillSourceFor(ability)`. DoT sempre `dot:<tipo>` (o spec separa DoT por tipo).
- [ ] **Step 1:** Eval `.superpowers/tools/evals/run-stats.cs` (Play pelo Main_Menu, Auto Play ligado 60 s, cada herói ativo uma spec): imprime `RunStats.Dealt` ranqueado e a % de `other`. Rodar → `other` ~100% (ainda sem etiqueta nos botões).
- [ ] **Step 2:** Implementar.
- [ ] **Step 3:** Eval → `skill:*` e `dot:*` aparecem; anotar `other` restante por herói.
- [ ] **Step 4:** Commit `feat(resumo): dano por skill e por DoT`.

### Task 4: Etiquetar cartas, pets, clone e o resto

**Files:** os chamadores de `.TakeDamage(` em monstros fora de `HeroDamage`/DoT (`grep -rn "\.TakeDamage(" Assets/Scripts --include=*.cs`, ~51), envolvendo cada um com `using (StatSource.Push(...))`: carta → `card:<id>`; pet → `pet`; clone → `clone`; projétil/área de skill que bate por fora do Direct → `SkillSourceFor(ability)`.
- [ ] **Step 1:** Eval do Task 3 com uma build de cartas ofensivas (`HeroCards.Instance.Grant` de 6 cartas de dano de item: Blast Charm, espinhos, pets etc. — escolher as que o grep mostrar) → `other` alto.
- [ ] **Step 2:** Etiquetar.
- [ ] **Step 3:** Eval → `other` ≤ 5% do dano em todos os heróis; anotar no ledger o que sobrou.
- [ ] **Step 4:** Suíte completa → verde (+3 BagTests conhecidos). Commit `feat(resumo): dano por carta, pet e clone`.

### Task 5: Defesa (tankado, evitado, atacante) e vida máxima

**Files:** Modify `HeroController.cs` (TakeDamage, AddShield, novo `DescribeMaxHealth(List<(string src, float amount)>)`), `Core/Cards/CardBonuses.cs` (contribuição por carta), causadores de dano no herói (`grep -rn "TakeDamage(" Enemies` que chamam o herói) com `StatSource.Push("enemy:<nome>")`.
**Interfaces — Produces:**
- `CardBonuses.Contributions(CardAbility, CardStat) -> IReadOnlyList<(string cardId, float value)>` preenchido no `Recompute`.
- Em `HeroController.TakeDamage`: imune (qualquer `return` de imunidade) ⇒ `AddAvoided(<fonte da imunidade>, amount)` (`skill:1` para rolagem/Coruja/camuflagem; `card:<id>` para Ember; `other` para ResumeGrace — que NÃO deve contar: ignorar); redução somada ⇒ evitado dividido por `SplitProportional` entre `perk` (DamageReductionPercent), cada carta DamageTaken e `ExtraReduction` (`card:` da fonte que a deu ou `other`); condicional ⇒ `skill:1`; Avatar ⇒ `card:<avatar>`; escudo absorvido ⇒ fonte gravada no `AddShield` (`StatSource.Current`); o que sobra ⇒ `AddTaken(StatSource.Current ?? "other", amount)`.
- `DescribeMaxHealth`: base `stats.maxHealth` + `SplitMultiplicative` entre `perk` (MaxHealthMultiplier·Central), cartas (`Cards.Get(None,MaxHealth)` dividido por carta via Contributions), `shop:maxhealth`, Titan, condicional (`skill:1`).
- [ ] **Step 1: Teste EditMode** do `Contributions` (2 cartas de MaxHealth níveis diferentes → valores por carta somam o Sum). Eval: herói com Iron Plate + Fúria Protetora leva dano → `Avoided` tem as 2 fontes; durante a rolagem do Rogue → todo dano em `Avoided[skill:1]`, `Taken` não sobe.
- [ ] **Step 2:** Implementar.
- [ ] **Step 3:** Teste + eval verdes. Commit `feat(resumo): defesa e vida por fonte`.

### Task 6: Cura por fonte + contadores restantes

**Files:** os 13 chamadores de `Heal(`/`HealFromCard(` do herói (lista: `grep -rn "\bHeal(\|HealFromCard(" Assets/Scripts/Player Assets/Scripts/World`), cada um com a fonte: Fúria/Shift → `skill:1`; lifesteal de carta/perk → `card:<id>`/`perk`; regen → `regen`; Meat/poção/BloodOrb → `pickup`. `RunStats` ganha: `Level`, `Chests`, `Vendors`, `Rerolls`, `Escapes` (Cheat Death/Ember/Revival), `CardPicks` (id, nível final, minuto via `DayTimer.Instance.RunElapsed`), lidos dos eventos/contadores existentes (`GameEvents.OnCardGranted`, abrir baú, abrir vendor, `HeroCards.Reroll`).
- [ ] **Step 1:** Eval: Barbarian em Fúria batendo → `Healed[skill:1]` > 0; pegar Meat → `pickup`; `HealWasted` sobe com vida cheia. Rodar → falha.
- [ ] **Step 2:** Implementar.
- [ ] **Step 3:** Eval verde; suíte. Commit `feat(resumo): cura por fonte e contadores`.

### Task 7: Textos e nomes de fonte

**Files:** `Core/Localization/UiStrings.cs` (rótulos: abas Summary/Damage/Defense/Healing/Health/Build; linhas Hero, Map, Level, Kills, MiniBosses, Bosses, TotalDamage, Dps, BiggestHit, Crits, DamageTaken, HitsTaken, BiggestTaken, TopAttacker, Avoided, Healed, Wasted, BaseHealth, FinalHealth, Escapes, Chests, Vendors, Rerolls, CardsPicked, Items, Upgrades, Stats, Other, Base, Regen, Pickup, Perks, Pet, Clone, Shop); Create `Core/RunStats/StatSourceNames.cs` com `Label(string id, HeroController hero) -> string` (skill → `hero.SkillTitle(slot)`; card → título traduzido da carta; dot → nome traduzido do status; enemy → nome do monstro; resto → UiStrings); pt-BR na tabela + planilha.
- [ ] **Step 1: Teste EditMode** de `Label` para `other`, `regen`, id desconhecido (→ "Outros"/"Other").
- [ ] **Step 2–3:** Implementar; `L10nCodeStringsSync.Run()`; pt-BR na planilha; Import+Export.
- [ ] **Step 4:** Commit `feat(resumo): textos do resumo`.

### Task 8: Tela — painéis com abas

**Files:** Create `Assets/Editor/UI/RunSummaryPanelBuilder.cs` (menu `Tools/UI/Montar resumo da run`: em cada um dos 2 painéis troca o fundo para `Shop_Painel_1` em escala inteira, cria barra de abas (6 botões) e área com ScrollRect+Mask+VerticalLayoutGroup e um template de linha `nome | valor | % | barra`; mantém Time/Total/Back_To_Menu e os textos de título existentes); Modify `UI/RunSummaryScreen.cs` (`Show` preenche as 6 abas a partir de `RunStats`/`StatSourceNames`, aba Resumo aberta; vazio ⇒ "—"; aba Build = cartas de `RunStats.CardPicks` em Itens/Upgrades/Stats + especialização + níveis comprados da loja permanente (`PermanentBonuses`/save, só os > 0); DPS = dano total ÷ tempo sobrevivido).
- [ ] **Step 1:** `git diff` da cena limpo; rodar o builder; `git diff --stat` mostra só `_TestScene.unity`; conferir que os objetos fora dos 2 painéis não mudaram.
- [ ] **Step 2:** Screenshot em preview scene (técnica dos créditos) dos 2 painéis com dados falsos (30 cartas, 15 fontes) em `Temp/resumo-gameover.png` e `Temp/resumo-victory.png`; olhar e ajustar até caber e rolar.
- [ ] **Step 3:** Commit `feat(resumo): tela do resumo com 6 abas`.

### Task 9: Conferência final

- [ ] **Step 1:** Eval de run completa: Auto Play até morrer (e uma vitória forçada via `GameEvents.RunEnded(true)`), 2 runs seguidas; confere: % de cada aba somam 100, `other` ≤ 5%, abates = contador do jogo, 2ª run começa zerada, tela abre sem erro, EN e pt-BR.
- [ ] **Step 2:** Screenshot em Play das 6 abas (pt-BR).
- [ ] **Step 3:** Suíte; ledger; memória; relatório ao usuário com as imagens.
