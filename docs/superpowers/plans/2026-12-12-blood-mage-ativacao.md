# Ativação do Blood Mage — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Blood Mage jogável com 2 especializações que mudam o jogo:
- **Sacrifício:** o ataque custa vida e deixa a horda sangrando. O Shift suga a tela inteira e cura muito em quem
  sangra.
- **Invocador:** começa com 1 Elemental fixo. O Shift suga 1 monstro e cria 1 Elemental temporário; a Ultimate
  invoca 5.

Mais: buff de todos os pets fixos para 100% do dano do herói, cartas, loja "Sangue", Auto Play, clone, sons e visual.

**Architecture:**
- Regras puras em `Assets/Scripts/Core/Heroes/BloodMageRules.cs` (testadas).
- `BloodMage.cs` decide por `isSacrifice`, setado em `ApplySpecialization` (como `isExecutor` do Assassin).
- Dano sai por `HeroDamage.Direct`. Hoje `BloodMageProjectile`, `BloodMageShockwave` e o Shift usam
  `enemy.TakeDamage` cru.
- Elementais temporários: `PetSummoner.SpawnTemporary` numa lista própria, fora de `pets`. A contagem de pets fixos
  não muda. A duração usa o `PetController.Lifetime` que já existe (o mesmo da Arma Desperta).
