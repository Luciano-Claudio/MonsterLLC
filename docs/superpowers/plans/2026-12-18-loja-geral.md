# Loja geral de upgrades permanentes — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** trocar a loja permanente por herói por uma loja única da conta, com a Arma Lendária (1 upgrade, efeito por herói), preços ×3, devolução do ouro dos saves antigos e entrada própria no menu.

**Architecture:** o save (profile.json) ganha uma lista única de níveis + `shopVersion`; a conversão do save antigo devolve o ouro por uma tabela de preços congelada. `PermanentShop` perde o parâmetro de herói. `PermanentBonuses.Build(heroKey)` continua igual para quem lê os bônus: os 15 gerais vêm da lista única e a Arma Lendária vira o `PermanentStat` do herói (os 10 assets antigos de arma ficam só como "efeito" referenciado pelo catálogo). A tela é o `Stats_Painel` atual, movido para o menu principal e rearrumado por eval.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, evals do Unity CLI (`.superpowers/tools/`).

**Spec:** docs/superpowers/specs/2026-12-18-loja-geral-design.md

## Global Constraints

- Todo texto ao usuário em pt-BR; textos novos em EN nos assets + PT-BR na tabela Content (fluxo `L10nContentSync.Run()` → `L10nSpreadsheet.Export()`).
- Preços: ×3 em todos os 15 gerais; Arma Lendária = 150 · 300 · 900 · 1.500 · 3.000, 5 níveis.
- Arma Lendária: 5 níveis para todos; Mage +10% de chama/nível (até +50%); Barbarian Terremoto +5% de tamanho, Lâminas +1 ricochete; Druid Verdant +1 vinha, Fúria Primal +5% do tamanho do urso; os outros +1 projétil (tabela da spec).
- Save antigo: devolve 100% do ouro gasto (inclusive upgrades desligados) **pelos preços antigos**, uma vez só.
- Nunca `git stash`; commit com caminhos explícitos; rodapé `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Edição de cena/asset só por eval do Unity (nada de YAML à mão); antes de mexer em `Main_Menu.unity`: `git diff`, backup em `.superpowers/backup/`, conferir o diff depois.
- Evals em Play: `PermanentGold.UseFileForTests("Temp/...")` e conferir o profile.json real com `cmp` depois.

## Review Focus

1. Save antigo com o mesmo upgrade comprado em vários heróis → devolve a soma de todos (teste na Task 1).
2. Save antigo com upgrade **desligado** → também devolve (teste na Task 1).
3. Abrir o jogo duas vezes com save antigo → devolve só na primeira (teste na Task 1).
4. Save novo vazio (jogador novo) → nada devolvido, versão já 2, nenhum erro (teste na Task 1).
5. Herói sem efeito de arma no catálogo (ex.: chave desconhecida) → bônus neutros, sem exceção (teste na Task 3).

---

### Task 1: Save global + conversão do save antigo

**Files:**
- Create: `Assets/Scripts/Core/Meta/LegacyShopRefund.cs`
- Modify: `Assets/Scripts/Core/Save/PermanentGold.cs`
- Test: `Assets/Tests/EditMode/LegacyShopRefundTests.cs`, `Assets/Tests/EditMode/PermanentGoldTests.cs`

**Interfaces:**
- Produces: `LegacyShopRefund.PriceOf(string id, int level) -> long` (soma dos níveis 1..level pelos preços antigos; id desconhecido = 0); `LegacyShopRefund.Total(IEnumerable<PermanentGold.HeroUpgradeLevels> heroes) -> long`.
- Produces: `PermanentGold.FindLevel(string id)`, `PermanentGold.GetOrAddLevel(string id)` (globais; as versões com herói saem). `PermanentGold.ShopVersion` (const 2).

- [ ] **Step 1: testes que falham** — `LegacyShopRefundTests`:
  - `Damage_level_3_refunds_450` → `PriceOf("perm_damage", 3) == 50+100+300`.
  - `Unknown_id_refunds_0`.
  - `Sums_every_hero` → Barbarian dano 2 + Ranger dano 1 + Mage flame_area 3 = 150 + 50 + 450 = 650.
  - `Disabled_upgrades_also_refund`.
  
  `PermanentGoldTests` (arquivo temporário via `UseFileForTests`):
  - `Old_profile_is_refunded_once` → grava JSON antigo `{"gold":100,"heroes":[{"heroKey":"Barbarian","upgrades":[{"id":"perm_damage","level":2}]}]}`; `Amount == 250`; `FindLevel("perm_damage") == null`; recarrega (`UseFileForTests` de novo no mesmo arquivo) → `Amount == 250`.
  - `New_profile_refunds_nothing` → sem arquivo: `Amount == 0`, sem exceção.
  - `Global_level_is_shared` → `GetOrAddLevel("perm_damage").level = 2`; `FindLevel("perm_damage").level == 2`.
- [ ] **Step 2:** `bash .superpowers/tools/edittest-filter.sh LegacyShopRefundTests` → falha de compilação (classe não existe).
- [ ] **Step 3: implementar.** Tabela congelada em `LegacyShopRefund` com os preços de hoje (`perm_damage/max_health/armor` e os 10 de arma = 50,100,300,500,1000; `perm_cooldown/ultimate_charge/ultimate_cost/magnet` = 100,200,500; `perm_move_speed/regeneration/flame_area/size` = 50,100,300; `perm_growth/greed/reroll` = 100,200,500,1000,2000; `perm_luck` = 100,200,500,1000; `perm_curse` = 500,1000,2000,5000,10000; `perm_revival` = 10000). `Profile` ganha `int shopVersion` e `List<UpgradeLevel> upgrades`. No getter `Current`, depois de ler: se `shopVersion < 2` → `gold += LegacyShopRefund.Total(heroes)`, `heroes.Clear()`, `shopVersion = 2`, `Save()` (só se havia algo a devolver ou herói listado; perfil novo só marca a versão).
- [ ] **Step 4:** rodar as duas classes → verde.
- [ ] **Step 5: commit** `feat(loja): save global e devolução do ouro dos saves antigos`.

### Task 2: `PermanentShop` sem herói

**Files:**
- Modify: `Assets/Scripts/Core/Meta/PermanentShop.cs`, `Assets/Scripts/UI/PermanentShopUI.cs` (só o necessário para compilar), `Assets/Scripts/Core/GameEvents.cs`
- Test: `Assets/Tests/EditMode/PermanentShopTests.cs`

**Interfaces:**
- Consumes: Task 1 `FindLevel(id)`, `GetOrAddLevel(id)`.
- Produces: `PermanentShop.Level(string id)`, `IsActive(string id)`, `EffectiveLevel(string id)`, `CanBuy(def)`, `Buy(def) -> bool`, `RefundAll(IReadOnlyList<def>) -> long`, `SetActive(string id, bool)`. `NextPrice`/`TotalSpent` iguais. `GameEvents.PermanentUpgradesChanged()` sem argumento.

- [ ] **Step 1:** reescrever os testes de `PermanentShopTests` para a API sem herói + `Bought_level_counts_for_every_hero` (compra dano → `PermanentBonuses.Build("Mage")` e `Build("Ranger")` têm `DamageFactor` 1,2).
- [ ] **Step 2:** rodar → falha de compilação.
- [ ] **Step 3:** implementar; ajustar chamadas em `PermanentShopUI` (remove `hero` dos usos da loja; mantém a tela funcionando) e em `PermanentBonuses.Build` (`EffectiveLevel(d.id)`).
- [ ] **Step 4:** `edittest-filter.sh PermanentShopTests` e `PermanentBonusesTests` → verde.
- [ ] **Step 5: commit** `feat(loja): loja permanente da conta, não do herói`.

### Task 3: Catálogo geral + Arma Lendária + preços ×3

**Files:**
- Modify: `Assets/Scripts/Core/Meta/PermanentUpgradeCatalog.cs`, `PermanentUpgradeDefinition.cs` (enum: acrescenta `Signature` no FIM), `PermanentBonuses.cs`
- Create (por eval): `Assets/Settings/PermanentUpgrades/perm_signature.asset`; edita `Resources/PermanentUpgradeCatalog.asset` e os preços dos 15 gerais
- Test: `Assets/Tests/EditMode/PermanentBonusesTests.cs`

**Interfaces:**
- Produces: `PermanentUpgradeCatalog.Shop -> IReadOnlyList<PermanentUpgradeDefinition>` (16, na ordem da grade: Dano, Vida, Armadura, Regeneração, Cooldown, Carga da Ultimate, Custo da Ultimate, Velocidade, Ímã, Crescimento, Sorte, Ganância, Maldição, Revivê, Reroll, Arma Lendária); `SignatureFor(string heroKey) -> PermanentUpgradeDefinition` (o asset antigo de arma do herói; null se não houver). `HeroUpgrades.upgrades` é trocado por `signatureEffect`.
- `PermanentBonuses.Build(heroKey)`: gerais por `EffectiveLevel(id)`; se `SignatureFor(heroKey)` existe: `levels[effect.stat] = EffectiveLevel("perm_signature")`, `values[effect.stat] = effect.valuePerLevel`.

- [ ] **Step 1: testes** (catálogo real via `PermanentUpgradeCatalog.Load()`, save temporário):
  - `Signature_5_gives_Mage_50_percent_flame` → `FlameAreaFactor == 1.5`.
  - `Signature_5_gives_Ranger_5_arrows` → `ExtraArrows == 5`.
  - `Signature_5_gives_Barbarian_size_and_ricochets` → `SizeFactor == 1.25`, `SizeLevel == 5`.
  - `Signature_5_gives_Druid_level_5` → `DruidNatureLevel == 5`.
  - `Signature_does_not_leak_to_other_heroes` → nível 5, `Build("Mage")` → `ExtraArrows == 0`.
  - `Unknown_hero_is_neutral` → `Build("Nobody")` sem exceção, `FlameAreaFactor == 1`.
  - `Shop_has_16_upgrades_with_signature_last` e `Damage_prices_are_tripled` (`150,300,900,1500,3000`).
- [ ] **Step 2:** rodar → falha.
- [ ] **Step 3:** código (catálogo + bônus) e eval de assets: cria `perm_signature` (id `perm_signature`, buttonName = o do `perm_size` no grupo Barbarian, title `Legendary Weapon`, descrição EN com a tabela, ícone de `perm_multishot` provisório, `stat = Signature`, maxLevel 5, preços acima); `maxLevel = 5` em `perm_flame_area` e `perm_size`; preços ×3 nos 15 gerais; preenche `general` e `signatureEffect` dos 10 heróis.
- [ ] **Step 4:** testes verdes + `rc.sh` sem erro.
- [ ] **Step 5: commit** `feat(loja): Arma Lendária e preços ×3`.

### Task 4: Textos da loja ("agora → próximo") + localização

**Files:**
- Create: `Assets/Scripts/Core/Meta/PermanentShopText.cs`
- Test: `Assets/Tests/EditMode/PermanentShopTextTests.cs`

**Interfaces:**
- Produces: `PermanentShopText.Effect(PermanentUpgradeDefinition d, int level) -> string` — percentuais com `valuePerLevel < 1` em "+40%", inteiros em "+2"; nível 0 = "—". Arma Lendária = "+N" (nível). `PermanentShopText.NowNext(d, level, Func<string,string> loc)` → "Agora: +40% · Próximo: +60%" (no máximo: só "Agora").

- [ ] **Step 1: testes:** `Damage_2_is_plus_40_percent`, `Level_0_is_dash`, `Reroll_3_is_plus_3`, `Maxed_shows_only_now`.
- [ ] **Step 2:** rodar → falha.
- [ ] **Step 3:** implementar; chaves de UI novas em `UiStrings` (`ShopNow`, `ShopNext`, `ShopRefundConfirm`, `MenuUpgrades`) com EN + PT-BR; texto PT-BR da Arma Lendária (título "Arma Lendária" + lista dos 10 heróis) pela tabela Content; sync + export da planilha.
- [ ] **Step 4:** verde.
- [ ] **Step 5: commit** `feat(loja): textos agora → próximo e Arma Lendária em pt-BR`.

### Task 5: Tela no menu principal

**Files:**
- Modify: `Assets/Scripts/UI/MainMenuNavigationUI.cs`, `Assets/Scripts/UI/PermanentShopUI.cs`; `Assets/Scenes/Main_Menu.unity` por eval (`.superpowers/tools/evals/loja-geral-cena.cs`)

**Interfaces:**
- Consumes: Tasks 2–4.
- `PermanentShopUI.Open()` sem herói; lê `catalog.Shop`; um grupo de botões só (`General`).

- [ ] **Step 1:** eval de cena (com backup): botão `Upgrades` em `Menu_Buttons` (cópia do `Settings`, logo abaixo do `New_Game`); `Stats_Painel` passa a filho do `Panel` (fora de `Heros_Painel`); grupo `Barbarian` vira `General`, demais grupos apagados; botão de `perm_size` vira o da Arma Lendária; grade 4×4 sem rolagem à esquerda; painel de descrição fixo à direita (ícone, nome, "Nv x/5", agora → próximo, Comprar dourado, Ligar/Desligar); `Hero_Image` escondido; Reembolsar pequeno no rodapé; `Upgrade` do `Select_Confirm` escondido.
- [ ] **Step 2:** código: `MainMenuNavigationUI` liga `Upgrades` → `OpenStats()` (voltar = menu principal); clicar no herói vai direto ao `OpenMapSelect` (sem `Select_Confirm`); Reembolsar pede 2º clique em 3 s (rótulo `ShopRefundConfirm`).
- [ ] **Step 3:** screenshot pela preview/Play do menu → loja (save temporário) e conferir: 16 quadrados sem corte, painel à direita, textos em pt-BR, compra funciona; `cmp` do profile.json real.
- [ ] **Step 4:** suíte inteira `edittests.sh` → 0 falhas além dos 3 BagTests conhecidos.
- [ ] **Step 5: commit** `feat(menu): botão Upgrades e loja geral no menu principal`.
