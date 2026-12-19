# UI fase 3 — informação na run — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** carta com antes→depois, barra de efeitos ativos sob a vida, botão Build na pausa com aba Status.

**Architecture:** regras puras em `Assets/Scripts/Core/UI/` (testadas em EditMode); a UI é montada por código
em Play (a `_TestScene` não pode ser salva). As contas do combate viram propriedades únicas usadas pelo
combate E pela ficha.

**Tech Stack:** Unity 6000.3, C#, NUnit EditMode, TMP, Unity Localization.

**Spec:** `docs/superpowers/specs/2026-12-18-ui-fase3-info-run-design.md`

## Global Constraints
- Prosa/texto do jogo em pt-BR via `UiStrings` + sync da planilha; nunca ✓ (fonte sem glifo).
- Não salvar/commitar `Assets/Scenes/_TestScene.unity` nem arquivos do usuário.
- Cor dourada dos números: `#FFD966`.
- Teste em Play: `PermanentGold.UseFileForTests` DENTRO do Play; depois restaurar profile.json por cp+cmp.

## Review Focus
- Carta no nível máximo−1 e cartas cujo valor não muda por nível (CinderHalo) — não mostrar "X → X".
- Ficha com herói nulo (pausa sem herói) — não quebrar.
- Abrir Build, trocar aba, fechar e reabrir; Esc volta um passo (Build → Menu).
- Fim da run depois de ter aberto o Build: painel do resumo volta com título/tempo/ouro/botão originais.
- Barra de efeitos sem nenhum efeito ligado: some inteira.

---

### Task 1: Carta antes → depois
**Files:** Modify `Assets/Scripts/Core/Cards/CardText.cs`, `Assets/Scripts/UI/CardSlotUI.cs`; Test `Assets/Tests/EditMode/CardTextTests.cs`
**Produces:** `CardText.OfferValue(CardDefinition d, int currentLevel, float[] frost, float cinder) -> string`
- [ ] Testes: nível 0 = `NextLevelValue`; nível 2 de BlastChance(0.05, base 0.05) = `"<color=#FFD966>15% → 20%</color>"`; CinderHalo nível 1 = só o valor (sem seta).
- [ ] Rodar `edittest-filter.sh CardTextTests` → falha (método não existe).
- [ ] Implementar; `CardSlotUI.ValueText` passa a usar `OfferValue`.
- [ ] Rodar → passa. Commit `feat(cartas): carta já tida mostra atual → novo`.

### Task 2: Ficha de Status (regras + contas únicas)
**Files:** Create `Assets/Scripts/Core/UI/HeroStatSheet.cs`; Modify `HeroController.cs`, `HeroDamage.cs`; Test `Assets/Tests/EditMode/HeroStatSheetTests.cs`
**Produces:** `struct HeroStatValues { maxHealth, damage, critChance, critMultiplier, damageTaken, regenPerSecond, speed, area, cooldown, projectiles, magnet, xp, gold, lifesteal }` (multiplicadores/frações) e `HeroStatSheet.Rows(HeroStatValues v) -> List<(LocString label, string value)>` (14 linhas, ordem do spec); `HeroController.CardReductionFactor`, `HeroController.RegenPercentPerSecond`, `HeroDamage.CritChanceNow(float bonus)`, `HeroDamage.CritMultiplierNow`.
- [ ] Testes: formatação (damage 1.85 → "+85%", critChance 0.25 → "25%", critMultiplier 2.5 → "250%", damageTaken 0.7 → "30%", cooldown 0.8 → "-20%", projectiles 2 → "+2", regen 0.012 → "1.2%/s"); 14 linhas; e `HeroDamageRules`-consistência: `CritChance` da ficha = `HeroDamageRules.CritChance(sum, t, bonus)`.
- [ ] Rodar → falha. Implementar; o combate passa a chamar as propriedades novas (mesma conta). Rodar → passa.
- [ ] Commit `feat(pausa): ficha de status com as contas do combate`.

### Task 3: Barra de efeitos ativos
**Files:** Create `Assets/Scripts/Core/UI/ActiveEffects.cs`, `Assets/Scripts/UI/ActiveEffectsBarUI.cs`; Modify `PlayerHealthBarUI.cs` (adiciona a barra no Awake); Test `ActiveEffectsTests.cs`
**Produces:** `ActiveEffects.Text(float value) -> string` ("12%") e `ActiveEffects.Merge(IReadOnlyList<(CardStat, float)>) -> List<(CardStat stat, float value)>` (soma o mesmo stat, tira ≤0).
- [ ] Testes: lista vazia → vazia; valor 0 some; mesmo stat soma; 0.12 → "12%".
- [ ] Falha → implementar → passa. UI: até 6 ícones (carta via `CardSources.For` + `RunSummaryLabels.Card`), texto embaixo, `HudCardHoverUI.Setup(func)`.
- [ ] Commit `feat(hud): barra de efeitos ativos sob a vida`.

### Task 4: Pausa → Build com aba Status
**Files:** Modify `RunSummaryTabs.cs`, `RunSummaryScreen.cs`, `PauseMenuUI.cs`; Test `RunSummaryTabsLiveTests.cs`
**Produces:** `RunSummaryTabs.LiveCount = 7`, `RunSummaryTabs.LiveTabName(int)` (0 = Status, depois as 6), `RunSummaryTabs.BuildLive(int tab, RunSummaryContext ctx, HeroStatValues? stats)`; `RunSummaryScreen.ShowLive(System.Action onClose)` / `HideLive()`.
- [ ] Testes: LiveTabName(0) = Status, LiveTabName(1) = Resumo; BuildLive(0) com valores = 14 linhas Row; sem valores = Note "—".
- [ ] Falha → implementar → passa. Pausa: botão "Build" clonado do "Settings" no Menu_Esc; estado Build; Esc volta pro Menu.
- [ ] Commit `feat(pausa): botão Build abre o resumo ao vivo com a aba Status`.

### Task 5: Textos pt-BR + verificação em Play
- [ ] `UiStrings` (Status, 14 rótulos, Build, Voltar); eval de sync; commit `feat(ui): textos da fase 3`.
- [ ] Play com save de teste: screenshots da carta, da barra, do Build/Status; restaurar save (SAVE_IGUAL).
- [ ] Suíte inteira verde; self-review.
