# Cartas impactantes — 1ª leva: plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 8 cartas novas que mudam o que o jogador vê — Massa Bruta, Avatar, Abismo, Rugido do Abismo, Rastro de Chamas,
Bosque Sagrado, Arma Desperta e Clone — para Barbarian, Druid (Feral e Floresta) e Mage.

**Architecture:** cada carta = regra pura em `Assets/Scripts/Core/Cards/<Nome>Rules.cs` (testada em EditMode) + efeito
em `Assets/Scripts/Player/Cards/HeroStateCardEffects.cs` ou no herói + asset `CardDefinition`. Arma Desperta e Clone
reaproveitam o `PetController` (IA, coleira, teleporte), com o molde do `Bear.controller` (params `DirX DirY IsMoving
AttackTrigger DieTrigger ActionSpeedMultiplier`; estados `Summon Idle Move Attack Die`) e a fumaça do Assassin.

**Tech Stack:** Unity 6000.3.8f1, URP 2D, C#, NUnit EditMode, Unity Localization.

**Spec:** `docs/superpowers/specs/2026-12-10-cartas-impactantes-leva1-design.md`

## Global Constraints

- Tudo em pt-BR (comentários e conversa); descrição da carta no asset em EN com `{0}` (a tabela PT-BR o usuário reescreve).
- `CardStat`: **só acrescentar no fim** do enum (valor serializado como número). Ordem: `AwakenedWeapon, CloneCall,
  Avatar, AbyssPull, BruteMass, AbyssRoar, FlameTrail, SacredGrove`.
