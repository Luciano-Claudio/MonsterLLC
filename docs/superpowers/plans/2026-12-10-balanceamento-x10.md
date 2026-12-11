# Balanceamento ×10 (modo fácil) — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** ×10 em dano e vida, proteção visível contra insta-kill (piscada + golpe único), novas regras de acúmulo, curas em % por segundo com teto, Divine God que mata em 1 golpe, e tabelas de monstros calculadas por simulação numérica.

**Arquitetura:** As regras novas são funções puras em `Assets/Scripts/Core` (testáveis no EditMode): `HitProtectionRules`, `HitVolley`, `HealRules` reescrito, `CardBonuses` ajustado e o modelo de simulação `BalanceModel`. O `HeroController` e as cartas só chamam essas regras. Os números finais (tabelas de monstros, bases dos heróis) saem do `BalanceModel` e entram nos assets por script de eval (SerializedObject), nunca editando YAML à mão.

**Tecnologia:** Unity 6000.3.8f1, C#, NUnit (EditMode). Helpers em `.superpowers/tools/`: `rc.sh` (recompilar), `edittest-filter.sh <Classe>`, `edittests.sh` (suíte toda), `play-from-menu.sh <eval> <saída> [maxSeg]`, evals em `.superpowers/tools/evals/`.

**Spec:** `docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md`

## Restrições globais

- Toda prosa (comentários novos, commits, textos) em pt-BR. Textos de jogo em EN + pt-BR pelo fluxo de localização (UiStrings/cartas → `Traducao/textos-ptbr.csv`).
- Valores de carta redondos, com tabela por nível: 0,5 / 0,8 / 1,2 / 1,6 / 2 (%/s) e 5 / 8 / 12 / 16 / 20 (%). Nada de 8,75%.
- Assets mudam pela API do Unity (SerializedObject em eval), nunca editando YAML à mão. Antes de salvar prefab: `git diff`, depois `AssetDatabase.ImportAsset(path, ForceUpdate)` e conferir.
- Nunca `git stash`. Commit com caminhos explícitos. Nunca incluir `Assets/Sprites/UI/Icons.png`(.meta) nem `Assets/TextMesh Pro/Fonts/Fonts/ChakraPetch*.asset`. Rodapé: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Nunca fazer push nem merge sem perguntar ao usuário.
- Evals: OnDisable antes de destruir, apagar SOs temporários, zerar estáticos, usar preview scene (domain reload OFF).
- Divine God ignora tudo: piscada, proteção de golpe único, escudo, redução, imunidades, Última Brasa, Ressurreição, Segunda Chance.
- Piscada: **0,4 s**. Proteção de golpe único: só com vida **100%**, corta o golpe em **90%** da vida máxima.
- Teto de cura contínua: **8% da vida máxima por segundo**.
- O ×10 vale só para dano e vida. XP, gold e tempos não mudam.

## Foco da revisão

1. **Mage e Paladin sobrescrevem `TakeDamage`.** A piscada e a proteção têm que valer neles também, e o Divine God tem que matar neles. Coberto na Tarefa 3 (eval com os 5 heróis ativos).
2. **Dano com `isDirectPlayerHit: false`** (DoT de status, totem do Orc Shaman, poças): atravessa a piscada e não começa uma. Coberto pelo teste `Dot_passes_through_blink_and_does_not_start_it` (Tarefa 1).
3. **Herói com vida cheia recebendo dois projéteis do mesmo disparo:** o primeiro é cortado em 90% e o segundo mata. Coberto por `Same_volley_ignores_its_own_blink` (Tarefa 1) e pelo eval da Tarefa 3.
4. **Vida máxima subindo durante a run** (carta de vida pega com vida cheia): o herói continua "com vida cheia"? A proteção usa `health >= max - 0,001`; `OnCardBonusesChanged` mantém a proporção. Coberto por `Full_health_check_tolerates_float_noise` (Tarefa 1).
5. **Regeneração de várias cartas ativas ao mesmo tempo** passando do teto de 8%/s: o excesso vai para "desperdiçada" no resumo. Coberto por `Continuous_heal_is_capped_at_8_percent` (Tarefa 4).

