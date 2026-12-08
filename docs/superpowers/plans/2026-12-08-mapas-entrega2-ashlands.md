# Mapas-desafio — entrega 2 (Ashlands) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** No Ashlands, a cada 60 s uma carta cai do céu numa sombra perto do herói; os monstros comuns por perto correm até ela; se o herói pegar, abre um "Choose a card" igual ao do baú; se um monstro pegar, ele vira mini boss.

**Architecture:** Regras puras em `SkyCardRules` (tempos, fases, quem pega, quem é atraído). Um `SkyCardDropper` (MonoBehaviour criado por código no começo da run, só quando `MapRun.Modifiers.skyCards`) controla o relógio e cria a carta. A carta (`SkyCard`) cuida da sombra, da queda, da atração e da coleta. Os monstros seguem um alvo temporário (`EnemyController.LureTarget`), no mesmo padrão das iscas do Assassin (`HeroDecoys`). A promoção a mini boss reaproveita `WorldPopulationManager.PrepareMiniBoss`.

**Tech Stack:** Unity 6, C#, NUnit (EditMode), Unity CLI (eval/Play), Unity Localization.

**Spec:** `docs/superpowers/specs/2026-12-08-mapas-desafios-design.md` (seção "Ashlands — cartas caindo do céu").

## Global Constraints

- Ashlands: XP normal; a cada **60 s** aparece uma sombra redonda perto do jogador; **2 s** depois a carta cai nela; fica no chão **15 s** e some.
- Os monstros perto da carta correm até ela de propósito (vira uma corrida).
- Herói pega → "Choose a card" com a mesma mistura do baú (`OfferSource.Chest`).
- Monstro pega → vira mini boss (mesma vida/dano de mini boss que o jogo já usa) e a carta some.
- Nenhuma regra pode multiplicar o número de monstros vivos (WebGL).
- `MapCatalog.ModifiersOf` é a fonte única dos efeitos do mapa; o popup lê dela.
- Todo texto novo em EN e pt-BR (tabela "UI Text" + `Traducao/textos-ptbr.csv`).
- Números redondos. Testar no Play começando pelo Main_Menu. Não salvar cenas com edições do usuário.

## Minhas decisões (o spec deixa para o construtor)

- Distância da queda: 3 a 6 unidades do herói, num ponto caminhável (`WorldSpawnUtility.TryGetSpawnPosition`).
- A atração começa quando a sombra aparece. Só **monstros comuns** são atraídos e podem pegar (boss e mini boss ignoram).
- Atrai os **5** monstros comuns mais perto da carta, dentro de **8** unidades. A lista é refeita a cada 1 s.
- Coleta: raio de **1** unidade, só depois que a carta caiu. Se o herói e um monstro estão no raio no mesmo frame, o herói ganha.
- O tier do mini boss é o do próprio monstro (mínimo 1). A promoção ignora o limite de 2 mini bosses vivos (é o preço do mapa).
- O mini boss promovido ganha o contorno dourado, a fumaça de chegada e o som de mini boss. Não cresce de tamanho.
- O relógio só anda com o jogo ativo (`GameplayGate.IsActive`). A primeira carta cai aos 60 s.
- Visual: carta verde de `Cards_In_Game.png` (`Cards_In_Game_0`) em escala 0,3; sombra `BlobShadow_32x12` crescendo de 40% a 100% durante os 2 s. Referências num `SkyCardSettings` em `Resources` (funciona no WebGL).
- Visibilidade (pedido do usuário 2026-12-08: o Ashlands é escuro e a noite piora; uma sombra sozinha não se vê): por cima da sombra, um **anel dourado pulsando** (elipse vazada gerada por código, ordem acima da sombra) e uma **luz dourada suave** na carta (`FireLight.Attach`, raio 2, intensidade baixa — luz forte apaga os sprites). O anel e a luz ficam ligados da sombra até a carta sumir.

## Review Focus

1. Carta caindo com a tela de cartas aberta (jogo pausado) — o relógio, a sombra e os 15 s não podem andar.
2. Monstro atraído que morre, é reposicionado para longe ou some no amanhecer antes de chegar — o próximo da lista assume; nenhum erro.
3. Herói morre ou a run acaba com a carta no chão — nada fica atraído nem dá oferta depois.
4. Run em outro mapa — nada aparece (nem o objeto do relógio).
5. Monstro promovido continua na conta certa: sai da lista de comuns e entra na de mini bosses (não é apagado no amanhecer).

---

### Task 1: Ashlands no catálogo e no popup

