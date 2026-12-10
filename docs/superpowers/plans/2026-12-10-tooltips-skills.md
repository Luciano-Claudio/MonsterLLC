# Tooltips das skills no HUD — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Passar o mouse nos 3 ícones de skill do HUD mostra nome, texto e números ao vivo da skill, nos 5 heróis ativos × 2 specs.

**Architecture:** Regra pura `SkillTooltipRules` monta o texto (descrição + linhas "Rótulo: valor"). `HeroController.DescribeSkill(slot, lines)` virtual: a base põe recarga (slots 0/1) e custo de Energia (slot 2); cada herói acrescenta as linhas dele usando as MESMAS contas da skill. Textos (nome/descrição por spec e slot) ficam no `SpecializationDefinition` em inglês e viram tradução `skill.<specId>.<slot>.name/desc` pelo `L10nContentSync`. Componente `SkillHoverUI` nos 3 botões do `SkillsHUDUI` abre `PopupController.ShowSimple`.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity Localization, CLI eval (`.superpowers/tools/evals/`).

**Spec:** `docs/superpowers/specs/2026-12-10-tooltips-skills-design.md`

## Global Constraints

- Tudo em pt-BR na conversa; textos do jogo em EN (asset) + pt-BR (tabela/planilha).
- Números sempre lidos na hora do hover — nenhum valor fixo no texto (o ×10 vem depois).
- Número da caixa = mesma conta que a skill usa; nunca uma conta paralela.
- Slot = posição no HUD: 0 primário, 1 Shift, 2 Ultimate (no Bombardier o slot 0 é a bomba).
- Dano: `LargeNumberFormatter.Format`; segundos com 1 casa ("1,2 s" em pt-BR, "1.2 s" em EN); área em % do base ("130%").
- Tradução: mudar EN pelo asset + `L10nContentSync.Run()`; pt-BR na tabela E na planilha antes de `L10nSpreadsheet.Import()+Export()` (Import sobrescreve a tabela com a planilha).
- Controle: sem tooltip. Heróis inativos: fora.
- Suíte só quando há código novo; commit com caminhos explícitos; nunca `git stash`; push/merge só com aprovação.

## Review Focus

- Hover antes de escolher a spec (início da run): caixa sem texto de spec → mostrar nome genérico ("Primary Attack"/"Shift"/"Ultimate") + só os números, sem exceção. Teste no Task 2.
- Bombardier: slot 0 tem que descrever a bomba e o slot 2 o pulso (ordem do HUD, não do código). Teste no Task 6.
- Popup aberto quando o herói morre / a cena troca: tem que sumir (OnDisable do hover chama Hide). Teste no Task 2 (eval).
- Idioma trocado no meio da run: o texto é lido no hover, não guardado. Coberto pelo eval do Task 7 (lê em EN e pt-BR).
- Herói sem override (algum caminho esquecido): ainda mostra a linha da base, nunca caixa vazia. Teste no Task 2.

---

### Task 1: Regra pura de montagem do texto

**Files:**
- Create: `Assets/Scripts/Core/UI/SkillTooltipRules.cs`
- Test: `Assets/Tests/EditMode/SkillTooltipRulesTests.cs`

**Interfaces:**
- Produces: `public readonly struct SkillStatLine { public readonly LocString Label; public readonly string Value; public SkillStatLine(LocString label, string value) }`
- Produces: `SkillTooltipRules.Seconds(float seconds, bool comma) -> string` ("1,2 s"/"1.2 s"); `Percent(float factor) -> string` (1.3 → "130%"); `Compose(string description, IReadOnlyList<(string label, string value)> lines) -> string` (descrição, linha em branco, uma linha "Rótulo: valor" por item; sem linhas = só a descrição; descrição vazia = só as linhas).
- Produces em `UiStrings`: `SkillDamage("ui.skill.damage","Damage")`, `SkillArea("ui.skill.area","Area")`, `SkillCooldown("ui.skill.cooldown","Cooldown")`, `SkillEnergyCost("ui.skill.energy_cost","Energy cost")`, `SkillDuration("ui.skill.duration","Duration")`, `SkillCount("ui.skill.count","Count")`, e nomes genéricos `SkillPrimaryName("ui.skill.primary","Primary Attack")`, `SkillShiftName("ui.skill.shift","Shift")`, `SkillUltimateName("ui.skill.ultimate","Ultimate")`.

