# Ativação do Cleric — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cleric jogável com 2 especializações — Penance (magias põem Fogo) e Benediction (regeneração passiva) —, lançando Oração e Reza andando.

**Architecture:** Regras puras em `Assets/Scripts/Core/Heroes/ClericRules.cs` (testadas). `Cleric.cs` decide por `isPenance` (setado em `ApplySpecialization`, como o `isBombardier` do Rogue). Prece andando pelo mecanismo que já existe (`walkableAttackStates` + gêmeo `<Estado>_Walk`). Regeneração da Benediction entra na soma de `UpdateHpRegen` (mesmo texto a cada 2 s). Cartas exclusivas da Benediction por um campo novo `excludedTags` (as tags da Penance contêm as da Benediction). Resto do checklist (cartas, loja, sons, visual) por eval do Unity, como no Rogue.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-11-cleric-ativacao-design.md` · Precedente: `docs/superpowers/plans/2026-12-10-rogue-ativacao.md` (seguir o commit equivalente do Rogue em cada tarefa).

## Global Constraints

- Prosa ao usuário em pt-BR; textos de jogo EN (asset) + PT-BR (tabela + `Traducao/textos-ptbr.csv`: editar as linhas com Python csv ANTES de `L10nSpreadsheet.Export()`).
- Penance: id `cleric_penance`, slot 0, tags `Dot | Heal | Projectile`. Benediction: id `cleric_benediction`, slot 1, tags `Heal | Projectile`.
- Atributos: dano 40, vida 320 (prefab + `HeroDisplayTable`); passiva 2× removida.
- Reza: 10% da vida máxima no total, 2,5% por onda (4 ondas).
- Fogo (Penance): 50% do dano do acerto por segundo, 3 s; no projétil e na Oração; nunca na Reza.
- Regeneração (Benediction): 1% da vida máxima por segundo, via a soma de `UpdateHpRegen` (teto 8%/s de `HealContinuous`, texto a cada 2 s).
- Loja: "Fé"/"Faith" (`perm_cleric_faith`, `PermanentStat.ClericFaith` no FIM do enum), 5 níveis, preços {50,100,300,500,1000}, +1 projétil/nível nas 2 specs, botão `Faith_Button` (já existe em `Content/Cleric` do Main_Menu).
- Valores redondos. Heróis prontos não mudam. Prefab/cena só com backup + `git diff` antes/depois (memória "Save de prefab apaga edição do usuário"). Nada de `git stash`. Nunca commitar `Icons.png`(.meta) nem `ChakraPetch*.asset`.
- Branch `cleric` a partir da main. Commit por tarefa, caminhos explícitos, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push/merge só com aprovação.
- Compilar: `bash .superpowers/tools/rc.sh` (→ `compilationFailed: false`); filtro: `bash .superpowers/tools/edittest-filter.sh <Classe>` (arquivo de teste novo pode pedir um `rc.sh` extra); suíte: `bash .superpowers/tools/edittests.sh` (→ só as 3 BagTests conhecidas falham).
- **Play liberado nesta task (usuário, 2026-12-11)**: sempre pelo Main_Menu, `bash .superpowers/tools/play-from-menu.sh <eval> <saída>`; evals em `.superpowers/tools/evals/` (git-ignored), limpar estáticos/SOs temporários.
- `testAlwaysOfferCards` vazio antes de merge/push/build.

## Review Focus

- Trocar de spec entre runs (Penance → Benediction): Fogo e regeneração não ficam presos do run anterior (domain reload OFF; `isPenance` vem só de `ApplySpecialization`). Teste: `ClericRules.RegenPercent(false, 3) == 0` e `PenanceFor` (Task 1).
- Carta da Benediction oferecida ao Penance (tags se sobrepõem): `excludedTags` bloqueia. Teste `TagsAllow` (Task 4).
- Andar e parar no meio da Oração/Reza: Animation Events (cast da Oração, fim da Reza) disparam UMA vez (gêmeo `_Walk` tem os mesmos eventos; Oração já sem trava de duplo — adicionar trava `prayerCastFired` como a `projectileLaunchFired`). Conferir em Play (Task 3).
- Projétil teleguiado cujo alvo morre no ar: continua reto, sem erro, sem Fogo em ninguém (já existe; manter ao trocar para `HeroDamage.Direct`).
- Boss com muitos projéteis (cartas + Fé = até 16): se derreter boss, aplicar `VolleyRules.HitFactor` (1º cheio, demais 25%) — decidir em Play (Task 5) e registrar como Ruling.

---

### Task 1: Regras puras do Cleric

**Files:** Create `Assets/Scripts/Core/Heroes/ClericRules.cs`; Test `Assets/Tests/EditMode/ClericRulesTests.cs`

**Interfaces — Produces (`public static class ClericRules`):**
- `bool? PenanceFor(string specId)` → `cleric_penance` true, `cleric_benediction` false, outro null
- `const float ShiftHealTotalPercent = 10f, FirePercentOfHit = 50f, FireSeconds = 3f, RegenPercentPerSecond = 1f, RegenCardPercentPerLevel = 0.5f`
- `float HealWave(float maxHealth)` → `maxHealth × 10% / 4`
- `float FireDps(float hitDamage)` → 50% (0 se ≤ 0)
- `float RegenPercent(bool benediction, int cardLevel)` → fração por segundo: Benediction `(1 + 0,5 × nível) / 100`; Penance 0
- `int ProjectileCount(float cardProjectiles, int faithLevel)` → `1 + round(cardProjectiles) + faithLevel`

- [ ] **Step 1: testes**
```csharp
[Test] public void Spec_ids() { Assert.AreEqual(true, ClericRules.PenanceFor("cleric_penance")); Assert.AreEqual(false, ClericRules.PenanceFor("cleric_benediction")); Assert.IsNull(ClericRules.PenanceFor("x")); }
[Test] public void Heal_wave_is_2_5_percent() { Assert.AreEqual(8f, ClericRules.HealWave(320f), 1e-4f); }
[Test] public void Fire() { Assert.AreEqual(20f, ClericRules.FireDps(40f)); Assert.AreEqual(0f, ClericRules.FireDps(0f)); }
[Test] public void Regen() { Assert.AreEqual(0.01f, ClericRules.RegenPercent(true, 0), 1e-6f); Assert.AreEqual(0.025f, ClericRules.RegenPercent(true, 3), 1e-6f); Assert.AreEqual(0f, ClericRules.RegenPercent(false, 3)); }
[Test] public void Projectiles() { Assert.AreEqual(1, ClericRules.ProjectileCount(0f, 0)); Assert.AreEqual(16, ClericRules.ProjectileCount(10f, 5)); }
```
- [ ] **Step 2:** `rc.sh` → não compila (RED).
- [ ] **Step 3:** implementar `ClericRules`.
- [ ] **Step 4:** `edittest-filter.sh ClericRulesTests` → `passed= 5 failed= 0`.
- [ ] **Step 5: commit** `feat(cleric): regras puras (spec, cura da Reza, Fogo, regeneração, projéteis)`.

### Task 2: Atributos, Reza 10%, sem passiva, especializações

**Files:** Modify `Assets/Scripts/Player/Heroes/Cleric.cs`, `Assets/Scripts/Player/Heroes/HeroController.cs` (regeneração por herói), `Assets/Tests/EditMode/HeroBaseStatsTests.cs` (Cleric 30 → 40). Eval: `Cleric.prefab` dano 40; `Assets/Settings/HeroDisplayTable.asset` Cleric baseDamage 40; `Assets/Settings/Specializations/cleric_penance.asset`, `cleric_benediction.asset` + `SpecializationCatalog` + loc `spec.<id>.name/desc` (o botão do Cleric no Main_Menu fica para a Task 7, que é quem commita a cena). História `hero.Cleric.story` reescrita sem a passiva (EN + PT-BR).

**Interfaces:** Consumes Task 1. Produces em `HeroController`: `protected virtual float HeroRegenPercentPerSecond => 0f;` somado ao `regen` de `UpdateHpRegen` (sob `StatSource.Push(StatSource.Regen)`). Em `Cleric`: `public bool IsPenance { get; }`.

Textos: Penance — "Your spells set enemies on fire." / "Suas magias incendeiam os inimigos." Benediction — "You slowly heal over time." / "Você se cura aos poucos, o tempo todo."

- [ ] **Step 1:** `HeroBaseStatsTests` esperando Cleric 40 → `edittest-filter.sh HeroBaseStatsTests` falha (RED).
- [ ] **Step 2:** eval: prefab dano 40 (backup + `git diff` — o prefab tem `prayerDuration: 4` do usuário, manter), `HeroDisplayTable` 40 → teste passa.
- [ ] **Step 3:** `Cleric.cs`: remove `ClericDamageMultiplier` e `healPercentOfMaxHealth`; `ApplyHealWave` cura `ClericRules.HealWave(stats.maxHealth)` sob `StatSource.Push(StatSource.Skill(1))`; `ApplySpecialization` → `isPenance = ClericRules.PenanceFor(spec.id) ?? isPenance`; override `HeroRegenPercentPerSecond => ClericRules.RegenPercent(!isPenance, Cards.Level(CardAbility.Shift, CardStat.Regen))`.
- [ ] **Step 4:** eval cria specs + catálogo + loc + história; `rc.sh` → `compilationFailed: false`.
- [ ] **Step 5: commit** `feat(cleric): dano 40, Reza 10%, sem passiva 2x, especializações Penance e Benediction`.

### Task 3: Oração e Reza andando

**Files:** Create (eval, pela API — nunca YAML à mão) `Assets/Animation/Heros/Cleric/Ultimate/ult_walk_{ne,nw,se,sw}.anim`, `Assets/Animation/Heros/Cleric/Shift/shift_walk_{ne,nw,se,sw}.anim` com os sprites de `Assets/Sprites/Heros/Cleric/Cleric_Prey_Walk.png` (fatiar como `_ClericPray.png` se ainda não estiver), mesmos tempos e Animation Events de `ult_*`/`shift_*`; estados `Prayer_Walk` e `Heal_Walk` em `Cleric.controller` (blend trees iguais às de `Prayer`/`Heal`, mesmas transições de saída). Modify `Cleric.prefab` `walkableAttackStates` += `Prayer`, `Heal`; `Cleric.cs` (trava `prayerCastFired`; `CanWalkDuringCurrentAction`/Shift se a base bloquear).

- [ ] **Step 1:** eval gera clipes/estados/prefab; conferir que `.controller` não tem linha em branco solta (memória "Unity controller YAML") e que cada clipe novo tem os mesmos eventos do original.
- [ ] **Step 2:** `rc.sh`; Play (eval `cleric-walk.cs`): Ultimate e Shift com movimento ligado → herói se move, estado `Prayer_Walk`/`Heal_Walk`; para no meio → volta ao parado no mesmo `normalizedTime`; `AnimationPrayerCastEvent` 1×, 4 ondas de cura, 0 erros.
- [ ] **Step 3: commit** `feat(cleric): Oração e Reza lançadas andando (prece andando)`.

### Task 4: Cartas só da Benediction (`excludedTags`)

**Files:** Modify `Assets/Scripts/Core/Cards/CardDefinition.cs` (`public SpecTag excludedTags = SpecTag.None;` depois de `requiredTags`), `Assets/Scripts/Core/Cards/CardRules.cs` (linhas ~374 e ~397 passam a usar a regra). Test `Assets/Tests/EditMode/CardRulesTests.cs`.

**Interfaces — Produces:** `public static bool CardRules.TagsAllow(SpecTag required, SpecTag excluded, SpecTag heroTags)` → `(required == None || (required & heroTags) != 0) && (excluded & heroTags) == 0`.

- [ ] **Step 1: teste**
```csharp
[Test] public void Excluded_tags_block_penance() {
  var pen = SpecTag.Dot | SpecTag.Heal | SpecTag.Projectile; var ben = SpecTag.Heal | SpecTag.Projectile;
  Assert.IsTrue(CardRules.TagsAllow(SpecTag.Heal, SpecTag.Dot, ben)); Assert.IsFalse(CardRules.TagsAllow(SpecTag.Heal, SpecTag.Dot, pen));
  Assert.IsTrue(CardRules.TagsAllow(SpecTag.None, SpecTag.None, pen)); Assert.IsFalse(CardRules.TagsAllow(SpecTag.Dot, SpecTag.None, ben)); }
