# Cleric — rework das especializações: plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: superpowers:executing-plans (execução nativa) ou
> superpowers:subagent-driven-development. Passos com caixinha (`- [ ]`).

**Objetivo:** Julgamento (`cleric_penance`) — raio acende um fogo que pula de monstro em monstro e marca; o Shift
explode as marcas (Word of Pain 1 s, cura por estouro) e a Ultimate marca a tela inteira e explode (4 s).
Benediction — 3 orbes girando com dano de contato que saem perseguindo no ataque e voltam; a Ultimate é um Santuário
gigante (300% na tela inteira + cura 10%).

**Arquitetura:** números e escolhas puras em `ClericRules` (EditMode). Componentes novos `ClericFireJump` (fogo que
pula), `ClericOrbs` + `ClericOrb` (órbita e orbe) e `ClericSanctuary` (o clipe gigante com evento de dano). Marca nova
`EnemyMark.Penance` no `EnemyMarkDisplay` (mesmo sprite da Trophy, estado separado). Prefabs e clipes por um builder
de Editor (molde `RogueBladeBuilder`); controlador, cartas, etiquetas e textos por eval na API do Unity.

**Stack:** Unity 6000.3.8f1 (domain reload OFF), C#, NUnit EditMode, ferramentas em `.superpowers/tools/`
(`rc.sh`, `edittest-filter.sh <Classe>`, `edittests.sh`, `play-from-menu.sh`).

**Spec:** `docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md`

## Restrições globais

- Conversa em pt-BR; textos do jogo em EN + pt-BR (planilha `Traducao/textos-ptbr.csv`, fluxo do Rogue: se a trava
  da exportação recusar, conferir que só as chaves trocadas diferem e esvaziar a coluna pt-BR delas antes de exportar).
- Ids `cleric_penance` e `cleric_benediction` **não mudam**. Nome exibido do Penance: EN "Judgment" / pt-BR
  "Julgamento". Etiquetas: Julgamento `Dot|Projectile` (3); Benediction `Projectile|Heal` (66).
- Arte do usuário (não editar): `Assets/Sprites/Heros/Cleric/Attack/ClericAttack_Benediction.png` (24 quadros 32×32,
  4 linhas de 6, sprites `ClericAttack_0..23`), `Divine_Orb.png` (`Divine_Orb_0..15`), `Sanctuary.png`
  (`Sanctuary_0..28`, 320×320), PPU 8. Ainda não commitados — vão no commit que primeiro referenciar cada um.
- Orbe: Sorting Layer **Foreground**, ordem **0** (igual ao Cleric → atrás dele na metade de cima da órbita).
- A marca do Julgamento **some antes** do Word of Pain tocar (limpar a marca e aplicar o status no mesmo frame, nessa
  ordem). Nunca ligar a carta Trophy Hunter (`EnemyMark.Trophy` só para bosses dela).
- Valores de carta redondos e por nível. Curas: estouro 0,5%/marca, teto 10% (+5% por nível da carta); Santuário 10%
  (+5% por nível).
- Branch `rebalanceamento`. Commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  Nunca `git stash`. Nunca commitar edições do usuário: monster prefabs/anims, `Clone_Rogue*/*.anim`,
  `Goblin_King.prefab`, `ChakraPetch*`, `RunSettings.asset` (exceto se a task mudar um campo dele — aí diff antes e
  só a linha nova), ícones do `Ranger.prefab`, `Phoenix/summon.anim`, `Ranger/Passiva/summonpet.anim`.
- Prefab/controller: backup em `.superpowers/backup/` e `git diff` antes e depois de salvar por eval.
- Evals com objeto criado: `NewPreviewScene`. Evals em Play: perfil de teste (`PermanentGold.UseFileForTests`),
  limpar estáticos no fim, conferir o save real com `cmp` contra `.superpowers/backup/profile.json.before-druid`.