- [ ] **Step 1: Testes** — `Seconds(1.25f,true)=="1,3 s"`, `Seconds(1.2f,false)=="1.2 s"`, `Percent(1.3f)=="130%"`, `Percent(1f)=="100%"`, `Compose("Faz X.", [("Dano","20"),("Recarga","1,2 s")]) == "Faz X.\n\nDano: 20\nRecarga: 1,2 s"`, `Compose("Faz X.", []) == "Faz X."`, `Compose("", [("Dano","20")]) == "Dano: 20"`.
- [ ] **Step 2:** `bash Temp/rc.sh` → erro de compilação (tipos não existem).
- [ ] **Step 3:** Implementar `SkillStatLine`, `SkillTooltipRules` e as `LocString` em `UiStrings`.
- [ ] **Step 4:** `bash .superpowers/tools/edittest-filter.sh SkillTooltipRulesTests` → todos verdes.
- [ ] **Step 5:** Commit `feat(ui): regra de texto dos tooltips das skills`.

### Task 2: Base no herói + hover no HUD

**Files:**
- Modify: `Assets/Scripts/Player/Heroes/HeroController.cs` (perto de `UltimateEnergyNeeded`)
- Create: `Assets/Scripts/UI/SkillHoverUI.cs`
- Modify: `Assets/Scripts/UI/SkillsHUDUI.cs` (adiciona `SkillHoverUI` nos 3 botões, como `InventoryHudUI` faz com `HudCardHoverUI`)
- Create: `.superpowers/tools/evals/skill-tooltips.cs` (git-ignored)

**Interfaces:**
- Consumes: Task 1.
- Produces: `public virtual void DescribeSkill(int slot, List<SkillStatLine> lines)` em `HeroController` — base: slot 0 = recarga do primário (segundos do `attackCooldown` efetivo), slot 1 = recarga do Shift (`secondaryAbilityCooldown` efetivo, com cartas), slot 2 = `UltimateEnergyNeeded` arredondado. Herói sobrescreve chamando `base.DescribeSkill` e acrescentando.
- Produces: `public string SkillTitle(int slot)` / `public string SkillDescription(int slot)` em `HeroController` — leem `Loc.Content(LocKeys.SkillName(specId, slot), fallback)` e `LocKeys.SkillDescription`; sem spec = nome genérico (`UiStrings.Skill*Name`) e descrição vazia.
- Produces: `LocKeys.SkillName(string specId, int slot) => $"skill.{specId}.{slot}.name"`, `LocKeys.SkillDescription(...) => ".desc"`.
- `SkillHoverUI.Setup(int slot)`; OnPointerEnter → `PopupController.ShowSimple(gameObject, hero.SkillTitle(slot), SkillTooltipRules.Compose(...))`; OnPointerExit e OnDisable → `Hide()`.

- [ ] **Step 1:** Eval `skill-tooltips.cs` (Play pelo Main_Menu): para cada herói ativo × slot da spec, chama `OnPointerEnter` do `SkillHoverUI` de cada botão e lê o título/descrição do popup; imprime; checa (a) título não vazio, (b) ≥ 1 linha de número, (c) antes da spec ser escolhida mostra nome genérico, (d) depois de carregar o Main_Menu o popup está escondido. Rodar → falha (componente não existe).
- [ ] **Step 2:** Implementar base + `SkillHoverUI` + ligação no `SkillsHUDUI`.
- [ ] **Step 3:** `bash Temp/rc.sh` limpo; rodar o eval → (a)(b)(c)(d) ok para todos (só linhas da base por enquanto).
- [ ] **Step 4:** Commit `feat(ui): tooltip das skills no HUD (base)`.

