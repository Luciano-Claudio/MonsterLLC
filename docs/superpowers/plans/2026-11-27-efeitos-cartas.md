# Efeitos visuais das cartas — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** As cartas aparecem na tela: 2 itens novos (Cinder Halo, Frostbite Charm), 8 cartas com efeito só visual e 5 atributos reformulados, reaproveitando clipes e sprites que já existem.

**Architecture:** Uma camada de efeitos (`CardVfx`) toca prefabs de efeito curtos pela fila de objetos já existente (`HeroProjectilePool`) e os devolve sozinhos no fim (`TimedRelease`). Efeitos contínuos (chamas orbitando, chuva de raios) são componentes próprios sem collider; acerto sempre por consulta de distância. Marcas acima do monstro (Gold, Trophy) ficam num filho criado em tempo de execução (`EnemyMarkDisplay`), separado do filho `Status`. Os números novos ficam em `RunSettings`.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode (`Assets/Tests/EditMode`), evals de Editor (`.superpowers/tools/eval.sh`).

**Spec:** `docs/superpowers/specs/2026-11-27-efeitos-cartas-design.md`

## Global Constraints

- Branch nova `efeitos-cartas` a partir da `main`.
- Toda prosa ao usuário em pt-BR; texto de carta no jogo em inglês.
- Efeito que só enfeita **não tem collider**; acerto em monstro é por consulta (`Physics2D.OverlapCircle` com buffer reaproveitado), nunca trigger.
- Marcas (Gold, Trophy) ficam **fora** do filho `Status` do monstro; nunca usar `StatusEffectController` para elas.
- Animação de cura de verdade (oração do Cleric) só quando o herói realmente cura.
- Valores novos são `// 🔢` em `RunSettings` e no asset `Assets/Resources/RunSettings.asset`.
- `CardStat` só cresce **no fim** do enum (valores serializados como número).
- Prefabs, assets e clipes são criados/alterados **só pela API da Unity** (eval), com `git diff` antes e depois; YAML gerado sem linhas em branco; fileIDs nunca por max+1.
- Evals limpam tudo (OnDisable, DestroyImmediate, estáticos zerados — domain reload desligado).
- Testar no Play sempre começando pelo `Main_Menu`; não rodar Play no Editor do usuário sem pedir.
- Commits só com caminhos explícitos; terminam com `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push só depois de confirmar com o usuário.
- Fora de escopo: Gravebound Plate, Stormstep Boots, raízes, fumaça, folhas; os outros 7 heróis; som.

## Review Focus

1. **Efeitos durante a pausa** (menu, tela de cartas): chamas, raios e marcas não podem dar dano/stun com o jogo pausado (`GameplayGate.IsActive`), e as animações dos efeitos não podem "terminar" sozinhas e sumir no meio da pausa de um jeito que deixe objeto preso. → teste na Task 4 e Task 9.
2. **Monstro morre com marca/efeito preso nele:** a marca e efeitos filhos voltam para a fila quando o monstro morre ou é reaproveitado; um monstro novo nunca nasce marcado. → teste na Task 6.
3. **Muitos efeitos ao mesmo tempo** (Echo Fang + Shattered Fortune com 300 monstros): sem criação de objeto depois do aquecimento e sem lixo por quadro. → medição na Task 10.
4. **Fim da run / troca de cena:** filas estáticas com objetos destruídos não quebram a próxima run (domain reload desligado). → teste na Task 1.
5. **Boss imune ou já incapacitado:** congelar/stunar um boss usa metade do tempo (Frostbite) e não acumula indefinidamente com Stun do Spirit Link. → teste na Task 5 e Task 9.

---

### Task 1: Camada de efeitos (`CardVfx` + `TimedRelease`)

**Files:**
- Create: `Assets/Scripts/Player/Cards/CardVfx.cs`, `Assets/Scripts/Player/Cards/TimedRelease.cs`
- Modify: `Assets/Scripts/Core/Run/RunSettings.cs` (cabeçalho `[Header("Efeitos das cartas")]` com as referências de prefab da Task 2)
- Test: `.superpowers/evals-tmp/vfx_core.cs`

**Interfaces:**
- Produces:
  - `public static GameObject CardVfx.Play(GameObject prefab, Vector3 position, Transform follow = null, float lifetime = 0f)` — pega da `HeroProjectilePool`; `lifetime <= 0` = duração do 1º clipe do Animator; `follow != null` = vira filho dele (posição local zero).
  - `public static void CardVfx.Stop(GameObject effect)` — devolve na hora.
  - `TimedRelease` (MonoBehaviour, `IPooledProjectile`): `public void Arm(float seconds)`; conta só com `GameplayGate.IsActive`; no fim chama `HeroProjectilePool.Release`. `ResetForReuse` zera o tempo.

- [ ] **Step 1:** Eval `vfx_core.cs`: com um prefab de teste (SpriteRenderer + Animator), `Play` 3x → 3 ativos; simular o tempo do `TimedRelease` além do `lifetime` → 0 ativos e 3 guardados; `Play` de novo → nenhum objeto novo criado; `Play(..., follow: x)` → `parent == x`; com `GameplayGate` inativo o tempo não corre; `HeroProjectilePool.Clear()` + destruir os objetos + `Play` → cria sem exceção.
- [ ] **Step 2:** Rodar; esperado FAIL (tipos não existem).
- [ ] **Step 3:** Implementar `CardVfx` e `TimedRelease` conforme as interfaces.
- [ ] **Step 4:** Rodar eval; esperado PASS. Rodar `.superpowers/tools/edittests.sh`; esperado 389 passados + 3 BagTests conhecidos.
- [ ] **Step 5:** Commit `feat(efeitos): CardVfx toca efeitos pela fila e devolve sozinho`.

### Task 2: Prefabs de efeito

**Files:**
- Create (pela API): pasta `Assets/Prefabs/Effects/Cards/` com os prefabs abaixo; clipes novos em `Assets/Animation/Effects/Cards/`.
- Modify: `Assets/Resources/RunSettings.asset` (ligar cada prefab no campo da Task 1).
- Test: `.superpowers/evals-tmp/vfx_prefabs.cs`

Cada prefab: SpriteRenderer (sorting layer `Foreground`, igual ao `Thornwake_Spike`) + Animator com controller de 1 estado, **sem collider**.

| Campo em RunSettings | Prefab | Clipe |
|---|---|---|
| `vfxDotExplosion` | `Vfx_DotExplosion` | `Assets/Animation/Heros/Rogue/Bomb/bomb_explode.anim` |
| `vfxEchoSlash` | `Vfx_EchoSlash` | `Assets/Animation/Heros/Assassin/Projectile/ThousandBlades/effect.anim` |
| `vfxCritImpact` | `Vfx_CritImpact` | `Assets/Animation/Heros/Gunslinger/Impact/impact.anim` |
| `vfxExecuteRay` | `Vfx_ExecuteRay` | `Assets/Animation/Bosses/Floor10/DivineRayStrike/ray_land.anim` |
| `vfxHealGlow` | `Vfx_HealGlow` | `Assets/Animation/Heros/Cleric/Shift/HealStatusCleric.anim` |
| `vfxEmberBurst` | `Vfx_EmberBurst` | `Assets/Animation/Heros/Mage/Ultimate/Projectile/Explosion.anim` |
| `vfxSoulDrop` | `Vfx_SoulDrop` | **novo** `SoulDrop.anim` de `Heros/Blood_Mage/Shift/Floating_Blood.png`, 12 fps, loop |
| `vfxShockwave` | `Vfx_Shockwave` | **novo** `Shockwave.anim` de `Bosses/Floor6/Ancient_Danger_Leader/Attack_Impact.png`, 12 fps |
| `vfxStatusClip` | `Vfx_StatusClip` | `Assets/Animation/Status/Status.controller` inteiro (o código escolhe o estado: `Fire`, `Shock`, `Heal`, `Ice`) |

- [ ] **Step 1:** Eval `vfx_prefabs.cs`: para cada campo da tabela, o prefab existe, tem Animator com clipe, **não tem nenhum `Collider2D`**, e o comprimento do clipe é > 0; `Vfx_StatusClip` tem os estados `Fire`, `Shock`, `Heal`, `Ice`.
- [ ] **Step 2:** Rodar; esperado FAIL.
- [ ] **Step 3:** Criar clipes e prefabs pela API (eval de criação em `.superpowers/evals-tmp/make_vfx.cs`); conferir `git diff` dos assets; ligar no `RunSettings.asset`. Se um clipe da tabela não existir no caminho, procurar o precedente mais próximo com `find Assets/Animation -name "*.anim"` e registrar a troca no ledger.
- [ ] **Step 4:** Rodar eval; esperado PASS.
- [ ] **Step 5:** Commit `feat(efeitos): prefabs de efeito das cartas (sem collider)`.

### Task 3: Efeitos contínuos — `OrbitingEffects` e `EffectRain`

**Files:**
- Create: `Assets/Scripts/Player/Cards/OrbitingEffects.cs`, `Assets/Scripts/Player/Cards/EffectRain.cs`
- Test: `.superpowers/evals-tmp/vfx_orbit_rain.cs`

**Interfaces:**
- Produces:
  - `OrbitingEffects` (MonoBehaviour no herói, criado sob demanda): `public void SetCount(int count)`; `public IReadOnlyList<Transform> Flames`; cada chama = `Vfx_StatusClip` no estado `Fire`, raio sorteado `[orbitMinRadius, orbitMaxRadius]` = **2..9**, velocidade sorteada **-3..3 rad/s**, ângulo inicial sorteado; gira só com `GameplayGate.IsActive`; `SetCount(0)` devolve todas.
  - `public static void EffectRain.Strike(Vector3 center, int count, float minRadius, float maxRadius, System.Action<Vector3> onLand)` — toca `Vfx_StatusClip` no estado `Shock` em `count` pontos sorteados no anel e chama `onLand(ponto)` para cada um.

- [ ] **Step 1:** Eval: `SetCount(5)` → 5 chamas, todas com distância ao herói entre 2 e 9, nenhuma com Collider2D; após `SetCount(3)` → 3 ativas e 2 de volta na fila; posição muda depois de simular 0,5 s; com `GameplayGate` inativo não muda. `EffectRain.Strike(c, 8, 2, 7, cb)` → `cb` chamado 8 vezes, cada ponto a distância entre 2 e 7 de `c`.
- [ ] **Step 2:** Rodar; FAIL.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** Rodar; PASS.
- [ ] **Step 5:** Commit `feat(efeitos): chamas orbitando e chuva de raios (sem collider)`.

### Task 4: Cinder Halo (substitui o Ironroot Core)

**Files:**
- Modify: `Assets/Scripts/Core/Cards/CardDefinition.cs` (acrescentar `CinderHalo` no **fim** do `CardStat`), `Assets/Scripts/Player/Cards/HeroStateCardEffects.cs`, `Assets/Scripts/Core/Run/RunSettings.cs`
- Modify (pela API): `Assets/Settings/Cards/Items/item_ironroot_core.asset` → `id: item_cinder_halo`, `title: Cinder Halo`, `stat: CinderHalo`, `valuePerLevel: 1`, `maxLevel: 5`, `requiredTags: 0`; mantém `healthPerLevel`. Renomear o asset para `item_cinder_halo.asset` com `AssetDatabase.RenameAsset` (mantém o GUID). Ícone: o atual até o usuário trocar.
- Description (exata): `Flames orbit around you. Enemies they touch catch Fire, burning for {0} of your damage per second\n+{1} max HP` — `{0}` mostra `cinderBurnDamagePerSecondFactor` em %.
- Create: `Assets/Tests/EditMode/CinderHaloRulesTests.cs`
- Test: `.superpowers/evals-tmp/cinder_halo.cs`

**Interfaces:**
- Consumes: `OrbitingEffects` (Task 3).
- Produces: `public static int CinderHaloRules.FlameCount(int level)` → níveis 1..5 = **3, 5, 7, 9, 12**; 0 → 0; acima de 5 → 12.

Valores em `RunSettings`: `cinderBurnDamagePerSecondFactor = 0.5` (dps = `HeroController.Instance.EffectsBaseDamage` × fator), `cinderBurnDuration = 3`, `cinderTouchRadius = 0.5`, `cinderReapplyInterval = 0.5` (mesma chama, mesmo monstro).

- [ ] **Step 1:** EditMode `CinderHaloRulesTests`: `FlameCount(0)==0`, `(1)==3`, `(2)==5`, `(3)==7`, `(4)==9`, `(5)==12`, `(6)==12`.
- [ ] **Step 2:** Eval `cinder_halo.cs`: Barbarian sem especialização recebe a carta pelo `HeroCards.Grant` → `OrbitingEffects` com 3 chamas; nível 5 → 12; monstro colocado em cima de uma chama → depois de um tick tem `StatusEffectType.Fire` com dps = dano×0,5; com `GameplayGate` inativo não aplica; o mesmo monstro não recebe de novo da mesma chama antes de 0,5 s; perder a carta (reset da run) → 0 chamas; a carta aparece no sorteio para o Barbarian sem a especialização de DoT.
- [ ] **Step 3:** Rodar ambos; FAIL.
- [ ] **Step 4:** Implementar: `HeroStateCardEffects.Update` sincroniza `OrbitingEffects.SetCount(FlameCount(nível))`; a cada quadro ativo, cada chama faz `OverlapCircle(cinderTouchRadius)` com buffer estático e aplica Fire nos `EnemyController` vivos, respeitando o intervalo por par (chama, monstro). Editar o asset pela API.
- [ ] **Step 5:** Rodar; PASS. Suíte EditMode verde (+ os testes novos).
- [ ] **Step 6:** Commit `feat(cartas): Cinder Halo — chamas orbitando que incendeiam (substitui Ironroot Core)`.

### Task 5: Frostbite Charm (item novo, 31º)

**Files:**
- Modify: `CardDefinition.cs` (`Frostbite` no fim do `CardStat`), `Assets/Scripts/Player/Cards/HitCardEffects.cs`, `Assets/Scripts/Enemies/EnemyController.cs:675` (incapacitado também com `Ice`), `Assets/Scripts/Core/StatusEffectController.cs:262-280` (prioridade visual: WordOfPain > Stun > **Ice** > resto), `RunSettings.cs`
- Create (pela API): `Assets/Settings/Cards/Items/item_frostbite_charm.asset` — `id: item_frostbite_charm`, `title: Frostbite Charm`, `kind: Item`, `stat: Frostbite`, `valuePerLevel: 0.02`, `baseValue: 0.02`, `maxLevel: 5`, `healthPerLevel` igual aos outros itens, `requiredTags: 0`, ícone vazio (usuário desenha). Description: `Direct hits have {0} chance to freeze the enemy for 1s (bosses: 0.5s)\n+{1} max HP`. Entra no catálogo (`CardCatalog`).
- Test: `.superpowers/evals-tmp/frostbite.cs`

Valores: chance por nível = `0.02 + 0.02×nível` → **4/6/8/10/12%**; `frostDuration = 1`, `frostBossFactor = 0.5`.

- [ ] **Step 1:** Eval: com chance forçada a 100% (`Random` substituído pelo valor da carta 1.0 no teste), um acerto direto aplica `Ice` por 1 s num monstro comum e 0,5 s num boss; monstro com Ice fica `IsIncapacitated` para o `EnemyController` (não anda/ataca); o ícone mostrado é Ice quando há Fire + Ice, e Stun quando há Stun + Ice; o herói com Ice continua só lento (comportamento do `HeroController:803` intacto); a carta está no `CardCatalog` e no sorteio de item; com 0 chance nunca congela.
- [ ] **Step 2:** Rodar; FAIL.
- [ ] **Step 3:** Implementar no `HitCardEffects.HandleHit` (só acerto direto, nunca eco: `!CardRunState.InEcho`); criar o asset pela API.
- [ ] **Step 4:** Rodar; PASS. Suíte verde.
- [ ] **Step 5:** Commit `feat(cartas): Frostbite Charm — acertos congelam (status Ice)`.

### Task 6: Área de marcas acima do monstro (`EnemyMarkDisplay`)

**Files:**
- Create: `Assets/Scripts/Enemies/EnemyMarkDisplay.cs`
- Modify: `EnemyController.cs` (limpar marcas na morte e ao reaproveitar/spawnar)
- Test: `.superpowers/evals-tmp/marks.cs`

**Interfaces:**
- Produces: `public enum EnemyMark { Gold, Trophy }`; `public static void EnemyMarkDisplay.Set(EnemyController enemy, EnemyMark mark, float seconds)` (`seconds <= 0` = até morrer); `public static bool EnemyMarkDisplay.Has(EnemyController enemy, EnemyMark mark)`; `public static void EnemyMarkDisplay.ClearAll(EnemyController enemy)`.
- Comportamento: cria sob demanda um filho `Marks` posicionado **acima do filho `Status`** (offset Y = `markOffsetY = 0.6` em RunSettings); mostra no máximo 1 marca, **Gold vence Trophy**; Gold = `Assets/Animation/Status/Status_Gold.controller` em loop; Trophy = sprite parado do 1º quadro do clipe `WordOfPain` de `Status.controller`; o tempo só corre com `GameplayGate.IsActive`. Nenhum prefab de monstro é editado.

- [ ] **Step 1:** Eval: `Set(e, Gold, 0)` → filho `Marks` existe acima do `Status`, Animator tocando, status do monstro inalterado (Fire aplicado continua mostrando Fire no `Status`); `Set(e, Trophy, 10)` com Gold ativo → continua mostrando Gold, `Has(e, Trophy)==true`; Trophy sozinho → sprite parado sem Animator rodando; após 10 s simulados Trophy some; monstro morre → `ClearAll`, nada visível; mesmo objeto reaproveitado nasce sem marca.
- [ ] **Step 2:** FAIL. **Step 3:** Implementar. **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(efeitos): área de marcas acima do monstro (Gold/Trophy), separada dos status`.

