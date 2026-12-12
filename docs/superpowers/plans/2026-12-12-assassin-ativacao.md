# Ativação do Assassin — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Assassin jogável com 2 especializações que mudam o jogo:
- **Executor:** estocada reta que atravessa, lâminas extras que procuram o monstro mais ferido, execução, golpe pelas
  costas no teleporte.
- **Sombra:** círculo de lâminas que deixa sombras-isca, teleporte com sombra explosiva.

Mais: Ultimate sem imunidade (boss e mini boss enxergam o invisível), cartas, loja "Lâminas", Auto Play, clone de
item/pets, sons e visual.

**Architecture:**
- Regras puras em `Assets/Scripts/Core/Heroes/AssassinRules.cs` (testadas).
- `Assassin.cs` decide por `isExecutor`, setado em `ApplySpecialization` (como `isDeadeye` do Gunslinger).
- `AssassinDashProjectile` ganha um modo **estocada**: varredura por quadro na ida (como a `GunslingerBullet`),
  perfuração, trava em alvo, cartas de projétil, filhas só de ida. O modo de hoje (acerto em área no fim) continua para
  Sombra e Thousand Blades.
- Dano sai por `HeroDamage.Direct`; hoje é `enemy.TakeDamage` cru.
- Sombra = componente novo `AssassinShadow` (isca de monstro comum, explosão, golpe na Ultimate).
- Cartas, loja, sons e visual por eval do Unity, como no Gunslinger.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-12-assassin-ativacao-design.md`. Precedente direto:
`docs/superpowers/plans/2026-12-11-gunslinger-ativacao.md`; seguir o commit equivalente do Gunslinger em cada tarefa.

## Global Constraints

**Textos e idioma**
- Prosa ao usuário em pt-BR.
- Textos de jogo: EN no asset, PT-BR na tabela e em `Traducao/textos-ptbr.csv`. Linhas novas via
  `L10nSpreadsheet.Export()`; linha EXISTENTE mudada → replace cirúrgico no CSV antes do Export.

**Specs**
- Executor: id `assassin_executor`, slot 0, tags `Projectile`.
- Sombra: id `assassin_shadow`, slot 1, tags `Prefab`.
- Atributos ficam: dano 50, vida 280 (`HeroBaseStatsTests`).

**Base (as duas specs)**
- A Ultimate **não dá imunidade**: tirar `isStealthActive` de `IsDamageImmune`. Continuam imunes as transições, o
  teleporte e as lâminas no ar.
- **Boss e mini boss enxergam o Assassin invisível.** A regra do mini boss vale **só para o Assassin**: Druid (Coruja)
  e Ranger (camuflagem) não mudam.
- A Ultimate continua no próprio herói (`UltimateByClone` false), 10 s, Thousand Blades 2× sem recarga.
- O dano da Thousand Blades conta como `CardAbility.Ultimate`.

**Executor**
- Lâmina com alcance ×2 (velocidade ×2 no mesmo clipe "Start"). Acerta pelo caminho e atravessa 3 (+ cartas `Pierce`).
- Lâminas extras: cada uma no monstro **mais ferido** (fração de vida) dentro do alcance, sem repetir; sem alvo → leque
  de hoje.
- Execução: monstro comum abaixo de 15% (Ultimate 30%; + carta `ExecuteThreshold`) depois do golpe morre. Boss e mini
  boss: 2× o dano da estocada (+ carta `EliteDamage`).
- Teleporte: monstro a até 1,5 do ponto mirado → surge 0,8 atrás dele e golpeia (1× o dano do ataque × cartas do
  Shift, com execução). Matou → `ReduceShiftCooldown(float.MaxValue)`.
- Ultimate: todo golpe crítico (`forceCrit`).
- Cartas de projétil na estocada: `SizeFactor`, `SpeedFactor`, `Steer`, Prisma, Ricochete, `LodestoneMagnets`. Só a
  lâmina principal volta; filhas só de ida, sem netas.

**Sombra**
- Círculo de hoje (75° em 75°), alcance ×0,75, acerto em área no fim.
- Sombra onde cada lâmina para, por 2 s (+ carta `ShadowDuration`). Isca só para monstro **comum**: boss e mini boss
  ignoram.
- Teleporte: sombra no ponto de saída explode em 2 s, com 2× o dano do ataque, raio 2 (× cartas do Shift `Damage` /
  `Area`).
- Ultimate: sombras golpeiam quem encosta, 1×/s, com 50% do dano.
- Máximo 12 sombras vivas (a mais velha some).

**Loja, valores, assets**
- Lâminas (carta + loja): `Blades = clamp(1 + cartas + loja, 1, 5)`.
- Loja "Blades"/"Lâminas": `perm_assassin_blades`, `PermanentStat.AssassinBlades` no FIM do enum, 4 níveis, preços
  {50, 100, 300, 500}, +1/nível. **O nome do botão vem do usuário** (a aba ainda não existe).
- Valores redondos. Heróis prontos não mudam: parâmetros novos sempre opcionais, com padrão = comportamento atual.
- Prefab e cena só com backup + `git diff` antes e depois. Nada de `git stash`.
- Nunca commitar arquivos do usuário: `Icons.png` (.meta), `ChakraPetch*.asset`, `RunSettings.asset`, `Rogue.prefab`,
  `cleric_penance.asset`, `paladin_*.asset`, `.anim` do `Clone_Rogue*`, prefabs/animações de monstros alterados, nem o
  `Main_Menu.unity` sem perguntar.

**Git e ferramentas**
- Commit por tarefa, caminhos explícitos, `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push/merge só
  com aprovação.