- Cartas, loja, sons e visual por eval do Unity, como no Assassin.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-12-blood-mage-ativacao-design.md`. Precedente direto:
`docs/superpowers/plans/2026-12-12-assassin-ativacao.md`; seguir o commit equivalente do Assassin em cada tarefa.

## Global Constraints

**Textos e idioma**
- Prosa ao usuário em pt-BR.
- Textos de jogo: EN no asset, PT-BR na tabela e em `Traducao/textos-ptbr.csv`. Linhas novas via
  `L10nSpreadsheet.Export()`; linha EXISTENTE mudada → replace cirúrgico no CSV antes do Export.

**Specs**
- Sacrifício: id `bloodmage_sacrifice`, slot 0, tags `Dot | Projectile` (= 3).
- Invocador: id `bloodmage_summoner`, slot 1, tags `Pet` (= 8).
- Atributos ficam como estão no prefab (dano 40).

**Base (as duas specs)**
- Todo dano por `HeroDamage.Direct`: projétil `Primary`, Shift `Shift`, anel `Ultimate`.
- Projétil: leque de 1–5 a 15°, como hoje. Alcance 8 × `Cards.GetOwn(Primary, Range)`.

**Sacrifício**
- Custo: 2% da vida máxima por disparo (não por projétil) × `(1 − Cards.Sum(Primary, HealthCost))`.
- Bloqueio: não dispara se a vida depois de pagar ficaria abaixo de 10% da máxima. Nunca morre pelo custo.
- O custo é perda de vida direta. Não passa por piscada, golpe único nem escudo. Não mostra número de dano no herói.
  Não conta como dano sofrido.
- Sangramento no acerto: `StatusEffectType.Bleeding`, 20% do dano do acerto por segundo, 4 s.
- Shift: todos os monstros **na tela** (`AutoPlayRules.OnScreen`), 1× o dano do ataque cada.
  - Cura: 1% do dano sugado em quem não sangra, 100% em quem sangra.
  - No máximo 20 orbs; a cura total é repartida entre elas.
  - Recarga 4 s.
- Ultimate: todo monstro acertado pelo anel fica sangrando (mesma regra do primário, sobre o dano do estágio).

**Invocador**
- 1 Elemental fixo (`PetSummoner.HasPet = true` pela spec) a run inteira.
- Shift: só o monstro mais perto (raio 15). Cura 200% do dano sugado. Cria 1 temporário no ponto dele.
- Ultimate: o anel + 5 temporários em volta do herói (raio 1,5).
- Temporário:
  - dano 50% do de um pet fixo (`TempDamageShare`) × cartas;
  - tamanho 50% do pet fixo (`TempSizeFactor`) × `PetSize`;
  - vida 20 s (Shift) / 10 s (Ultimate);
  - no máximo 10 vivos; o mais velho some;
  - nasce sem animação de invocar no herói;
  - mesma IA de pet.

**Buff de pets**
- `PetHitRules.HeroDamageShare` 0,5 → 1,0.
- Segunda Fênix do Mage (`IsHalfDamage`) deixa de ter metade: todo pet fixo bate 100%.
- Clone (`CloneShare`) e Arma Desperta (`WeaponShare`) não mudam.

**Loja, valores, assets**
- Loja "Blood"/"Sangue": `perm_bloodmage_projectiles`, `PermanentStat.BloodMageProjectiles` no FIM do enum.
  - 4 níveis, preços {50, 100, 300, 500}, +1 projétil/nível.
  - Total de projéteis = `clamp(1 + cartas + loja, 1, 5)`.
  - **O nome do botão vem do usuário.**
- `CardStat` novos só no FIM (a partir de 113).
- Valores redondos.
- Heróis prontos não mudam (fora o buff de pet): parâmetros novos sempre opcionais, com padrão = comportamento atual.
- Prefab e cena só com backup + `git diff` antes e depois. Nada de `git stash`.
- Nunca commitar arquivos do usuário:
  - `Icons.png` (.meta), `ChakraPetch*.asset`, `RunSettings.asset`, `Rogue.prefab`;
  - `cleric_penance.asset`, `paladin_*.asset`, `.anim` do `Clone_Rogue*`;
  - prefabs/animações de monstros alterados;
  - o `Main_Menu.unity` sem perguntar.

**Git e ferramentas**
- Commit por tarefa, caminhos explícitos, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push/merge só
  com aprovação.
- Compilar: `bash .superpowers/tools/rc.sh` → `compilationFailed: false`.
- Testes: `bash .superpowers/tools/edittest-filter.sh <Classe>`; suíte `bash .superpowers/tools/edittests.sh` → só
  as 3 BagTests conhecidas.
- Play pelo Main_Menu: `bash .superpowers/tools/play-from-menu.sh .superpowers/tools/evals/<x>.cs Temp/<x>.txt`.
- `testAlwaysOfferCards` vazio antes de merge, push ou build.

## Review Focus

- **Trocar de spec entre runs** (Invocador → Sacrifício) com domain reload OFF:
  - temporários e Elemental fixo não vazam;
  - o bloqueio não fica ligado.
  - Garantias: `isSacrifice` só de `ApplySpecialization`; `PetSummoner.ClearTemporaries()` no início da run e na
    morte; `HasPet` setado nas duas specs.
  - Teste `SacrificeFor` + Play nas 2 ordens.
- **Custo nunca mata nem prende:** com vida em 10% exato, ou com a vida máxima caindo depois de uma carta, o herói não
  dispara e não morre. Com a vida voltando (cura/orb), volta a disparar.
  - Testes `CanPay` e `HealthAfterCost` nas bordas.
- **Temporários em excesso** com a Ultimate seguida (Auto Ultimate, Energia ×2): nunca mais de 10.
  - Teste `TemporariesToRemove`; Play com 5 Ultimates em fila.
- **Horda grande no Shift do Sacrifício** (200+ na tela): no máximo 20 orbs e a cura total igual à soma.
  - Teste `SplitHeal`; Play contando orbs.
- **Buff de pet não vaza para o Clone nem para a Arma Desperta.** Os prefabs deles têm `heroDamageShare` serializado
  (1 e 0,4); os pets fixos usam o padrão do código.
  - Conferir por grep que nenhum pet fixo (Fênix, Urso, Elemental) tem 0,5 serializado.
  - Teste `PetHitRules` com as 3 fatias.

---

### Task 1: Regras puras do Blood Mage

**Files:** Create `Assets/Scripts/Core/Heroes/BloodMageRules.cs`. Modify `Assets/Scripts/Core/Heroes/AutoPlayRules.cs`.
Test `Assets/Tests/EditMode/BloodMageRulesTests.cs` (+ casos em `AutoPlayRulesTests`).

**Interfaces — Produces (`public static class BloodMageRules`):**
- `bool? SacrificeFor(string specId)`: `bloodmage_sacrifice` → true, `bloodmage_summoner` → false, outro → null.
- Constantes:
  - `float CostFraction = 0.02f, BlockFloor = 0.10f`
  - `float BleedFraction = 0.20f, BleedSeconds = 4f`
  - `float DrainMultiplier = 1f, HealPlain = 0.01f, HealBleeding = 1f, SummonerHeal = 2f`
  - `int MaxOrbs = 20`
  - `float SacrificeShiftCooldown = 4f`
  - `float TempDamageShare = 0.5f, TempSizeFactor = 0.5f`
  - `float ShiftTempSeconds = 20f, UltTempSeconds = 10f`
  - `int UltTemps = 5, MaxTemps = 10`
  - `float UltTempRing = 1.5f`
- `float Cost(float maxHealth, float costReduction)` → `maxHealth × CostFraction × max(0, 1 − costReduction)`.
- `bool CanPay(float health, float maxHealth, float cost)` → `health − cost >= maxHealth × BlockFloor`.
- `float HealPerTarget(float drained, bool bleeding, float bonus)` → `drained × (bleeding ? HealBleeding × (1 + bonus) :
  HealPlain)`.
- `float[] SplitHeal(float totalHeal, int targets)` → `n = min(targets, MaxOrbs)` partes iguais que somam
  `totalHeal` (0 alvos → vazio).
- `int TemporariesToRemove(int alive, int adding, int max)` → `max(0, alive + adding − max)`.
- `int Projectiles(float cardCount, int shopLevel)` → `clamp(1 + round(cardCount) + shopLevel, 1, 5)`.
- `Vector2[] RingPoints(Vector2 center, int count, float radius)` → `count` pontos igualmente espaçados, o 1º em
  `center + (radius, 0)`.
- `AutoPlayRules.BloodSacrificeWantsShift(float healthFraction, int bleedingOnScreen)` → `healthFraction < 0.6f &&
  bleedingOnScreen >= 3`.
- `AutoPlayRules.BloodSummonerWantsShift(bool enemyInRange)` → `enemyInRange`.

- [ ] **Step 1: testes**
```csharp
[Test] public void Spec_ids() { Assert.AreEqual(true, BloodMageRules.SacrificeFor("bloodmage_sacrifice")); Assert.AreEqual(false, BloodMageRules.SacrificeFor("bloodmage_summoner")); Assert.IsNull(BloodMageRules.SacrificeFor("x")); }
[Test] public void Cost_two_percent_with_cards() { Assert.AreEqual(20f, BloodMageRules.Cost(1000f, 0f), 1e-3f); Assert.AreEqual(10f, BloodMageRules.Cost(1000f, 0.5f), 1e-3f); Assert.AreEqual(0f, BloodMageRules.Cost(1000f, 2f), 1e-3f); }
[Test] public void Block_below_ten_percent() { Assert.IsTrue(BloodMageRules.CanPay(120f, 1000f, 20f)); Assert.IsTrue(BloodMageRules.CanPay(100f, 1000f, 0f)); Assert.IsFalse(BloodMageRules.CanPay(119f, 1000f, 20f)); Assert.IsFalse(BloodMageRules.CanPay(50f, 1000f, 0f)); }
[Test] public void Heal_much_more_on_bleeding() { Assert.AreEqual(1f, BloodMageRules.HealPerTarget(100f, false, 0f), 1e-4f); Assert.AreEqual(100f, BloodMageRules.HealPerTarget(100f, true, 0f), 1e-4f); Assert.AreEqual(150f, BloodMageRules.HealPerTarget(100f, true, 0.5f), 1e-4f); }
[Test] public void Split_heal_caps_orbs_keeps_total() { var s = BloodMageRules.SplitHeal(300f, 200); Assert.AreEqual(20, s.Length); Assert.AreEqual(300f, s.Sum(), 1e-2f); Assert.AreEqual(3, BloodMageRules.SplitHeal(30f, 3).Length); Assert.AreEqual(0, BloodMageRules.SplitHeal(30f, 0).Length); }
[Test] public void Temporary_cap() { Assert.AreEqual(0, BloodMageRules.TemporariesToRemove(5, 5, 10)); Assert.AreEqual(5, BloodMageRules.TemporariesToRemove(10, 5, 10)); }
[Test] public void Projectiles_capped_at_five() { Assert.AreEqual(1, BloodMageRules.Projectiles(0f, 0)); Assert.AreEqual(4, BloodMageRules.Projectiles(1f, 2)); Assert.AreEqual(5, BloodMageRules.Projectiles(4f, 4)); }
[Test] public void Ring_points() { var p = BloodMageRules.RingPoints(Vector2.zero, 4, 1.5f); Assert.AreEqual(4, p.Length); Assert.AreEqual(1.5f, p[0].x, 1e-4f); Assert.AreEqual(1.5f, p[1].y, 1e-4f); }
// AutoPlayRulesTests: BloodSacrificeWantsShift(0.5f, 3) true; (0.7f, 5) false; (0.5f, 2) false. BloodSummonerWantsShift(true) true.
```
- [ ] **Step 2:** `rc.sh` → não compila (RED).
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh BloodMageRulesTests` → `passed= 8 failed= 0`; `AutoPlayRulesTests` verde.
- [ ] **Step 5: commit** `feat(blood-mage): regras puras (spec, custo, bloqueio, cura, orbs, temporários)`.