**Files:**
- Modify: `Assets/Scripts/Core/WorldGeneration/MapCatalog.cs` (`MapModifiers`, `ModifiersOf`, `BonusLines`, `DebuffLines`)
- Modify: `Assets/Scripts/Core/Localization/UiStrings.cs` (ou onde está `MapBonusStatCard`)
- Modify: tabela "UI Text" (via `L10nCodeStringsSync.Run()` + pt-BR) e `Traducao/textos-ptbr.csv`
- Test: `Assets/Tests/EditMode/MapCatalogTests.cs`

**Interfaces:**
- Produces: `MapModifiers.skyCards` (bool); `UiStrings.MapBonusSkyCards`, `UiStrings.MapDebuffSkyCardMonster`.

- [ ] **Step 1: Trocar o teste `Ashlands_has_no_modifiers_yet` por:**

```csharp
[Test]
public void Ashlands_drops_sky_cards_and_nothing_else()
{
    var m = MapCatalog.ModifiersOf("Ashlands");
    Assert.IsTrue(m.skyCards);
    Assert.AreEqual(1f, m.monsterHealth); Assert.AreEqual(1f, m.monsterSpeed); Assert.AreEqual(1f, m.healMultiplier);
    Assert.IsFalse(m.alwaysNight);
    Assert.IsFalse(MapCatalog.ModifiersOf("Heartlands").skyCards);
    Assert.IsFalse(MapCatalog.ModifiersOf("TheVoid").skyCards);
}

[Test]
public void Ashlands_popup_has_one_bonus_and_one_debuff()
{
    Assert.AreEqual(UiStrings.MapBonusSkyCards, MapCatalog.BonusLines("Ashlands")[0].text);
    Assert.AreEqual(1, MapCatalog.BonusLines("Ashlands").Count);
    Assert.AreEqual(UiStrings.MapDebuffSkyCardMonster, MapCatalog.DebuffLines("Ashlands")[0].text);
    Assert.AreEqual(1, MapCatalog.DebuffLines("Ashlands").Count);
}
```

- [ ] **Step 2: Rodar `MapCatalogTests`** — Expected: FAIL (não compila: `skyCards`/chaves não existem).
- [ ] **Step 3: Implementar.** `MapModifiers.skyCards`; `ModifiersOf` com `case "Ashlands": m.skyCards = true;`. `BonusLines` adiciona `MapBonusSkyCards` quando `skyCards`; `DebuffLines` adiciona `MapDebuffSkyCardMonster` quando `skyCards`. Chaves:
  - `ui.map.bonus_sky_cards` = "Cards fall from the sky near you. Grab one to choose a card" / pt-BR "Cartas caem do céu perto de você. Pegue uma para escolher uma carta"
  - `ui.map.debuff_sky_card_monster` = "Monsters race for the card. The one that grabs it becomes a mini boss" / pt-BR "Os monstros correm até a carta. Quem pegar vira mini boss"
  - Rodar `L10nCodeStringsSync.Run()`, gravar o pt-BR na tabela e adicionar as 2 linhas no CSV.
- [ ] **Step 4: Rodar `MapCatalogTests` e `PopupRichTextTests`** — Expected: PASS.
- [ ] **Step 5: Commit** `feat(mapas): Ashlands com cartas do céu no catálogo e no popup`.

### Task 2: Regras puras das cartas do céu

**Files:**
- Create: `Assets/Scripts/Core/Run/SkyCardRules.cs`
- Test: `Assets/Tests/EditMode/SkyCardRulesTests.cs`

**Interfaces:**
- Produces:
  - `public static class SkyCardRules` com `const float Interval = 60f, WarnSeconds = 2f, GroundSeconds = 15f, LureRadius = 8f, PickupRadius = 1f, MinDropDistance = 3f, MaxDropDistance = 6f, RelureEvery = 1f; const int MaxLured = 5;`
  - `public enum SkyCardPhase { Falling, Landed, Gone }`
  - `SkyCardPhase PhaseAt(float age)` — `< WarnSeconds` Falling; `< WarnSeconds + GroundSeconds` Landed; senão Gone.
  - `float ShadowScale(float age)` — de 0,4 (age 0) a 1 (age ≥ WarnSeconds), linear.
  - `bool DueToDrop(ref float timer, float dt)` — soma dt; ao passar de `Interval`, subtrai `Interval` e devolve true.
  - `enum SkyCardTaker { None, Hero, Monster }`; `SkyCardTaker Taker(SkyCardPhase phase, float heroDistSqr, float nearestMonsterDistSqr)` — só em Landed; herói ganha empate.
  - `void PickLured(IReadOnlyList<Vector2> monsters, Vector2 card, List<int> result)` — índices dos até `MaxLured` mais perto dentro de `LureRadius`, do mais perto ao mais longe.