- Compilar: `bash .superpowers/tools/rc.sh` → `compilationFailed: false`.
- Testes: `bash .superpowers/tools/edittest-filter.sh <Classe>`; suíte `bash .superpowers/tools/edittests.sh` → só
  as 3 BagTests conhecidas.
- Play pelo Main_Menu: `bash .superpowers/tools/play-from-menu.sh <eval> <saída>`. Evals em
  `.superpowers/tools/evals/`.
- `testAlwaysOfferCards` vazio antes de merge, push ou build.

## Review Focus

- **Trocar de spec entre runs** (Sombra → Executor) com domain reload OFF: sombras, isca e círculo não vazam
  (`isExecutor` só de `ApplySpecialization`; `AssassinShadow.ClearAll()` no início da run e na morte). Testes
  `ExecutorFor` + Play nas 2 ordens.
- **`IsPlayerUntargetable` travado** após morte ou fim de run na Ultimate: o flag novo do mini boss também volta a
  false. Teste de `AssassinRules.HiddenFrom` + Play morrendo na Ultimate.
- **Execução em boss/mini boss:** nunca executa, só 2×. Teste `ShouldExecute(…, bossOrMini: true)` = false.
- **Sombras em excesso** com Thousand Blades sem recarga: nunca mais de 12. Teste `ShadowsToRemove`.
- **Golpe pelas costas** que cairia dentro de obstáculo ou fora do alcance: usa `TeleportUtility.ResolveDistance` e
  cai no teleporte normal se não couber.

---

### Task 1: Regras puras do Assassin

**Files:** Create `Assets/Scripts/Core/Heroes/AssassinRules.cs`. Modify `Assets/Scripts/Core/Heroes/AutoPlayRules.cs`.
Test `Assets/Tests/EditMode/AssassinRulesTests.cs` (+ caso em `AutoPlayRulesTests`).

**Interfaces — Produces (`public static class AssassinRules`):**
- `bool? ExecutorFor(string specId)`: `assassin_executor` → true, `assassin_shadow` → false, outro → null.
- Constantes:
  - `int ExecutorBasePierce = 3, MaxBlades = 5, MaxShadows = 12`
  - `float ExecutorRangeFactor = 2f, ShadowRangeFactor = 0.75f`
  - `float ExecuteThreshold = 0.15f, UltExecuteThreshold = 0.30f, EliteDamageMultiplier = 2f`
  - `float BackstabRadius = 1.5f, BackstabBehind = 0.8f`
  - `float ShadowSeconds = 2f, ExplosionDelay = 2f, ExplosionMultiplier = 2f, ExplosionRadius = 2f`
  - `float UltStrikeFraction = 0.5f, UltStrikeInterval = 1f`
