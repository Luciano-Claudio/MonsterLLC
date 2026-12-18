# UI fase 2 — seleção e loading — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** herói/mapa em mestre-detalhe (sem rolagem, sem popup) e loading com etapas ✓/●/○ e dicas que trocam.

**Architecture:** regras puras e testáveis (`LoadingSteps`, `LoadingTips`) em `Core/UI`; um componente `MenuDetailPanelUI` preenche o painel da direita a partir do card em foco (mouse ou controle); `HeroCardHoverUI`/`WorldCardHoverUI` passam a avisar o painel em vez de abrir popup. A cena é rearrumada por eval.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, evals do Unity CLI.

**Spec:** docs/superpowers/specs/2026-12-18-ui-fase2-selecao-loading-design.md

## Global Constraints

- Texto ao usuário em pt-BR; chaves novas em `UiStrings` (EN) + pt-BR na tabela "UI Text" (`L10nCodeStringsSync.Run()` → `L10nSpreadsheet.Export()`).
- Etapas, nesta ordem: Carregando a cena → Criando o herói → Gerando o mundo → Entrando no mundo. Dica troca a cada 5 s; 20 dicas; nunca a mesma 2× seguidas. Sem atraso artificial.
- Random no loading mostra "Mapa aleatório" (não revela o sorteado).
- Cena só por eval, backup + `git diff` antes/depois. Evals em Play: save de teste dentro do Play e `cp` do backup + `cmp` do profile.json real no fim.
- Nunca `git stash`; commit com caminhos explícitos; rodapé `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. Etapa repetida ou fora de ordem (ex.: `SetStep(Hero)` duas vezes, ou pular de Scene para World) → a lista nunca volta atrás (teste na Task 1).
2. Progresso da etapa fora de 0..1 → barra presa em 0..1 (teste na Task 1).
3. Lista de dicas com 1 só dica → não trava procurando outra (teste na Task 1).
4. Herói sem especialização no catálogo → painel mostra o resto sem erro (teste na Task 2).
5. Card em foco por controle (sem mouse) → painel atualiza (verificado na Task 3 por `OnSelect`).

---

### Task 1: Regras do loading (etapas e dicas)

**Files:** Create `Assets/Scripts/Core/UI/LoadingSteps.cs`, `Assets/Scripts/Core/UI/LoadingTips.cs`; Test `Assets/Tests/EditMode/LoadingStepsTests.cs`, `LoadingTipsTests.cs`.

**Interfaces — Produces:**
- `enum LoadingStep { Scene, Hero, World, Enter }`
- `static class LoadingSteps`: `const int Count = 4`; `static LoadingStep Advance(LoadingStep current, LoadingStep next)` (nunca volta); `static float Overall(LoadingStep step, float stepProgress01)` = `(int(step) + clamp01(p)) / 4`; `static string Mark(LoadingStep row, LoadingStep current)` = "✓" se row < current, "●" se igual, "○" se maior.
- `static class LoadingTips`: `const float SecondsPerTip = 5f`; `static int Next(int current, int count, float random01)` — sorteia outro índice ≠ current (count ≤ 1 → 0).

- [ ] Testes: `Overall(Scene,0)=0`, `Overall(World,0.5)=0.625`, `Overall(Enter,1)=1`, `Overall(Hero,2)=0.5`, `Overall(Hero,-1)=0.25`; `Advance(World,Hero)=World`, `Advance(Scene,World)=World`; `Mark(Scene,World)="✓"`, `Mark(World,World)="●"`, `Mark(Enter,World)="○"`; `Next(3,20,r)≠3` para r em {0, 0.15, 0.5, 0.99}; `Next(0,1,0.7)=0`; `Next(-1,20,0)` válido em 0..19.
- [ ] RED → implementar → GREEN (`edittest-filter.sh LoadingStepsTests` e `LoadingTipsTests`).
- [ ] Commit `feat(loading): regras de etapas e dicas`.

### Task 2: Textos (etapas, dicas, painel)

**Files:** Modify `Assets/Scripts/Core/Localization/UiStrings.cs`; Create `Assets/Scripts/Core/UI/MenuDetailText.cs`; Test `Assets/Tests/EditMode/MenuDetailTextTests.cs`; localização por eval.

**Interfaces — Produces:**
- `UiStrings.LoadingStepScene/Hero/World/Enter` ("Loading scene", "Creating hero", "Generating world", "Entering world"); `UiStrings.LoadingRandomMap` ("Random map"); `UiStrings.LoadingTips` = `LocString[20]` (campos `Tip01..Tip20`, chaves `ui.tip.01..20`).
- `static class MenuDetailText`: `static string Specs(IReadOnlyList<(string name, string desc)> specs)` — por spec: `<color=#FFD966>{name}</color>\n{desc}`, separadas por linha em branco; lista vazia/null → "".
- [ ] Testes de `Specs`: 2 specs na ordem dada; vazio → ""; null → "".
- [ ] pt-BR por eval: etapas "Carregando a cena", "Criando o herói", "Gerando o mundo", "Entrando no mundo"; "Mapa aleatório"; 20 dicas (jogo real: Auto Play, Shift, Ultimate, cartas, loja Upgrades, Arma Lendária, mapas-desafio, Random +50% de ouro, pets, curas…). Exportar a planilha.
- [ ] Commit `feat(ui): textos das etapas, dicas e painel de detalhes`.