### Task 7: Cartas só visuais

**Files:**
- Modify: `DotCardEffects.cs` (Affliction Heart, Plague Herald), `HitCardEffects.cs` (Echo Fang, Shattered Fortune, Crimson Pact, Reaper's Feast, Soul Furnace via kill), `HeroDamage.cs` ou `HitCardEffects.cs` (Executioner's Mark), `HeroStateCardEffects.cs` (Wellspring Chalice), `HeroController.cs:1193-1201` (Last Ember), regen do `HeroController.cs:1343` (Everliving Heart)
- Test: `.superpowers/evals-tmp/visual_cards.cs`

| Carta | Gatilho (código atual) | Efeito |
|---|---|---|
| Affliction Heart | `DotCardEffects.HandleDotTick`, quando explode | `vfxDotExplosion` na posição do monstro |
| Echo Fang | `HitCardEffects.Echo` vindo do Echo Fang | `vfxEchoSlash` no alvo |
| Shattered Fortune | `Echo` vindo do `CritSecondImpact` | `vfxCritImpact` no alvo |
| Executioner's Mark | acerto direto com bônus de execução aplicado (alvo < 30%) | `vfxExecuteRay` no alvo, no máximo 1 por monstro a cada `executeVfxInterval = 1` s |
| Everliving Heart, Reaper's Feast, Wellspring Chalice, Crimson Pact | cura realmente aplicada (> 0) | `vfxHealGlow` seguindo o herói, no máximo 1 a cada `healGlowMinInterval = 2` s (compartilhado) |
| Last Ember | quando salva o herói | `vfxEmberBurst` no herói |
| Plague Herald | cada `ApplyStatusEffect` do espalhamento | `Vfx_StatusClip` no estado do DoT espalhado, no vizinho, por 0,5 s |
| Soul Furnace | abate com a carta | `vfxSoulDrop` do monstro até o herói (voa em 0,4 s e some) |