- `int Blades(float cardBlades, int shopLevel)` → `clamp(1 + round(cardBlades) + shopLevel, 1, 5)`.
- `float Threshold(bool ultimate, float cardBonus)` → `(ultimate ? 0.30 : 0.15) + cardBonus`.
- `bool ShouldExecute(float healthFractionAfterHit, bool bossOrMini, float threshold)` → `!bossOrMini && 0 <
  fraction && fraction < threshold`.
- `List<int> VictimOrder(Vector2 origin, IReadOnlyList<Vector2> positions, IReadOnlyList<float> healthFractions,
  float range)` → índices dentro do alcance, do mais ferido ao menos ferido (empate = mais perto).
- `Vector2 BackstabPoint(Vector2 hero, Vector2 enemy, float behind)` → `enemy + (enemy − hero).normalized × behind`
  (hero == enemy → `enemy + Vector2.up × behind`).
- `bool HiddenFrom(bool untargetable, bool isBoss, bool isMiniBoss, bool miniBossSees)` → `untargetable && !isBoss &&
  !(isMiniBoss && miniBossSees)`.
- `int ShadowsToRemove(int alive, int adding, int max)` → `max(0, alive + adding − max)`.
- `AutoPlayRules.AssassinShadowWantsShift(int near)` → `near >= 3`.