### Task 2: Base + buff de pets

**Files:** Modify `BloodMage.cs`, `BloodMageProjectile.cs` (linha ~68), `BloodMageShockwave.cs` (linha ~86),
`PetHitRules.cs`, `Mage.cs` (linhas 856–876), `PetSummoner.cs` (comentário de `IsHalfDamage`). Prefab `BloodMage.prefab`:
acrescentar `CompanionSummoner` via eval, com backup (seguir o do Assassin). Test `PetHitRulesTests` (existente).

**Interfaces — Produces:**
- `BloodMageProjectile.Launch(…)` ganha `CardAbility ability = CardAbility.Primary` e `float bleedFraction = 0f`. O acerto
  vira `HeroDamage.Direct(enemy, damage, ability)`. Com `bleedFraction > 0`, aplica `Bleeding` por `BleedSeconds` +
  cartas, a `hit.damage × bleedFraction` por segundo, via `StatusEffectController.ApplyStatusEffect`.
  - O tempo do sangramento vem num parâmetro `float bleedSeconds`, também opcional.
- `BloodMageShockwave` ganha `float bleedFraction = 0f, float bleedSeconds = 0f`, mesma regra, ability `Ultimate`.
- `BloodMage`:
  - dano do projétil = `stats.damage × CentralDamageMultiplier × Cards.Get(Primary, Damage)`;
  - `HeroDamage.BeginPrimaryAttack()` no `PrimaryAttack`;
  - quantidade = `BloodMageRules.Projectiles(Cards.Sum(Primary, ProjectileCount), PermanentBonuses.BloodMageProjectileLevel)`
    (o campo é da Task 7; até lá, 0);
  - o Shift de hoje passa por `HeroDamage.Direct(…, Shift)`, e a orb cura `hit.damage` (o dano real).
