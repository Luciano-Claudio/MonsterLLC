# Rogue — rework das especializações: plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: superpowers:executing-plans (execução nativa) ou
> superpowers:subagent-driven-development. Passos com caixinha (`- [ ]`).

**Objetivo:** o pulso some. Bloodletter vira **Dançarino de Lâminas** (bumerangue que volta + shurikens teleguiadas
que acertam 3 e voltam ao clone, projétil, sem veneno) e o **Bombardeiro** fica 100% bombas (bomba gigante que se
estilhaça em 6, Cambalhota que solta mini bombas dos lados).

**Arquitetura:** números e escolhas puras em `RogueRules` (EditMode). Bumerangue, shuriken e estilhaço num componente
novo `RogueBlade` (3 modos) com um contador `RogueBladeGroup` que avisa quando a última lâmina de um lançamento volta
ou some (garantido por `OnDestroy`). O herói e o clone esperam esse aviso para tocar o `*_end`. Bombas reaproveitam
`RogueBomb` (anel de filhas novo). Cartas, etiquetas e textos por eval na API do Unity, nunca YAML à mão.

**Stack:** Unity 6000.3.8f1 (domain reload OFF), C#, NUnit EditMode, ferramentas em `.superpowers/tools/`
(`rc.sh`, `edittest-filter.sh <Classe>`, `edittests.sh`, `play-from-menu.sh`).

**Spec:** `docs/superpowers/specs/2026-12-14-rogue-rework-especializacoes-design.md`

## Restrições globais

- Conversa em pt-BR; textos do jogo em EN + pt-BR, pt-BR revisado pelo usuário em `Traducao/textos-ptbr.csv`.
- Ids `rogue_bloodletter` e `rogue_bombardier` **não mudam**. Nome exibido: EN "Blade Dancer" / pt-BR "Dançarino de
  Lâminas". Etiquetas: Dançarino `Projectile|UltProjectile` (2050); Bombardeiro `Projectile` (2).
- Clipes e estados já prontos (commits b67620ba, 0936deac, f05274c1) — **não recriar**:
  - Herói `Rogue.controller`: `AttackStart`/`AttackEnd` (+ `_Walk`) tocam `attack_boomerang_*`/`walk_boomerang_*`
    (eventos `AnimationAttackStartEndEvent` no fim do start, `AnimationAttackEndEvent` no fim do end);
    `UltBladeStart/End` (+ `_Walk`) existem **sem transição de entrada** — deixar assim (pedido do usuário);
    `Ultimate`/`Ultimate_Walk` = arremesso da bomba (Bombardeiro: ataque e Ultimate).
  - Clone `Clone_RogueBloodletter.controller`: `Attack` = `attack_boomerang_start` (evento `AnimationAttackHitEvent`)
    → Idle; `AttackEnd` por `AttackEndTrigger`; `Ultimate` = `ult_blade_start` (evento `AnimationCloneUltimateEvent`)
    → Idle; `UltimateEnd` por `UltimateEndTrigger`. Os `*_end` terminam em `AnimationAttackEndEvent`.
- Arte: `Assets/Sprites/Heros/Rogue/Attack/Boomerang.png` (`Boomerang_0..3`, 16×16) e `Shuriken_projectile.png`
  (`Shuriken_projectile_0..3`, 7×7), PPU 8 — giro em loop, o projétil **não** rotaciona pela direção.
  Ícones em `Assets/Sprites/UI/UI_On_Game/Heros_Skills/Rogue/`: `Attack_BladeDance`, `Ult_BladeDance`,
  `Attack_Bombardier`, `Ult_Bombardier`, `Shift`.
- Valores de carta redondos e por nível (tabela da Task 6).
- Branch `rebalanceamento`. Commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  Nunca `git stash`. Nunca commitar edições do usuário: monster prefabs/anims, os `Clone_Rogue*/*.anim` antigos
  (`attack_*`, `idle_*`, `move_*`, `ult_*` — modificados por ele), `Goblin_King.prefab`, `ChakraPetch*`,
  `RunSettings.asset`, a posição no `Slug.prefab`, ícones do `Ranger.prefab`, `Phoenix/summon.anim`,
  `Ranger/Passiva/summonpet.anim`. O `Rogue.prefab` tem só a linha `pulseTickInterval` removida pela
  reserialização do Unity (campo que não existe mais) — pode ir junto no save.
