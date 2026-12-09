# Ativação do Druid — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** ligar o Druid (kit de jogo já pronto) a todos os sistemas da alpha — dano das cartas, cartas próprias, especializações, loja permanente, sons e polimento — para ele ser jogável como Barbarian/Ranger/Mage.

**Architecture:** copiar, ponto a ponto, o que o Ranger e o Mage já fazem (precedente primeiro, nada novo). As contas puras do Druid (quantas vinhas, escala do urso, qual forma pela especialização) ficam em `Core/Heroes/DruidRules.cs`, testáveis em EditMode; o `Druid.cs` só lê essas contas. Dados (especializações, cartas, upgrade da loja, sons) são assets criados por eval na API da Unity.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, A* não envolvido. Eval: `bash Temp/ev.sh <arquivo.cs>`. Suíte: `bash .superpowers/tools/edittests.sh`.

**Spec:** conversa de 2026-12-09 (aprovada pelo usuário: "pode seguir com o plano") + `docs/superpowers/specs/2026-11-24-etapa-4-especializacoes-tags-design.md` (linhas 70–71: Druid **Verdant Grace** = Florest, tags Cura; **Primal Fury** = Feral, tags Tank + Tamanho) + `docs/superpowers/plans/2026-12-05-pendencias-polimento-outros-herois.md` (checklist de ativação).

## Global Constraints

- Tudo em pt-BR (textos de jogo: EN no asset + pt-BR na tabela de localização; o usuário revisa na planilha `Traducao/textos-ptbr.csv`).
- Upgrade específico da loja: **5 níveis**, preços padrão `{50, 100, 300, 500, 1000}`, **Floresta = +1 vinha por nível; Feral = +5% de tamanho do urso por nível; nunca os 2** (só o da especialização escolhida; antes da escolha, nada).
- Equilíbrio (vida 36, dano 3, cadência) **não muda** neste plano.
- Mudar asset via API da Unity (nunca YAML à mão em prefab/cena); salvar prefab/cena só com backup + `git diff` antes e depois (memória: save de prefab apaga edição do usuário).
- Botão da aba do Druid na loja: o usuário já renomeou — ler o nome atual na cena (`Content/Druid/*`), não assumir `Area_Button`.
- Valores de carta redondos (5/8/12/16/20%), mesmo valor das cartas equivalentes do Ranger/Mage.
- Commit por tarefa, caminhos explícitos, sem `git stash`, push só com confirmação.

## Review Focus

1. Badlands com o Druid: a escolha de carta do começo precisa ter as 3 cartas `badlands_druid_*` (sem elas a tela pode abrir vazia) — Task 3 verifica em Play.
2. Especialização escolhida com o Druid ocupado (atacando/transformando): a forma tem que trocar quando ele ficar livre (o `DruidVariantRules` já faz por estado) e o upgrade da loja seguir a forma nova — Task 2/4 testam a regra com `isFeral` mudando.
3. Feral + cartas de tamanho (Colossus/Titan, `HeroController.CardSizeFactor`) + upgrade de 5%/nível: o Druid escreve `transform.localScale` direto no urso — os 3 fatores precisam multiplicar, nunca um sobrescrever o outro (Task 4, teste da escala).
4. Herói recriado no meio da run (`ReapplyRunSpecialization`): o Feral tem que voltar urso e com o tamanho certo (Task 2 em Play: morrer não recria; checar o caminho de respawn no código).
5. Dano: nenhum golpe do Druid pode ficar fora do `HeroDamage.Direct` (vinha, garra, cabeçada); ticks no chão (Ground Crack) e veneno (Leaves_Spell) continuam fora, mas multiplicados pela carta de dano da Ultimate (Task 1, contagem de `OnDirectHit` em Play).

---

### Task 1: Dano pelo HeroDamage + regras puras do Druid

**Files:**
- Create: `Assets/Scripts/Core/Heroes/DruidRules.cs`
- Test: `Assets/Tests/EditMode/DruidRulesTests.cs`
- Modify: `Assets/Scripts/Player/Heroes/Vine.cs` (linha ~59), `Assets/Scripts/Player/Heroes/Druid.cs` (garra ~515, cabeçada ~763, Ground Crack ~432, Leaves_Spell ~373–420, spawn das vinhas ~337)

**Interfaces:**
- Produces: `DruidRules.VineCount(int baseCount, float cardProjectiles, int permanentLevel, bool feral) -> int` (feral = 0 extra da loja; cartas somam arredondado); `DruidRules.ElkScale(float baseScale, float cardSizeFactor, int permanentLevel, bool feral) -> float` (= base × cartas × (1 + 0,05 × nível) só no Feral; Floresta devolve base × cartas); `DruidRules.FeralFor(string specId) -> bool?` (`druid_primal_fury` → true, `druid_verdant_grace` → false, outro → null); `const string SpecVerdantGrace = "druid_verdant_grace", SpecPrimalFury = "druid_primal_fury"; const float SizePerLevel = 0.05f`.
- Vine recebe `CardAbility` implícito Primary: `Vine.Launch(...)` passa a chamar `HeroDamage.Direct(enemy, damage, CardAbility.Primary)`.