- `PetHitRules.HeroDamageShare = 1f`. Na Mage, `isExtra ? PetDamage × 0.5f : PetDamage` vira `PetDamage` nos dois
  lugares.

- [ ] **Step 1:** teste `Pet_share_full_clone_and_weapon_unchanged`:
  - `HitDamage(100, 1, 1)` = 100;
  - `HitDamage(100, CompanionRules.CloneShare, 1, 1)` = 100;
  - `HitDamage(100, CompanionRules.WeaponShare, 1, 1)` = 40.
  - RED.
- [ ] **Step 2:** grep `heroDamageShare` nos prefabs de pet fixo (Fênix, Urso, `BloodElemental`). Valor 0,5
  serializado → trocar para 1 por eval. Sem a linha → o padrão do código vale.
- [ ] **Step 3:** implementar; verde; `rc.sh`; suíte.
- [ ] **Step 4: commit** `feat(blood-mage): dano pelas cartas + pets fixos com 100% do dano`.

### Task 3: Especializações

**Files:** Modify `BloodMage.cs` (`isSacrifice`, `ApplySpecialization`). Eval: `bloodmage_sacrifice.asset` /
`bloodmage_summoner.asset` + `SpecializationCatalog` + loc `spec.<id>.name/desc`. Ícones das specs copiados de
outro herói (o usuário troca).

Textos:
- **Sacrifício:** "Every shot costs your own blood and leaves enemies bleeding. Drain the whole screen to heal — far
  more from the bleeding." / "Cada disparo custa o seu sangue e deixa os inimigos sangrando. Sugue a tela inteira para
  se curar — muito mais de quem sangra."