- `testAlwaysOfferCards` vazio antes de qualquer merge/push/build. Perguntar antes de cada push/merge.
- Suíte completa só quando código mudou; Play só na Task 7.

## Foco da revisão

1. Orbes órfãos/travados: Cleric morre, troca de spec (Benediction → Julgamento some a órbita; volta → reaparece),
   run acaba, alvo morre no meio da perseguição → o orbe volta e o ataque fecha; nunca fica "ataque resolvendo".
2. Marca × Word of Pain: monstro marcado que explode não mostra a marca durante o Word of Pain; monstro que morre
   marcado sai do registro (sem `MissingReference` na próxima explosão).
3. Fogo que pula: sem monstro sem marca no raio 4 → apaga; alvo morre no meio do pulo → apaga sem erro; nunca pula
   para o mesmo monstro 2× num mesmo fogo.
4. Cura do estouro respeita o teto por uso (Shift e Ultimate separados) mesmo com 200 marcas na tela.
5. Cartas: Julgamento não recebe nenhuma carta de Cura/orbe/Santuário; Benediction não recebe fogo/marca/duração da
   Oração; `cleric_prayer_area` não sobra com texto de "tamanho da Oração".

---

### Task 1: Regras puras + CardStats

**Arquivos:** `Assets/Scripts/Core/Heroes/ClericRules.cs`, `Assets/Tests/EditMode/ClericRulesTests.cs` (criar se não
existir; se existir, acrescentar), `Assets/Scripts/Core/Cards/CardDefinition.cs` (acrescentar **no fim** de
`CardStat`: `FireJumps, MarkHeal, OrbitRadius, OrbDamage, SanctuaryHeal`), `CardText.cs` (`FireJumps` é número
inteiro → `IsPlainNumber`; `MarkHeal`/`SanctuaryHeal` em % somando 5 por nível) + teste em `CardTextTests`.

**Interfaces produzidas (`ClericRules`):**
- Ficam: `PenanceFor`, `HealWave`, `FireDps`, `RegenPercent`, `ProjectileCount`, `FirePercentOfHit`, `FireSeconds`.
- Fogo 🔢: `const float FireJumpRadius = 4f, FireJumpInterval = 1f; const int FireBaseJumps = 3`;
  `int FireJumps(float cardSum)` = 3 + `RoundToInt(max(0, cardSum))`;
  `int PickJumpTarget(IReadOnlyList<float> distances, IReadOnlyList<bool> marked, IReadOnlyList<bool> visited, float
  radius)` = índice do mais perto dentro do raio que não está marcado nem foi visitado por este fogo; nenhum → -1.
- Explosão 🔢: `const float ShiftExplodeSeconds = 1f, UltExplodeSeconds = 4f, MarkHealEach = 0.5f, MarkHealCapBase =
  10f`; `float MarkHealCap(float cardSum)` = 10 + 5 × max(0, cardSum) (em %); `float MarkHealPercent(int explosions,
  float cap)` = `min(explosions × 0.5, cap)`.
- Orbes 🔢: `const int OrbBaseCount = 3; const float OrbitRadius = 1.5f, OrbAngularSpeed = 3f, OrbContactInterval =
  0.5f, OrbSeekSpeed = 12f, OrbReturnSpeed = 14f, OrbSeekTimeout = 3f, OrbCatchRadius = 0.3f`;
  `int OrbCount(float cardProjectiles, int faithLevel)` = 3 + `RoundToInt(max(0, cards))` + `max(0, fé)`;
  `float OrbSlotAngle(int index, int count, float baseAngle)` = `baseAngle + 2π × index / count` (radianos);
  `bool OrbCanContactHit(float lastHit, float now)` = `now - lastHit >= 0.5` (nunca acertado = `float.NegativeInfinity`).