- [ ] **Step 1: testes** `DruidRulesTests`: `VineCount(1, 0, 0, false) == 1`; `VineCount(1, 2, 3, false) == 6`; `VineCount(1, 2, 3, true) == 3` (loja não vale no Feral); `ElkScale(1, 1, 5, true) == 1.25f`; `ElkScale(1, 1.2f, 2, true) == 1.32f` (±0,001); `ElkScale(1, 1, 5, false) == 1f`; `FeralFor("druid_primal_fury") == true`, `FeralFor("druid_verdant_grace") == false`, `FeralFor("x") == null`.
- [ ] **Step 2:** recompilar → falha de compilação (`DruidRules` não existe).
- [ ] **Step 3:** implementar `DruidRules`; trocar os 3 `enemy.TakeDamage` de golpe direto por `HeroDamage.Direct` (vinha = Primary; garra = Primary; cabeçada = Ultimate) com o dano base multiplicado como no Ranger: `stats.damage × PrimaryDamageMultiplier × CentralDamageMultiplier × Cards.Get(ability, CardStat.Damage)`; `HeroDamage.BeginPrimaryAttack()` no início de cada ataque primário (vinha: `AnimationVineSummonEvent`; garra: evento de início do golpe); Ground Crack e veneno da Leaves_Spell × `Cards.Get(CardAbility.Ultimate, CardStat.Damage)`; quantidade de vinhas por `DruidRules.VineCount(vineCount, Cards.Sum(Primary, ProjectileCount), PermanentBonuses.DruidNatureLevel /* Task 4; até lá 0 */, IsFeral)`.
- [ ] **Step 4:** testes passam; Play pelo Main_Menu (Druid, Heartlands, Auto Play): `HeroDamage.OnDirectHit` dispara (contar por eval) e `EnemyHit` toca.
- [ ] **Step 5: commit** `feat(druid): dano pelo HeroDamage e regras puras (vinhas, escala do urso, forma pela especialização)`.

### Task 2: Especializações Verdant Grace / Primal Fury

**Files:**
- Create (eval): `Assets/Settings/Specializations/druid_verdant_grace.asset` (heroId `Druid`, slot 0, tags `Heal`), `druid_primal_fury.asset` (slot 1, tags `Tank | Size`)
- Modify: `Assets/Scripts/Player/Heroes/Druid.cs` — `protected override void ApplySpecialization(SpecializationDefinition spec)` → `IsFeral = DruidRules.FeralFor(spec.id) ?? IsFeral`; chamar `ReapplyRunSpecialization()` onde o Ranger/Mage chamam (fim do recompute/Start).
- Localização: textos EN no asset + pt-BR pelo mesmo caminho das especializações existentes (conferir como `barbarian_bloodlust` é traduzido e repetir).

**Textos provisórios:** Verdant Grace — "Fight in human form: vines, Owl and poisonous Leaves. Healing cards." / "Lute na forma humana: vinhas, Coruja e Folhas venenosas. Cartas de cura." Primal Fury — "Become the bear for the whole run: claws, Roar and Headbutt. Tank and size cards." / "Vire o urso a run inteira: garras, Rugido e Cabeçada. Cartas de tanque e tamanho."

- [ ] **Step 1:** eval cria os 2 assets; conferir que a tela de especialização mostra 2 botões para o Druid (Play).
- [ ] **Step 2:** override `ApplySpecialization`; Play: escolher slot 1 → urso (`IsFeral` true, transformação toca); slot 0 → humano.
- [ ] **Step 3:** localização + `L10nValidate.Report()` sem faltas.
- [ ] **Step 4: commit** `feat(druid): especializações Verdant Grace (Floresta) e Primal Fury (Feral)`.

### Task 3: Cartas próprias do Druid

**Files:** Create (eval, copiando o asset equivalente do Ranger/Mage e trocando `id`/`heroId`/textos): `badlands_druid_primary` (Primary/Damage), `badlands_druid_shift` (Shift/Damage), `badlands_druid_ultimate` (Ultimate/Damage), `druid_primary_cooldown`, `druid_primary_area`, `druid_primary_projectiles` (Primary/ProjectileCount, `requiredTags = Heal` — só Floresta), `druid_shift_anim_speed`, `druid_shift_cooldown`, `druid_ultimate_anim_speed`, `druid_ultimate_area`, `druid_ultimate_cooldown`, `druid_size` (None/HeroSize, `requiredTags = Size`, copiado de `barbarian_size`). Ícones ficam vazios/copiados (o usuário troca à mão).
- Modify: `Druid.cs` — área: `Cards.Get(Primary, Area) × CardAttackSizeFactor` no raio da vinha/hitbox da garra; `Cards.Get(Ultimate, Area)` no Ground Crack e no raio da Leaves_Spell; `Cards.Get(Shift, AnimSpeed)` onde a duração do Shift é medida (como o Ranger linha 711). Cooldown/velocidade de animação gerais já são aplicados pelo `HeroController` (conferir que o Druid usa os mesmos cooldowns da base).
- Localização dos títulos/descrições igual às cartas do Ranger.