```
- [ ] **Step 2:** RED; implementar; `edittest-filter.sh CardRulesTests` → tudo verde.
- [ ] **Step 3: commit** `feat(cartas): excludedTags (carta só de uma especialização com tags sobrepostas)`.

### Task 5: Dano pelo HeroDamage, Fogo da Penance, cartas de projétil

**Files:** Modify `Assets/Scripts/Player/ClericProjectile.cs`, `Cleric.cs`.

**Interfaces:** `ClericProjectile.Launch(EnemyController target, float reserve, LayerMask mask, float speed, float maxDistance, float knockback, bool fire, CloneSource from = null)`.

- [ ] **Step 1:** projétil acerta por `HeroDamage.Direct(enemy, dano, CardAbility.Primary, pierce: true, from: from)` (seguir `RangerKnife`); com `fire`, `ApplyStatusEffect(Fire, ClericRules.FireSeconds, ClericRules.FireDps(dano do acerto))`. Recebe os efeitos de `ProjectileCards` como a `RangerKnife` (velocidade/tamanho, `Steer`, Divisão/Ricochete com filhas, `LodestoneMagnets`) — a tag `Projectile` faz esses itens aparecerem.
- [ ] **Step 2:** `Cleric.cs`: quantidade = `ClericRules.ProjectileCount(Cards.Sum(Primary, ProjectileCount), PermanentBonuses.ClericFaithLevel)` (campo da Task 7; até lá 0); raio de mira × `Cards.Get(Primary, Area)`; velocidade × `Cards.Get(Primary, ProjectileSpeed)`.
- [ ] **Step 3:** Oração: área × `Cards.Get(Ultimate, Area)`, duração × `Cards.Get(Ultimate, PrayerDuration)` (stat nova, Task 6), dano por tick × `Cards.Get(Ultimate, Damage)`; Penance → no cast, `Fire` por `duração da Oração + FireSeconds + Cards.Sum(Primary, FireDuration)` com `FireDps(dano por tick)` (decisão: o tick do WordOfPain roda dentro do `StatusEffectController`, então o Fogo cobre a Oração inteira desde o cast em vez de reaplicar a cada tick). Duração do Fogo do projétil também soma `Cards.Sum(Primary, FireDuration)`.
- [ ] **Step 3b — Fé + boss:** Play com 16 projéteis num mini boss com vida 1e6; se a 1ª leva tirar > 2× o que tira o Ranger com a mesma quantidade de flechas, aplicar `VolleyRules.HitFactor` (1 `Volley` por clique) e registrar Ruling.
- [ ] **Step 4:** Play (Penance e Benediction): Penance → monstro com Fire ativo após o projétil e após a Oração; Benediction → nenhum Fire; vida sobe sozinha ~1%/s; 0 erros.
- [ ] **Step 5: commit** `feat(cleric): dano pelo HeroDamage, Fogo da Penance e cartas de projétil`.

### Task 6: Cartas próprias

**Files:** Modify `CardDefinition.cs` (append no FIM de `CardStat`: `FireDuration, PrayerDuration` = 92, 93). Create (eval, copiando o equivalente do Rogue; ícones copiados) em `Assets/Settings/Cards/Upgrades/Cleric/` e `.../Badlands/`; catálogo; loc + CSV.

| id | ability/stat | requiredTags / excludedTags |
|---|---|---|
| `badlands_cleric_penance_primary` / `_shift` / `_ultimate` | Primary Damage ×1,5 / Shift Cooldown 0,4 / Ultimate Damage ×1,5 | Dot / — |
| `badlands_cleric_benediction_primary` / `_shift` / `_ultimate` | idem | Heal / Dot |
| `cleric_projectiles` (maxLevel 10), `cleric_cooldown`, `cleric_range`, `cleric_projectile_speed` | Primary ProjectileCount / Cooldown / Area / ProjectileSpeed | — |
| `cleric_prayer_area`, `cleric_prayer_duration`, `cleric_prayer_damage` | Ultimate Area / PrayerDuration / Damage | — |
| `cleric_ult_cost_penance`, `cleric_ult_cost_benediction` | Ultimate Cooldown, texto "-{0} Ultimate Energy Cost" / "-{0} de Custo de Energia da Ultimate", ícone da Ult de cada spec | Dot / Heal + excl. Dot |
| `cleric_shift_cooldown`, `cleric_shift_anim_speed` | Shift Cooldown / AnimSpeed | — |
| `cleric_fire_duration` | Primary FireDuration, +1 s/nível | Dot |
| `cleric_regen` | Shift Regen, +0,5%/s por nível | Heal / Dot |

- [ ] **Step 1:** eval cria as 20 cartas; contar por `heroId == "Cleric"` = 20; textos de mega no padrão do Rogue ("+50% Projectile damage" etc.).
- [ ] **Step 2:** Play Badlands: Penance vê só `badlands_cleric_penance_*`; Benediction só `_benediction_*`; `cleric_regen` nunca na Penance.
- [ ] **Step 3:** suíte; **commit** `feat(cleric): cartas próprias por especialização`.

### Task 7: Loja permanente (Fé)

**Files:** Modify `Assets/Scripts/Core/Meta/PermanentUpgradeDefinition.cs` (`ClericFaith` no fim, comentário "Cleric: +1 projétil/nível nas 2 specs"), `Assets/Scripts/Core/Meta/PermanentBonuses.cs` (`ClericFaithLevel`), `Cleric.cs`. Create (eval) `perm_cleric_faith.asset` (buttonName `Faith_Button`); `PermanentUpgradeCatalog` entrada `Cleric` = 15 comuns na ordem do Rogue + Fé. Test `Assets/Tests/EditMode/PermanentBonusesTests.cs`.

- [ ] **Step 1:** teste `BuildFrom({ClericFaith: 3}) → ClericFaithLevel == 3` (formato do teste do `DruidNature`); RED; implementar; verde.
- [ ] **Step 2:** eval + Play no Main_Menu: botão do Cleric ativo na escolha de heróis (como o do Rogue); aba do Cleric com 16 itens, Fé no `Faith_Button`. O `Main_Menu.unity` tem a loja do Cleric feita pelo usuário ainda não commitada — entra neste commit (é parte desta feature); conferir com `git diff --stat` que nada além da loja do Cleric/botão mudou por nós.
- [ ] **Step 3: commit** `feat(cleric): loja permanente (15 comuns + Fé)`.

### Task 8: Auto Play + clone

**Files:** Modify `Cleric.cs` (implementa `ICloneHero`), `Assets/Scripts/Core/Heroes/AutoPlayRules.cs` + `Assets/Tests/EditMode/AutoPlayRulesTests.cs`.

**Interfaces:** `AutoPlayRules.ClericWantsHeal(float healthFraction)` → `healthFraction <= 0.6f`.

- [ ] **Step 1:** teste `ClericWantsHeal(0.6f)` true, `(0.61f)` false; RED; implementar; verde.
- [ ] **Step 2:** `AutoPlayPrimaryRange` = raio de mira efetivo; `AutoPlayWantsShift() => ClericWantsHeal(HealthFraction)`; Ultimate padrão. Clone: `CloneAttack` lança os projéteis da posição do clone (com `from`), `CloneUltimate` = Oração no raio do clone, `CloneShift` → false; `ClonePrimaryRange` = raio de mira.
- [ ] **Step 3:** Play: Auto Play 30 s em cada spec → primário, Oração e Reza saem sozinhos; `item_clone` nv5 → clone atira e reza; 0 erros.
- [ ] **Step 4: commit** `feat(cleric): Auto Play e clone`.

### Task 9: Sons provisórios + polimento visual

**Files:** `SoundId.cs` (append `ClericProjectileCast, ClericProjectileHit, ClericPrayer, ClericHealWave`), `SoundLibrary.asset` (eval, arquivos não usados de `Assets/Sound`), `Cleric.cs`/`ClericProjectile.cs`, `docs/som/2026-12-09-sons-que-faltam.md` (seção Cleric); visual da seção Cleric de `docs/superpowers/plans/2026-12-05-pendencias-polimento-outros-herois.md` (luz clara no projétil, clarão suave nas curas, `PixelTrail` branco-dourado) — luz Multiply/suave, nunca Additive forte (memória "Luz Additive vira borrão"); atualizar a nota do Cleric na seção "Tags".

- [ ] **Step 1:** ids + entradas + ganchos; Play grava os 4 (`Sfx.OnPlayedForTests`); screenshot do projétil e da cura.
- [ ] **Step 2: commit** `feat(cleric): sons provisórios e polimento visual`.

### Task 10: Teste completo

- [ ] **Step 1:** Cleric × 5 mapas × 2 specs pelo Main_Menu, 0 erros; cartas próprias aparecem; sons tocam; prece andando nos dois botões.
- [ ] **Step 2:** `testAlwaysOfferCards` vazio; suíte completa (só as 3 BagTests conhecidas).
- [ ] **Step 3:** memória `project_hero_perk_wiring_status` → Cleric ativado; relatar com os artefatos concretos (`ult_walk_ne`, `Prayer_Walk`, `cleric_regen`...).