### Task 3: Textos das 30 skills

**Files:**
- Modify: `Assets/Scripts/Core/Specializations/SpecializationDefinition.cs` — `public string[] skillNames = new string[3]; [TextArea] public string[] skillDescriptions = new string[3];` (EN, índice = slot do HUD)
- Modify: `Assets/Editor/L10nContentSync.cs` — para cada spec e slot com texto: `Put(LocKeys.SkillName(id, i), skillNames[i])` e `Put(LocKeys.SkillDescription(id, i), skillDescriptions[i])`
- Modify: os 10 assets `Assets/Settings/Specializations/*.asset` (via SerializedObject), `Content_pt-BR`, `Traducao/textos-ptbr.csv`

**Interfaces:** Consumes `LocKeys.SkillName/SkillDescription` (Task 2).

- [ ] **Step 1:** Ler o código de cada skill (UseUltimate/PrimaryAttack/UseSecondaryAbility e ApplySpecialization) e escrever nome + descrição EN de 1–2 frases (o que faz, sem números) para as 10 specs × 3 slots; descrição cita o efeito da spec (ex.: "envenena", "sangra").
- [ ] **Step 2:** Eval de edição: grava nos assets, `L10nContentSync.Run()`, põe pt-BR na tabela, atualiza as células pt-BR da planilha, `Import+Export`.
- [ ] **Step 3:** Conferir no CSV: 60 linhas `skill.*` com EN e pt-BR; rodar eval do Task 2 → descrições aparecem.
- [ ] **Step 4:** Commit `feat(ui): textos das skills (10 especializações)`.

### Task 4: Linhas do Barbarian e do Ranger
### Task 5: Linhas do Mage e do Druid
### Task 6: Linhas do Rogue

Mesma forma para os 3 tasks — **Files:** `Assets/Scripts/Player/Heroes/<Herói>.cs` (override `DescribeSkill`).

**Interfaces:** Consumes `DescribeSkill`, `SkillStatLine`, `SkillTooltipRules` (Tasks 1–2).

Regras das linhas (spec, "Linhas por skill"): Dano em toda skill de dano direto; Área (%) onde há área; Duração (s) em skill com duração; Quantidade onde há N projéteis/bombas/vinhas. O valor vem de um método que a skill JÁ usa (se a conta estiver inline na skill, extrair para um método e a skill passar a chamá-lo — nunca copiar a fórmula).

- [ ] **Step 1:** Em cada herói, listar onde a skill calcula dano/área/duração/quantidade; extrair para métodos quando inline.
- [ ] **Step 2:** Estender o eval do Task 2: para cada herói/spec, imprimir as linhas; dar uma carta de dano do primário (`Cards.Grant`) e conferir que a linha "Dano" do slot 0 aumentou; no Rogue, conferir que no Bombardier o slot 0 tem "Quantidade" (bombas) e o slot 2 "Duração" 6,0 s, e no Bloodletter o inverso. Rodar → falha (linhas não existem).
- [ ] **Step 3:** Implementar os overrides.
- [ ] **Step 4:** Eval verde; `bash .superpowers/tools/edittests.sh` (código mudou) → verde + 3 BagTests conhecidos.
- [ ] **Step 5:** Commit por task: `feat(ui): números nos tooltips do <Herói>`.

### Task 7: Conferência final

- [ ] **Step 1:** Rodar o eval completo em EN e em pt-BR (trocar `LocalizationSettings.SelectedLocale`), imprimir as 30 caixas num arquivo `Temp/skill-tooltips.txt`.
- [ ] **Step 2:** Screenshot em preview scene de 1 caixa (Bombardier slot 0) para o usuário ver o visual.
- [ ] **Step 3:** Ledger + memória; relatório ao usuário com as 30 caixas (pt-BR) para revisão de texto.