---

### Task 1: Regras de proteção (piscada, golpe único, disparo)

**Arquivos:**
- Criar: `Assets/Scripts/Core/Combat/HitProtectionRules.cs`
- Criar: `Assets/Scripts/Core/Combat/HitVolley.cs`
- Teste: `Assets/Tests/EditMode/HitProtectionRulesTests.cs`

**Interfaces:**
- Produz:
  - `HitProtectionRules.BlinkSeconds = 0.4f`
  - `HitProtectionRules.OneShotCap = 0.9f`
  - `bool HitProtectionRules.Blocks(bool isDirect, float blinkRemaining, int volleyId, int blinkVolleyId)`
  - `bool HitProtectionRules.StartsBlink(bool isDirect, float healthLost)`
  - `float HitProtectionRules.CapOneShot(float amount, float health, float maxHealth)`
  - `int HitVolley.NewId()`, `int HitVolley.Current`, `IDisposable HitVolley.Push(int id)`. Usa o mesmo padrão de `StatSource.Push`; 0 = sem disparo.

- [ ] **Passo 1: Escrever os testes que falham**

```csharp
[Test] public void Direct_hit_during_blink_is_blocked() => Assert.IsTrue(HitProtectionRules.Blocks(true, 0.2f, 0, 0));
[Test] public void Dot_passes_through_blink_and_does_not_start_it()
{ Assert.IsFalse(HitProtectionRules.Blocks(false, 0.2f, 0, 0)); Assert.IsFalse(HitProtectionRules.StartsBlink(false, 50f)); }
[Test] public void No_blink_no_block() => Assert.IsFalse(HitProtectionRules.Blocks(true, 0f, 0, 0));
[Test] public void Same_volley_ignores_its_own_blink() => Assert.IsFalse(HitProtectionRules.Blocks(true, 0.3f, 7, 7));
[Test] public void Other_volley_is_blocked() => Assert.IsTrue(HitProtectionRules.Blocks(true, 0.3f, 8, 7));
[Test] public void Shield_only_hit_does_not_start_blink() => Assert.IsFalse(HitProtectionRules.StartsBlink(true, 0f));
[Test] public void One_shot_at_full_health_is_cut_to_90_percent() => Assert.AreEqual(900f, HitProtectionRules.CapOneShot(5000f, 1000f, 1000f), 0.01f);
[Test] public void One_shot_below_full_health_is_not_cut() => Assert.AreEqual(5000f, HitProtectionRules.CapOneShot(5000f, 990f, 1000f), 0.01f);
[Test] public void Small_hit_at_full_health_is_unchanged() => Assert.AreEqual(100f, HitProtectionRules.CapOneShot(100f, 1000f, 1000f), 0.01f);
[Test] public void Full_health_check_tolerates_float_noise() => Assert.AreEqual(900f, HitProtectionRules.CapOneShot(5000f, 999.9995f, 1000f), 0.01f);
[Test] public void Volley_ids_are_unique_and_scoped()
{ int a = HitVolley.NewId(), b = HitVolley.NewId(); Assert.AreNotEqual(a, b); Assert.AreNotEqual(0, a);
  using (HitVolley.Push(a)) Assert.AreEqual(a, HitVolley.Current); Assert.AreEqual(0, HitVolley.Current); }
```

- [ ] **Passo 2: Rodar e ver falhar.** `bash .superpowers/tools/edittest-filter.sh HitProtectionRulesTests`. Esperado: erro de compilação (classes não existem).
- [ ] **Passo 3: Implementar as duas classes.** `CapOneShot` considera vida cheia quando `health >= maxHealth - 0.001f`.
- [ ] **Passo 4: Rodar e ver passar.** Mesmo comando. Esperado: 11/11 passam.
- [ ] **Passo 5: Commit.** `feat(proteção): regras da piscada, golpe único e disparo` com os 3 arquivos e os `.meta`.