### Task 3: Herói e mapa em mestre-detalhe

**Files:** Create `Assets/Scripts/UI/MenuDetailPanelUI.cs`; Modify `HeroCardHoverUI.cs`, `WorldCardHoverUI.cs`, `MainMenuNavigationUI.cs`; cena por eval `.superpowers/tools/evals/ui-fase2-selecao.cs`.

**Interfaces:**
- `MenuDetailPanelUI` (no `Detail_Panel` de cada painel; filhos `Portrait`, `Name`, `Stats`, `Body`): `void Show(Sprite portrait, string name, string stats, string body)`.
- `HeroCardHoverUI.Setup(heroKey, table, MenuDetailPanelUI panel, Sprite portrait)` e `WorldCardHoverUI.Setup(worldKey, table, panel, portrait)`; implementam `IPointerEnterHandler` + `ISelectHandler`, chamam `Show` (nada de PopupController). Herói: stats = `PopupRichText.HeroStats`, body = `MenuDetailText.Specs` (slot 0, depois 1, de `SpecializationCatalog.ForHero`) + linha em branco + história. Mapa: body = história + regras (mesmo texto do popup atual); Random = texto do Random.
- `MainMenuNavigationUI`: cards achados em `Hero_Grid` / `Map_Grid`; ao abrir cada tela, mostra o 1º card no painel.
- [ ] Eval (backup da cena): grade 5 colunas fora da rolagem (`Hero_Grid`/`Map_Grid`, scroll view apagado), escala para caber à esquerda; `Detail_Panel` à direita com Menu_Stats_7 fatiado (igual à loja).
- [ ] Screenshot das 2 telas (Play, save de teste + restauração): 10 e 6 cards inteiros, painel preenchido em pt-BR.
- [ ] Commit `feat(menu): herói e mapa com painel de detalhes`.

### Task 4: Loading com etapas e dicas

**Files:** Modify `Assets/Scripts/UI/LoadingScreenUI.cs`, `GameplayBootstrap.cs`, `MainMenuUI.cs`; cena por eval `.superpowers/tools/evals/ui-fase2-loading.cs`.

**Interfaces:**
- `LoadingScreenUI.SetHeader(string title, string subtitle)`, `SetStep(LoadingStep step, float progress01 = 0f)` (usa `LoadingSteps.Advance/Overall/Mark`, atualiza barra e as 4 linhas `Steps/Step_0..3`), dica em `Tip` troca a cada `LoadingTips.SecondsPerTip` (tempo real).
- Chamadas: LoadScene → `SetStep(Scene, p)` no loop; `GameplayBootstrap` → `Hero` antes do SpawnHero, `World` enquanto espera `IsInitialAreaReady`, `Enter` antes do clarear; `MainMenuUI.StartRun` → `SetHeader(nome do herói, mapa ou "Mapa aleatório")`.
- [ ] Eval (backup): `Title`, `Subtitle`, `Steps/Step_0..3`, `Tip` no canvas LoadingScreen.
- [ ] Screenshot do loading em Play (save de teste + restauração).
- [ ] Suíte inteira (0 falhas além das 3 BagTests).
- [ ] Commit `feat(loading): etapas com ✓ e dicas que trocam`.