- `SpecTag.Melee = 512` (novo), em `barbarian_bloodlust`, `barbarian_earthquake` e `druid_primal_fury`.
- Valores redondos por nível (números abaixo, copiados do spec).
- Assets/prefabs/cenas pela API do Unity; antes de salvar prefab: `git diff`, backup, depois conferir.
- Nunca `git stash`. Commit com caminhos explícitos, mensagem terminando em
  `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Testes: `bash .superpowers/tools/edittest-filter.sh <Classe>`; suíte: `bash .superpowers/tools/edittests.sh`
  (verde = `failed=0`, 3 BagTests conhecidos excluídos). Arquivo novo → `eval.sh 'AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); return "ok";'` + ~15 s antes de rodar.
- Domain reload OFF: todo estado estático novo zera em `CardRunStateReset`.
- Ícones provisórios (o usuário desenha): reaproveitar o ícone indicado em cada tarefa.
- Cartas de pet (Matilha, Vínculo Primal, Mordida Ardente, Vínculo Vital, Fúria Compartilhada) **não** afetam Arma
  Desperta nem Clone.

## Review Focus

1. Herói morre / run acaba / volta ao menu com armas, clone, poças de fogo ou Avatar ativos → tudo some, nada vaza para a próxima run (Task 7 testa o reset).
2. Avatar acabando no meio de outra mudança de tamanho (Feral transformando, Colossus subindo de nível) → volta exatamente ao tamanho das cartas, sem acumular (Task 2 testa `ScaleAt` nas bordas).
3. Abismo/Rugido com boss ou mini boss no raio → boss nunca é puxado (Task 3 testa `ShouldPull`).
4. Jogo pausado (cartas, tutor, ESC) → timers do Avatar/Abismo/Clone/Bosque não andam (usar o `dt` do `HeroStateCardEffects`, que já para na pausa).
5. Druid troca de forma com o Clone na tela → o clone nascido continua com a forma em que nasceu até sumir (Task 9).

---

### Task 1: Massa Bruta (Stat, Tank)

**Files:**
- Create: `Assets/Scripts/Core/Cards/BruteMassRules.cs`, `Assets/Tests/EditMode/BruteMassRulesTests.cs`
- Modify: `Assets/Scripts/Core/Cards/CardDefinition.cs` (acrescentar os 8 `CardStat` de uma vez, ordem dos Global Constraints),
  `Assets/Scripts/Core/Cards/HeroDamageRules.cs` (`SelfInfo.bruteMass`), `Assets/Scripts/Player/HeroDamage.cs` (`BuildSelf`),
  `Assets/Scripts/Player/Heroes/HeroController.cs` (`RunStartMaxHealth`)
- Asset: `Assets/Settings/Cards/Stats/stat_brute_mass.asset` (duplicar `stat_final_stand.asset`), tag Tank, ícone provisório = o do `stat_scars_of_battle`.

**Interfaces:**
- Produces: `BruteMassRules.DamageBonus(float baseMaxHealth, float effectiveMaxHealth) -> float`; `SelfInfo.bruteMass` (float);
  `HeroController.RunStartMaxHealth` (float, capturado no Start antes das cartas; Druid = vida humana).

- [ ] **Step 1: teste que falha**
```csharp
[Test] public void Each_5_percent_extra_health_is_1_percent_damage() => Assert.AreEqual(0.4f, BruteMassRules.DamageBonus(100f, 300f), 1e-4f);
[Test] public void No_extra_health_no_bonus() { Assert.AreEqual(0f, BruteMassRules.DamageBonus(100f, 100f)); Assert.AreEqual(0f, BruteMassRules.DamageBonus(100f, 80f)); }
[Test] public void Bonus_caps_at_100_percent() => Assert.AreEqual(1f, BruteMassRules.DamageBonus(100f, 1000f));
[Test] public void Zero_base_is_safe() => Assert.AreEqual(0f, BruteMassRules.DamageBonus(0f, 50f));
[Test] public void Self_multiplier_applies_brute_mass() => Assert.AreEqual(1.4f, HeroDamageRules.SelfMultiplier(new SelfInfo { bruteMass = 0.4f }, RunSettings.Current ?? ScriptableObject.CreateInstance<RunSettings>()), 1e-4f);
```
- [ ] **Step 2:** `edittest-filter.sh BruteMassRulesTests` → não compila (classe não existe).
- [ ] **Step 3:** implementar `DamageBonus` = `clamp((eff/base − 1) × 0,2, 0, 1)`; `SelfMultiplier` multiplica `1 + s.bruteMass`;
  `BuildSelf` preenche `bruteMass` só se `S(CardStat.BruteMass) > 0`.
- [ ] **Step 4:** filtro verde; criar o asset (Stat, `stat = BruteMass`, descrição EN "Every 5% max HP above your starting HP gives +1% damage (up to +100%)").
- [ ] **Step 5:** commit `feat(cartas): Massa Bruta — vida extra vira dano`.

### Task 2: Avatar (Item, todos)

**Files:**
- Create: `Assets/Scripts/Core/Cards/AvatarRules.cs`, `Assets/Tests/EditMode/AvatarRulesTests.cs`
- Modify: `HeroStateCardEffects.cs` (`UpdateAvatar`), `CardRunState.cs` (`AvatarTimer`, `AvatarElapsed`, `AvatarScale = 1`),
  `CardRunStateReset.cs`, `HeroController.cs` (`CardSizeFactor` e `CardAttackSizeFactor` × `CardRunState.AvatarScale`),
  `HeroDamageRules.cs` (`SelfInfo.avatar` bool), `HeroDamage.cs`, `CardText.cs` (+ `CardTextTests.cs`)
- Asset: `Assets/Settings/Cards/Items/item_avatar.asset` (duplicar `item_meteor_call.asset`), sem tag, maxLevel 5, ícone provisório = `item_colossus_heart`.

**Interfaces:**
- Produces: `AvatarRules.Cooldown = 30f`, `GrowSeconds = 0.5f`, `SizeMultiplier = 4f`, `DamageBonus = 0.5f`,
  `Duration(int level) -> float` (6/7/8/9/10; 0 se level ≤ 0), `ScaleAt(float elapsed, float duration) -> float`.

- [ ] **Step 1: teste que falha**
```csharp
[Test] public void Duration_by_level() { Assert.AreEqual(0f, AvatarRules.Duration(0)); Assert.AreEqual(6f, AvatarRules.Duration(1)); Assert.AreEqual(10f, AvatarRules.Duration(5)); }
[Test] public void Grows_in_half_second() { Assert.AreEqual(1f, AvatarRules.ScaleAt(0f, 6f), 1e-4f); Assert.AreEqual(2.5f, AvatarRules.ScaleAt(0.25f, 6f), 1e-4f); Assert.AreEqual(4f, AvatarRules.ScaleAt(0.5f, 6f), 1e-4f); }
[Test] public void Holds_then_shrinks_back_to_exactly_one() { Assert.AreEqual(4f, AvatarRules.ScaleAt(3f, 6f), 1e-4f); Assert.AreEqual(2.5f, AvatarRules.ScaleAt(5.75f, 6f), 1e-4f); Assert.AreEqual(1f, AvatarRules.ScaleAt(6f, 6f)); Assert.AreEqual(1f, AvatarRules.ScaleAt(9f, 6f)); }
[Test] public void Avatar_adds_half_damage() => Assert.AreEqual(1.5f, HeroDamageRules.SelfMultiplier(new SelfInfo { avatar = true }, ScriptableObject.CreateInstance<RunSettings>()), 1e-4f);
// CardTextTests:
[Test] public void Avatar_text_is_duration() => Assert.AreEqual("6", CardText.CurrentValue(Card(CardStat.Avatar, 1f), 1, Frost, Cinder));
```
- [ ] **Step 2:** filtro `AvatarRulesTests` → não compila.
- [ ] **Step 3:** implementar. `UpdateAvatar(hero, dt)`: nível 0 → zera; conta `AvatarTimer` até 30 s, então
  `AvatarElapsed` de 0 até `Duration`; `AvatarScale = ScaleAt(...)`; brilho = cor do `SpriteRenderer` do herói em
  `(1, 0.85, 0.4)` enquanto `AvatarScale > 1`, volta a branco ao fim. O bloco "Escala" já existente aplica o tamanho.
  `Sfx.Play(SoundId.CardBuffOn)` ao começar.
- [ ] **Step 4:** filtros verdes; criar o asset (EN: "Every 30s, become a giant (4x size, +50% damage) for {0}s").
- [ ] **Step 5:** commit `feat(cartas): Avatar — herói gigante e dourado por alguns segundos`.

### Task 3: Abismo (Item, Corpo a corpo) + marcador Melee

**Files:**
- Create: `Assets/Scripts/Core/Cards/AbyssRules.cs`, `Assets/Tests/EditMode/AbyssRulesTests.cs`
- Modify: `Assets/Scripts/Core/Specializations/SpecTag.cs` (`Melee = 512`), os 3 assets de especialização (somar 512),
  `Assets/Scripts/Enemies/EnemyController.cs` (`PullTo`), `HeroStateCardEffects.cs` (`UpdateAbyss`), `CardRunState.cs`
  (`AbyssTimer`), `CardRunStateReset.cs`, `CardText.cs`
- Asset: `Assets/Settings/Cards/Items/item_abyss.asset`, `requiredTags = Melee`, maxLevel 5, ícone provisório = `item_gravity_core`.

**Interfaces:**
- Produces: `AbyssRules.Interval = 8f`, `StopDistance = 1.5f`, `PullSeconds = 0.3f`, `RoarRadius = 6f`,
  `Radius(int level) -> float` (4/5/6/7/8), `ShouldPull(bool isBoss, bool isMiniBoss) -> bool`,
  `Destination(Vector2 enemy, Vector2 hero) -> Vector2`, `RoarStun(int level) -> float` (1/1,5/2),
  `BossStun(float stun) -> float` (metade); `EnemyController.PullTo(Vector2 destination, float seconds)`.

- [ ] **Step 1: teste que falha**
```csharp
[Test] public void Radius_by_level() { Assert.AreEqual(0f, AbyssRules.Radius(0)); Assert.AreEqual(4f, AbyssRules.Radius(1)); Assert.AreEqual(8f, AbyssRules.Radius(5)); }
[Test] public void Bosses_are_never_pulled() { Assert.IsFalse(AbyssRules.ShouldPull(true, false)); Assert.IsFalse(AbyssRules.ShouldPull(false, true)); Assert.IsTrue(AbyssRules.ShouldPull(false, false)); }
[Test] public void Pulls_to_stop_distance() => Assert.AreEqual(new Vector2(1.5f, 0f), AbyssRules.Destination(new Vector2(6f, 0f), Vector2.zero));
[Test] public void Already_close_stays() => Assert.AreEqual(new Vector2(1f, 0f), AbyssRules.Destination(new Vector2(1f, 0f), Vector2.zero));
[Test] public void Roar_stun_by_level_and_half_on_boss() { Assert.AreEqual(1f, AbyssRules.RoarStun(1)); Assert.AreEqual(2f, AbyssRules.RoarStun(3)); Assert.AreEqual(1f, AbyssRules.BossStun(2f)); }
```
- [ ] **Step 2:** filtro → não compila.
- [ ] **Step 3:** implementar. `PullTo` move o `Rigidbody2D` (MovePosition) até `destination` em `seconds`, suspendendo a
  perseguição do monstro durante o puxão (mesmo mecanismo do `ApplyKnockback`). `UpdateAbyss`: a cada 8 s,
  `CardEffectsUtil.Nearby(hero, Radius)`, puxa quem `ShouldPull`; visual `Vfx_Shockwave` na posição do herói,
  escala do raio até 0 em 0,3 s. Som `SoundId.CardBuffOn` provisório.
- [ ] **Step 4:** filtros verdes; somar `Melee` nos 3 assets de especialização pela API; criar o asset (EN: "Every 8s, pull nearby enemies to you (radius {0}). Bosses are not pulled").
- [ ] **Step 5:** commit `feat(cartas): Abismo puxa os monstros + marcador Corpo a corpo`.

### Task 4: Rugido do Abismo (Upgrade, Druid Feral)

**Files:**
- Modify: `Assets/Scripts/Player/Heroes/Druid.cs` (`StartRoar`), `CardText.cs`
- Asset: `Assets/Settings/Cards/Upgrades/Druid/druid_feral_shift_abyss.asset` (duplicar `druid_feral_shift_cooldown`),
  `stat = AbyssRoar`, `ability = Shift`, tag Tank, maxLevel 3, ícone provisório = o do `druid_feral_shift_cooldown`.

**Interfaces:**
- Consumes: `AbyssRules.RoarRadius`, `RoarStun`, `BossStun`, `ShouldPull`, `Destination`, `PullSeconds`; `EnemyController.PullTo`.

- [ ] **Step 1: teste que falha** (`CardTextTests`): `Assert.AreEqual("1.5", CardText.CurrentValue(Card(CardStat.AbyssRoar, 1f), 2, Frost, Cinder));`
- [ ] **Step 2:** filtro `CardTextTests` → falha (texto devolve percentual).
- [ ] **Step 3:** `CardText`: AbyssRoar mostra `RoarStun(level)` com cultura invariante. Em `StartRoar`, se nível > 0:
  monstros no raio 6 → `PullTo(Destination)` se `ShouldPull`, e `StatusEffectType.Stun` por `RoarStun` (boss: `BossStun`).
- [ ] **Step 4:** filtro verde; criar o asset (EN: "Roar pulls nearby enemies to you and stuns them for {0}s").
- [ ] **Step 5:** commit `feat(druid): Rugido do Abismo puxa e atordoa`.

### Task 5: Rastro de Chamas (Item, DoT)

**Files:**
- Create: `Assets/Scripts/Core/Cards/FlameTrailRules.cs`, `Assets/Tests/EditMode/FlameTrailRulesTests.cs`,
  `Assets/Scripts/Player/Cards/FlameTrailPatch.cs`, `Assets/Prefabs/Effects/Cards/Vfx_FlameTrail.prefab`
- Modify: `HeroStateCardEffects.cs` (`UpdateFlameTrail`), `CardRunState.cs` (`TrailDistance`), `CardRunStateReset.cs`, `CardText.cs`
- Asset: `Assets/Settings/Cards/Items/item_flame_trail.asset`, tag Dot, maxLevel 5, ícone provisório = `item_cinder_halo`.

**Interfaces:**
- Produces: `FlameTrailRules.Spacing = 1f`, `PatchSeconds = 3f`, `PatchScale = 0.3f`, `BurnSeconds = 3f`,
  `ReapplySeconds = 1f`, `Dps(int level) -> float` (0,10/0,15/0,20/0,25/0,30), `ShouldDrop(ref float traveled, float delta) -> bool`.

- [ ] **Step 1: teste que falha**
```csharp
[Test] public void Dps_by_level() { Assert.AreEqual(0f, FlameTrailRules.Dps(0)); Assert.AreEqual(0.10f, FlameTrailRules.Dps(1), 1e-4f); Assert.AreEqual(0.30f, FlameTrailRules.Dps(5), 1e-4f); }
[Test] public void Drops_every_one_unit_walked() { float t = 0f; Assert.IsFalse(FlameTrailRules.ShouldDrop(ref t, 0.6f)); Assert.IsTrue(FlameTrailRules.ShouldDrop(ref t, 0.6f)); Assert.AreEqual(0.2f, t, 1e-4f); }
[Test] public void Standing_still_drops_nothing() { float t = 0f; Assert.IsFalse(FlameTrailRules.ShouldDrop(ref t, 0f)); }
```
- [ ] **Step 2:** filtro → não compila.
- [ ] **Step 3:** implementar. Prefab: a **parte do chão** da ultimate do Mage — reaproveitar o clipe de explosão que o
  `MageFireball` toca ao impactar (frames de `Explossion_Full_Effect`, sem o projétil), escala 0,3, some em 3 s.
  `FlameTrailPatch`: a cada 0,25 s, `OverlapCircle` no raio do sprite; aplica `StatusEffectType.Fire` por 3 s com
  `EffectsBaseDamage × Dps(level)`; mesmo monstro na mesma poça só a cada 1 s (como o Cinder Halo).
  `UpdateFlameTrail`: distância andada pelo herói neste frame → `ShouldDrop` → `HeroProjectilePool`/Instantiate no `HerosContainer`.
- [ ] **Step 4:** filtros verdes; criar o asset (EN: "Walking leaves fire on the ground that burns enemies for {0} of your damage per second").
- [ ] **Step 5:** commit `feat(cartas): Rastro de Chamas`.

### Task 6: Bosque Sagrado (Upgrade, Druid Floresta)

**Files:**
- Create: `Assets/Scripts/Core/Cards/SacredGroveRules.cs`, `Assets/Tests/EditMode/SacredGroveRulesTests.cs`
- Modify: `Druid.cs` (extrair `SpawnVinesOn(List<EnemyController> targets, int count)` do primário e chamar dos dois lugares;
  `UpdateSacredGrove`), `CardText.cs`
- Asset: `Assets/Settings/Cards/Upgrades/Druid/druid_forest_sacred_grove.asset`, `stat = SacredGrove`, tag Heal,
  maxLevel 3, ícone provisório = o do `druid_forest_primary_projectiles`.

**Interfaces:**
- Produces: `SacredGroveRules.StillSeconds = 2f`, `Interval = 3f`, `Radius = 6f`, `VinesPerPulse(int level) -> int`
  (1/2/3, teto 3), `ShouldPulse(float stillSeconds, ref float sincePulse, float dt) -> bool`.

- [ ] **Step 1: teste que falha**
```csharp
[Test] public void Vines_by_level() { Assert.AreEqual(0, SacredGroveRules.VinesPerPulse(0)); Assert.AreEqual(3, SacredGroveRules.VinesPerPulse(3)); Assert.AreEqual(3, SacredGroveRules.VinesPerPulse(9)); }
[Test] public void Needs_two_seconds_still() { float s = 0f; Assert.IsFalse(SacredGroveRules.ShouldPulse(1.9f, ref s, 5f)); }
[Test] public void Pulses_every_three_seconds_while_still() { float s = 0f; Assert.IsFalse(SacredGroveRules.ShouldPulse(2f, ref s, 2.9f)); Assert.IsTrue(SacredGroveRules.ShouldPulse(2f, ref s, 0.1f)); Assert.AreEqual(0f, s, 1e-4f); }
```
- [ ] **Step 2:** filtro → não compila.
- [ ] **Step 3:** implementar. Só na forma humana (`!isFeral`). "Parado" = sem input de movimento e sem atacar; andou → `stillSeconds = 0`.
- [ ] **Step 4:** filtros verdes; criar o asset (EN: "Standing still for 2s, {0} vines sprout on nearby enemies every 3s").
- [ ] **Step 5:** commit `feat(druid): Bosque Sagrado`.

### Task 7: Companheiros — PetController pronto para Arma Desperta e Clone

**Files:**
- Create: `Assets/Scripts/Core/Heroes/CompanionRules.cs`, `Assets/Tests/EditMode/CompanionRulesTests.cs`,
  `Assets/Animation/Cards/Companions/smoke_appear.anim` (4 primeiros quadros de `Smoke_Bomb_Appear`),
  `smoke_disappear.anim` (4 primeiros de `Smoke_Bomb_Disappear`, evento `AnimationDieEndEvent` no fim)
- Modify: `Assets/Scripts/Core/Heroes/PetHitRules.cs`, `Assets/Scripts/Enemies/PetController.cs`, `PetHitRulesTests.cs`

**Interfaces:**
- Produces:
  - `PetHitRules.HitDamage(float heroDamage, float share, float multiplier, float temporaryBonus)` (a antiga chama com `HeroDamageShare`).
  - `PetController`: `[SerializeField] float heroDamageShare = 0.5f`, `[SerializeField] bool petCardsApply = true`,
    `[SerializeField] float attackRange = 0f` (0 = contato), `public float Lifetime { get; set; }` (0 = para sempre → `Disappear()` ao acabar),
    `public event Action<PetController, List<EnemyController>, float> HitLanded` (melee, depois do dano: alvos e dano por alvo),
    `public event Action<PetController, EnemyController> RangedAttack` (no `AnimationAttackHitEvent` quando `attackRange > 0`).
  - `CompanionRules.WeaponShare = 0.4f`, `WeaponCount(int level) -> int` (teto 4), `CloneShare = 1f`,
    `CloneDuration = 8f`, `CloneCooldown(int level) -> float` (40/35/30/25/20), `CloneAlpha = 0.6f`.

- [ ] **Step 1: teste que falha**
```csharp
[Test] public void Hit_damage_uses_share() => Assert.AreEqual(4f, PetHitRules.HitDamage(10f, 0.4f, 1f, 1f), 1e-4f);
[Test] public void Old_hit_damage_is_still_half() => Assert.AreEqual(5f, PetHitRules.HitDamage(10f, 1f, 1f), 1e-4f);
[Test] public void Weapon_count_caps_at_4() { Assert.AreEqual(0, CompanionRules.WeaponCount(0)); Assert.AreEqual(4, CompanionRules.WeaponCount(7)); }
[Test] public void Clone_cooldown_by_level() { Assert.AreEqual(40f, CompanionRules.CloneCooldown(1)); Assert.AreEqual(20f, CompanionRules.CloneCooldown(5)); }
```
- [ ] **Step 2:** filtros → não compila.
- [ ] **Step 3:** implementar. Com `petCardsApply = false`: sem Mordida Ardente, Vínculo Vital nem Fúria Compartilhada
  (`HandleUltimateUsed` ignora). Com `attackRange > 0`: para de andar a `attackRange` do alvo e não usa hitbox.
  Conferir na Unity se o `Smoke_Bomb_*.png` já está fatiado; se não, fatiar na grade da folha antes do clipe.
- [ ] **Step 4:** filtros verdes + suíte inteira (Bear/Fênix não podem mudar: `PetHitRulesTests` antigos verdes).
- [ ] **Step 5:** commit `feat(pets): companheiros — dano por fatia, sem cartas de pet, alcance e tempo de vida`.

### Task 8: Arma Desperta (Upgrade, Barbarian)

**Files:**
- Create: clipes `Assets/Animation/Heros/Barbarian/Awakend/{idle,walk,attack}_{se,sw,ne,nw}.anim`, `AwakenedWeapon.controller`,
  `Assets/Prefabs/Heros/Barbarian/AwakenedWeapon.prefab`, `Assets/Scripts/Player/CompanionSummoner.cs`
- Modify: `Assets/Scripts/Player/Heroes/Barbarian.cs` (efeito da especialização no golpe da arma), `Barbarian.prefab`
  (componente `CompanionSummoner` com o prefab da arma), `CardText.cs`
- Asset: `Assets/Settings/Cards/Upgrades/Barbarian/barbarian_awakened_weapon.asset`, `heroId = Barbarian`, maxLevel 4,
  `stat = AwakenedWeapon`, ícone provisório = o do `barbarian_size`.

**Interfaces:**
- Consumes: tudo da Task 7.
- Produces: `CompanionSummoner` (no herói): `SetWeaponCount(int)` mantém N armas vivas; cada uma nasce perto do herói
  (`Initialize(owner, spawnPoint, 1, 1)`). `Barbarian.ApplyCompanionHit(PetController pet, List<EnemyController> hits, float damage)`:
  Sede de Sangue → Sangramento `damage × bloodlustBleedPercentOfHit/100` por `bloodlustBleedDuration`; Terremoto → Rachadura
  na posição da arma, na direção dela, com o dano da Rachadura × `CompanionRules.WeaponShare`.

- [ ] **Step 1: teste que falha** (`CardTextTests`): `Assert.AreEqual("2", CardText.CurrentValue(Card(CardStat.AwakenedWeapon, 1f), 2, Frost, Cinder));`
- [ ] **Step 2:** filtro → falha.
- [ ] **Step 3: arte e prefab (instrução do usuário: copiar literalmente)**
  - Fatiar `Assets/Sprites/Heros/Barbarian/Awakend/` em 32×32, igual às folhas do Barbarian: Attack 6×4, Walk 4×4, Idle 4×4;
    linhas de cima para baixo SE, SW, NE, NW (conferir contra o fatiamento do `Minifantasy_TrueHeroesBarbarianAttack`). PPU 8, Point, sem compressão como as do herói.
  - Clipes a 12 fps. `attack_*`: **os mesmos eventos e tempos** do `Assets/Animation/Heros/Barbarian/attack_*.anim`
    (`AnimationAttackHitEvent@0,1667`, `AnimationAttackEndEvent@0,4167` no SE — copiar de cada direção).
  - Controller: copiar a estrutura do `Bear.controller`; Summon = `smoke_appear`, Die = `smoke_disappear`.
  - Prefab: duplicar o `Bear.prefab`; trocar Animator; hitboxes NE/NW/SE/SW com **as mesmas posições e tamanhos** do
    `attackHitbox*` do `Barbarian.prefab`; `heroDamageShare = 0.4`, `petCardsApply = false`. Backup + diff antes de salvar o `Barbarian.prefab`.
  - `CompanionSummoner` lê `Cards.Level(CardAbility.None, CardStat.AwakenedWeapon)` todo frame (só age quando muda) e
    respeita `HeroCards.RunOpeningDone` (como o `PetSummoner`).
- [ ] **Step 4:** filtro verde; criar o asset (EN: "+{0} Awakened Weapon: your axe floats beside you and fights on its own (40% damage, same Bleed/Ground Crack)").
- [ ] **Step 5:** commit `feat(barbarian): Arma Desperta — até 4 armas lutando como pets`.

### Task 9: Clone — sistema + heróis de perto (Barbarian, Druid Feral)

**Files:**
- Create: `Assets/Editor/CloneAnimatorBuilder.cs` (menu `Tools/Cards/Build Clone Animators`), controllers
  `Assets/Animation/Cards/Clones/Clone_{Barbarian,DruidFeral}.controller` + clipes, prefabs
  `Assets/Prefabs/Heros/Clones/Clone_{Barbarian,DruidFeral}.prefab`
- Modify: `CompanionSummoner.cs` (timer do Clone), `HeroController.cs` (`[SerializeField] GameObject clonePrefab`;
  `protected virtual GameObject ClonePrefabNow => clonePrefab`), `Druid.cs` (override: urso → feral, humano → floresta),
  `Barbarian.prefab`, `Druid.prefab`, `CardText.cs`
- Asset: `Assets/Settings/Cards/Items/item_clone.asset`, sem tag, maxLevel 5, ícone provisório = `item_echo_fang`.

**Interfaces:**
- Consumes: Task 7, `Barbarian.ApplyCompanionHit` (Task 8).
- Produces: `CloneAnimatorBuilder.Build(RuntimeAnimatorController hero, string outName, string hitEventSourceName)`: copia os
  clipes `idle_*`, `walk_*`, `attack_*` do herói (mesmas curvas de sprite) trocando os eventos por
  `AnimationAttackHitEvent` (no tempo do evento de acerto do herói) e `AnimationAttackEndEvent` (no fim), no molde do Bear.
  O Druid Feral usa os clipes do controller do urso (`elkAnimatorController`).

- [ ] **Step 1: teste que falha** (`CardTextTests`): `Assert.AreEqual("40", CardText.CurrentValue(Card(CardStat.CloneCall, 1f), 1, Frost, Cinder));`
- [ ] **Step 2:** filtro → falha.
- [ ] **Step 3:** implementar. Clone: `SpriteRenderer.color.a = CloneAlpha`, `heroDamageShare = 1`, `petCardsApply = false`,
  `Lifetime = 8`; hitboxes copiadas do prefab do herói. Barbarian: `HitLanded → ApplyCompanionHit`. A cada
  `CloneCooldown(level)` s de run (para na pausa), 1 clone nasce com a fumaça; o clone guarda a forma em que nasceu.
- [ ] **Step 4:** filtro verde; criar o asset (EN: "Every {0}s, a smoke clone of you appears and fights on its own for 8s").
- [ ] **Step 5:** commit `feat(cartas): Clone — Barbarian e Druid Feral`.

### Task 10: Clone — heróis de longe (Ranger, Druid Floresta, Mage)

**Files:**
- Create: `Clone_{Ranger,DruidForest,Mage}.controller` + prefabs (pelo `CloneAnimatorBuilder`)
- Modify: `Ranger.cs` (`FireCloneArrow(Vector2 origin, Vector2 dir)`: 1 flecha com o mesmo cálculo de dano do primário —
  extrair o cálculo para um método usado pelos dois), `Druid.cs` (`SpawnVinesOn` da Task 6 com os monstros perto do clone,
  quantidade = vinhas do primário), `Mage.cs` (`CloneFlameBurst(Vector2 origin, Vector2 dir)`: instancia uma cópia do
  objeto de `attackHitbox` na origem, virada para `dir`, roda **1 ciclo** de chama e se destrói), prefabs dos heróis.

**Interfaces:**
- Consumes: `PetController.RangedAttack`, `attackRange`; Task 9.
- Produces: alcance do clone: Ranger 5, Mage 2,5, Druid Floresta 6.

- [ ] **Step 1: teste que falha:** `CompanionRules.CloneRange(string heroId) -> float` — `Assert.AreEqual(5f, CompanionRules.CloneRange("Ranger")); Assert.AreEqual(2.5f, CompanionRules.CloneRange("Mage")); Assert.AreEqual(6f, CompanionRules.CloneRange("DruidForest")); Assert.AreEqual(0f, CompanionRules.CloneRange("Barbarian"));`
- [ ] **Step 2:** filtro → não compila.
- [ ] **Step 3:** implementar e ligar `RangedAttack` de cada clone ao método do herói dono.
- [ ] **Step 4:** filtros verdes.
- [ ] **Step 5:** commit `feat(cartas): Clone — Ranger, Druid Floresta e Mage`.

### Task 11: Textos, suíte e teste no jogo

**Files:**
- Modify: tabela Content (via `L10nContentSync.Run()`), entradas pt-BR provisórias das 8 cartas (o usuário reescreve),
  `Assets/Settings/Cards/...` (conferir `requiredTags`/`heroId`/`maxLevel` das 8)

- [ ] **Step 1:** `eval.sh 'return L10nContentSync.Run();'` → as 8 chaves `card.<id>.title/.desc` aparecem em EN; preencher pt-BR.
- [ ] **Step 2:** suíte inteira: `bash .superpowers/tools/edittests.sh` → `failed=0`.
- [ ] **Step 3:** Play a partir do Main_Menu (auto tick antes do Play): Barbarian Terremoto com Arma Desperta nv 4 + Abismo +
  Massa Bruta + Avatar + Clone; Druid Feral com Rugido do Abismo; Druid Floresta com Bosque Sagrado + Clone; Mage Imolação
  com Rastro de Chamas + Clone; Ranger com Clone. Conferir por screenshot: armas com fumaça, clone translúcido, Avatar
  dourado e 4×, poças de fogo, vinhas parado. Morrer e voltar ao menu: nada sobra (Review Focus 1).
- [ ] **Step 4:** commit `feat(cartas): textos da 1ª leva` com os caminhos da tabela.