### Task 2: Disparo nos projéteis dos monstros

**Arquivos:**
- Modificar: `Assets/Scripts/Enemies/EnemyProjectile.cs`, `RatPeopleThrowProjectile.cs` e `SpiderWebProjectile.cs`: guardam `HitVolley.Current` no lançamento e fazem `using (HitVolley.Push(volleyId))` em volta do `TakeDamage` no herói.
- Modificar: todo script de monstro que cria mais de 1 projétil na mesma chamada. Levantar com `grep -rn "Instantiate\|Spawn" Assets/Scripts/Enemies` cruzando com os 3 tipos acima e registrar a lista no ledger. Envolver o laço com `using (HitVolley.Push(HitVolley.NewId()))`.
- Teste: `Assets/Tests/EditMode/HitProtectionRulesTests.cs`. O teste puro já cobre a regra; a integração é verificada no eval da Tarefa 3.

**Interfaces:** consome `HitVolley` (Tarefa 1).

- [ ] **Passo 1: Implementar.** Projétil lançado fora de laço fica com `HitVolley.Current == 0`, ou seja, sem disparo e bloqueado normalmente pela piscada.
- [ ] **Passo 2: Recompilar.** `bash .superpowers/tools/rc.sh`. Esperado: 0 erros.
- [ ] **Passo 3: Commit.** `feat(proteção): projéteis do mesmo disparo levam o id do disparo`.

### Task 3: Herói — piscada, golpe único, Divine God

**Arquivos:**
- Modificar: `Assets/Scripts/Player/Heroes/HeroController.cs` (`TakeDamage`, de ~1509 em diante; Update; visual).
- Modificar: `Assets/Scripts/Enemies/DivineGodController.cs`, `DivineRayStrike.cs` e `EnemyContactDamage.cs` (marcam golpe divino).
- Modificar: `Assets/Scripts/Core/RunStats/StatSource.cs` (`Blink = "blink"`, `OneShotGuard = "oneshot"`) e `StatSourceNames.cs`, mais 2 `UiStrings` (`SummaryBlink` "Blink"/"Piscada", `SummaryOneShotGuard` "One-shot guard"/"Proteção de golpe único").
- Criar: `Assets/Scripts/Core/Combat/DivineStrike.cs`: `IDisposable DivineStrike.Push()`, `bool DivineStrike.Active`.
- Teste: `Assets/Tests/EditMode/HitProtectionRulesTests.cs` (`Divine_strike_scope`) e eval `.superpowers/tools/evals/hit-protection.cs`.

**Interfaces:**
- Consome: Tarefa 1 e `HitVolley.Current` (Tarefa 2).
- Produz: `public float BlinkRemaining { get; }` no `HeroController`.

Ordem dentro do `TakeDamage`:
1. `isDead`.
2. **Divine God:** se `DivineStrike.Active`, conta a vida inteira como `AddTaken(attacker, health)`, zera a vida e chama `OnDeath()`, sem passar por Ember, Ressurreição nem Segunda Chance.
3. Imunidades existentes.
4. **Piscada:** se `Blocks(...)`, faz `AddAvoided(StatSource.Blink, amount)` e retorna.
5. Reduções e escudo existentes.
6. **Golpe único:** `CapOneShot` só para `isDirectPlayerHit`; o corte vai para `AddAvoided(StatSource.OneShotGuard, …)`.
7. `ApplyDamage`.
8. Se `StartsBlink(isDirect, vidaPerdida)`, ajusta `BlinkRemaining = BlinkSeconds` e `blinkVolleyId = HitVolley.Current`.

O visual da piscada alterna o alpha dos `SpriteRenderer` do herói a ~15 Hz enquanto `BlinkRemaining > 0` e restaura o alpha no fim e no `OnDisable`, sem mexer no flash de dano existente (`TriggerDamageFlash`). Mage e Paladin chamam `base.TakeDamage`; conferir que nada antes disso pula a regra.