- Prefab/controller: backup em `.superpowers/backup/` e `git diff` antes e depois de salvar por eval.
- Evals com objeto criado: `NewPreviewScene`. Evals em Play: perfil de teste (`PermanentGold.UseFileForTests`),
  limpar estáticos no fim, conferir o save real com `cmp` contra `.superpowers/backup/profile.json.before-druid`.
- `testAlwaysOfferCards` vazio antes de qualquer merge/push/build. Perguntar antes de cada push/merge.
- Suíte completa só quando código mudou; Play só na Task 7.

## Foco da revisão

1. Lâminas órfãs: Rogue morre, troca de spec, a run acaba ou o **clone some** (Timeout, fim da run) com bumerangue ou
   shuriken no ar → somem (`RogueBlade.ClearAll`/dono nulo) e o grupo avisa uma vez só; o herói não fica preso em
   "ataque resolvendo" e o clone não fica parado para sempre.
2. Bumerangue volta durante a Cambalhota ou a Prisão → o `AttackEnd` espera (`attackEndPending`), não arranca o
   Animator do `Roll`/`Trapped`.
3. Shuriken sem alvo no raio (todos mortos, mapa vazio) → volta na hora; alvo morre no meio do voo → pega outro ainda
   não acertado por ela, sem `MissingReference`.
4. Clone de item (carta Clone) com a barra cheia usa a Ultimate do Dançarino: shurikens voltam a **ele** e ele toca o
   `UltimateEnd`; o timeout do clone não corta a espera enquanto as lâminas estão no ar.
5. Cartas: nenhuma carta de bomba aparece para o Dançarino nem de bumerangue/shuriken para o Bombardeiro
   (`requiredTags`/`excludedTags`), e nenhuma `rogue_pulse_*` com texto de pulso sobra no catálogo.

---

### Task 1: Regras puras + CardStats

**Arquivos:**
- Reescrever `Assets/Scripts/Core/Heroes/RogueRules.cs`; atualizar `Assets/Tests/EditMode/RogueRulesTests.cs`.
- `Assets/Scripts/Core/Cards/CardDefinition.cs`: acrescentar **no fim** de `CardStat`: `ShurikenTargets,
  GiantBombShards, RollBombPairs`. `PulseDuration` (91) **fica** no enum (assets antigos usam o número); passa a
  significar "alcance do bumerangue" no Dançarino — renomear o membro para `BoomerangRange` mantendo o valor 91.

**Interfaces produzidas (`RogueRules`):**
- Saem: `UltPulse*`, `Pulse*`, `PoisonPercentOfHit`, `PoisonSeconds`, `PoisonDps`, `PulseAreaFactor`.
- Ficam: `BombardierFor`, `EnergyMultiplier`, `BombCount`, `FanAngles`, `AutoBombDistance`, `BombPrimary*`,
  `BombSizeFactor` (Bombardeiro 2×; o 4× vira o tamanho da bomba gigante).
- Bumerangue 🔢: `const float BoomerangRange = 8f, BoomerangSpeed = 10f, BoomerangLifetime = 4f,
  BoomerangHitMultiplier = 1f, BoomerangCatchRadius = 0.5f`; `float BoomerangSizeFactor(int explosivesLevel)` =
  `1 + 0.1 × max(0, nível)` (loja "Explosivos"); `int BoomerangCount(float cardProjectiles)` = `1 + RoundToInt(max(0,
  cards))`.
- `enum BladeLeg { Out, Back }`; `bool BladeCanHit(BladeLeg leg, bool hitOnOut, bool hitOnBack)` = só se ainda não
  acertou **nessa** perna.
- Shurikens 🔢: `const int ShurikenBaseCount = 8, ShurikenBaseTargets = 3; const float ShurikenDamageMultiplier =
  1.5f, ShurikenSpeed = 12f, ShurikenSeekRadius = 12f, ShurikenLifetime = 3.5f`; `int ShurikenCount(float
  cardProjectiles)` = 8 + `RoundToInt(max(0, cards))`; `int ShurikenTargets(float cardSum)` = 3 + `RoundToInt(max(0,
  cardSum))`.