- **Invocador:** "Start with a Blood Elemental. Draining an enemy creates another, and your Ultimate summons a whole
  pack." / "Começa com um Elemental de Sangue. Sugar um inimigo cria outro, e a Ultimate invoca um bando inteiro."

- [ ] **Step 1:** `private bool isSacrifice = true;` + override `ApplySpecialization`, com
  `BloodMageRules.SacrificeFor(id) ?? isSacrifice`.
  - Na mesma chamada: `petSummoner.HasPet = !isSacrifice`, `petSummoner.ClearTemporaries()` (Task 5; até lá, só o
    `HasPet`).
  - Recarga do Shift: `SacrificeShiftCooldown` no Sacrifício; a do prefab (8 s) no Invocador.
- [ ] **Step 2:** eval de specs, catálogo e loc; `rc.sh`. O eval confere 2 entradas do BloodMage no catálogo, com tags
  3 / 8.
- [ ] **Step 3: commit** `feat(blood-mage): especializações Sacrifício e Invocador`.

### Task 4: Sacrifício

**Files:** Modify `BloodMage.cs`, `HeroController.cs` (perda de vida direta e bloqueio do primário),
`Assets/Scripts/UI/SkillsHUDUI.cs` (botão escuro).

**Interfaces — Produces:**
- `HeroController.LoseHealthDirect(float amount)` (public): `stats.health = max(1, health − amount)`, depois
  `GameEvents.HealthChanged`. Não passa por `TakeDamage`, número de dano nem estatística de dano sofrido.
- `protected virtual bool PrimaryBlocked => false` no `HeroController`, checado em `TryPrimaryAttack` junto de
  `ShouldConsumeCooldownOnAttack()`. `public bool IsPrimaryBlocked => PrimaryBlocked` para o HUD.
- `SkillsHUDUI`: `primaryIcon.color` = cinza escuro `(0.35, 0.35, 0.35, 1)` com `IsPrimaryBlocked`, branco sem.
  Atualiza no `Update`; só escreve quando muda.

**`BloodMage.cs` (Sacrifício):**
- `PrimaryBlocked` → `isSacrifice && !CanPay(health, EffectiveMaxHealth, Cost(EffectiveMaxHealth, Cards.Sum(Primary,
  HealthCost)))`.
- No disparo: `LoseHealthDirect(cost)` uma vez por leva + gotinhas (`PixelBurstPool.Burst`, vermelho escuro, 6
  pixels).
- Projétil com `bleedFraction = BleedFraction × (1 + Cards.Sum(Primary, BleedDamage))`, `bleedSeconds = BleedSeconds +
  Cards.Sum(Primary, BleedDuration)`.
- Shift (`AnimationExtractBloodEvent`):
  - alvos = todo monstro vivo a até `ScanRadius` e `OnScreen`;
  - por alvo: `sangrando = status.IsEffectActive(Bleeding)` **antes** do golpe; `Direct(alvo, stats.damage ×
    CentralDamageMultiplier × DrainMultiplier × Cards.Get(Shift, Damage), Shift)`;
  - cura = soma de `HealPerTarget(hit.damage, sangrando, Cards.Sum(Shift, DrainHeal))`;
  - orbs: `SplitHeal(total, alvos)`, cada uma saindo de um alvo (os primeiros na ordem de distância).
- Ultimate: shockwave com `bleedFraction`/`bleedSeconds` iguais aos do primário.

- [ ] **Step 1:** implementar; `rc.sh`.
- [ ] **Step 2: Play** (eval `bloodmage-sacrifice.cs`, Badlands, Sacrifício):
  - 1 disparo com 3 projéteis tira exatamente 2% da vida máxima;
  - com a vida em 11% → não dispara, e o botão fica escuro; depois de uma orb volta a disparar;
  - acerto → monstro com `Bleeding`;
  - Shift com 30 monstros na tela, 10 sangrando → cura ≈ 100% do dano nos 10 + 1% nos outros; ≤ 20 orbs;
  - recarga do Shift = 4 s;
  - anel deixa os acertados sangrando;
  - vida nunca chega a 0 pelo custo;
  - 0 erros.
- [ ] **Step 3:** suíte; **commit** `feat(blood-mage): Sacrifício — custo de vida, bloqueio, sangria, Shift na tela`.

### Task 5: Invocador