Sem mudar nenhum número das cartas.

- [ ] **Step 1:** Eval: para cada linha, disparar o gatilho real (mesmo caminho das evals `family_a/family_b`) e contar efeitos ativos daquele prefab: 1 para cada; sem a carta, 0; cura de 0 não toca brilho; 2 curas em 1 s → 1 brilho; Echo Fang e Shattered Fortune tocam efeitos diferentes.
- [ ] **Step 2:** FAIL. **Step 3:** Implementar com `CardVfx.Play`. **Step 4:** PASS.
- [ ] **Step 5:** Rodar `family_a.cs` e `family_b.cs` (scratchpad da sessão; se não existirem mais, recriar a partir da memória das 87 cartas) → todas OK, números iguais aos de antes.
- [ ] **Step 6:** Commit `feat(efeitos): 8 cartas ganham efeito visual (sem mudar números)`.

### Task 8: Adrenaline Rush e Golden Momentum

**Files:**
- Modify: `HeroStateCardEffects.cs:113-117` e `:158-166`, `EnemyController.cs` (`DropXpGems`: moeda garantida se marcado Gold), `RunSettings.cs` + asset, descrições pelas API.
- Test: `.superpowers/evals-tmp/adrenaline_golden.cs`

Valores: Adrenaline — `adrenalineBonus = 0.40`, `adrenalineDuration = 4`, `adrenalineCooldown = 20`, `adrenalineShockRadius = 3`, `adrenalineStunDuration = 1.5`, empurrão com a força de knockback padrão do herói. Golden Momentum — mantém velocidade; `goldenPulseEvery = 50` coletas (conta **1 por coleta** em `HandleXpCollected`/`HandleLootCollected`, nunca o valor em gold; contador em `CardRunState.GoldenPickups`, zerado no reset da run), `goldenPulseRadius = 6`, `goldenPulseMaxTargets = 10`.