- `int PickShurikenTarget(IReadOnlyList<float> distances, IReadOnlyList<int> rank, IReadOnlyList<bool> hitByThis,
  IReadOnlyList<int> claims, float radius)` — `rank` 2 = boss, 1 = mini boss, 0 = comum. Entre os candidatos dentro do
  raio e **não** acertados por esta shuriken: menos `claims`, depois maior `rank`, depois mais perto. Nenhum → -1.
- Bomba gigante 🔢: `const float GiantBombSize = 4f, GiantBombDamageMultiplier = 4f, GiantShardDamageShare = 0.25f,
  GiantShardDistance = 3f; const int GiantBombBaseShards = 6`; `int GiantBombShards(float cardSum)` = 6 +
  `RoundToInt(max(0, cardSum))`; `void RingAngles(int count, List<float> results)` = `count` ângulos igualmente
  espaçados em 360°, começando em 0.
- Mini bombas 🔢: `const int RollBombBasePairs = 3; const float RollBombSideOffset = 1.5f, RollBombFuse = 0.5f,
  RollBombRadius = 1.5f`; `int RollBombPairs(float cardSum)` = 3 + `RoundToInt(max(0, cardSum))`;
  `bool RollBombDue(float elapsed, float duration, int pairs, int dropped)` = já passou a fração `(dropped + 0.5) /
  pairs` da duração (pares espalhados ao longo da Cambalhota); `Vector2 RollSidePush(Vector2 rollDir, Vector2
  toEnemy)` = perpendicular de `rollDir` para o lado em que o monstro está (empate → esquerda).

- [ ] **Step 1: testes (vermelho)** em `RogueRulesTests` (apagar os testes de pulso/veneno):
  `BoomerangCount(0)=1`, `(2)=3`; `BoomerangSizeFactor(0)=1`, `(5)=1.5`;
  `BladeCanHit(Out,false,false)=true`, `(Out,true,false)=false`, `(Back,true,false)=true`, `(Back,true,true)=false`;
  `ShurikenCount(0)=8`, `(4)=12`; `ShurikenTargets(0)=3`, `(3)=6`;
  `PickShurikenTarget({5,2,3},{0,0,2},{F,F,F},{0,0,0},12)=2` (boss);
  `({5,2,3},{0,0,2},{F,F,F},{0,0,1},12)=1` (boss já reservado → o mais perto livre);
  `({5,2},{0,0},{F,T},{0,0},12)=0`; `({20},{2},{F},{0},12)=-1`; `({},{},{},{},12)=-1`;
  `GiantBombShards(0)=6`, `(2)=8`; `RingAngles(6)` = `{0,60,120,180,240,300}`; `RollBombPairs(0)=3`;
  `RollBombDue(0.1,1,3,0)=false`, `(0.2,1,3,0)=true`, `(0.4,1,3,1)=false`, `(0.6,1,3,1)=true`;
  `RollSidePush((1,0),(0,1))=(0,1)`, `((1,0),(0,-1))=(0,-1)`, `((1,0),(1,0))=(0,1)`.