**Files:** Modify `PetSummoner.cs`, `PetController.cs` (transparência no fim da vida), `BloodMage.cs`.

**Interfaces — `PetSummoner` (Produces):**
- `PetController SpawnTemporary(Transform owner, Vector2 at, float sizeMultiplier, float actionSpeedMultiplier, float
  damageMultiplier, float cooldownReductionMultiplier, float chaseRadiusMultiplier, float lifetime)`:
  - instancia o `petPrefab` em `at` e chama `Initialize(owner, null, …)` (ponto nulo → segue o dono);
  - `Lifetime = lifetime`;
  - entra numa lista própria `temporaries`, **não** em `pets`;
  - antes de nascer, chama `Disappear()` nos `TemporariesToRemove(vivos, 1, MaxTemps)` mais velhos.
- `IReadOnlyList<PetController> Temporaries`, `void ClearTemporaries()` (`Disappear` em todos).
  - Chamado em `ApplySpecialization`, no início da run e em `OnHeroDeath` do Blood Mage.
- `PetController`: com `Lifetime > 0`, o alpha do sprite cai até 0,5 no último 1 s.

**`BloodMage.cs` (Invocador):**
- `TempSize = PetSize × TempSizeFactor`; `TempDamage = PetDamage × TempDamageShare × (1 + Cards.Sum(None,
  SummonDamage))`.
  - `PetSize`/`PetActionSpeed`/`PetCooldown`/`PetDamage` como no Ranger (cartas `PetSize`, `PetAttackSpeed`,
    `PetCooldown`, `PetBond`).
  - `RefreshPets` aplica no fixo **e** nos temporários (temporário com `TempSize`/`TempDamage`).
- O fixo nasce pelo fluxo de hoje (`AnimationSummonPetEvent` com os multiplicadores acima, não mais `1f`).
- Shift: alvo = o mais perto (como hoje, N = 1). Cura `hit.damage × SummonerHeal × (1 + Cards.Sum(Shift, DrainHeal))`.
  Cria `1 + round(Cards.Sum(Shift, ShiftExtraSummon))` temporários no ponto do alvo, por `ShiftTempSeconds +
  Cards.Sum(None, SummonDuration)` s.
- Ultimate: ao soltar o anel, `UltTemps + round(Cards.Sum(Ultimate, SummonCount))` temporários em
  `RingPoints(herói, n, UltTempRing)`, por `UltTempSeconds + Cards.Sum(None, SummonDuration)` s.

- [ ] **Step 1:** implementar; `rc.sh`.
- [ ] **Step 2: Play** (eval `bloodmage-summoner.cs`, Badlands, Invocador):
  - começa com 1 Elemental fixo;
  - Shift → +1 temporário com metade da escala do fixo e cura ≈ 200%;
  - golpe do temporário = metade do golpe do fixo;
  - Ultimate → +5 em volta;
  - 3 Ultimates em fila → nunca mais de 10 temporários;
  - o temporário some aos 20 s / 10 s;
  - `mage_pet_size` forçada no Blood Mage não vale (é do Mage); `bloodmage_pet_size` (Task 6) vale para os dois;
  - na próxima run com Sacrifício → 0 pets;
  - 0 erros.
- [ ] **Step 3:** suíte; **commit** `feat(blood-mage): Invocador — Elemental fixo, temporários no Shift e na Ultimate`.

### Task 6: Cartas próprias (21 + 6 megas)

**Files:** `CardDefinition.cs`: append, a partir de 113, `HealthCost, BleedDamage, BleedDuration, DrainHeal,
SummonDuration, SummonCount, SummonDamage, FreeCastBelowHalf, DrainSpreadBleed, UltBleedHeal, KillSummon,
ShiftExtraSummon, SummonBurst`. Eval (copiando o equivalente do Assassin; ícones copiados) em
`Assets/Settings/Cards/Upgrades/BloodMage/` e `.../Badlands/`; catálogo; loc + CSV.