- [ ] **Step 1: testes**
```csharp
[Test] public void Spec_ids() { Assert.AreEqual(true, AssassinRules.ExecutorFor("assassin_executor")); Assert.AreEqual(false, AssassinRules.ExecutorFor("assassin_shadow")); Assert.IsNull(AssassinRules.ExecutorFor("x")); }
[Test] public void Blades_capped_at_five() { Assert.AreEqual(1, AssassinRules.Blades(0f, 0)); Assert.AreEqual(4, AssassinRules.Blades(1f, 2)); Assert.AreEqual(5, AssassinRules.Blades(4f, 4)); }
[Test] public void Threshold() { Assert.AreEqual(0.15f, AssassinRules.Threshold(false, 0f), 1e-4f); Assert.AreEqual(0.25f, AssassinRules.Threshold(false, 0.10f), 1e-4f); Assert.AreEqual(0.30f, AssassinRules.Threshold(true, 0f), 1e-4f); }
[Test] public void Execute_only_common_below_threshold() { Assert.IsTrue(AssassinRules.ShouldExecute(0.10f, false, 0.15f)); Assert.IsFalse(AssassinRules.ShouldExecute(0.20f, false, 0.15f)); Assert.IsFalse(AssassinRules.ShouldExecute(0.05f, true, 0.15f)); Assert.IsFalse(AssassinRules.ShouldExecute(0f, false, 0.15f)); }
[Test] public void Victims_most_wounded_first_in_range() {
    var p = new List<Vector2> { new(2, 0), new(3, 0), new(30, 0), new(1, 0) };
    var h = new List<float> { 0.9f, 0.2f, 0.01f, 0.2f };
    CollectionAssert.AreEqual(new[] { 3, 1, 0 }, AssassinRules.VictimOrder(Vector2.zero, p, h, 10f)); }
[Test] public void Backstab_lands_behind() { Assert.AreEqual(new Vector2(5.8f, 0f), AssassinRules.BackstabPoint(Vector2.zero, new Vector2(5, 0), 0.8f)); }
[Test] public void Mini_boss_sees_only_when_flag() { Assert.IsTrue(AssassinRules.HiddenFrom(true, false, true, false)); Assert.IsFalse(AssassinRules.HiddenFrom(true, false, true, true)); Assert.IsFalse(AssassinRules.HiddenFrom(true, true, false, false)); Assert.IsTrue(AssassinRules.HiddenFrom(true, false, false, true)); Assert.IsFalse(AssassinRules.HiddenFrom(false, false, false, true)); }
[Test] public void Shadow_cap() { Assert.AreEqual(0, AssassinRules.ShadowsToRemove(7, 5, 12)); Assert.AreEqual(3, AssassinRules.ShadowsToRemove(10, 5, 12)); }
// AutoPlayRulesTests: AssassinShadowWantsShift(3) true, (2) false.
```
- [ ] **Step 2:** `rc.sh` → não compila (RED).
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh AssassinRulesTests` → `passed= 8 failed= 0`; `AutoPlayRulesTests` verde.
- [ ] **Step 5: commit** `feat(assassin): regras puras (spec, lâminas, execução, vítimas, costas, invisível, sombras)`.

### Task 2: Base: Ultimate sem imunidade, mini boss vê, dano pelas cartas

**Files:** Modify `Assassin.cs`, `AssassinDashProjectile.cs`, `EnemyController.cs` (linha ~760),
`HeroController.cs` (flag estático), `Assets/Scripts/Core/Heroes/HeroDecoys.cs`. Test `HeroDecoysTests` (novo, EditMode
com GameObjects criados e destruídos no teste).

**Interfaces — Produces:**
- `HeroController.MiniBossSeesUntargetable` (`public static bool`, padrão false). O Assassin liga junto com
  `IsPlayerUntargetable = true` e desliga em **todo** lugar que hoje zera `IsPlayerUntargetable` (fim da forma, morte,
  `ForceEndAction`). Zerar também no `RuntimeInitializeOnLoadMethod` que já reseta o estático (ou criar um, seguindo
  `HeroProjectilePool.Clear`).
- `EnemyController` ~760: `bool isPlayerUntargetable = AssassinRules.HiddenFrom(HeroController.IsPlayerUntargetable,
  isBoss, IsMiniBoss, HeroController.MiniBossSeesUntargetable);`. As outras 3 checagens (909/920/932) ficam como
  estão.
- `HeroDecoys.Register(Transform decoy, bool commonsOnly = false)`.
- `HeroDecoys.PickNearest(Vector2 from, bool isBossOrMini = false)` ignora as iscas `commonsOnly` quando `isBossOrMini`.
  `EnemyController` ~808 passa `isBoss || IsMiniBoss`.
- `AssassinDashProjectile.Launch(…, CardAbility ability, bool forceCrit = false)`: o acerto passa a usar
  `HeroDamage.Direct(enemy, damage, ability, forceCrit: forceCrit)` + o knockback de hoje.
- `Assassin`:
  - dano da lâmina = `stats.damage × CentralDamageMultiplier × Cards.Get(ability, Damage)` (× 2 na Thousand Blades,
    com ability `Ultimate`);
  - `HeroDamage.BeginPrimaryAttack()` no `PrimaryAttack`;
  - `IsDamageImmune` sem `isStealthActive`.

- [ ] **Step 1:** testes `HeroDecoysTests`:
  - `Commons_only_decoy_ignored_by_boss`: registra 1 isca comum (perto) e 1 `commonsOnly` (mais perto).
    `PickNearest(p, true)` → a comum; `PickNearest(p, false)` → a `commonsOnly`.
  - `Clear_empties`.
  - RED.
- [ ] **Step 2:** implementar; verde; `rc.sh`; suíte (nenhum outro herói muda).
- [ ] **Step 3: commit** `feat(assassin): Ultimate sem imunidade, mini boss enxerga, lâmina pelas cartas`.

### Task 3: Especializações

**Files:** Modify `Assassin.cs` (`isExecutor`, `ApplySpecialization`). Eval: `assassin_executor.asset` /
`assassin_shadow.asset` + `SpecializationCatalog` + loc `spec.<id>.name/desc` + `hero.Assassin.story` (tirar "imune
a dano" da Ultimate). Ícones das specs copiados de outro herói (o usuário troca).

Textos:
- **Executor:** "Your blades thrust straight through enemies, hunt the most wounded and execute the weak." / "Suas
  lâminas atravessam os inimigos em linha, caçam os mais feridos e executam os fracos."
- **Sombra:** "Your blades leave shadows that lure the horde, and your teleport leaves one that explodes." / "Suas
  lâminas deixam sombras que atraem a horda, e seu teleporte deixa uma que explode."
- História, EN: "Strikes from the shadows with returning blades and short teleports. Ultimate: turns invisible —
  but bosses and mini bosses still see through it."
- História, PT-BR: "Ataca das sombras com lâminas que vão e voltam e teleportes curtos. Ultimate: fica invisível —
  mas bosses e mini bosses ainda o enxergam."

- [ ] **Step 1:** `private bool isExecutor = true;` + override `ApplySpecialization`, com
  `AssassinRules.ExecutorFor(id) ?? isExecutor` (seguir o Gunslinger).
- [ ] **Step 2:** eval de specs, catálogo, loc, história; `rc.sh`; o eval confere 2 entradas do Assassin no catálogo
  com tags 2 / 1024.
- [ ] **Step 3: commit** `feat(assassin): especializações Executor e Sombra`.

### Task 4: Executor

**Files:** Modify `AssassinDashProjectile.cs` (modo estocada), `Assassin.cs`. Prefab da lâmina: acrescentar o que a
varredura precisar só via eval, com backup.

**Interfaces — `AssassinDashProjectile`:**
- `void ConfigureThrust(int pierce /* −1 = ilimitado */, EnemyController lockTarget, float executeThreshold, float
  eliteMultiplier, bool isChild)`, chamado logo depois do `Launch`. Sem chamar → modo de hoje.
- Na ida, CircleCast do trecho do quadro (raio = `effectCollider.radius × escala`), em ordem de distância, só tag
  "Enemy", `HashSet` por lâmina **e** `owner.TryClaimDashHit`.
- Acerto:
  - boss ou mini boss → dano × `eliteMultiplier`;
  - comum → `Direct` e depois, se `AssassinRules.ShouldExecute(vida/máx, false, threshold)` →
    `HeroDamage.Direct(enemy, enemy.stats.health, ability, canCrit: false, juice: false, raw: true)`.
- Pierce esgotado → para de acertar; segue até o fim do "Start" e volta como hoje. **Sem** o acerto em área do fim.
- `lockTarget` vivo e não acertado → a direção vira para ele a cada quadro (como a mira assistida do Deadeye).
- Cartas de projétil:
  - escala × `ProjectileCards.SizeFactor` e velocidade × `SpeedFactor` só no pai;
  - `ProjectileCards.Steer`;
  - `LodestoneMagnets.Add`;
  - Prisma e Ricochete como `GunslingerBullet.SpawnCardChildren`.
  - As filhas são `isChild`: nascem do mesmo prefab, só de ida (somem ao fim do "Start" ou do pierce), sem netas,
    **sem** `HeroDecoys` e sem avisar `OnDashProjectileReturned`.

**`Assassin.cs` (Executor):**
- Velocidade da lâmina × `ExecutorRangeFactor` × `Cards.GetOwn(Primary, ProjectileSpeed)`.
- Pierce = `ExecutorBasePierce + round(Cards.Sum(Primary, Pierce))`.
- Lâminas = `AssassinRules.Blades(Cards.Sum(Primary, ProjectileCount), PermanentBonuses.AssassinBladeLevel)` (campo
  da Task 7; até lá 0).
- 1ª lâmina na mira; extras em `VictimOrder` (excluindo o alvo da 1ª); faltou vítima → ângulo do leque de hoje.
- Threshold = `Threshold(isStealthActive, Cards.Sum(Primary, ExecuteThreshold))`.
- Multiplicador de elite = `EliteDamageMultiplier × Cards.GetOwn(Primary, EliteDamage)`.
- Ultimate → `forceCrit` em todas.
- Teleporte (`AnimationTeleportDisappearEvent`):
  - procura o monstro vivo mais perto do ponto mirado, a até `BackstabRadius`;
  - destino = `BackstabPoint`, limitado por `TeleportUtility.ResolveDistance` (não coube → teleporte normal);
  - golpe = `HeroDamage.Direct(alvo, stats.damage × CentralDamageMultiplier × Cards.Get(Shift, Damage), Shift)` +
    execução;
  - morreu → `ReduceShiftCooldown(float.MaxValue)`.

- [ ] **Step 1:** implementar; `rc.sh`.
- [ ] **Step 2: Play** (eval `assassin-executor.cs`, Badlands, Executor):
  - uma estocada acerta 3+ monstros em fila;
  - com 3 lâminas forçadas (cartas), as extras acertam monstros diferentes;
  - um comum com 10% de vida morre no golpe; mini boss toma 2×;
  - golpe pelas costas zera a recarga quando mata;
  - com Prisma e Ricochete, as filhas aparecem e não voltam;
  - 0 erros.
- [ ] **Step 3:** suíte; **commit** `feat(assassin): Executor — estocada, vítimas, execução, golpe pelas costas`.

### Task 5: Sombra

**Files:** Create `Assets/Scripts/Player/AssassinShadow.cs` + prefab `Assets/Prefabs/Heros/Assassin/Assassin_Shadow.prefab`
(SpriteRenderer com o sprite de idle do Assassin, cor `(0.15, 0.1, 0.25, 0.6)`). Modify `Assassin.cs`.

**Interfaces — `AssassinShadow`:**
- `static AssassinShadow Spawn(GameObject prefab, Vector2 at, float seconds, float explodeDamage /* 0 = não explode
  */, float explodeRadius, CardAbility ability)`.
- Ao nascer:
  - `HeroDecoys.Register(transform, commonsOnly: true)`;
  - lista estática viva; antes de nascer remove as `ShadowsToRemove(vivas, 1, MaxShadows)` mais velhas.
- Fim: com `explodeDamage > 0` → `OverlapCircle` raio `explodeRadius`, `CollectDistinct`, `HeroDamage.Direct(…,
  ability)`, `LightFlashPool.Flash`; `Unregister`; `Destroy`.
- `static bool UltStrikes`: o Assassin liga na forma sombria. Ligado → a cada `UltStrikeInterval`, golpeia os
  monstros a até 0,8 com `UltStrikeFraction × dano do ataque` (ability `Ultimate`).
- `static void ClearAll()`: no início da run, no `OnHeroDeath`/`ForceEndAction` do Assassin e no
  `RuntimeInitializeOnLoadMethod`.

**`Assassin.cs` (Sombra):**
- Velocidade da lâmina × `ShadowRangeFactor`.
- Círculo de hoje com `Blades(…)` lâminas.
- Uma sombra no ponto final de cada lâmina (`AnimationProjectileEffectHitEvent`), por `ShadowSeconds + Cards.Sum(Primary,
  ShadowDuration)` s.
- `+ round(Cards.Sum(Primary, ShadowCount))` sombras extras a ±0,6 do ponto.
- `Cards.Sum(Primary, Slow) > 0` → a sombra aplica `StatusEffectType.Slow` 1 s em quem encosta.
- Teleporte: sombra no ponto de saída com `ExplosionDelay`, dano `ExplosionMultiplier × stats.damage ×
  CentralDamageMultiplier × Cards.Get(Shift, Damage)`, raio `ExplosionRadius × Cards.GetOwn(Shift, Area)`.

- [ ] **Step 1:** implementar; `rc.sh`.
- [ ] **Step 2: Play** (eval `assassin-shadow.cs`, Badlands, Sombra):
  - círculo de 5 lâminas → 5 sombras;
  - monstros comuns vão até elas e o mini boss não;
  - explosão do teleporte causa dano;
  - Ultimate com 10 s de ataque sem recarga → nunca mais de 12 sombras vivas, e elas golpeiam;
  - trocar para o Executor na próxima run → 0 sombras;
  - 0 erros.
- [ ] **Step 3:** suíte; **commit** `feat(assassin): Sombra — sombras-isca, sombra explosiva, golpe na Ultimate`.

### Task 6: Cartas próprias (~26)

**Files:** `CardDefinition.cs` — append `ExecuteThreshold, EliteDamage, ShadowDuration, ShadowCount, Slow`
(102–106). Eval (copiando o equivalente do Gunslinger; ícones copiados) em `Assets/Settings/Cards/Upgrades/Assassin/`
e `.../Badlands/`; catálogo; loc + CSV.

| id | ability/stat (valor por nível) | requiredTags / excludedTags |
|---|---|---|
| `assassin_blades` (maxLevel 4) | Primary ProjectileCount +1 | — |
| `assassin_cooldown`, `assassin_blade_speed`, `assassin_range` | Primary Cooldown / ProjectileSpeed +20% / Range +20% | — |
| `assassin_shift_cooldown`, `assassin_teleport_range` | Shift Cooldown / Range +20% | — |
| `assassin_ult_duration` | Ultimate UltimateDuration +2 s | — |
| `assassin_primary_damage`, `assassin_ult_damage` | Primary / Ultimate Damage (como no Gunslinger) | — |
| `assassin_ult_cost_executor` / `assassin_ult_cost_shadow` | Ultimate Cooldown, texto padrão de custo de Energia, ícone da Ult de cada spec | Projectile / Prefab |
| `assassin_execute_threshold` (maxLevel 2) | Primary ExecuteThreshold +0,05 | Projectile / Prefab |
| `assassin_pierce` | Primary Pierce +1 | Projectile / Prefab |
| `assassin_elite_damage` | Primary EliteDamage +20% | Projectile / Prefab |
| `assassin_backstab_damage` | Shift Damage +20% | Projectile / Prefab |
| `assassin_shadow_duration` | Primary ShadowDuration +1 s | Prefab / Projectile |
| `assassin_explosion_damage`, `assassin_explosion_area` | Shift Damage +20% / Area +20% | Prefab / Projectile |
| `assassin_shadow_slow` (maxLevel 1) | Primary Slow 1 | Prefab / Projectile |
| `assassin_shadow_count` (maxLevel 2) | Primary ShadowCount +1 | Prefab / Projectile |
| `badlands_assassin_executor_primary` / `_shift` / `_ultimate` | ver abaixo | Projectile / Prefab |
| `badlands_assassin_shadow_primary` / `_shift` / `_ultimate` | ver abaixo | Prefab / Projectile |

**Megas do Badlands** (stat novo só se preciso, no FIM do enum):
- Executor:
  - primário: mini boss abaixo de 10% também é executado;
  - Shift: teleporte com 2 cargas;
  - Ultimate: cada execução na forma sombria soma +1 s.
- Sombra:
  - primário: ao sumir, cada sombra solta 1 lâmina no monstro mais perto;
  - Shift: o teleporte deixa 3 sombras explosivas;
  - Ultimate: as sombras da forma sombria explodem quando ela acaba.

Implementar cada efeito no `Assassin.cs` / `AssassinShadow.cs` lendo `Cards.Sum` do stat da mega.

- [ ] **Step 1:** eval cria as cartas; contar `heroId == "Assassin"` = 26.
- [ ] **Step 2:** efeitos das 6 megas; `rc.sh`.
- [ ] **Step 3:** conferência pelas regras de tag (`CardRules.TagsAllow`, mesma do sorteio):
  - Executor nunca vê `_shadow_*` / `_explosion_*`;
  - Sombra nunca vê `_execute_*` / `_pierce` / `_elite_*` / `_backstab_*`;
  - cartas gerais de projétil só no Executor.
- [ ] **Step 4:** suíte; **commit** `feat(assassin): cartas próprias por especialização`.

### Task 7: Loja permanente (Lâminas)

**Bloqueio do usuário:** precisa da aba do Assassin no `Main_Menu` e do **nome do botão** das Lâminas. Perguntar no
início da tarefa. Sem resposta, fazer só o código e o asset e deixar o `buttonName` para quando ele disser.

**Files:** `PermanentUpgradeDefinition.cs` (`AssassinBlades` no fim), `PermanentBonuses.cs` (`AssassinBladeLevel`).
Eval: `perm_assassin_blades.asset`, "Blades"/"Lâminas": "Your attack throws 1 more blade per level." / "Seu ataque
lança 1 lâmina a mais por nível."; `PermanentUpgradeCatalog` entrada `Assassin` = 15 comuns na ordem do Gunslinger +
Lâminas; `Assassin_Card` interactable 0 → 1. Test `PermanentBonusesTests`.

- [ ] **Step 1:** teste `BuildFrom({AssassinBlades: 3}) → AssassinBladeLevel == 3`; RED; implementar; verde.
- [ ] **Step 2:** eval + Play no Main_Menu: aba do Assassin com 16 itens ligados. **Perguntar antes de commitar o
  `Main_Menu.unity`.**
- [ ] **Step 3: commit** `feat(assassin): loja permanente (15 comuns + Lâminas)`.

### Task 8: Auto Play + clone de item e pets

**Files:** `Assassin.cs` (`ICloneHero`, `UltimateByClone => false`), `Assets/Editor/CloneAnimatorBuilder.cs`
(`BuildAssassin`, seguir `BuildGunslinger`), prefab (`CompanionSummoner` + `clonePrefab = Clone_Assassin`, seguir o
Gunslinger, com backup). **Hoje o prefab não tem `CompanionSummoner`:** pets e o item de clone quebram sem ele.

- [ ] **Step 1: Auto Play**
  - `AutoPlayPrimaryRange` = alcance real da lâmina (velocidade × duração do "Start" × fator da spec), com `CapRange`.
  - `AutoPlayPickTargetIndex`:
    - Executor → 1º de `VictimOrder`, com boss/mini boss no alcance primeiro;
    - Sombra → −1 (o mais perto, padrão).
  - `AutoPlayWantsShift()`:
    - Executor → há monstro a até `BackstabRadius` da mira com vida < threshold, ou mini boss;
    - Sombra → `AssassinShadowWantsShift(autoScan.SurroundCount)`.
  - Na forma sombria, conferir que o Auto Play já foge de boss/mini boss (`BossAvoidanceZones`); se não fugir,
    registrar como ruling e anotar, sem criar sistema novo.
- [ ] **Step 2: clone**
  - `CloneAttack` = uma leva de lâminas da posição do clone na direção do alvo (com `from`, sem invisibilidade, sem
    isca, sem sombra);
  - `CloneUltimate` = nada;
  - `CloneShift` false.
- [ ] **Step 3: Play**
  - Auto Play 30 s por spec → primário, Shift e Ultimate sozinhos;
  - `item_clone` → o clone ataca;
  - pet de carta nasce;
  - 0 erros.
- [ ] **Step 4: commit** `feat(assassin): Auto Play e clone`.

### Task 9: Sons provisórios + polimento visual

**Files:** `SoundId.cs` (append `AssassinThrust, AssassinExecute, AssassinBackstab, AssassinShadowSpawn,
AssassinShadowExplode`), `SoundLibrary.asset` (arquivos não usados de `Assets/Sound`, conferir com grep no
`SoundLibrary.asset`), ganchos; `docs/som/2026-12-09-sons-que-faltam.md`; nota do Assassin em
`2026-12-05-pendencias-polimento-outros-herois.md`.

Visual:
- execução = `LightFlashPool.Flash(ponto, HotWhite, 1.5f, 0.5f)` + número de dano crítico;
- explosão da sombra = `HeroActionFx.Cloud` + flash `Fire`;
- sem luz forte.

- [ ] **Step 1:** ids + entradas + ganchos; Play grava os 5 (`Sfx.OnPlayedForTests`).
- [ ] **Step 2:** suíte; **commit** `feat(assassin): sons provisórios e polimento visual`.

### Task 10: Teste completo

- [ ] **Step 1:** Assassin × 5 mapas × 2 specs pelo Main_Menu (Sombra antes do Executor em cada mapa), 0 erros:
  - nada vaza entre specs;
  - morrer na Ultimate deixa `IsPlayerUntargetable` e `MiniBossSeesUntargetable` em false;
  - cartas da outra spec nunca aparecem.
- [ ] **Step 2:** `testAlwaysOfferCards` vazio; suíte completa.
- [ ] **Step 3:** memória `project_hero_perk_wiring_status` → Assassin; relatar com artefatos concretos (cartas,
  specs, botão).