- [ ] **Step 1: Escrever os testes**

```csharp
[Test] public void Phase_falls_for_2s_stays_15s_then_gone()
{ Assert.AreEqual(SkyCardPhase.Falling, SkyCardRules.PhaseAt(1.9f));
  Assert.AreEqual(SkyCardPhase.Landed, SkyCardRules.PhaseAt(2f));
  Assert.AreEqual(SkyCardPhase.Landed, SkyCardRules.PhaseAt(16.9f));
  Assert.AreEqual(SkyCardPhase.Gone, SkyCardRules.PhaseAt(17f)); }

[Test] public void Shadow_grows_from_40_to_100_percent()
{ Assert.AreEqual(0.4f, SkyCardRules.ShadowScale(0f), 1e-4f);
  Assert.AreEqual(0.7f, SkyCardRules.ShadowScale(1f), 1e-4f);
  Assert.AreEqual(1f, SkyCardRules.ShadowScale(5f), 1e-4f); }

[Test] public void Drops_every_60_seconds()
{ float t = 0f;
  Assert.IsFalse(SkyCardRules.DueToDrop(ref t, 59f));
  Assert.IsTrue(SkyCardRules.DueToDrop(ref t, 2f));
  Assert.AreEqual(1f, t, 1e-4f); }

[Test] public void Only_landed_card_can_be_taken_and_hero_wins_ties()
{ Assert.AreEqual(SkyCardTaker.None, SkyCardRules.Taker(SkyCardPhase.Falling, 0f, 0f));
  Assert.AreEqual(SkyCardTaker.Hero, SkyCardRules.Taker(SkyCardPhase.Landed, 0.5f, 0.1f));
  Assert.AreEqual(SkyCardTaker.Monster, SkyCardRules.Taker(SkyCardPhase.Landed, 4f, 0.5f));
  Assert.AreEqual(SkyCardTaker.None, SkyCardRules.Taker(SkyCardPhase.Landed, 4f, 4f)); }

[Test] public void Lures_the_5_nearest_within_8_units()
{ var m = new List<Vector2> { new(1,0), new(9,0), new(2,0), new(3,0), new(4,0), new(5,0), new(6,0) };
  var r = new List<int>();
  SkyCardRules.PickLured(m, Vector2.zero, r);
  CollectionAssert.AreEqual(new[] { 0, 2, 3, 4, 5 }, r); }
```

- [ ] **Step 2: Rodar `SkyCardRulesTests`** — Expected: FAIL (não compila).
- [ ] **Step 3: Implementar `SkyCardRules`** conforme as Interfaces. `PickLured` limpa `result` e não aloca (inserção ordenada num array fixo de 5 ou ordenação parcial).
- [ ] **Step 4: Rodar `SkyCardRulesTests`** — Expected: PASS.
- [ ] **Step 5: Commit** `feat(mapas): regras das cartas do céu do Ashlands`.

### Task 3: Monstro atraído e promoção a mini boss

**Files:**
- Modify: `Assets/Scripts/Enemies/EnemyController.cs` (bloco das iscas, ~linha 790)
- Modify: `Assets/Scripts/World/WorldPopulationManager.cs`

**Interfaces:**
- Produces:
  - `EnemyController.LureTarget` (`Vector2?`, público, `[NonSerialized]`). Com valor, monstro comum vivo e sem golpe em andamento anda até o ponto (`SetMoving(true)`, `MoveInDirection(ApplyPackCohesion(dir))`, `UpdateStuckEscape`) e não ataca. Boss e mini boss ignoram. Fica logo depois do bloco do golpe em andamento, antes das iscas do Assassin. Também ignora a camuflagem do herói (o alvo é a carta).
  - `WorldPopulationManager.AliveCommons` (`IReadOnlyList<EnemyController>`, a lista `aliveEnemies`).
  - `bool WorldPopulationManager.PromoteToMiniBoss(EnemyController enemy)` — false se nulo, morto, boss ou já mini boss. Senão: tira de `aliveEnemies`, `LureTarget = null`, `PrepareMiniBoss(enemy, Mathf.Max(1, enemy.Tier))`, mantém o multiplicador de velocidade da noite, põe em `aliveMiniBosses`, `BossArrivalFx.Play(pos)`, `Sfx.Play(SoundId.MiniBossSpawn)`; true.