- [ ] **Step 2:** `rc.sh` → erro de símbolos ausentes (só nos testes; `Rogue.cs` ainda usa as antigas — removê-las
  nesta task quebra `Rogue.cs`: **manter as antigas marcadas `[System.Obsolete]` até a Task 4**, que as apaga).
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh RogueRulesTests` → verde.
- [ ] **Step 5:** commit `feat(rogue): regras do bumerangue, shurikens e bombas novas`.

### Task 2: `RogueBlade` — bumerangue, shuriken e estilhaço (componente + prefabs + giro)

**Arquivos:**
- Criar `Assets/Scripts/Player/RogueBlade.cs`, `Assets/Scripts/Player/RogueBladeGroup.cs`.
- Criar `Assets/Editor/RogueBladeBuilder.cs` (menu `Tools/Rogue/Build Blades`, molde `DruidFungusBuilder`): clipes
  `Assets/Animation/Heros/Rogue/BladeDance/boomerang_spin.anim` e `shuriken_spin.anim` (4 quadros, **16 fps**, loop,
  `m_Sprite`), um controller de 1 estado para cada, e os prefabs `Assets/Prefabs/Heros/Rogue/Boomerang.prefab` e
  `Shuriken.prefab` (SpriteRenderer na mesma sorting layer/ordem da bomba do Rogue, `CircleCollider2D` trigger,
  Animator, `RogueBlade`).

**Interfaces produzidas:**
- `public sealed class RogueBladeGroup { public RogueBladeGroup(System.Action onAllDone); public void Add();
  public void Done(); public int Alive { get; } }` — `onAllDone` dispara **uma vez**, quando `Alive` volta a 0
  depois de pelo menos um `Add`.
- `RogueBlade : MonoBehaviour`:
  - `public void LaunchBoomerang(Transform owner, Vector2 dir, float damage, float speed, float range, float lifetime,
    LayerMask enemies, CardAbility ability, Volley volley, RogueBladeGroup group)` — sai reto até `range`, depois
    persegue `owner.position`; some ao chegar a `BoomerangCatchRadius` dele (ou sem dono, ou `lifetime`). Acerto por
    perna com `RogueRules.BladeCanHit` (dois `HashSet<EnemyController>`).
  - `public void LaunchShuriken(Transform owner, float damage, float speed, int targets, float seekRadius, float
    lifetime, LayerMask enemies, Volley claims, RogueBladeGroup group)` — teleguiada: escolhe alvo com
    `RogueRules.PickShurikenTarget` (rank pelo `IsBoss`/`IsMiniBoss`, `claims` pela `Volley.Claim/Unclaim`), acerta,
    escolhe o próximo não acertado por ela; depois de `targets` acertos **ou sem candidato**, volta ao `owner` como o
    bumerangue.
  - `public void LaunchShard(Vector2 dir, float damage, float speed, float distance, LayerMask enemies, CardAbility
    ability, EnemyController ignore)` — reto, some no 1º acerto ou na distância (filhas das cartas Divisão/Ricochete e
    da Estilhaçada; filhas não geram filhas).
  - `public static void ClearAll()` — destrói todas as vivas (lista estática `Active`, limpa em `OnDestroy`).
  - `OnDestroy` chama `group?.Done()` uma vez.
- Dano: `HeroDamage.Direct(enemy, dmg × factor, ability, pierce: true, from: cloneSource)` dentro de
  `StatSource.Push`, `cloneSource = CloneSource.Current` no lançamento (como `RogueBomb`). Bumerangue usa
  `VolleyRules.HitFactor` (boss leva 1 acerto cheio por lançamento); shurikens **não** (Ultimate).
- Cartas de projétil (só bumerangue, `ability == Primary`, como a `RogueBomb`): `ProjectileCards.SizeFactor` no
  tamanho, `SpeedFactor` na velocidade e no alcance, `LodestoneMagnets.Add`, Predator's Eye (`ProjectileCards.Steer`)
  só na ida, Divisão (`SplitChance`, 2 estilhaços ±45°, `t.shardDamagePercent`) e Ricochete (`RicochetTarget`,
  `t.ricochetDamagePercent`) por acerto, via `LaunchShard`.
- Rastro: `PixelTrail` cinza-azulado fraco (molde do `ClericProjectile`); som provisório `SoundId.RogueBombThrow` no
  lançamento e o do acerto do Cleric (`ClericBoltHit`) — sons provisórios.

- [ ] **Step 1: teste (vermelho)** `RogueBladeGroupTests`: grupo com 2 `Add` e 1 `Done` não dispara; 2º `Done`
  dispara 1 vez; `Done` extra não dispara de novo; grupo sem `Add` nunca dispara.
- [ ] **Step 2:** `edittest-filter.sh RogueBladeGroupTests` → falha (classe ausente).
- [ ] **Step 3:** implementar `RogueBladeGroup`, `RogueBlade` e o builder; rodar o builder por eval.
- [ ] **Step 4:** testes verdes; `rc.sh` limpo; screenshot em preview scene do bumerangue e da shuriken ao lado do
  Rogue (escala: bumerangue ≈ metade da altura do Rogue, shuriken bem menor) — ajustar a escala do prefab se preciso.
- [ ] **Step 5:** commit `feat(rogue): RogueBlade (bumerangue, shuriken, estilhaço) e prefabs`.

### Task 3: Clone espera as lâminas voltarem

**Arquivos:** `Assets/Scripts/Enemies/PetController.cs`, `Assets/Scripts/Core/Heroes/UltimateCloneRules.cs` (ou
`CompanionRules`), testes em `UltimateCloneRulesTests`/`CompanionRulesTests`.

**Interfaces produzidas (`PetController`):**
- `public void BeginWaitForReturn()` — marca que a ação continua até as lâminas voltarem.
- `public void EndWaitForReturn(string endTrigger)` — desmarca e dispara `endTrigger` (`AttackEndTrigger` ou
  `UltimateEndTrigger`) se o Animator tiver o parâmetro; sem o parâmetro, encerra como `AnimationAttackEndEvent`.
- Regra pura: `bool ActionTimedOut(float elapsed, float timeout, bool waitingForReturn)` = `!waiting && elapsed >
  timeout`. Usada no `CloneAttackTimeout` (3 s) e no `UltimateCloneRules.Timeout` (5 s); enquanto espera, o tempo não
  conta. Rede de segurança final: a vida máxima das lâminas (Task 1) garante o `Done`.
- `AnimationAttackEndEvent` vindo do fim de um `*_end` funciona como hoje (Ultimate por clone: some; clone de item:
  recarga). Ele **não** pode encerrar a ação enquanto `waitingForReturn` (o start não tem esse evento, mas proteger).

- [ ] **Step 1: teste (vermelho):** `ActionTimedOut(4,3,false)=true`, `(4,3,true)=false`, `(2,3,false)=false`.
- [ ] **Step 2:** filtro → falha.
- [ ] **Step 3:** implementar regra + API no `PetController`.
- [ ] **Step 4:** filtro verde; `rc.sh` limpo.
- [ ] **Step 5:** commit `feat(pets): clone espera projéteis que voltam antes do fim da ação`.

### Task 4: Dançarino de Lâminas no `Rogue.cs` (e o pulso sai)

**Arquivos:** `Assets/Scripts/Player/Heroes/Rogue.cs`; apagar `Assets/Scripts/Player/RoguePulseArea.cs` (+ .meta);
`Assets/Prefabs/Heros/Rogue/Rogue.prefab` (por eval: remover o filho `RoguePulseArea`, ligar `boomerangPrefab`,
`shurikenPrefab` e os 4 ícones); `RogueRules.cs` (apagar as constantes `[Obsolete]`). Assets do pulso (clipe
`PulseArea/cycle.anim`, controller, sprites) **ficam** no disco (arte do usuário), só sem uso. Comentário do
`OrcShamanTotem.cs` que cita `RoguePulseArea`: ajustar o texto.

**Comportamento (Dançarino, `!isBombardier`):**
- `PrimaryAttack`: trava, `AttackTrigger` (estado `AttackStart`). `AnimationAttackStartEndEvent`: solta
  `BoomerangCount` bumerangues em leque (`RogueRules.FanAngles`, mira crua; Auto Play mira no grupo), cada um com dano
  `EffectsBaseDamage × BoomerangHitMultiplier`, tamanho `BoomerangSizeFactor(loja) × Cards.Get(Primary, Area)`,
  alcance `BoomerangRange × Cards.Get(Primary, BoomerangRange)`, um `RogueBladeGroup` e uma `Volley`. Solta
  `isAttacking` (anda livre); `isAttackResolving` fica true. No `onAllDone`: se `isAttacking || isTrapped` →
  `attackEndPending`, senão `BeginAttackEnd()` (lógica de hoje do pulso, renomeando `isPulseActive` →
  `bladesOut`). `AnimationAttackEndEvent` fecha o primário (cooldown começa).
- `PrimaryKeepsRunningWhenTrapped => !isBombardier && (bladesOut || attackEndPending)`.
- Ultimate: `UltimateByClone => !isBombardier` (fica). `CloneUltimate` (Dançarino): `LaunchShurikens(origin =
  clone.transform, owner = clone.transform)` — `ShurikenCount(Cards.Sum(Ultimate, ProjectileCount))` shurikens (a
  carta "Mais Shurikens" e o item Leque somam no mesmo stat), dano `UltimateBaseDamage × ShurikenDamageMultiplier`,
  alvos `ShurikenTargets(Cards.Sum(None, ShurikenTargets))`, uma `Volley` só para espalhar; `clone.BeginWaitForReturn()`
  e no `onAllDone` `clone.EndWaitForReturn("UltimateEndTrigger")`. Item Estilhaçada (`UltimateShatter`): a cada
  acerto de shuriken, `UltimateCardRules.ShardAngles` estilhaços (`LaunchShard`, escala `ShardScale`, dano ×
  `ShatterPercent`).
- Caminho antigo (sem prefab de clone → o herói faz a Ultimate): `UseUltimate` toca `UltimateTrigger` como hoje e
  `AnimationBombLaunchEvent` solta as shurikens com dono = o Rogue; os estados `UltBladeStart/End` **continuam sem
  transição**.
- `CloneAttack` (Dançarino): bumerangue(s) com dono = o clone, `clone.BeginWaitForReturn()`, `onAllDone` →
  `clone.EndWaitForReturn("AttackEndTrigger")`.
- Sem veneno: apagar `ApplyBloodletterPoison`, `applyPoison` nas bombas vira `false` sempre (tirar o parâmetro do
  `RogueBomb.Launch` e as chamadas de `RogueBomb` que envenenam).
- Ícones: `[SerializeField] Sprite bladeAttackIcon, bladeUltIcon, bombAttackIcon, bombUltIcon` (saem `attackIcon` e
  `ultimateIcon`). `ApplySpecialization` manda os dois slots para as duas specs: slot 0 = ataque da spec, slot 2 =
  Ultimate da spec.
- Limpeza: `RogueBlade.ClearAll()` + `bladesOut = false` + `attackEndPending = false` em `ApplySpecialization`,
  `OnHeroDeath` e `OnDisable`.
- Auto Play: Dançarino mira no `BestClusterIndex` com raio `BoomerangCatchRadius × 3` 🔢 dentro do alcance do
  bumerangue; `AutoPlayPrimaryRange` = alcance; `AutoPlayWantsUltimate` = regra padrão. `ClonePrimaryRange` =
  alcance. `DescribeSkill`: slot 0 Dançarino = dano, alcance, quantidade; slot 2 = dano por shuriken, quantidade,
  alvos.

- [ ] **Step 1: teste (vermelho)** em `RogueRulesTests`: os nomes `Obsolete` não existem mais (o build dos testes
  falha se algo ainda os usar) — rodar `rc.sh` depois de apagar as constantes para listar os usos.
- [ ] **Step 2:** implementar no `Rogue.cs`; apagar `RoguePulseArea.cs`; eval do prefab (backup + `git diff` antes e
  depois; o diff só pode ter: filho do pulso removido, campos novos, linha `pulseTickInterval`).
- [ ] **Step 3:** `rc.sh` limpo; `edittest-filter.sh RogueRulesTests` verde.
- [ ] **Step 4:** commit `feat(rogue): Dançarino de Lâminas — bumerangue e shurikens; pulso removido`.

### Task 5: Bombardeiro — bomba gigante e Cambalhota com mini bombas

**Arquivos:** `Assets/Scripts/Player/Heroes/Rogue.cs`, `Assets/Scripts/Player/Heroes/RogueBomb.cs`.

**Interfaces:**
- `RogueBomb.SetRing(int count, float damageShare, float scale, float distance)` — na explosão solta `count` filhas
  nos ângulos de `RogueRules.RingAngles` (independente da Estilhaçada), cada uma com `damage × damageShare`, tamanho
  `× scale`, alcance `distance`; filhas não geram filhas.
- Ultimate (Bombardeiro, o próprio Rogue, `UltimateTrigger` + `AnimationBombLaunchEvent` de hoje, mira automática
  `TryAutoBombAim` de hoje): 1 bomba, tamanho `GiantBombSize`, dano `UltimateBaseDamage × GiantBombDamageMultiplier`,
  raio `bombExplosionRadius × Cards.Get(Ultimate, Area) × GiantBombSize`, `SetRing(GiantBombShards(Cards.Sum(None,
  GiantBombShards)), GiantShardDamageShare, 1 / GiantBombSize, GiantShardDistance)`. Cartas `rogue_bomb_ult_*`
  (área, cooldown, velocidade do arremesso) passam a valer para ela.
- `CanUseUltimate` volta a ser só `!isAttacking`. `CloneUltimate` do clone **de item** Bombardeiro: a mesma bomba
  gigante saindo do clone.
- Cambalhota (só Bombardeiro): durante `UpdateRoll`, com `RollBombDue(elapsed, duração do clipe Roll, pares,
  soltos)`, solta 1 par: duas bombas `RogueBomb` lançadas da posição do Rogue para os dois lados perpendiculares a
  `rollDirection`, velocidade `RollBombSideOffset / RollBombFuse`, alcance `RollBombSideOffset` (explodem em 0,5 s a
  1,5 da linha), raio `RollBombRadius`, dano `EffectsBaseDamage`, ability `Shift`, sem cartas de projétil.
  Pares = `RollBombPairs(Cards.Sum(None, RollBombPairs))`. Empurrão: `enemy.ApplyKnockback(RogueRules.RollSidePush(
  rollDirection, toEnemy), rollKnockbackForce)` (Dançarino continua empurrando para a frente).
- Auto Play Bombardeiro: `AutoPlayWantsUltimate` = regra padrão (multidão/boss); `AutoPlayUltimateAim` = interceptação
  de hoje.

- [ ] **Step 1: teste:** as regras já têm teste (Task 1); aqui só `rc.sh` e um eval em preview scene que chama
  `SetRing(6, …)` numa `RogueBomb` e confere 6 filhas a 60° — falha antes do `SetRing` existir.
- [ ] **Step 2:** implementar.
- [ ] **Step 3:** eval verde; `rc.sh` limpo.
- [ ] **Step 4:** commit `feat(rogue): Bombardeiro — bomba gigante e mini bombas na Cambalhota`.

### Task 6: Cartas, etiquetas, textos e tooltips

**Arquivo:** eval `.superpowers/tools/evals/rogue-rework-assets.cs` (molde `druid-rework-assets.cs`) +
`CardText.cs` se algum stat novo for número inteiro (`IsPlainNumber`: `ShurikenTargets`, `GiantBombShards`,
`RollBombPairs`, e a quantidade de shurikens).

**Specs:** `rogue_bloodletter`: `displayName` "Blade Dancer", tags 2050, ícone continua; `rogue_bombardier`: tags 2.
Nomes de habilidade e descrições novas (EN + pt-BR); `spec.rogue_bloodletter.name` pt-BR "Dançarino de Lâminas".

**Cartas** (pasta `Assets/Settings/Cards/Upgrades/Rogue/`). Dançarino = `requiredTags UltProjectile` (2048);
Bombardeiro = `requiredTags Projectile` + `excludedTags UltProjectile`; ambas = sem etiqueta.

| Id | Título EN / pt-BR | Ability, stat, valor × níveis | Spec |
|---|---|---|---|
| `rogue_pulse_area` | Wide Boomerang / Bumerangue Largo | Primary, Area, 0,15 × 10 | Dançarino |
| `rogue_pulse_cooldown` | Quick Boomerang / Bumerangue Rápido | Primary, Cooldown, 0,15 × 4 | Dançarino |
| `rogue_pulse_duration` | Long Reach / Longo Alcance | Primary, BoomerangRange, 0,1 × 10 | Dançarino |
| `rogue_blade_primary_damage` (nova) | Sharp Edge / Gume Afiado | Primary, Damage, 1,2 × 5 | Dançarino |
| `rogue_blade_shuriken_count` (nova) | More Shurikens / Mais Shurikens | Ultimate, ProjectileCount, 2 × 4 | Dançarino |
| `rogue_blade_shuriken_targets` (nova) | Ricochet Blade / Lâmina Ricocheteante | None, ShurikenTargets, 1 × 3 | Dançarino |
| `rogue_pulse_ult_damage` | Sharp Shurikens / Shurikens Afiadas | Ultimate, Damage, 1,2 × 5 | Dançarino |
| `rogue_pulse_ult_cooldown` | Quick Rain / Chuva Rápida | Ultimate, Cooldown, 0,15 × 4 | Dançarino |
| `rogue_bomb_area/cooldown/projectiles` | como hoje | como hoje | Bombardeiro |
| `rogue_bomb_ult_area/cooldown/anim_speed` | Giant Bomb … / Bomba Gigante … | como hoje | Bombardeiro |
| `rogue_bomb_giant_shards` (nova) | More Shards / Mais Estilhaços | None, GiantBombShards, 2 × 3 | Bombardeiro |
| `rogue_bomb_roll_pairs` (nova) | Explosive Trail / Rastro Explosivo | None, RollBombPairs, 1 × 3 | Bombardeiro |
| `rogue_shift_*` | como hoje | como hoje | ambas |

- `rogue_pulse_ult_duration`: **sai** do catálogo e o asset é apagado.
- Badlands: `badlands_rogue_bloodletter_*` → `requiredTags` 2048, textos de bumerangue/shurikens; o bônus `stat 2`
  (energia) e de dano ficam; `badlands_rogue_bombardier_*` → `excludedTags` 2048; a Ultimate troca o bônus `stat 91
  +0,3` por `Area +0,3` e os textos (bomba gigante). Títulos novos: Badlands Boomerang / Bumerangue das Badlands,
  Badlands Shurikens / Shurikens das Badlands, Badlands Giant Bomb / Bomba Gigante das Badlands.
- Ícones das cartas novas: `Attack_BladeDance` (primário), `Ult_BladeDance` (shurikens), `Ult_Bombardier`
  (estilhaços), `Shift` (rastro).
- Loja `shop.perm_rogue_explosives.desc`: "Bombardier: +1 bomb per level (up to +5). Blade Dancer: +10% boomerang size
  per level (up to +50%)." / "Bombardeiro: +1 bomba por nível (até +5). Dançarino de Lâminas: +10% de tamanho do
  bumerangue por nível (até +50%)."
- Planilha: `L10nContentSync.Run()` + `L10nSpreadsheet.Export()` (como no Druid).

- [ ] **Step 1:** eval de checagem (vermelho): para cada spec, lista as cartas oferecíveis (`CardRules.TagsAllow`) e
  falha se o Dançarino recebe alguma `rogue_bomb_*` ou o Bombardeiro alguma `rogue_pulse_*`/`rogue_blade_*`, se sobra
  texto com "Pulse"/"Pulso"/"poison"/"veneno" em carta/spec/habilidade do Rogue, ou se `testAlwaysOfferCards` não está
  vazio.
- [ ] **Step 2:** rodar o eval de assets.
- [ ] **Step 3:** eval de checagem verde; `rc.sh` limpo.
- [ ] **Step 4:** commit `feat(rogue): cartas, textos e tooltips do rework` (com os .asset, a tabela pt-BR e o CSV).

### Task 7: Teste em jogo + suíte

- [ ] **Step 1:** eval em Play pelo menu (`play-from-menu.sh`, perfil de teste), Dançarino: bumerangue volta ao Rogue
  andando (acertos ida/volta = 2 por monstro no caminho); `AttackEnd` só depois do último; Cambalhota no meio →
  end depois do Roll; Ultimate pelo clone → 8 shurikens, nenhuma acerta o mesmo monstro 2×, todas voltam, clone toca
  `UltimateEnd` e some; morte com lâminas no ar → 0 vivas.
- [ ] **Step 2:** mesmo eval, Bombardeiro: bomba gigante → 6 filhas; Cambalhota → 3 pares, todos dos lados (distância
  à linha ≈ 1,5), empurrão lateral; troca de spec no meio → 0 lâminas.
- [ ] **Step 3:** clone de item (carta Clone) nas duas specs: ataca e volta a andar; Ultimate com barra cheia.
- [ ] **Step 4:** `edittests.sh` → verde (baseline 1221 + novos; 3 BagTests conhecidos). Save real intacto (`cmp`).
- [ ] **Step 5:** commit do que faltar; avisar o usuário "testa aí" com a lista de clipes/estados envolvidos.