- [ ] **Passo 1: Teste puro.** `Divine_strike_scope`: `Active` é false fora do `using` e true dentro. Rodar e ver falhar.
- [ ] **Passo 2: Implementar `DivineStrike`, as mudanças no `TakeDamage`, o visual, os `StatSource` e os textos.** `DivineGodController.ExecuteAttackHit`, `DivineRayStrike` e o contato do Divine God (`EnemyContactDamage.Initialize(..., divine: true)`) envolvem o `TakeDamage` com `DivineStrike.Push()`.
- [ ] **Passo 3: Rodar o teste puro.** Esperado: passa.
- [ ] **Passo 4: Eval `hit-protection.cs`.** Roda pelo Main_Menu com `play-from-menu.sh`, para cada um dos 5 heróis ativos (Barbarian, Ranger, Mage, Druid, Rogue):
  - golpe direto de 5× a vida com vida cheia → sobra 10%;
  - golpe direto 0,1 s depois → bloqueado (a vida não muda);
  - DoT 0,1 s depois → tira vida;
  - 2 golpes com o mesmo `HitVolley` id e vida cheia → herói morre;
  - golpe dentro de `DivineStrike.Push()` com Last Ember ativo → morre;
  - depois de 0,5 s, golpe direto → tira vida.

  Esperado: todas as checagens `OK` e 0 warnings.
- [ ] **Passo 5: Commit.** `feat(proteção): piscada visível, golpe único e Divine God que mata em 1 golpe`.

### Task 4: Curas em % com teto

