# Ativação do Rogue — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rogue jogável com 2 especializações — Bloodletter (o Rogue de hoje + Poison) e Bombardier (bomba no primário em leque, pulso grande na Ultimate).

**Architecture:** Regras puras em `Assets/Scripts/Core/Heroes/RogueRules.cs` (testadas). `Rogue.cs` decide o papel de cada botão por `isBombardier` (setado em `ApplySpecialization`, como o `isFeral` do Druid). Ícones trocados por `GameEvents.ActionIconOverrideChanged`. Bomba ganha os efeitos de `ProjectileCards` como a `RangerKnife`. Resto do checklist do Druid (cartas, loja, sons, visual) por eval do Unity.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-10-rogue-ativacao-design.md` · Precedente: `docs/superpowers/plans/2026-12-09-druid-ativacao.md`

## Global Constraints

- Prosa ao usuário em pt-BR; textos de jogo EN (asset) + PT-BR (tabela + `Traducao/textos-ptbr.csv`, inserir com `Temp/csv-insert.py`, depois `Temp/l10n-ie.cs`).
- Bloodletter: id `rogue_bloodletter`, slot 0, tags `Dot | UltProjectile`, energia 4×. Bombardier: id `rogue_bombardier`, slot 1, tag `Projectile`, energia 1×.
- Poison (Bloodletter): 50% do dano do acerto por segundo, 3 s, no tick do pulso e na explosão da bomba.
- Bomba primária (Bombardier): dano 1×, raio 1,5, 1 bomba de base, leque = conta dos martelos do Paladin (0, ±15°, ±30°...; par = ângulo extra do lado da mira), sem teto.
- Pulso Ultimate (Bombardier): dano por tick 3×, 6 s, área 2×; cartas dele só duração e dano (nenhuma de área).
- Leva de bombas no boss/mini boss: 1ª explosão cheia, demais 25% (`VolleyRules.HitFactor`).
- Loja: item "Explosivos" (`perm_rogue_explosives`, `PermanentStat.RogueExplosives` no FIM do enum), 5 níveis, preços {50,100,300,500,1000}: Bombardier +1 bomba/nível, Bloodletter +10% área do pulso/nível.
- Os 4 heróis prontos não mudam. Prefab só com backup + `git diff` antes/depois. Nada de `git stash`. Commit por tarefa, caminhos explícitos, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push/merge só com aprovação.
- Play sempre pelo Main_Menu: `bash Temp/play-from-menu.sh <eval> <saída>`; suíte: `bash .superpowers/tools/edittests.sh`; filtro: `bash Temp/rc.sh && bash .superpowers/tools/edittest-filter.sh <Classe>`.

## Review Focus

- Trocar de especialização entre runs (Bombardier → Bloodletter): ícones e papéis voltam ao padrão (override com `null`), nada fica preso do run anterior (domain reload OFF).
- Clique no primário do Bombardier durante a bomba ainda no ar: não sai bomba dupla fora de ritmo (`isAttacking` trava como hoje na Ultimate).
- Pulso da Ultimate ativo e o jogador aperta Ultimate de novo: não reinicia nem cancela (não é Ultimate com duração cancelável — `IsUltimateActive` fica false).
- Bomba com Divisão/Ricochete: filhas não geram filhas e contam na mesma leva (`Volley`) para o boss.
- Morte durante o pulso: área desligada (já existe em `OnHeroDeath`), clone some (já existe).

---

### Task 1: Regras puras do Rogue

**Files:** Create `Assets/Scripts/Core/Heroes/RogueRules.cs`; Test `Assets/Tests/EditMode/RogueRulesTests.cs`

**Interfaces — Produces (`public static class RogueRules`):**
- `bool? BombardierFor(string specId)` → `rogue_bombardier` true, `rogue_bloodletter` false, outro null
- `float EnergyMultiplier(bool bombardier)` → 1 / 4
- `int BombCount(float cardProjectiles, int permanentLevel)` → `1 + round(cardProjectiles) + permanentLevel`
- `void FanAngles(int count, float aimY, List<float> results)` — algoritmo do `Paladin.GetHammerAngles` sem teto
- `float PulseAreaFactor(bool asUltimate, int permanentLevel)` → Ultimate: 2; primário: `1 + 0.1 × nível`
- `const float UltPulseDamageMultiplier = 3f, UltPulseDuration = 6f, BombPrimaryDamageMultiplier = 1f, BombPrimaryRadius = 1.5f, PoisonPercentOfHit = 50f, PoisonSeconds = 3f`
- `float PoisonDps(float hitDamage)` → 50% (0 se hit ≤ 0)

- [ ] **Step 1: testes**
```csharp
[Test] public void Spec_ids() { Assert.AreEqual(true, RogueRules.BombardierFor("rogue_bombardier")); Assert.AreEqual(false, RogueRules.BombardierFor("rogue_bloodletter")); Assert.IsNull(RogueRules.BombardierFor("x")); }
[Test] public void Energy() { Assert.AreEqual(1f, RogueRules.EnergyMultiplier(true)); Assert.AreEqual(4f, RogueRules.EnergyMultiplier(false)); }
[Test] public void Bomb_count() { Assert.AreEqual(1, RogueRules.BombCount(0f, 0)); Assert.AreEqual(14, RogueRules.BombCount(10f, 3)); }
[Test] public void Fan_like_paladin_without_cap() { var r = new List<float>(); RogueRules.FanAngles(1, 1f, r); CollectionAssert.AreEqual(new[] { 0f }, r); RogueRules.FanAngles(2, 1f, r); CollectionAssert.AreEqual(new[] { 0f, 15f }, r); RogueRules.FanAngles(2, -1f, r); CollectionAssert.AreEqual(new[] { 0f, -15f }, r); RogueRules.FanAngles(3, 1f, r); CollectionAssert.AreEqual(new[] { 0f, 15f, -15f }, r); RogueRules.FanAngles(11, 1f, r); Assert.AreEqual(11, r.Count); Assert.Contains(75f, r); }
[Test] public void Pulse_area() { Assert.AreEqual(2f, RogueRules.PulseAreaFactor(true, 5)); Assert.AreEqual(1.3f, RogueRules.PulseAreaFactor(false, 3), 1e-5f); }
[Test] public void Poison() { Assert.AreEqual(5f, RogueRules.PoisonDps(10f)); Assert.AreEqual(0f, RogueRules.PoisonDps(0f)); }
```
- [ ] **Step 2:** rodar → não compila (RED).
- [ ] **Step 3:** implementar `RogueRules`.
- [ ] **Step 4:** rodar → 6/6 PASS.
- [ ] **Step 5: commit** `feat(rogue): regras puras (especialização, energia, leque, pulso, veneno)`.

### Task 2: Especializações + troca de botões + ícones

**Files:** Modify `Assets/Scripts/Player/Heroes/Rogue.cs`; `Assets/Scripts/Core/Meta/PermanentUpgradeDefinition.cs` não (Task 7). Create (eval) `Assets/Settings/Specializations/rogue_bloodletter.asset`, `rogue_bombardier.asset` + `SpecializationCatalog` + loc `spec.<id>.name/desc`. Botão do Rogue ativo no Main_Menu (mesmo jeito que o do Druid foi ativado — conferir no commit do Druid).

**Interfaces:** Consumes Task 1. Produces em `Rogue`: `public bool IsBombardier { get; }`; `[SerializeField] Sprite attackIcon, ultimateIcon` (os de `Assets/Sprites/UI/UI_On_Game/Heros_Skills/Rogue/Attack.png`, `Ult.png`, ligados pela API no prefab).

Textos: Bloodletter — "Pulse, roll and bomb. Every attack poisons." / "Pulso, cambalhota e bomba. Todo ataque envenena." Bombardier — "Bombs become your attack, in a growing fan; the pulse becomes a huge Ultimate." / "A bomba vira seu ataque, em leque que cresce; o pulso vira uma Ultimate enorme."

- [ ] **Step 1:** `ApplySpecialization` → `isBombardier = RogueRules.BombardierFor(spec.id) ?? isBombardier`; Bombardier: `ActionIconOverrideChanged(0, ultimateIcon)` e `(2, attackIcon)`; Bloodletter: `(0, null)`, `(2, null)`. `UltimateEnergyMultiplier => RogueRules.EnergyMultiplier(isBombardier)`.
- [ ] **Step 2:** `PrimaryAttack()`: Bombardier → fluxo da bomba (animação/evento da Ultimate de hoje, `AnimationBombLaunchEvent`) lançando `BombCount` bombas em `FanAngles` com dano `stats.damage × BombPrimaryDamageMultiplier` e raio `BombPrimaryRadius × Cards.Get(Primary, Area)`; `UseUltimate()`: Bombardier → fluxo do pulso (`AttackTrigger`) com área `PulseAreaFactor(true, 0)`, dano por tick × `UltPulseDamageMultiplier × Cards.Get(Ultimate, Damage)`, duração `UltPulseDuration × Cards.Get(Ultimate, Duration)`. Bloodletter: tudo como hoje, com `PulseAreaFactor(false, PermanentBonuses.RogueExplosivesLevel)` (campo criado na Task 7; até lá, 0).
- [ ] **Step 3:** eval cria as 2 specs + catálogo + loc; `bash Temp/rc.sh` → completed.
- [ ] **Step 4:** Play (eval `rogue-smoke.cs`, Bombardier e Bloodletter): clique primário → Bombardier solta bomba(s), Bloodletter liga o pulso; Ultimate com energia cheia → o contrário; ícones da HUD trocados no Bombardier; 0 erros.
- [ ] **Step 5: commit** `feat(rogue): especializações Bloodletter e Bombardier (troca de primário e Ultimate)`.

### Task 3: Dano pelo HeroDamage + Poison + leva no boss

**Files:** Modify `Assets/Scripts/Player/RoguePulseArea.cs`, `Assets/Scripts/Player/Heroes/RogueBomb.cs`, `Rogue.cs`.

**Interfaces:** `RoguePulseArea.Activate(float damagePerSecond, float tickInterval, CardAbility ability, bool poison)`; `RogueBomb.Launch(..., CardAbility ability, bool poison, Volley volley)`.

- [ ] **Step 1:** pulso e bomba passam a `HeroDamage.Direct(alvo, dano, ability, from: cloneSource)`; bomba aplica `VolleyRules.HitFactor` quando há `Volley` (leva do primário do Bombardier = 1 `new Volley()` por clique; Ultimate do Bloodletter sem volley).
- [ ] **Step 2:** Bloodletter: após cada dano, `StatusEffectType.Poison` por `PoisonSeconds` com `PoisonDps(dano)` (mesma chamada do `Vine.AnimationVineHitEvent`).
- [ ] **Step 3:** Play: Bloodletter → monstro com Poison ativo depois do pulso e da bomba; Bombardier, 5 bombas num mini boss com vida 1e6 → 1 acerto cheio e 4 ≈ 25%; 0 erros.
- [ ] **Step 4: commit** `feat(rogue): dano pelo HeroDamage, veneno do Bloodletter e leva de bombas no boss`.

### Task 4: Cartas de projétil na bomba (Bombardier)

**Files:** Modify `RogueBomb.cs` (seguir `RangerKnife.Launch/UpdateFlying/SpawnCardChildren/SpawnChild`).

- [ ] **Step 1:** `Launch`: `LodestoneMagnets.Add`, velocidade/distância × `ProjectileCards.SpeedFactor`, escala × `ProjectileCards.SizeFactor` (não em filha); voo com `ProjectileCards.Steer`; na explosão por acerto, Divisão/Ricochete criam bombas filhas (`isChild`, `ignoreTarget`, mesma `Volley`). Só quando `ability == Primary` (Bombardier); a bomba da Ultimate do Bloodletter recebe `SetShatter` (item Estilhaçada) e o leque do item Leque via `UltimateCardRules.FanOffsets(1 + Sum(Ultimate, ProjectileCount), MageFanSpacing)`.
- [ ] **Step 2:** Play com `item_lodestone`, teleguiado, divisão e `item_ultimate_shatter` (Bloodletter): sem erros, filhas aparecem, estilhaços aparecem.
- [ ] **Step 3: commit** `feat(rogue): bomba com as cartas de projétil e os itens de Ultimate`.

### Task 5: Auto Play + clone

**Files:** Modify `Rogue.cs` (implementa `ICloneHero`), `Assets/Scripts/Core/Heroes/AutoPlayRules.cs` se precisar de regra nova (com teste).

- [ ] **Step 1:** Auto Play: Bombardier `AutoPlayPrimaryRange` = alcance da bomba (`bombMaxDistance`), mira no mais perto (default); `AutoPlayWantsUltimate` do pulso = há monstro no raio do pulso (as duas specs para o pulso; Bloodletter mantém a regra padrão para a bomba).
- [ ] **Step 2:** `CloneAttack`/`CloneUltimate`/`CloneShift` (Shift não ofensivo → `false`) usando `isBombardier` do herói e a origem do clone; `ClonePrimaryRange` por spec.
- [ ] **Step 3:** Play: Auto Play ligado 30 s em cada spec → primário e Ultimate saem sozinhos; `item_clone` nv5 → clone solta bomba/pulso; 0 erros.
- [ ] **Step 4: commit** `feat(rogue): Auto Play e clone nas 2 especializações`.

### Task 6: Cartas próprias

**Files:** Create (eval, copiando o equivalente do Druid/Ranger; ícones copiados) em `Assets/Settings/Cards/Upgrades/Rogue/` e `.../Badlands/`; catálogo; loc + CSV. Modify `Rogue.cs` para ler `Cards.Get(<slot>, Area/AnimSpeed/Duration)` onde faltar.

| id | ability/stat | requiredTags |
|---|---|---|
| `badlands_rogue_bloodletter_primary` / `_shift` / `_ultimate` | megas, copiar `badlands_druid_*` | Dot |
| `badlands_rogue_bombardier_primary` / `_shift` / `_ultimate` | megas (a da Ultimate sem bônus de área) | Projectile |
| `rogue_pulse_cooldown`, `rogue_pulse_area`, `rogue_pulse_duration` | Primary Cooldown/Area/Duration | Dot |
| `rogue_bomb_ult_cooldown`, `rogue_bomb_ult_area`, `rogue_bomb_ult_anim_speed` | Ultimate Cooldown/Area/AnimSpeed | Dot |
| `rogue_bomb_projectiles` (maxLevel 10), `rogue_bomb_area`, `rogue_bomb_cooldown` | Primary ProjectileCount/Area/Cooldown | Projectile |
| `rogue_pulse_ult_duration`, `rogue_pulse_ult_damage`, `rogue_pulse_ult_cooldown` | Ultimate Duration/Damage/Cooldown | Projectile |
| `rogue_shift_cooldown`, `rogue_shift_anim_speed` | Shift Cooldown/AnimSpeed | — |

- [ ] **Step 1:** eval cria as 20 cartas; contar por `heroId == "Rogue"` = 20.
- [ ] **Step 2:** Play Badlands: Bombardier vê só `badlands_rogue_bombardier_*`; Bloodletter só `_bloodletter_*`.
- [ ] **Step 3:** suíte; **commit** `feat(rogue): cartas próprias por especialização`.

### Task 7: Loja permanente

**Files:** Modify `PermanentUpgradeDefinition.cs` (`RogueExplosives` no fim), `PermanentBonuses.cs` (`RogueExplosivesLevel`), `Rogue.cs` (`BombCount(..., Bombardier ? nível : 0)`, `PulseAreaFactor(false, nível)`). Create (eval) `perm_rogue_explosives.asset` (buttonName = o botão específico em `Content/Rogue` da cena do menu); `PermanentUpgradeCatalog` entrada `Rogue` = 15 comuns na ordem do Druid + este. Test: o arquivo de testes da loja (o mesmo do `DruidNature`).

- [ ] **Step 1:** teste `BuildFrom({RogueExplosives: 3}) → RogueExplosivesLevel == 3` falha; implementar; passa.
- [ ] **Step 2:** eval + Play no Main_Menu: aba do Rogue com 16 itens, o específico no botão certo.
- [ ] **Step 3: commit** `feat(rogue): loja permanente (15 comuns + Explosivos)`.

### Task 8: Sons provisórios

**Files:** `SoundId.cs` (append `RoguePulse, RogueBombThrow, RogueBombExplode, RogueRoll`), `SoundLibrary.asset` (eval, arquivos não usados de `Assets/Sound`), `Rogue.cs`/`RogueBomb.cs`, `docs/som/2026-12-09-sons-que-faltam.md` (seção Rogue).
- [ ] **Step 1:** ids + entradas + ganchos; Play grava os 4 (`Sfx.OnPlayedForTests`).
- [ ] **Step 2: commit** `feat(som): 4 sons provisórios do Rogue`.

### Task 9: Polimento visual

**Files:** `Rogue.cs`, `RogueBomb.cs`; seções do Rogue em `2026-12-05-pendencias-polimento-outros-herois.md` (sombra da bomba, luz do pavio, fagulha, `PixelTrail`, nuvem na cambalhota); atualizar a nota do Rogue na seção "Tags".
- [ ] **Step 1:** aplicar; screenshot em Play para conferir.
- [ ] **Step 2: commit** `art(rogue): polimento visual do checklist`.

### Task 10: Teste completo

- [ ] **Step 1:** Rogue × 5 mapas × 2 specs pelo Main_Menu, 0 erros; cartas próprias aparecem; sons tocam.
- [ ] **Step 2:** `testAlwaysOfferCards` vazio; suíte completa (só as 3 BagTests conhecidas).
- [ ] **Step 3:** memória `project_hero_perk_wiring_status` → Rogue ativado; relatar com os artefatos concretos.