| id | ability/stat (valor por nível) | requiredTags / excludedTags |
|---|---|---|
| `bloodmage_projectiles` (maxLevel 4) | Primary ProjectileCount +1 | — |
| `bloodmage_cooldown`, `bloodmage_range` | Primary Cooldown / Range +20% | — |
| `bloodmage_primary_damage`, `bloodmage_ult_damage` | Primary / Ultimate Damage (como no Assassin) | — |
| `bloodmage_shift_cooldown` | Shift Cooldown | — |
| `bloodmage_ult_area` | Ultimate Area +20% | — |
| `bloodmage_ult_cost_sacrifice` / `bloodmage_ult_cost_summoner` | Ultimate Cooldown, texto padrão de custo de Energia, ícone da Ult de cada spec | Dot / Pet |
| `bloodmage_health_cost` (maxLevel 4) | Primary HealthCost +0,2 | Dot / Pet |
| `bloodmage_bleed_damage` | Primary BleedDamage +0,2 (soma; lido como `1 + Sum`) | Dot / Pet |
| `bloodmage_bleed_duration` | Primary BleedDuration +1 s | Dot / Pet |
| `bloodmage_drain_heal` | Shift DrainHeal +0,2 | Dot / Pet |
| `bloodmage_drain_damage` | Shift Damage +20% | Dot / Pet |
| `bloodmage_pet_size`, `bloodmage_pet_attack_speed`, `bloodmage_pet_cooldown` | None PetSize +0,15 / PetAttackSpeed / PetCooldown +0,1 (valores do `mage_pet_*`) | Pet / Dot |
| `bloodmage_summon_duration` | None SummonDuration +4 s | Pet / Dot |
| `bloodmage_summon_count` (maxLevel 3) | Ultimate SummonCount +1 | Pet / Dot |
| `bloodmage_summon_damage` | None SummonDamage +0,2 (soma; lido como `1 + Sum`) | Pet / Dot |
| `bloodmage_summoner_heal` | Shift DrainHeal +0,2 | Pet / Dot |
| `badlands_bloodmage_sacrifice_primary` / `_shift` / `_ultimate` | FreeCastBelowHalf / DrainSpreadBleed / UltBleedHeal = 1 | Dot / Pet |
| `badlands_bloodmage_summoner_primary` / `_shift` / `_ultimate` | KillSummon / ShiftExtraSummon / SummonBurst = 1 | Pet / Dot |

**Efeitos das megas:**
- Sacrifício:
  - `FreeCastBelowHalf`: vida < 50% → custo 0 (o bloqueio continua valendo);
  - `DrainSpreadBleed`: alvo sugado que sangrava passa o sangramento a até 3 vizinhos a 2 de distância;
  - `UltBleedHeal`: cada monstro sangrando acertado pelo anel cura 1% da vida máxima.
- Invocador:
  - `KillSummon`: projétil que mata cria 1 temporário (`ShiftTempSeconds`);
  - `ShiftExtraSummon`: o Shift cria 2;
  - `SummonBurst`: temporário que some explode (raio 1,5, 1× `TempDamage` do golpe, `CardVfx.Play(vfxDotExplosion)`).

- [ ] **Step 1:** eval cria as cartas; contar `heroId == "BloodMage"` = 21 (+ 6 megas no Badlands).
- [ ] **Step 2:** efeitos das 6 megas; `rc.sh`.
- [ ] **Step 3:** conferência pelas regras de tag (`CardRules.TagsAllow`, a mesma do sorteio):
  - o Sacrifício nunca vê as `_pet_*` / `_summon_*` / `_summoner_*`, e o Invocador nunca vê `_health_*` / `_bleed_*` /
    `_drain_*`;
  - as 5 cartas gerais de pet só aparecem no Invocador;
  - as cartas gerais de projétil e de DoT só aparecem no Sacrifício.
- [ ] **Step 4:** suíte; **commit** `feat(blood-mage): cartas próprias por especialização`.

### Task 7: Loja permanente (Sangue)

**Bloqueio do usuário:** precisa da aba do Blood Mage no `Main_Menu` e do **nome do botão** do Sangue. Perguntar no
início da tarefa. Sem resposta, fazer só o código e o asset e deixar o `buttonName` para quando ele disser.

**Files:** `PermanentUpgradeDefinition.cs` (`BloodMageProjectiles` no fim), `PermanentBonuses.cs`
(`BloodMageProjectileLevel`). Eval:
- `perm_bloodmage_projectiles.asset`, "Blood"/"Sangue": "Your attack fires 1 more blood bolt per level." / "Seu ataque
  dispara 1 projétil de sangue a mais por nível.";