Descriptions:
- Adrenaline Rush: `When your HP drops below 25%, release a shockwave that pushes and stuns nearby enemies for 1.5s, and gain +40% movement speed for 4s (20s cooldown)`
- Golden Momentum: `Picking up loot gives +20% movement speed for 2s. Every 50 pickups, a golden pulse marks up to 10 nearby enemies: marked enemies always drop a gold coin`

- [ ] **Step 1:** Eval: Adrenaline — vida cai abaixo de 25% → monstros a ≤3 têm Stun 1,5 s e foram empurrados para longe, `vfxShockwave` tocou, velocidade +40% por 4 s, segunda queda antes de 20 s não dispara. Golden — 49 coletas: nenhuma marca; 50ª: até 10 monstros a ≤6 marcados Gold (`EnemyMarkDisplay.Has`); monstro marcado morre → exatamente 1 moeda extra garantida além do sorteio normal; não marcado → só o sorteio normal.
- [ ] **Step 2:** FAIL. **Step 3:** Implementar. **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(cartas): Adrenaline Rush com onda de choque e Golden Momentum com marca de ouro`.

### Task 9: Trophy Hunter, Survivor's Legacy e Spirit Link

**Files:**
- Modify: `GameEvents.cs` (novo `OnMiniBossKilled` / `MiniBossKilled()`), `EnemyController.cs` (dispara na morte se `IsMiniBoss`; multiplicador de dano recebido enquanto marcado Trophy), `CardRunState.cs` (`MiniBossesKilled`, zerado no reset), `HeroDamage.cs:126` (conta bosses + mini-bosses), `HeroController.cs:1005-1012` (idem para Survivor), `HitCardEffects.HandleKill` (Survivor: +25% na hora ao matar boss), `HeroStateCardEffects.HandleShiftUsed` (Spirit Link), `StatusEffectController.cs` (`FlashStatus(StatusEffectType type, float duration, Color tint)` — tinge o `SpriteRenderer` do Status durante o flash e volta à cor original), assinante de `GameEvents.OnBossGroupSpawned` para marcar Trophy, `RunSettings.cs` + asset, descrições pela API.
- Test: `.superpowers/evals-tmp/boss_ult_attrs.cs`

Valores: `trophyCap = 1.0`, `trophyMarkDuration = 10`, `trophyMarkDamageTaken = 0.25` (multiplica **todo** dano recebido pelo boss marcado, inclusive DoT); `survivorCap` igual ao atual, `survivorBossKillEnergyPercent = 25`, flash Heal tingido de azul `survivorTint = (0.45, 0.7, 1, 1)` por `0.8` s; `spiritLinkEnergyPercent = 10`, `spiritLinkBolts = 8`, `spiritLinkMinRadius = 2`, `spiritLinkMaxRadius = 7`, `spiritLinkBoltRadius = 1`, `spiritLinkStunDuration = 0.3` (boss: metade).

Descriptions:
- Trophy Hunter: `Each boss or mini-boss you kill gives +5% damage against bosses (up to +100%). Every boss that appears is marked for 10s and takes +25% damage from everything`
- Survivor's Legacy: `Each boss or mini-boss you kill gives +5% Ultimate energy gain (up to +50%). Killing a boss instantly fills 25% of your Ultimate`
- Spirit Link: `Using Shift gives 10% Ultimate energy and calls lightning around you, briefly stunning enemies where it strikes`

- [ ] **Step 1:** Eval: Trophy — matar 1 boss e 1 mini-boss → bônus 10%; 30 → limitado a 100%; `BossGroupSpawned` → boss marcado Trophy por 10 s e toma ×1,25 de dano direto **e** de DoT; após 10 s, ×1. Survivor — mini-boss conta no fator; matar boss → energia +25% do máximo na hora e o `Status` do herói faz flash Heal **azul** que volta à cor original no fim; cura de verdade continua com o brilho normal. Spirit Link — Shift dá +10%; 8 raios a 2..7 do herói; monstro a ≤1 de um ponto atingido fica Stun 0,3 s (boss 0,15 s) e **não perde vida**; Stun do Spirit Link sobre um Stun maior não encurta o maior; com `GameplayGate` inativo, nada acontece.
- [ ] **Step 2:** FAIL. **Step 3:** Implementar. **Step 4:** PASS. Suíte verde.
- [ ] **Step 5:** Commit `feat(cartas): Trophy Hunter, Survivor's Legacy e Spirit Link reformulados com efeitos`.

### Task 10: Fechamento — medição, cartas e revisão

**Files:**
- Test: `.superpowers/evals-tmp/vfx_bench.cs`; evals `family_a.cs`, `family_b.cs`; suíte EditMode.

- [ ] **Step 1:** Bench (mesmo formato de `bench_after.cs`): 300 monstros, Cinder Halo nível 5 (12 chamas) + 200 efeitos de Echo/Shattered/Execute por segundo durante 5 s → custo por quadro do código das cartas, objetos criados depois do 1º segundo (esperado 0) e lixo por quadro no caminho quente (esperado 0 B, salvo o primeiro uso de cada prefab).
- [ ] **Step 2:** `family_a` + `family_b` + evals das Tasks 1–9 + suíte EditMode → tudo verde (BagTests conhecidos à parte).
- [ ] **Step 3:** Relatar ao usuário em termos das cartas (quais efeitos aparecem onde), com a lista de testes no Play a fazer a partir do `Main_Menu`; ícone do Frostbite Charm e do Cinder Halo são do usuário.
- [ ] **Step 4:** Revisão final da branch; perguntar ao usuário antes de merge/push.