**Arquivos:**
- Modificar: `Assets/Scripts/Core/Combat/HealRules.cs`, reescrito.
- Modificar: `HeroController.cs` (`UpdateHpRegen`, `HealFromCard`), `HitCardEffects.cs` (Crimson Pact ~l.60, Reaper's Feast ~l.206), `PetController.cs` (~l.460, Vital Bond), `PetHitRules.cs` (sai `VitalBondHeal`), `HeroStateCardEffects.cs` (~l.384, Chalice), `RunSettings` (`meatHeal` vira `meatHealPercent = 0.10f`; `XpGemPool` usa `% da EffectiveMaxHealth`).
- Modificar: os perks antigos de cura (lifesteal do Mage, regeneração fora de combate do Ranger, `HpRegenPercentPerSecond` dos World Perks) e a cura do Shift do Barbarian passam a entrar no teto. O valor da cura do Shift do Barbarian **não muda**.
- Modificar assets: `item_everliving_heart`, `item_reapers_feast`, `item_crimson_pact`, `item_wellspring_chalice`, a carta Vital Bond e o upgrade de Regeneração da loja. Os valores vão para a tabela (via eval com SerializedObject), e as descrições EN + pt-BR passam a dizer "regenera X% da vida/s" e "ao matar/acertar/pet acertar: regenera X%/s por 3 s".
- Teste: `Assets/Tests/EditMode/HealRulesTests.cs`. Apagar os testes da regra antiga (fixa a cada 10) e escrever os novos.

**Interfaces:**
- Produz:
  - `float[] HealRules.RegenPercentByLevel = { 0, 0.005f, 0.008f, 0.012f, 0.016f, 0.02f }`
  - `float[] HealRules.ShopRegenPercentByLevel = { 0, 0.005f, 0.008f, 0.012f }`
  - `float[] HealRules.ChalicePercentByLevel = { 0, 0.05f, 0.08f, 0.12f, 0.16f, 0.20f }`
  - `HealRules.TriggerWindow = 3f`, `HealRules.ContinuousCapPerSecond = 0.08f`
  - `float HealRules.Window(float remaining, bool triggered, float dt)`: renova para 3 ao disparar e decrementa senão.
  - `float HealRules.ContinuousPercentPerSecond(int everliving, int shop, int reaperLvl, bool reaperOn, int crimsonLvl, bool crimsonOn, int vitalLvl, bool vitalOn, float otherPercent)`: soma, com teto.
  - O estado das janelas fica em `CardRunState.ReaperWindow`, `CrimsonWindow` e `VitalWindow`, zerados na run nova.

- [ ] **Passo 1: Escrever os testes que falham.**
  - `Everliving_level5_is_2_percent`: 0,02.
  - `Reaper_window_renews_not_stacks`: matar 10 vezes num quadro deixa a janela em 3 s e não em 30.
  - `Window_expires_after_3s`.
  - `Continuous_heal_is_capped_at_8_percent`: tudo no máximo mais 1,2% da loja dá 0,08.
  - `Inactive_trigger_cards_add_nothing`.
  - `Chalice_level3_is_12_percent`.
  - `Meat_heals_10_percent_of_max`: via função `HealRules.MeatHeal(max)`.
- [ ] **Passo 2: Rodar e ver falhar.** `edittest-filter.sh HealRulesTests`.
- [ ] **Passo 3: Implementar as regras e trocar os pontos de chamada.** A regeneração contínua cura a cada quadro, sem texto (`showFloatingText: false`), e mostra 1 texto acumulado a cada `hpRegenTextInterval` (2 s), igual hoje. O debuff de cura do mapa (`MapRun.Modifiers.healMultiplier`) continua valendo para as cartas e não para a loja. A Chalice continua com a recarga própria de 10 s.
- [ ] **Passo 4: Rodar e ver passar.** Depois rodar `HealRulesTests`, `ShiftHealRulesTests` e `CardRulesTests`.
- [ ] **Passo 5: Eval de assets.** Script em `.superpowers/tools/evals/heal-assets.cs` que grava os novos valores e descrições via SerializedObject. Conferir com `git diff` que só esses assets mudaram.
- [ ] **Passo 6: Commit.** `feat(curas): curas em % da vida por segundo com teto de 8%`.

### Task 5: Regras de acúmulo

**Arquivos:**
- Modificar: `Assets/Scripts/Core/Cards/CardBonuses.cs`, `HeroController.cs` (`DescribeMaxHealth`, redução no `TakeDamage`, `RecordSummedReduction`), `HeroDamageRules.cs` (`CritChance`), `HeroController.RollCritMultiplier`.
- Modificar asset: `Assets/Settings/Cards/Items/V0.1/item_deadeye_lens.asset`, com `valuePerLevel` de 0,05 para **0,12** (via eval).
- Teste: `Assets/Tests/EditMode/CardRulesTests.cs` (CardBonuses) e `HeroDamageRulesTests.cs`.

**Interfaces:**
- Produz:
  - `CardBonuses.Get(None, MaxHealth)` = Π(1 + vida de cada carta) × `healthMultiplier` × `PermanentBonuses.MaxHealthFactor`.
  - `HealthFactors` passa a listar **todas** as cartas de vida, cada uma com o próprio fator.
  - `Get(x, Cooldown)` = Π(1 − valor de cada carta da habilidade) × Π(1 − valor de cada carta geral) × permanente, **sem piso**. Sai `CooldownFloor`; `GetOwn` também vira produto.
  - `HeroDamageRules.CritChance` = `Mathf.Min(1f, base + cartas)`.
  - `float HeroDamageRules.ReductionFactor(IReadOnlyList<float> parts)` = Π(1 − parte), sem teto.
  - Sai o uso de `damageReductionCapPercent`.

- [ ] **Passo 1: Escrever os testes que falham.**
  - `Health_items_multiply_on_total`: 2 cartas de +10% dão 1,21.
  - `Health_example_from_user`: base 800 com +10% dá 880; depois +20% dá 1056.
  - `Cooldown_cards_multiply_remainder`: 2 × 15% dão 0,7225.
  - `Cooldown_has_no_floor`: 10 × 50% dão ≈ 0,00098.
  - `Crit_chance_caps_at_100`: base 0,05 + 1,2 dá 1.
  - `Reduction_multiplies_remainder`: 50% e 50% dão 0,25.
- [ ] **Passo 2: Rodar e ver falhar.**
- [ ] **Passo 3: Implementar.** No `TakeDamage`, a redução usa `ReductionFactor` com as mesmas partes que o `RecordSummedReduction` já monta. O evitado continua dividido na proporção das partes.
- [ ] **Passo 4: Rodar `CardRulesTests`, `HeroDamageRulesTests`, `RunSummaryRulesTests` e `RunStatsRulesTests`.** Esperado: tudo passa. Os testes antigos que fixavam soma, piso ou teto são atualizados para a regra nova, e cada um entra no ledger.
- [ ] **Passo 5: Eval do Deadeye Lens** (valor e texto, se a descrição mostra o número) e commit `feat(acúmulo): vida multiplica no total, recarga/redução sobre o que sobra, crítico com teto`.

### Task 6: Modelo de simulação

**Arquivos:**
- Criar: `Assets/Scripts/Core/Balance/BalanceModel.cs` (Core.asmdef).
- Teste: `Assets/Tests/EditMode/BalanceModelTests.cs`.

**Interfaces:**
- Produz:
  - `enum ShopProfile { None, Partial, Full }`
  - `enum BuildKind { Damage, Dot, Life }`
  - `struct HeroBase { string key; float damage; float maxHealth; float cooldown; float shotMultiplier; }`
  - `static HeroBase[] BalanceModel.Heroes` (os 5 ativos, já ×10 e com o buff do Druid).
  - `static float[] BalanceModel.BuildCompletion = { 0, .10f, .30f, .50f, .70f, .85f, .93f, .97f, 1, 1, 1 }`: fração da build fechada por tier, da medição atual.
  - `static (float dps, float hp) BalanceModel.Player(HeroBase h, BuildKind b, ShopProfile s, int tier)`.
  - `static float[] BalanceModel.TargetCommonKillSeconds = { 0, .5f, .5f, .5f, .7f, .7f, .8f, .8f, 1f, 1.5f, 2f }`.
  - `static float[] BalanceModel.TargetBossKillSeconds = { 0, 5, 5, 5, 8, 8, 11, 11, 14, 17, 0 }`.
  - `static float[] BalanceModel.TargetLossPerSecond = { 0, .08f, .08f, .08f, .10f, .10f, .15f, .15f, .20f, .25f, .25f }`.
  - `static float BalanceModel.HitsPerSecondSurrounded = 1f / HitProtectionRules.BlinkSeconds` (2,5).
  - `static (float[] health, float[] damage) BalanceModel.DeriveTierTables()`:
    - vida do monstro comum = DPS médio da build de dano dos 5 heróis (loja parcial) × `TargetCommonKillSeconds`;
    - dano do golpe = vida média da build de dano (loja parcial) × `TargetLossPerSecond` / `HitsPerSecondSurrounded`.
  - `static float[] BalanceModel.DeriveBossHealth()`: DPS × `TargetBossKillSeconds`.
  - `static float BalanceModel.DivineGodHealth()`: 20 × tiro médio do Ranger (build de dano, loja cheia, tier 10, com crítico: `dano × (1 + chance × (mult − 1))`).
  - `static float BalanceModel.TierSpeed(int tier) = 2.5f * (1f + 0.2f * (tier - 1) / 9f)`.

Os multiplicadores da build fechada saem das cartas reais. O modelo recebe os níveis máximos e os valores por nível das cartas da build de referência como dados de entrada, listados no topo do arquivo com o nome de cada carta. Ele aplica as regras novas de acúmulo (Tarefa 5): vida multiplica, dano multiplica, crítico com teto. A loja parcial usa metade dos níveis de dano e vida da loja; a cheia, todos.

- [ ] **Passo 1: Escrever os testes que falham.**
  - `Base_dps_of_active_heroes_within_20_percent`: o DPS base (`dano × shotMultiplier / recarga`) de cada herói fica dentro de ±20% da média dos 5.
  - `Derived_tables_hit_kill_targets`: para cada tier 1–9, vida derivada / DPS da build de dano parcial = alvo ±5%.
  - `Derived_tables_hit_loss_targets`: idem para a % perdida por segundo.
  - `Life_build_kills_slower_and_loses_less`: no tier 8, a build de vida leva entre 1,8× e 2,6× mais tempo para matar e perde entre 25% e 45% da vida por segundo da de dano.
  - `Shop_profiles_order`: no tier 8, o tempo que a build de dano aguenta cercada (100 / % perdida, contando cura média de 2%/s) vale `Full > Partial > None`, com `None` abaixo de 5 s e `Full` acima de 12 s.
  - `Tier_speed_plus_20_percent_at_10`: o tier 10 vale 1,2× o tier 1.
  - `Divine_god_is_20_ranger_shots`.
  - `Today_anchor_barbarian_t8`: com as bases atuais (÷10), as regras antigas e sem loja, a build de dano do Barbarian no tier 8 dá ~896 de DPS / ~1.932 de vida (±10%). Isso confere que o modelo reproduz a tabela da spec 6.2 antes de servir para derivar alguma coisa.
- [ ] **Passo 2: Rodar e ver falhar.**
- [ ] **Passo 3: Implementar.** Bases ×10, aprovadas pelo usuário em 2026-12-10:

  | Herói | Dano | Vida | Recarga | Multiplicador de tiro | DPS base |
  |---|---|---|---|---|---|
  | Barbarian | 40 | 600 | 1 | 1 | 40 |
  | Ranger | 30 | 300 | 1,2 | 2 | 50 |
  | Mage | 40 | 240 | 0,8 | 1 | 50 |
  | Druid Floresta | 40 | 360 | 2 | 2 (vinhas) | 40 |
  | Druid Feral | 40 | 720 (urso = 2× a vida, `elkMaxHealthMultiplier`) | 2 | 1 + veneno 50%/s (3 s) | ~40 |
  | Rogue | 40 | 280 | 1 | 1 | 40 |

  Barbarian e Ranger saem do ×10 puro (30 e 40) para caber nos ±20%.

  **Druid:** o dano sobe só para 40, em vez de 90. O buff vem das vinhas. O ataque dele hoje é quase de alvo único, e com mais vinhas fica "em área", como o dos outros heróis. Ele começa com **2 vinhas** e cada nível de carta de vinha (ProjectileCount do primário) dá **+2 vinhas** (Tarefa 7).
- [ ] **Passo 4: Rodar e ver passar.** Se `Shop_profiles_order` falhar, os ajustes permitidos são estes, e cada um entra no ledger como Ruling:
  - mexer no `healthPerLevel` dos itens (spec 5, recalibrar);
  - mexer nas metas dentro das faixas da spec 6.3.
- [ ] **Passo 5: Escrever as tabelas derivadas** em `docs/superpowers/specs/2026-12-10-balanceamento-x10-tabelas.md`, gerado por um teste `[Explicit]` que imprime em Markdown. Commit `feat(balanceamento): modelo de simulação e tabelas derivadas`.

### Task 7: Aplicar ×10 e as tabelas

**Arquivos:**
- Modificar: `Assets/Scripts/Core/AI/MonsterScaling.cs`:
  - padrões de vida e dano ← `BalanceModel.DeriveTierTables()`, com valores arredondados copiados para o código;
  - `TierSpeed` ← fórmula do modelo;
  - `BossHealthFactor` sai; o boss usa `BalanceModel.DeriveBossHealth()[tier] / TierHealth[tier]`, gravado como tabela `BossHealthByTier` no código;
  - `FinalBossHealth` ← `DivineGodHealth()`.
- Modificar: `Assets/Resources/MonsterScalingSettings.asset` (mesmas tabelas, via eval) e rodar o "Aplicar nos prefabs" (`Assets/Editor/MonsterScalingApplier.cs`) por eval.
- Modificar: prefabs dos 12 heróis (`stats.damage`/`stats.maxHealth`): os 5 ativos pela tabela da Tarefa 6, os 7 inativos ×10.
- Modificar (Druid): `vineCount` do prefab do Druid de 1 para **2**. `DruidRules.VineCount` passa a contar as cartas em dobro: `baseCount + 2 × RoundToInt(cardProjectiles) + loja`. A loja "Natureza" continua +1 por nível *(decisão do plano: o usuário só pediu ×2 nas cartas)*. Só o Druid muda; o ProjectileCount dos outros heróis (flechas do Ranger) continua igual. O texto da carta de vinha, quando o herói é o Druid, mostra +2 por nível (EN + pt-BR).
- Modificar (Druid Feral, pedido do usuário 2026-12-10): o veneno deixa de depender do Rugido (Shift). **Todo** golpe do Feral (garra e cabeçada) envenena: 50% do dano do golpe por segundo, por 3 s. Assim o Feral, que não usa vinhas, chega a ~40 de dano por segundo (20 da garra + 20 do veneno). Em `DruidRules`, `RoarPoisonDps(hitDamage, roarActive)` vira `FeralPoisonDps(hitDamage)`, sem condição. Em `Druid.cs`, as linhas ~720 e ~985 param de passar `roar`. O texto do Rugido e da especialização Feral (EN + pt-BR) deixa de dizer que o veneno é só no Rugido.
- Teste (Druid): atualizar `Assets/Tests/EditMode/DruidRulesTests.cs`:
  - `FeralPoisonDps(10f) == 5f`; sai o teste "sem Rugido não envenena";
  - `VineCount(2, 0f, 0, false) == 2`;
  - `VineCount(2, 2f, 3, false) == 9` (2 + 4 + 3);
  - Feral continua sem vinhas da loja: `VineCount(2, 2f, 3, true) == 6`.
- Modificar: valores fixos de dano ou vida (spec 4). Levantar com grep por campos `damage`/`Damage`/`health`/`Health`/`shield` não percentuais em `RunSettings.asset`, cartas (`Assets/Settings/Cards/**`), upgrades da loja e prefabs de poças e projéteis de herói. Gravar a lista no ledger antes de mudar. Exemplos: espinhos, dano fixo de cartas, poças de monstro (o Applier já escala os "por segundo" pela diferença de tabela — não multiplicar de novo).
- Modificar: `healthPerLevel` dos itens, com os valores que saíram da Tarefa 6.
- Teste: `Assets/Tests/EditMode/MonsterScalingTests.cs` (atualizar os valores esperados) e um novo `HeroBaseStatsTests` que carrega os 5 prefabs ativos e confere dano e vida da tabela.

- [ ] **Passo 1: Atualizar `MonsterScalingTests` e `DruidRulesTests` para as regras novas e escrever `HeroBaseStatsTests`** (inclui o `vineCount` 2 do Druid). Rodar e ver falhar.
- [ ] **Passo 2: Mudar o código e rodar os evals de assets.** Um eval por grupo: heróis, settings + Applier, valores fixos, itens. Conferir `git diff --stat` depois de cada um.
- [ ] **Passo 3: Rodar os testes da Tarefa 7 e ver passar.**
- [ ] **Passo 4: Suíte inteira.** `bash .superpowers/tools/edittests.sh`. Esperado: tudo verde, menos os 3 `BagTests` conhecidos.
- [ ] **Passo 5: Commit.** `feat(balanceamento): ×10 e tabelas novas de monstros e heróis`.

### Task 8: Conferência em jogo

**Arquivos:**
- Criar: eval `.superpowers/tools/evals/balance-smoke.cs`.

- [ ] **Passo 1: Eval pelo Main_Menu, com cada herói ativo:**
  - começar a run;
  - pular para o tier 1 e conferir que o dano e a vida mostrados batem ×10;
  - pular para o tier 8 com `testAlwaysOfferCards` vazio e conferir que um golpe de monstro comum tira ≤ 20% da vida do herói com build média;
  - conferir que a tela de resumo mostra "Piscada" e "Proteção de golpe único" quando houver.

  Esperado: todas as checagens `OK`.
- [ ] **Passo 2: Conferir `testAlwaysOfferCards` vazio** no RunSettings.
- [ ] **Passo 3: Atualizar a memória** `project_feedback_alpha03.md` com o estado.
- [ ] **Passo 4: Commit final.** Perguntar ao usuário antes de qualquer push ou merge.