- `PermanentUpgradeCatalog`, entrada `BloodMage` = 15 comuns na ordem do Assassin + Sangue;
- `BloodMage_Card` com interactable 0 → 1.

Test `PermanentBonusesTests`.

- [ ] **Step 1:** teste `BuildFrom({BloodMageProjectiles: 3}) → BloodMageProjectileLevel == 3`; RED; implementar;
  verde.
- [ ] **Step 2:** eval + Play no Main_Menu: aba do Blood Mage com 16 itens ligados. **Perguntar antes de commitar o
  `Main_Menu.unity`.**
- [ ] **Step 3: commit** `feat(blood-mage): loja permanente (15 comuns + Sangue)`.

### Task 8: Auto Play + clone

**Files:** `BloodMage.cs` (`ICloneHero`, `UltimateByClone => true`), `Assets/Editor/CloneAnimatorBuilder.cs`
(`BuildBloodMage`, seguir `BuildAssassin`), `Clone_BloodMage.prefab` e `clonePrefab` no `CompanionSummoner` (seguir o
Assassin, com backup).

- [ ] **Step 1: Auto Play**
  - `AutoPlayPrimaryRange` = `CapRange(8 × Cards.GetOwn(Primary, Range))`.
  - `AutoPlayWantsShift()`:
    - Sacrifício → `BloodSacrificeWantsShift(vida/máx, sangrando na tela)` (contagem com `OnScreen` +
      `IsEffectActive(Bleeding)`);
    - Invocador → `BloodSummonerWantsShift(há monstro a até 15)`.
  - Bloqueado → o Auto Play não dispara (o `TryPrimaryAttack` já recusa; conferir que não trava andando parado).
- [ ] **Step 2: clone**
  - `CloneAttack` = uma leva de projéteis da posição do clone (sem custo de vida, com sangramento no Sacrifício).
  - `CloneUltimate` = o anel parado no clone, **sem salto**, + no Invocador os temporários em `RingPoints(clone, …)`.
  - `CloneShift` false.
- [ ] **Step 3: Play**
  - Auto Play 30 s por spec → primário, Shift e Ultimate sozinhos; no Sacrifício com vida baixa, para de atacar e
    sobrevive;
  - Ultimate feita pelo clone (herói não para);
  - `item_clone` → o clone ataca;
  - pet de carta nasce;
  - 0 erros.
- [ ] **Step 4: commit** `feat(blood-mage): Auto Play e clone`.

### Task 9: Sons provisórios + polimento visual

**Files:**
- `SoundId.cs`: append `BloodBolt, BloodCost, BloodDrain, BloodOrbArrive, BloodSummon`.
- `SoundLibrary.asset`: arquivos não usados de `Assets/Sound` (conferir com grep no `SoundLibrary.asset`).
- Ganchos no código.
- `docs/som/2026-12-09-sons-que-faltam.md`.
- Nota do Blood Mage em `2026-12-05-pendencias-polimento-outros-herois.md`.

Visual:
- custo de vida = gotinhas (Task 4);
- sangramento = clipe Bleeding de status;
- temporário = transparência no fim (Task 5);
- sem luz forte.
- `BloodCost` toca no máximo 1× a cada 0,15 s (como o pop da sombra do Assassin).

- [ ] **Step 1:** ids + entradas + ganchos; Play grava os 5 (`Sfx.OnPlayedForTests`).
- [ ] **Step 2:** suíte; **commit** `feat(blood-mage): sons provisórios e polimento visual`.

### Task 10: Teste completo

- [ ] **Step 1:** Blood Mage × 5 mapas × 2 specs pelo Main_Menu (Invocador antes do Sacrifício em cada mapa), 0 erros:
  - nada vaza entre specs (pets, temporários, bloqueio);
  - morrer com temporários vivos → 0 na próxima run;
  - cartas da outra spec nunca aparecem;
  - Mage e Ranger com pet: golpe do pet = 100% do dano de um acerto do primário.
- [ ] **Step 2:** `testAlwaysOfferCards` vazio; suíte completa.
- [ ] **Step 3:** memória `project_hero_perk_wiring_status` → Blood Mage (todos os heróis ativos); relatar com
  artefatos concretos (cartas, specs, botão).