- [ ] **Step 1: Teste no Play (eval, sem teste EditMode — o comportamento é de MonoBehaviour com A\*):** começar uma run no Ashlands pelo Main_Menu; no eval, pegar o primeiro de `AliveCommons`, pôr `LureTarget` a 5 unidades do herói, esperar 3 s e conferir que a distância até o ponto caiu; chamar `PromoteToMiniBoss` e conferir `IsMiniBoss == true`, `MiniBossAliveCount` +1, `AliveCommons` sem ele, vida igual a `MonsterScaling.TargetHealth(tier, MonsterKind.MiniBoss, 1f)` (× fatores do mapa/Maldição). Antes de implementar: Expected FAIL (não compila).
- [ ] **Step 2: Implementar** conforme as Interfaces.
- [ ] **Step 3: Recompilar, rodar o eval** — Expected: distância caiu, promoção correta, sem erros no console.
- [ ] **Step 4: Commit** `feat(monstros): alvo de atração e promoção a mini boss`.

### Task 4: A carta que cai e o relógio do Ashlands

**Files:**
- Create: `Assets/Scripts/Core/Run/SkyCardSettings.cs` (ScriptableObject: `Sprite cardSprite`, `Sprite shadowSprite`, `float cardScale = 0.3f`; `static SkyCardSettings Load()` via `Resources.Load("SkyCardSettings")`, cacheado)
- Create: `Assets/Resources/SkyCardSettings.asset` (via Unity API: `Cards_In_Game_0`, `BlobShadow_32x12`)
- Create: `Assets/Scripts/World/SkyCard.cs`
- Create: `Assets/Scripts/World/SkyCardDropper.cs`

**Interfaces:**
- Consumes: `SkyCardRules` (Task 2), `LureTarget`/`AliveCommons`/`PromoteToMiniBoss` (Task 3), `MapRun.Modifiers.skyCards` (Task 1), `ChestRewardSystem.GrantReward()`.
- Produces:
  - `SkyCardDropper` — `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` tira e põe a assinatura de `GameEvents.OnDayStart` (padrão do `MapRevealUI`). No começo da run, se `MapRun.Modifiers.skyCards`, cria o GameObject "SkyCardDropper" na cena ativa. `Update`: só com `GameplayGate.IsActive` e herói vivo; `SkyCardRules.DueToDrop(ref timer, Time.deltaTime)` → acha um ponto com `WorldSpawnUtility.TryGetSpawnPosition(heroPos, MinDropDistance, MaxDropDistance, 0f, 20, out pos)`; sem ponto, tenta no próximo frame (o timer fica cheio). Cria `SkyCard` em `pos`.
  - `SkyCard` — idade própria que só anda com `GameplayGate.IsActive`. Filhos: sombra (`SpriteRenderer`, ordem como `BlobShadowRules.SortingOrder`, escala `ShadowScale`, alpha 0,5), anel dourado pulsando (mesma escala, ordem +1) e `FireLight` dourada (raio 2) e carta (cai do alto, de +6 unidades em y até o chão, nos últimos 0,4 s da fase Falling). A cada `RelureEvery` s refaz a lista com `PickLured` sobre `AliveCommons` e põe/tira `LureTarget`. Em `Landed`, `Taker(...)` com a distância do herói e do monstro comum mais perto: Hero → `Sfx.Play(SoundId.ChestOpen)` + `ChestRewardSystem.GrantReward()`; Monster → `PromoteToMiniBoss`. Em qualquer fim (pego, Gone, `OnDestroy`, herói morto) solta todos os `LureTarget` que ela pôs e se destrói.

- [ ] **Step 1: Teste no Play (eval):** run no Ashlands pelo Main_Menu, Barbarian; pular a especialização; pôr o timer do dropper (reflexão) em 59 s; esperar 1,5 s → existe 1 `SkyCard` com sombra a 3–6 unidades do herói; esperar 2 s → carta no chão; teleportar o herói até a carta → fila de ofertas com `OfferSource.Chest` e a carta sumiu. Repetir com o herói longe e um monstro teleportado em cima da carta → `MiniBossAliveCount` +1 e a carta sumiu. Repetir sem ninguém pegar → some aos 17 s e nenhum monstro fica com `LureTarget`. Run no Heartlands → não existe "SkyCardDropper". Antes de implementar: Expected FAIL (não compila).
- [ ] **Step 2: Implementar** `SkyCardSettings`, criar o asset pela Unity API, `SkyCard`, `SkyCardDropper`.
- [ ] **Step 3: Recompilar, rodar o eval e tirar um screenshot da sombra e da carta à noite no Ashlands** — Expected: tudo acima; anel e carta visíveis no escuro; sem erros no console.
- [ ] **Step 4: Rodar a suíte inteira** (`bash .superpowers/tools/edittests.sh`, depois de recompilar) — Expected: tudo verde, salvo as 3 exceções conhecidas de `BagTests`.
- [ ] **Step 5: Commit** `feat(mapas): cartas caem do céu no Ashlands`.
