# UI fase 4 — HUD com valores — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** fileira de valores escondidos acima da vida, com popup de fontes; HUD reorganizado.

**Architecture:** regras puras em `Assets/Scripts/Core/UI/HudStats.cs` (testadas); fontes por carta em
`Assets/Scripts/UI/HudStatSources.cs`; chips montados por `HudStatStripUI` (na cena, ícones no Inspector).
Layout pela eval `.superpowers/tools/evals/ui-fase4-hud.cs`.

**Tech Stack:** Unity 6000.3, C#, NUnit EditMode, TMP.

**Spec:** `docs/superpowers/specs/2026-12-18-ui-fase4-hud-valores-design.md`

## Global Constraints
- pt-BR pela planilha; fonte sem ✓.
- Commitar da `_TestScene` só os pedaços do HUD (a edição do Menu_Esc é do usuário).
- Backup da cena antes: `.superpowers/backup/_TestScene.unity.before-ui-fase4`.
- Save real protegido no Play (UseFileForTests dentro do Play + cp/cmp).

## Review Focus
- Herói nulo / Cards nulo (loading, morte): fileira some, sem erro.
- Valor que oscila (armadura com Multidão) não faz a fileira "pular" de lugar a cada quadro.
- Chip opcional que aparece/some reordena sem buracos.
- Popup aberto quando o chip some.
- Dano com cartas multiplicativas: fontes mostram o fator de cada carta e o total bate.

---

### Task 1: Fatores de dano por carta
**Files:** Modify `Assets/Scripts/Core/Cards/CardBonuses.cs`; Test `Assets/Tests/EditMode/CardBonusesDamageFactorsTests.cs`
**Produces:** `CardBonuses.DamageFactors : IReadOnlyList<(string cardId, CardAbility ability, float factor)>`
- [ ] Teste: carta de dano 1.25 nível 2 → fator 1.5625 com o id; mega com bônus de dano também entra; Reset limpa.
- [ ] Falha → implementar → passa → commit.

### Task 2: Regras dos chips
**Files:** Create `Assets/Scripts/Core/UI/HudStats.cs`; Test `HudStatsTests.cs`
**Produces:** `enum HudStat { Damage, CritChance, CritDamage, Armor, Shield, Cooldown, MoveSpeed, Area, Regen, Lifesteal, Magnet, Xp, Gold }`;
`HudStats.Order` (ordem acima); `HudStats.AlwaysShown(HudStat)`; `HudStats.Visible(HudStat, HeroStatValues v, float shield)`;
`HudStats.Value(HudStat, HeroStatValues v, float shield) -> string`; `HudStats.Label(HudStat) -> LocString`.
- [ ] Testes: os 5 fixos sempre visíveis; CritDamage 2 → escondido, 2.5 → visível "250%"; Shield 0 escondido, 120 → "120";
      Armor damageTaken 0.68 → "32%"; Cooldown 0.8 → "-20%"; Area 1 → escondido.
- [ ] Falha → implementar → passa → commit.

### Task 3: Fontes + componente da fileira
**Files:** Create `Assets/Scripts/UI/HudStatSources.cs`, `Assets/Scripts/UI/HudStatStripUI.cs`; Modify `PlayerHealthBarUI.cs` (tira a barra da fase 3), delete `ActiveEffectsBarUI.cs`.
**Produces:** `HudStatSources.Lines(HudStat, HeroController) -> List<(string name, string value)>`; `HudStatStripUI` com `[SerializeField] Sprite[] icons` (índice = HudStat).
- [ ] Chips 3 por linha crescendo para cima; atualiza a cada 0,25 s (tempo real); pisca ao subir; hover → `PopupController.ShowSimple`.
- [ ] Compila; commit.

### Task 4: Layout do HUD na cena
- [ ] Backup; eval move vida (canto inf. esq., margem 24), Atributos (abaixo do ouro), cria `Hud_Stats` com `HudStatStripUI` e ícones padrão; salva.
- [ ] Commit só dos pedaços do HUD (patch sem os pedaços do Menu_Esc).

### Task 5: Textos, Play e suíte
- [ ] Rótulos pt-BR (fontes: Base, Loja, Especialização, Perks do mundo, ligado agora); sync; commit.
- [ ] Play: screenshot do HUD com cartas, hover num chip; save restaurado.
- [ ] Suíte inteira; self-review.