- [ ] **Step 1:** eval cria as 12 cartas; listar por `heroId` = 12 para `Druid`.
- [ ] **Step 2:** ligar área/AnimSpeed no `Druid.cs`.
- [ ] **Step 3:** Play: Badlands com o Druid mostra as 3 `badlands_druid_*` na escolha do começo; com `testAlwaysOfferCards = druid_primary_projectiles` (RunSettings), Floresta ganha vinha extra.
- [ ] **Step 4:** suíte; **commit** `feat(druid): 12 cartas próprias (Badlands, cooldown, área, vinhas, tamanho...)`.

### Task 4: Loja permanente

**Files:**
- Modify: `Assets/Scripts/Core/Meta/PermanentUpgradeDefinition.cs` (enum `PermanentStat` + `DruidNature` no FIM), `Assets/Scripts/Core/Meta/PermanentBonuses.cs` (`public static int DruidNatureLevel`), `Druid.cs` (vinhas via Task 1; escala do urso via `DruidRules.ElkScale(elkSizeMultiplier, HeroController.CardSizeFactor, PermanentBonuses.DruidNatureLevel, IsFeral)` no ponto ~485)
- Create (eval): `Assets/Settings/PermanentUpgrades/perm_druid_nature.asset` (stat DruidNature, maxLevel 5, valuePerLevel 1, prices {50,100,300,500,1000}, buttonName = nome atual do botão na cena)
- Modify (eval): `PermanentUpgradeCatalog` entrada `Druid` = as 15 comuns na mesma ordem do Mage, com `perm_druid_nature` no lugar do `perm_flame_area`.
- Test: `Assets/Tests/EditMode/PermanentBonusesTests.cs` (ou o arquivo de testes da loja que já existir): `BuildFrom({DruidNature: 3}, {DruidNature: 1}) → DruidNatureLevel == 3`.

- [ ] **Step 1:** teste falha (sem `DruidNature`).
- [ ] **Step 2:** enum + `PermanentBonuses` + uso no Druid; teste passa; teste de escala do Review Focus 3 já coberto pelo `ElkScale` da Task 1.
- [ ] **Step 3:** eval cria o asset e preenche o catálogo; Play no Main_Menu: botão de upgrades do Druid fica ativo, aba mostra 16 itens com o específico no botão do usuário.
- [ ] **Step 4:** Play: comprar 2 níveis (perfil de teste), Floresta = 3 vinhas por ataque; Feral = urso 1,10×.
- [ ] **Step 5: commit** `feat(druid): loja permanente (15 comuns + Natureza: +1 vinha ou +5% de tamanho)`.

### Task 5: Sons provisórios

**Files:** `SoundId.cs` (append: `DruidVine, DruidClaw, DruidOwl, DruidRoar, DruidHeadbutt, DruidLeaves, DruidTransform`), `SoundLibrary.asset` (eval, arquivos ainda não usados de `Assets/Sound`, mesmo critério do doc de som), `Druid.cs` (Sfx.Play em cada evento), `docs/som/2026-12-09-sons-que-faltam.md` (seção Druid).
- [ ] **Step 1:** ids + entradas (eval, 7/7 com clipe).
- [ ] **Step 2:** ganchos; Play grava os 7 (`Sfx.OnPlayedForTests`).
- [ ] **Step 3: commit** `feat(som): 7 sons provisórios do Druid`.

### Task 6: Polimento visual (checklist dos outros heróis)

**Files:** `Druid.cs`, `Vine.cs`, prefab do Druid (só via API, com backup).
- [ ] **Step 0 (pedido do usuário 2026-12-09):** Rugido (Shift do Feral) igual ao Shift do Barbarian — `HeroActionFx.TickShift` (nuvem `Cloud` na arrancada + fantasmas `SpawnGhost` enquanto dura) passa a valer também para `hero is Druid` no Feral com o Rugido ativo (expor `public bool RoarActive` no Druid; o Rugido não usa `IsUsingSecondaryAbility`).
- [ ] **Step 1:** ler as 7 seções de `2026-12-05-pendencias-polimento-outros-herois.md` que citam o Druid e aplicar: sombra em elipse, luz fraca Multiply onde brilha (Leaves_Spell), nuvem (`HeroActionFx.Cloud`) na transformação e na cabeçada, partículas de ação, collider na camada `Player`.
- [ ] **Step 2:** screenshot em preview scene / Play para conferir; **commit** `art(druid): polimento visual do checklist`.

### Task 7: Teste completo pelo Main_Menu

- [ ] **Step 1:** Druid × 5 mapas (Heartlands, Badlands, Dreadwood, Ashlands, The Void), cada um com Floresta e Feral: sem erros no console (captura por `Application.logMessageReceived`), cartas próprias aparecem, sons tocam.
- [ ] **Step 2:** suíte completa verde (só os 3 BagTests conhecidos).
- [ ] **Step 3:** atualizar memória (`project_hero_perk_wiring_status` → Druid ativado) e relatar ao usuário com os artefatos concretos.
