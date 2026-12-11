# Ativação do Gunslinger — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Gunslinger jogável com 2 especializações — Deadeye (rifle: bala que atravessa, crítico) e Hellfire (escopeta de fogo: leque de 5 balinhas, Fogo e pocinha) —, balas como projéteis rápidos que casam com todas as cartas de projétil, cartas, loja (Balas), clone, Auto Play, sons e visual.

**Architecture:** Regras puras em `Assets/Scripts/Core/Heroes/GunslingerRules.cs` (testadas). O raycast (`FireHitscanShot`) sai; cada tiro vira um `GunslingerBullet` (novo, copiando o esqueleto do `ClericProjectile`: `HeroDamage.Direct`, cartas de projétil via `ProjectileCards`, filhas de Prisma/Ricochete, Magnetita). `Gunslinger.cs` decide por `isDeadeye` (setado em `ApplySpecialization`, como `isAegis` do Paladin). Pocinha do Hellfire = `FlameTrailPatch` (mesmo prefab da carta Rastro de Chamas). Resto (cartas, loja, sons, visual) por eval do Unity, como no Paladin.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-11-gunslinger-ativacao-design.md` · Precedentes: `docs/superpowers/plans/2026-12-11-paladin-ativacao.md` e `…-cleric-ativacao.md` (seguir o commit equivalente em cada tarefa).

## Global Constraints

- Prosa ao usuário em pt-BR; textos de jogo EN (asset) + PT-BR (tabela + `Traducao/textos-ptbr.csv`: linhas novas via `L10nSpreadsheet.Export()`; linhas EXISTENTES mudadas → replace cirúrgico no CSV antes do Export, nunca `csv.writer`).
- Deadeye: id `gunslinger_deadeye`, slot 0, tags `Projectile`. Hellfire: id `gunslinger_hellfire`, slot 1, tags `Projectile | Dot`.
- Atributos ficam: dano 40, vida 300 (já no prefab e no `HeroBaseStatsTests`).
- Deadeye: perfura 3 monstros (+ cartas); +10% de chance de crítico; Shift = tiro carregado 3x, perfuração ilimitada; Ultimate = tiros sempre críticos.
- Hellfire: leque de 5 balinhas em 40° (−20, −10, 0, 10, 20), leque inteiro = 1,5x a bala do Deadeye (balinha = 0,3x); recarga ×1,5; alcance ×0,5; Fogo 3 s com 50% do dano do acerto por segundo; pocinha 2 s no ponto do impacto (dps = 50% do dano da balinha); Ultimate do clone = leques em 8 direções por volta.
- +1 projétil (cartas e loja): Deadeye +1 bala na rajada; Hellfire **+1 leque inteiro** (decisão do usuário, "balanceia depois").
- Ultimate: tiros 5 → 8 → 12 (carta, nível 0/1/≥2). Ultimate por clone (`UltimateByClone = true`).
- Loja: "Bullets"/"Balas" (`perm_gunslinger_bullets`, `PermanentStat.GunslingerBullets` no FIM do enum), 5 níveis, preços {50,100,300,500,1000}, +1/nível, botão `Multishoot_Button` (já existe em `Content/Gunslinger` do Main_Menu, edição do usuário não commitada; o `perm_multishot` do Ranger usa o mesmo nome de botão em outra aba — não mexer nele).
- Valores redondos. Heróis prontos não mudam (parâmetros novos sempre opcionais, padrão = comportamento atual). Prefab/cena só com backup + `git diff` antes/depois. Nada de `git stash`. Nunca commitar `Icons.png`(.meta), `ChakraPetch*.asset`, `RunSettings.asset`, `Rogue.prefab`, `cleric_penance.asset`, `paladin_*.asset` alterados pelo usuário, `.anim` do `Clone_Rogue*`, nem os prefabs de monstros com ajustes de barra do usuário.
- Commit por tarefa, caminhos explícitos, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push/merge só com aprovação.
- Compilar: `bash .superpowers/tools/rc.sh` (→ `compilationFailed: false`); filtro: `bash .superpowers/tools/edittest-filter.sh <Classe>`; suíte: `bash .superpowers/tools/edittests.sh` (→ só as 3 BagTests conhecidas).
- Play liberado (task grande): sempre pelo Main_Menu, `bash .superpowers/tools/play-from-menu.sh <eval> <saída>`; evals em `.superpowers/tools/evals/` (git-ignored).
- `testAlwaysOfferCards` vazio antes de merge/push/build.

## Review Focus

- Trocar de spec entre runs (Hellfire → Deadeye) com domain reload OFF: leque/Fogo/recarga não vazam para o Deadeye (`isDeadeye` só de `ApplySpecialization`). Teste `GunslingerRules.DeadeyeFor` + Play nas 2 ordens.
- Hellfire com muitas cartas de projétil + Prisma/Ricochete: filhas nunca geram filhas e nunca criam pocinha (senão explode o número de objetos). Teste `GunslingerRules.SpawnsPatch(isChild)`.
- Bala que perfura acerta o mesmo monstro 2x (trigger em collider duplo do monstro): guardar os já atingidos por bala.
- Pool: bala reaproveitada do `HeroProjectilePool` volta com escala/estado zerados (`ResetForReuse`, Gravity Core multiplica a escala só uma vez).
- Clone ultando: dano credita ao clone (`from` = fonte do clone) e o herói continua andando/atirando.

---

### Task 1: Regras puras do Gunslinger

**Files:** Create `Assets/Scripts/Core/Heroes/GunslingerRules.cs`; Modify `Assets/Scripts/Core/*/AutoPlayRules.cs`, `Assets/Scripts/Core/Cards/HeroDamageRules.cs`; Test `Assets/Tests/EditMode/GunslingerRulesTests.cs` (+ caso em `AutoPlayRulesTests`, `HeroDamageRulesTests`).

**Interfaces — Produces (`public static class GunslingerRules`):**
- `bool? DeadeyeFor(string specId)` → `gunslinger_deadeye` true, `gunslinger_hellfire` false, outro null
- `const int DeadeyeBasePierce = 3, FanPellets = 5, HellfireUltDirections = 8; const float DeadeyeCritBonus = 0.10f, ChargedShotMultiplier = 3f, FanTotalMultiplier = 1.5f, FanSpreadDegrees = 40f, HellfireCooldownFactor = 1.5f, HellfireRangeFactor = 0.5f, FireSeconds = 3f, FireDpsFraction = 0.5f, PatchSeconds = 2f`
- `float PelletDamage(float bulletDamage)` → `bulletDamage × 1,5 / 5`
- `float FanAngle(int index, int count, float spread)` → espaçado igual, centrado em 0 (5 em 40° → −20, −10, 0, 10, 20; count 1 → 0)
- `int Volleys(float cardProjectiles, int shopLevel)` → `1 + round(cardProjectiles) + shopLevel`
- `int UltimateShots(int cardLevel)` → 0 → 5, 1 → 8, ≥2 → 12
- `int DeadeyePierce(float cardPierce)` → `3 + round(cardPierce)`
- `float Range(bool deadeye, float baseRange)` / `float Cooldown(bool deadeye, float baseCooldown)` → Hellfire ×0,5 / ×1,5
- `float FireDps(float hitDamage)` → `hitDamage × 0,5`
- `bool SpawnsPatch(bool deadeye, bool isChild)` → `!deadeye && !isChild`
- `int BestLineTarget(Vector2 hero, IReadOnlyList<Vector2> enemies, float range, float width)` → índice do inimigo (dentro do alcance) cuja linha herói→inimigo tem mais inimigos a até `width` dela, empate = mais perto; −1 se nenhum
- `AutoPlayRules.GunslingerWantsShift(int near)` → `near >= 3`
- `HeroDamageRules.CritChance(float cardCritChance, RunSettings t, float bonus)` (sobrecarga; teto 100%)

- [ ] **Step 1: testes**
```csharp
[Test] public void Spec_ids() { Assert.AreEqual(true, GunslingerRules.DeadeyeFor("gunslinger_deadeye")); Assert.AreEqual(false, GunslingerRules.DeadeyeFor("gunslinger_hellfire")); Assert.IsNull(GunslingerRules.DeadeyeFor("x")); }
[Test] public void Fan_sums_one_and_half_bullets() { Assert.AreEqual(12f, GunslingerRules.PelletDamage(40f), 1e-4f); Assert.AreEqual(60f, GunslingerRules.PelletDamage(40f) * GunslingerRules.FanPellets, 1e-4f); }
[Test] public void Fan_angles() { Assert.AreEqual(-20f, GunslingerRules.FanAngle(0, 5, 40f), 1e-4f); Assert.AreEqual(0f, GunslingerRules.FanAngle(2, 5, 40f), 1e-4f); Assert.AreEqual(20f, GunslingerRules.FanAngle(4, 5, 40f), 1e-4f); Assert.AreEqual(0f, GunslingerRules.FanAngle(0, 1, 40f), 1e-4f); }
[Test] public void Volleys() { Assert.AreEqual(1, GunslingerRules.Volleys(0f, 0)); Assert.AreEqual(9, GunslingerRules.Volleys(3f, 5)); }
[Test] public void Ultimate_shots() { Assert.AreEqual(5, GunslingerRules.UltimateShots(0)); Assert.AreEqual(8, GunslingerRules.UltimateShots(1)); Assert.AreEqual(12, GunslingerRules.UltimateShots(2)); Assert.AreEqual(12, GunslingerRules.UltimateShots(4)); }
[Test] public void Pierce() { Assert.AreEqual(3, GunslingerRules.DeadeyePierce(0f)); Assert.AreEqual(5, GunslingerRules.DeadeyePierce(2f)); }
[Test] public void Hellfire_shorter_and_slower() { Assert.AreEqual(5f, GunslingerRules.Range(false, 10f), 1e-4f); Assert.AreEqual(10f, GunslingerRules.Range(true, 10f), 1e-4f); Assert.AreEqual(1.5f, GunslingerRules.Cooldown(false, 1f), 1e-4f); Assert.AreEqual(1f, GunslingerRules.Cooldown(true, 1f), 1e-4f); }
[Test] public void Fire_dps() { Assert.AreEqual(6f, GunslingerRules.FireDps(12f), 1e-4f); }
[Test] public void Only_hellfire_parent_bullets_leave_patch() { Assert.IsTrue(GunslingerRules.SpawnsPatch(false, false)); Assert.IsFalse(GunslingerRules.SpawnsPatch(false, true)); Assert.IsFalse(GunslingerRules.SpawnsPatch(true, false)); }
[Test] public void Best_line_prefers_crowd_behind() {
    var e = new List<Vector2> { new(0, 3), new(4, 0), new(6, 0), new(8, 0) };
    Assert.AreEqual(1, GunslingerRules.BestLineTarget(Vector2.zero, e, 10f, 0.5f));
    Assert.AreEqual(-1, GunslingerRules.BestLineTarget(Vector2.zero, new List<Vector2> { new(20, 0) }, 10f, 0.5f)); }
// AutoPlayRulesTests: GunslingerWantsShift(3) true, (2) false.
// HeroDamageRulesTests: CritChance(0f, null, 0.10f) == 0.15f; CritChance(0.95f, null, 0.10f) == 1f.
```
- [ ] **Step 2:** `rc.sh` → não compila (RED).
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh GunslingerRulesTests` → `passed= 10 failed= 0`; `AutoPlayRulesTests` e `HeroDamageRulesTests` verdes.
- [ ] **Step 5: commit** `feat(gunslinger): regras puras (spec, leque, rajadas, perfuração, Auto Play, crítico bônus)`.

### Task 2: Especializações

**Files:** Modify `Gunslinger.cs` (`isDeadeye` em `ApplySpecialization`). Eval: `gunslinger_deadeye.asset` / `gunslinger_hellfire.asset` + `SpecializationCatalog` + loc `spec.<id>.name/desc` + `hero.Gunslinger.story` (tirar "hitscan"/"chicote" se houver); botão do Gunslinger ativo no Main_Menu (como o Paladin). Ícones das specs copiados (o usuário troca).

Textos: Deadeye — "Your bullets pierce through enemies and crit more often." / "Suas balas atravessam inimigos e acertam crítico com mais frequência." (nome PT-BR "Tiro Certeiro"). Hellfire — "Shoot a fan of burning pellets at close range that sets the ground on fire." / "Atira um leque de balas incendiárias de perto, que põem fogo no chão." (nome PT-BR "Fogo Infernal").

- [ ] **Step 1:** `Gunslinger.cs`: `private bool isDeadeye = true;` + override `ApplySpecialization(SpecializationDefinition)` com `GunslingerRules.DeadeyeFor(id) ?? true` (seguir `Paladin.ApplySpecialization`).
- [ ] **Step 2:** eval specs/catálogo/loc/história/botão; `rc.sh`; eval confere `SpecializationCatalog` com 2 entradas do Gunslinger e tags 2 / 3.
- [ ] **Step 3: commit** `feat(gunslinger): especializações Deadeye e Hellfire`.

### Task 3: Bala como projétil + as duas armas

**Files:** Create `Assets/Scripts/Player/GunslingerBullet.cs`, prefab `Assets/Prefabs/Heros/Gunslinger/Gunslinger_Bullet.prefab` (sprite pequeno: copiar o projétil mais fino existente; collider trigger pequeno; layer de projétil do herói igual ao do Cleric). Modify `Gunslinger.cs`, `HeroDamage.cs` (parâmetros opcionais `float critBonus = 0f, bool forceCrit = false` em `Direct`), `CardDefinition.cs` (append `Range, Pierce, PatchDuration` = 99–101).

**Interfaces — `GunslingerBullet` (`IPooledProjectile`):**
`void Launch(Vector2 dir, float damage, CardAbility ability, float speed, float maxDistance, int pierce /* -1 = ilimitado */, bool forceCrit, float critBonus, bool fire, float patchSeconds, CloneSource from = null)`
- Velocidade alta (60 u/s, chamada minha — visível 1–2 quadros), escala × `ProjectileCards.SizeFactor` só no pai, velocidade/alcance × `SpeedFactor`, `ProjectileCards.Steer` (Predator's Eye), `LodestoneMagnets.Add`.
- Acerto: `HeroDamage.Direct(enemy, damage, ability, pierce: true, critBonus, forceCrit, from)` sob `StatSource.Push`; `HashSet` de já atingidos; `fire` → `StatusEffectType.Fire` 3 s com `GunslingerRules.FireDps`; `impactVfxPrefab` no ponto; Prisma/Ricochete como `ClericProjectile.SpawnCardChildren` (filhas sem filhas, sem pocinha).
- Fim (perfuração esgotada ou alcance): `GunslingerRules.SpawnsPatch` → `FlameTrailPatch.Launch(FireDps(damage), patchSeconds)` no ponto; volta ao pool.

**Gunslinger.cs:**
- Primário: cada repetição do loop (`shotCount` = `GunslingerRules.Volleys(Cards.Sum(Primary, ProjectileCount), PermanentBonuses.GunslingerBulletLevel)` — campo da Task 5; até lá 0) dispara: Deadeye 1 bala (`stats.damage`, perfuração `DeadeyePierce(Cards.Sum(Primary, Pierce))`, `critBonus` 0,10) / Hellfire 5 balinhas em `FanAngle` (`PelletDamage`, perfuração 0, Fogo, pocinha `PatchSeconds + Cards.Sum(Primary, PatchDuration)`). `BeginPrimaryAttack()` no início da rajada. Alcance `Range(isDeadeye, hitscanMaxRange × Cards.GetOwn(Primary, Range))`; recarga `Cooldown(isDeadeye, …)` sobre a recarga atual. O desvio aleatório por tiro continua só no Deadeye com mais de 1 bala.
- Shift: Deadeye = 1 bala grande (escala ×2) `stats.damage × 3 × Cards.Get(Shift, Damage)`, perfuração −1, ability `Shift`; Hellfire = rajada atual de `shiftPelletCount + round(Cards.Sum(Shift, ProjectileCount))` balinhas com Fogo, ability `Shift`. Recuo × `Cards.GetOwn(Shift, Knockback)` nas duas.
- Ultimate (caminho do herói, usado pelo clone na Task 6): Deadeye = `UltimateShots(Cards.Level(Ultimate, ProjectileCount))` balas teleguiadas (alvo = mais perto, `forceCrit`), dano × `Cards.Get(Ultimate, Damage)`; Hellfire = mesmo número de voltas, cada volta um leque em `HellfireUltDirections` direções (45°) com Fogo.
- Remove `FireHitscanShot` e o `target.TakeDamage` direto da Ultimate.

- [ ] **Step 1:** `HeroDamage.Direct` com os 2 opcionais usando `HeroDamageRules.CritChance(..., bonus)`; `forceCrit` pula o sorteio. `rc.sh` + suíte (nenhum herói muda).
- [ ] **Step 2:** `GunslingerBullet.cs` + prefab (eval, backup + diff do `Gunslinger.prefab` ao ligar o campo `bulletPrefab`).
- [ ] **Step 3:** `Gunslinger.cs` como acima.
- [ ] **Step 4:** Play (Deadeye e Hellfire, Badlands): dano aparece no resumo como Primário/Sobrevivência/Ultimate; Deadeye → uma bala acerta 3+ monstros em fila; Hellfire → 5 balinhas, monstros com Fogo, pocinha some em ~2 s; com `item_shattered_prism` forçado por eval, filhas aparecem e não geram pocinha; 0 erros.
- [ ] **Step 5: commit** `feat(gunslinger): balas viram projéteis rápidos; Deadeye rifle e Hellfire escopeta de fogo`.

### Task 4: Cartas próprias

**Files:** Create (eval, copiando o equivalente do Paladin; ícones copiados) em `Assets/Settings/Cards/Upgrades/Gunslinger/` e `.../Badlands/`; catálogo; loc + CSV.

| id | ability/stat | requiredTags / excludedTags |
|---|---|---|
| `badlands_gunslinger_deadeye_primary` / `_shift` / `_ultimate` | Primary Damage ×1,5 / Shift Cooldown 0,4 / Ultimate Damage ×1,5 | Projectile / Dot |
| `badlands_gunslinger_hellfire_primary` / `_shift` / `_ultimate` | idem | Dot / — |
| `gunslinger_projectiles` (maxLevel 10), `gunslinger_cooldown`, `gunslinger_bullet_speed`, `gunslinger_range` | Primary ProjectileCount / Cooldown / ProjectileSpeed / Range (+20%/nível) | — |
| `gunslinger_shift_cooldown`, `gunslinger_recoil` | Shift Cooldown / Knockback | — |
| `gunslinger_charged_damage` | Shift Damage (+25%/nível) | Projectile / Dot |
| `gunslinger_shift_pellets` | Shift ProjectileCount (+2/nível) | Dot / — |
| `gunslinger_ult_shots` (maxLevel 2) | Ultimate ProjectileCount | — |
| `gunslinger_ult_cost_deadeye`, `gunslinger_ult_cost_hellfire` | Ultimate Cooldown, texto padrão "-{0} Ultimate Energy Cost" / "-{0} de Custo de Energia da Ultimate", ícone da Ult de cada spec | Projectile + excl. Dot / Dot |
| `gunslinger_pierce` | Primary Pierce (+1/nível) | Projectile / Dot |
| `gunslinger_patch_duration` | Primary PatchDuration (+1 s/nível) | Dot / — |

- [ ] **Step 1:** eval cria as 22 cartas; contar `heroId == "Gunslinger"` = 22.
- [ ] **Step 2:** Play Badlands: Deadeye vê só `badlands_gunslinger_deadeye_*` e nunca `gunslinger_patch_duration`/`_shift_pellets`; Hellfire só `_hellfire_*` e nunca `gunslinger_pierce`/`_charged_damage`; cartas de projétil do catálogo (Prisma, Ricochete, Núcleo de Gravidade…) aparecem nas duas.
- [ ] **Step 3:** suíte; **commit** `feat(gunslinger): cartas próprias por especialização`.

### Task 5: Loja permanente (Balas)

**Files:** `PermanentUpgradeDefinition.cs` (`GunslingerBullets` no fim), `PermanentBonuses.cs` (`GunslingerBulletLevel`), `Gunslinger.cs`. Eval: `perm_gunslinger_bullets.asset` (buttonName `Multishoot_Button`, "Bullets"/"Balas": "Your primary shoots 1 more bullet per level (Hellfire: 1 more fan)." / "Seu primário atira 1 bala a mais por nível (Hellfire: 1 leque a mais)."); `PermanentUpgradeCatalog` entrada `Gunslinger` = 15 comuns na ordem do Paladin + Balas. Test `PermanentBonusesTests`.

- [ ] **Step 1:** teste `BuildFrom({GunslingerBullets: 3}) → GunslingerBulletLevel == 3`; RED; implementar; verde.
- [ ] **Step 2:** eval + Play no Main_Menu: aba do Gunslinger com 16 itens, Balas no `Multishoot_Button` da aba dele; a aba do Ranger continua com o Multishot dele. `Main_Menu.unity` (loja do usuário) entra neste commit; conferir `git diff --stat`.
- [ ] **Step 3: commit** `feat(gunslinger): loja permanente (15 comuns + Balas)`.

### Task 6: Auto Play + clone + Ultimate por clone

**Files:** `Gunslinger.cs` (`ICloneHero`, `UltimateByClone => true`, `UltimateCloneIsArea`: Deadeye false / Hellfire true), `Assets/Editor/CloneAnimatorBuilder.cs` (`BuildGunslinger`, seguir `BuildCleric`), prefab (`CompanionSummoner` + `clonePrefab` = `Clone_Gunslinger`, seguir Cleric).

- [ ] **Step 1:** `AutoPlayPrimaryRange` = `CapRange(Range(isDeadeye, alcance atual))`; Deadeye mira em `GunslingerRules.BestLineTarget(…, width 0,5)`; `AutoPlayWantsShift() => AutoPlayRules.GunslingerWantsShift(autoScan.NearCount)`. Conferir que Shift seta `isAttacking` (já seta — manter).
- [ ] **Step 2:** clone: `CloneAttack` = uma rajada da posição do clone mirando o alvo (com `from`); `CloneUltimate` = Ultimate da spec (Task 3) da posição do clone; `CloneShift` false.
- [ ] **Step 3:** Play: Auto Play 30 s por spec → primário, Shift e Ultimate sozinhos; Ultimate solta clone e o herói continua atirando; `item_clone` → clone atira; 0 erros.
- [ ] **Step 4: commit** `feat(gunslinger): Auto Play, clone e Ultimate por clone`.

### Task 7: Sons provisórios + polimento visual

**Files:** `SoundId.cs` (append `GunslingerShot, GunslingerChargedShot, GunslingerFan, GunslingerFirePatch`), `SoundLibrary.asset` (arquivos não usados de `Assets/Sound`), ganchos; `docs/som/2026-12-09-sons-que-faltam.md`. Visual: clarão curto no cano a cada tiro (`HeroActionFx`, cor `HotWhite`), `FireLight` fraca (Multiply laranja, raio 1,5) na pocinha; atualizar a nota do Gunslinger em `2026-12-05-pendencias-polimento-outros-herois.md`.

- [ ] **Step 1:** ids + entradas + ganchos; Play grava os 4 (`Sfx.OnPlayedForTests`).
- [ ] **Step 2: commit** `feat(gunslinger): sons provisórios e polimento visual`.

### Task 8: Teste completo

- [ ] **Step 1:** Gunslinger × 5 mapas × 2 specs pelo Main_Menu, 0 erros; trocar Hellfire → Deadeye entre runs sem vazar leque/Fogo.
- [ ] **Step 2:** `testAlwaysOfferCards` vazio; suíte completa.
- [ ] **Step 3:** memória `project_hero_perk_wiring_status` → Gunslinger; relatar com artefatos concretos (cartas, specs, botão).