- Santuário 🔢: `const float SanctuaryDamageMultiplier = 3f, SanctuaryHealBase = 10f`;
  `float SanctuaryHealPercent(float cardSum)` = 10 + 5 × max(0, cardSum).

- [ ] **Step 1: testes (vermelho):** `FireJumps(0)=3`, `(1)=4`;
  `PickJumpTarget({3,1,2},{F,T,F},{F,F,F},4)=2`; `({3,1},{F,F},{F,T},4)=0`; `({5},{F},{F},4)=-1`; `({},{},{},4)=-1`;
  `MarkHealCap(0)=10`, `(2)=20`; `MarkHealPercent(4,10)=2`, `(40,10)=10`, `(0,10)=0`;
  `OrbCount(0,0)=3`, `(2,1)=6`; `OrbSlotAngle(1,4,0)=π/2` (±1e-4); `OrbCanContactHit(-inf,0)=true`,
  `(1,1.4)=false`, `(1,1.5)=true`; `SanctuaryHealPercent(0)=10`, `(1)=15`;
  `CardText`: `FireJumps` valor 1 → "1" / nível 3 → "3".
- [ ] **Step 2:** `rc.sh` → erros de símbolo ausente nos testes.
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh ClericRulesTests` e `CardTextTests` → verdes.
- [ ] **Step 5:** commit `feat(cleric): regras do fogo que pula, marcas, orbes e Santuário`.

### Task 2: Marca da Penitência + fogo que pula + arte (prefabs/clipes)

**Arquivos:** `Assets/Scripts/Enemies/EnemyMarkDisplay.cs`, criar `Assets/Scripts/Player/ClericFireJump.cs`,
`Assets/Scripts/Player/ClericProjectile.cs`, criar `Assets/Editor/ClericArtBuilder.cs` (menu `Tools/Cleric/Build Art`),
prefabs `Assets/Prefabs/Heros/Cleric/FireJump.prefab`, `DivineOrb.prefab`, `Sanctuary.prefab`, clipes em
`Assets/Animation/Heros/Cleric/Benediction/`.

**Interfaces produzidas:**
- `enum EnemyMark { Gold, Trophy, Penance }` (acrescentar no fim). `EnemyMarkDisplay.Set(enemy, EnemyMark.Penance,
  0f)` = até explodir/morrer; `static void Clear(EnemyController enemy, EnemyMark mark)`;
  `static void CollectMarked(EnemyMark mark, List<EnemyController> results)` (registro estático de quem tem
  Penance; sai no `Clear`, `ClearAll` e `OnDestroy`); `static void ClearAllPenance()` (troca de spec/fim de run).
  Desenho: Gold > (Trophy ou Penance) — Penance usa `RunSettings.markTrophySprite`.
- `ClericFireJump`: `static ClericFireJump Ignite(GameObject prefab, EnemyController first, float hitDamage, float
  fireSeconds, int jumps, LayerMask enemies)` — no `first`: `ClericProjectile.ApplyFire` + marca Penance; depois, a
  cada `FireJumpInterval` s, escolhe `PickJumpTarget` (raio 4, sem marca, não visitado), viaja até ele (deformando:
  escala esticada na direção do pulo, encolhe ao pousar — escolha livre da curva), aplica Fogo (`hitDamage`,
  `fireSeconds`) + marca. `jumps` pulos ou sem alvo → `Destroy`. `static readonly List<ClericFireJump> Active`;
  `static void ClearAll()`. Acerto do clone: guardar `CloneSource.Current`/`StatSource.Current` no `Ignite`, como o
  `ClericProjectile`.
- `ClericProjectile.Launch(...)`: o parâmetro `fire` passa a significar "Julgamento": no acerto chama
  `ClericFireJump.Ignite(...)` (precisa de `firePrefab` e `fireJumps` novos no `Launch`) em vez de `ApplyFire` direto.
  Filhas (Divisão/Ricochete) acendem fogo também, mas com 0 pulos.
- `ClericArtBuilder`: `FireJump.prefab` = SpriteRenderer + Animator com o clipe `fly` do projétil atual
  (`Assets/Animation/Heros/Cleric/Attack/fly.anim`, controller de 1 estado novo), layer/sorting do
  `ClericProjectile.prefab`, `ClericFireJump`. `DivineOrb.prefab` = `Divine_Orb_0..15` em loop 16 fps, Foreground 0,
  `CircleCollider2D` trigger raio 0,4, `ClericOrb`. `Sanctuary.prefab` = `Sanctuary_0..28` 1 vez a 16 fps, layer
  Foreground ordem -1 (como o `Ground_Crack` do Barbarian), `ClericSanctuary`, evento `AnimationSanctuaryHitEvent` no
  quadro 14 e `AnimationSanctuaryEndEvent` no último. Clipes `attack_benediction_{ne,nw,se,sw}` do
  `ClericAttack_Benediction` (6 quadros por linha; **conferir no Editor a ordem das 4 linhas** pelo desenho e
  registrar como Ruling), com `AnimationProjectileLaunchEvent` no quadro 3 e `AnimationProjectileEndEvent` no último.
  (`ClericOrb`/`ClericSanctuary` podem nascer aqui como classes vazias para o builder compilar; o corpo vem nas Tasks 4
  e 5.)

- [ ] **Step 1:** eval em preview scene (vermelho antes do código): 5 monstros de teste em linha a 3 unidades;
  `Ignite` no 1º com 3 pulos → depois de 3,5 s: 4 marcados, 4 com Fogo, `Active.Count == 0`; com o 2º já marcado →
  pula para o 3º; monstro destruído no meio do pulo → sem exceção e apaga. `CollectMarked` lista 4 e, após
  `Clear` em 1, lista 3.
- [ ] **Step 2:** implementar `EnemyMarkDisplay`, `ClericFireJump`, `ClericProjectile`; rodar o builder.
- [ ] **Step 3:** eval verde; screenshot (preview) do orbe e do Santuário para conferir escala; `rc.sh` limpo.
- [ ] **Step 4:** commit `feat(cleric): marca da Penitência, fogo que pula e arte da Benediction` (com os PNG/meta do
  usuário).

### Task 3: Julgamento no `Cleric.cs` — Shift e Ultimate explodem marcas

**Arquivos:** `Assets/Scripts/Player/Heroes/Cleric.cs`, `Cleric.prefab` (campo `fireJumpPrefab`), `AutoPlayRules.cs`
(+ teste) se precisar de regra nova.

**Interfaces:**
- `private int ExplodeMarks(float seconds, bool fromUltimate)` — `CollectMarked(Penance)` filtrando
  `EnemyController.IsOnScreen` e vivos; para cada um: `EnemyMarkDisplay.Clear(e, Penance)` **e depois**
  `ApplyStatusEffect(WordOfPain, seconds, tick)` (tick = o da Oração de hoje; no Shift sem as cartas de Ultimate:
  `stats.damage × 0.5 × CentralDamageMultiplier`). Cura `MarkHealPercent(n, MarkHealCap(Cards.Sum(None, MarkHeal)))`
  % da vida máxima (`StatSource.Skill(1)` no Shift, `Skill(2)` na Ultimate). Retorna `n`.
- Shift (Penance): mesma animação/efeito da Reza; na **1ª** onda do `ClericShiftEffect` chama
  `ExplodeMarks(ShiftExplodeSeconds, false)` e ignora as outras 3 (Benediction segue com `ApplyHealWave` normal).
- Ultimate (Penance) pelo clone e no fallback do herói: `CastPrayerAt` vira: marca **todos os vivos na tela**
  (`Set Penance`) e chama `ExplodeMarks(PrayerDuration, true)` — `PrayerDuration` já usa `cleric_prayer_duration`.
  Sem fogo extra na Ultimate. A Benediction ainda chama a Oração antiga até a Task 5.
- Primário (Penance): `LaunchProjectiles` passa `fireJumpPrefab` e `FireJumps(Cards.Sum(None, FireJumps))`.
- `ApplySpecialization`: `ClericFireJump.ClearAll()` + `EnemyMarkDisplay.ClearAllPenance()`; também em
  `OnHeroDeath`/`OnDisable`.
- Auto Play: `AutoPlayWantsShift` (Penance) = `ClericWantsHeal(vida)` **ou** ≥ 3 marcados na tela
  (`AutoPlayRules.JudgmentWantsShift(int markedOnScreen, float healthFraction)` + teste).

- [ ] **Step 1:** teste (vermelho) `JudgmentWantsShift(3,1)=true`, `(2,1)=false`, `(0,0.3)=true`.
- [ ] **Step 2:** implementar; prefab por eval (`fireJumpPrefab`); `rc.sh`; filtro de testes verde.
- [ ] **Step 3:** commit `feat(cleric): Julgamento — fogo marca, Reza e Oração explodem as marcas`.

### Task 4: Benediction — órbita, contato e ataque dos orbes

**Arquivos:** criar `Assets/Scripts/Player/ClericOrbs.cs` e preencher `ClericOrb.cs`; `Cleric.cs`; `Cleric.prefab`
(campo `orbPrefab`, lista `walkableAttackStates` + `AttackBenediction`); `Cleric.controller` por eval (estados
`AttackBenediction` e `AttackBenediction_Walk`, FreeformDirectional2D em `DiagonalAimX/Y` com os 4
`attack_benediction_*`, mesma velocidade/transições do `Attack`/`Attack_Walk`, trigger novo
`AttackBenedictionTrigger`; dump antes/depois, sem linha em branco).

**Interfaces:**
- `ClericOrbs` (componente criado em runtime no Cleric): `void SetActive(bool on)`; `void SetCount(int n)` (só
  refaz quando nenhum orbe está fora); `bool Launch(List<EnemyController> targets, float damage, System.Action
  onAllBack)` — 1 orbe por alvo (os demais seguem girando); `int Out`; `void ClearAll()`. Órbita: ângulo base +=
  `OrbAngularSpeed × dt`; posição = centro do Cleric + raio (`OrbitRadius × Cards.Get(None, OrbitRadius)`) ×
  (cos, sin) de `OrbSlotAngle`. Contato: cada orbe **em órbita** faz `OverlapCircle` e acerta com dano
  `EffectsBaseDamage × Cards.Get(Primary, OrbDamage)`, respeitando `OrbCanContactHit` por monstro (dicionário
  compartilhado pelos orbes).
- `ClericOrb`: estados Orbit / Seek / Return. Seek: persegue o alvo a `OrbSeekSpeed × ProjectileSpeed das cartas`;
  ao chegar (`OrbCatchRadius` + raio do alvo) acerta 1 vez (`HeroDamage.Direct`, ability Primary; das cartas de
  projétil os orbes só usam quantidade e velocidade — Divisão/Ricochete não se aplicam) e vira Return; alvo morto ou `OrbSeekTimeout` → Return. Return: volta para o seu lugar na
  órbita a `OrbReturnSpeed`; chegou → Orbit e avisa o grupo. Orbe "solto" (do clone): volta para o clone e se destrói
  na chegada.
- `Cleric.cs` (Benediction): `PrimaryAttack` toca `AttackBenedictionTrigger`; `AnimationProjectileLaunchEvent` chama
  `orbs.Launch(pendingTargets, ...)`; `AnimationProjectileEndEvent` libera o movimento (`isAttacking=false`) mas
  `isAttackResolving` só vira false no `onAllBack` (o cooldown começa quando o último volta). Troca de spec: Julgamento
  `SetActive(false)` + `ClearAll`; Benediction `SetActive(true)` + `SetCount(OrbCount(...))`. Cartas que mudam a
  quantidade → `SetCount` no próximo frame em que não há orbe fora.
- Clone (carta) na Benediction: `CloneAttack` solta orbes soltos do clone, voltando para ele, com
  `clone.BeginWaitForReturn()` e `EndWaitForReturn("AttackEndTrigger")` (o `Clone_Cleric.controller` não tem esse
  parâmetro → cai no `AnimationAttackEndEvent`, que é o esperado). O clipe do clone continua o de hoje (Ruling: o
  cajado com fogo no clone é aceito até haver arte).

- [ ] **Step 1:** eval em preview scene (vermelho): Cleric de teste + órbita de 3 → posições a 1,5 do centro com
  120° entre si; monstro parado encostado leva 3 acertos em ~1,1 s (não 6); `Launch` com 2 alvos → 2 saem, 1 gira;
  alvo destruído no meio → orbe volta; `onAllBack` chamado 1×.
- [ ] **Step 2:** implementar; controller e prefab por eval (backup + diff); `rc.sh`.
- [ ] **Step 3:** eval verde; commit `feat(cleric): orbes da Benediction (órbita, contato e ataque)`.

### Task 5: Benediction — Santuário (Ultimate pelo clone)

**Arquivos:** `ClericSanctuary.cs` (preencher), `Cleric.cs`, `Cleric.prefab` (campo `sanctuaryPrefab`).

**Interfaces:**
- `ClericSanctuary.Begin(System.Action onHit)`; `AnimationSanctuaryHitEvent` → `onHit` 1×;
  `AnimationSanctuaryEndEvent` → `Destroy`. `static void ClearAll()`.
- `Cleric.cs` (Benediction): `CloneUltimate` e o fallback do herói instanciam **um** Santuário no pivô do clone/herói;
  no `onHit`: `HeroDamage.Direct` em todos os vivos com `IsOnScreen`, dano = `stats.damage × UltimateDamageMultiplier ×
  CentralDamageMultiplier × Cards.Get(Ultimate, Damage) × SanctuaryDamageMultiplier`, ability Ultimate; cura
  `SanctuaryHealPercent(Cards.Sum(None, SanctuaryHeal))`% da vida máxima (`StatSource.Skill(2)`). Sem paralisia.
  `UltimateCloneIsArea` continua; `UltimateCloneAreaRadius` na Benediction pode ser `AutoPlayRules.UltCrowdRadius`.

- [ ] **Step 1:** eval em preview scene (vermelho): `Begin` + disparar os 2 eventos → `onHit` 1×, objeto destruído.
- [ ] **Step 2:** implementar; prefab por eval; `rc.sh`.
- [ ] **Step 3:** commit `feat(cleric): Santuário da Benediction`.

### Task 6: Cartas, etiquetas, textos e tooltips

**Arquivo:** eval `.superpowers/tools/evals/cleric-rework-assets.cs` (molde `rogue-rework-assets.cs`) + eval de
checagem `cleric-cards-check.cs` (molde `rogue-cards-check.cs`).

**Specs:** `cleric_penance`: `displayName` "Judgment", tags 3, descrição e habilidades novas; pt-BR
`spec.cleric_penance.name` "Julgamento". `cleric_benediction`: tags 66, textos de orbes/Santuário.
Habilidades — Julgamento: Holy Bolt / Raio Sagrado (acende o fogo que pula e marca), Judgment Prayer / Reza do
Julgamento (explode as marcas, cura por estouro), Judgment / Julgamento (marca a tela e explode). Benediction:
Divine Orbs / Orbes Divinos, Pray / Reza (igual), Sanctuary / Santuário.

**Cartas** (pasta `Assets/Settings/Cards/Upgrades/Cleric/`; Julgamento = `requiredTags Dot` (1); Benediction =
`requiredTags Heal` (64); ambas = sem etiqueta):

| Id | Mudança | Spec |
|---|---|---|
| `cleric_cooldown`, `cleric_projectiles`, `cleric_projectile_speed`, `cleric_range`, `cleric_shift_*`, `cleric_prayer_damage` | textos neutros ("Holy Bolt / orbs"), valores iguais | ambas |
| `cleric_prayer_duration` | req Dot | Julgamento |
| `cleric_prayer_area` | vira **Wide Orbit / Órbita Larga**: None, `OrbitRadius`, 0,15 × 5, req Heal | Benediction |
| `cleric_fire_duration`, `cleric_ult_cost_penance` | req Dot (como hoje) | Julgamento |
| `cleric_regen`, `cleric_ult_cost_benediction` | req Heal (como hoje) | Benediction |
| `cleric_fire_jumps` (nova) | Spreading Fire / Fogo Alastrante: None, `FireJumps`, 1 × 3 | Julgamento |
| `cleric_mark_heal` (nova) | Merciful Judgment / Julgamento Piedoso: None, `MarkHeal`, 1 × 2 (+5% de teto) | Julgamento |
| `cleric_orb_damage` (nova) | Radiant Orbs / Orbes Radiantes: Primary, `OrbDamage`, 1,2 × 5 | Benediction |
| `cleric_sanctuary_heal` (nova) | Blessed Ground / Solo Sagrado: None, `SanctuaryHeal`, 1 × 2 (+5%) | Benediction |

- Ícones das cartas novas: os do Cleric em `Assets/Sprites/UI/UI_On_Game/Heros_Skills/Cleric/` (ataque/Ultimate de
  cada uma; escolher pelo nome e registrar).
- Badlands `badlands_cleric_*`: Penance → req Dot e textos sem "Prayer area"/Fogo da Oração; Benediction → req Heal,
  bônus de Área da Ultimate vira `OrbitRadius` ou dano (Ruling).
- Planilha: `L10nContentSync.Run()` + `L10nSpreadsheet.Export()`.

- [ ] **Step 1:** checagem (vermelho): Julgamento não oferece carta com req Heal nem `cleric_orb_*`/`sanctuary`/
  `prayer_area`; Benediction não oferece `fire_*`/`mark_*`/`prayer_duration`/`ult_cost_penance`; nenhum texto do
  Cleric com "Prayer Size"/"Tamanho da Oração"; `testAlwaysOfferCards` vazio; tags 3 e 66.
- [ ] **Step 2:** eval de assets. **Step 3:** checagem verde; `rc.sh` limpo.
- [ ] **Step 4:** commit `feat(cleric): cartas, textos e tooltips do rework`.

### Task 7: Teste em jogo + suíte

- [ ] **Step 1:** eval em Play pelo menu (molde `rogue-rework.cs`), Julgamento: raio → fogo pula (≥ 2 marcados depois
  de 3 s), Shift → marcas na tela somem, Word of Pain ativo nelas, nenhuma com marca **e** Word of Pain no mesmo frame,
  cura ≤ 10%; Ultimate pelo clone → todos os vivos na tela com Word of Pain, 0 marcas; troca de spec → 0 fogos, 0
  marcas.
- [ ] **Step 2:** Benediction: 3 orbes girando; contato dá dano; ataque → orbes saem e voltam, `AttackBenediction`
  toca, resolvendo=false depois do último; Ultimate → 1 Santuário, todos na tela perdem vida, Cleric cura ~10%;
  morte/troca com orbe fora → nada travado.
- [ ] **Step 3:** clone da carta nas duas specs: ataca e fecha a ação; Ultimate com barra cheia.
- [ ] **Step 4:** `edittests.sh` → verde (baseline 1230 + novos; 3 BagTests conhecidos). Save real intacto (`cmp`).
- [ ] **Step 5:** commit do que faltar; avisar o usuário "testa aí" com a lista de clipes/estados envolvidos.
