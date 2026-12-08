# Mapas-desafio — entrega 3 (The Void) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** No The Void (sempre noite), a cada 60 s acontece um evento aleatório (bom, ruim ou curinga). Nos 5 s antes, o texto `The_Void_Timer_Event` conta "5, 4, 3, 2, 1" com o tique do relógio do boss e depois mostra o nome do evento.

**Architecture:** Regras puras em `VoidEventRules` (lista, sorteio, tempos, contagem). Efeitos com duração num estático `VoidEventState` (relógios por efeito), lido por ganchos pequenos nos sistemas que já existem (dano do herói, cura, gold, Shift, velocidade dos monstros). Um `VoidEventDirector` (criado por código no começo da run, só quando `MapRun.Modifiers.randomEvents`) conta o tempo, mostra a contagem no texto do usuário, liga o tique (`BossCountdown.Set`) e executa o evento.

**Tech Stack:** Unity 6, C#, NUnit (EditMode), Unity CLI (eval/Play), Unity Localization.

**Spec:** `docs/superpowers/specs/2026-12-08-mapas-desafios-design.md` (seção "The Void — eventos aleatórios").

## Global Constraints

- Sempre noite. Um evento a cada 60 s. Bons e ruins têm a mesma chance; o mesmo evento nunca sai duas vezes seguidas.
- Pedido do usuário (2026-12-08): o texto `The_Void_Timer_Event` (UI da `_TestScene`) aparece só nos 5 s finais: "5", "4", "3", "2", "1" e então o nome do evento (ex.: "Teleporte"). Junto, o tique do relógio do boss nos 5 s (`SoundId.BossCountdown` via `BossCountdown.Set`, a mesma fonte de loop e a mesma música abaixando).
- Nomes dos eventos em EN + pt-BR.
- Nenhum evento pode multiplicar o número de monstros vivos (WebGL). "Horda" e "Escuridão" cortados pelo usuário.
- Bons (duração do spec): Congelar 5 s; Limpeza (desativa os da tela, voltam aos poucos em 10 s, bosses não somem); Ultimate carregada; Ímã; Baú do céu (mesma sombra do Ashlands); Fúria +50% dano 15 s; Shift livre 10 s; Ouro em dobro 30 s; Banquete 5 carnes; Encolher (metade do tamanho e da vida) 20 s.
- Ruins: Boss duplo (1 boss do tier, outro 10 s depois; se o tier só tiver 1, o segundo é do tier anterior); Velozes +50% 20 s; Gigantes 1,5× 20 s; Sem cura 15 s; Promoção (3 perto viram mini boss); Regeneração 2%/s 20 s; Chuva de meteoros (precisa de arte).
- Curinga: Teleporte; Roleta (1 carta aleatória sem escolher).
- Não salvar cenas com edições do usuário: o texto é achado pelo nome em tempo de jogo, sem mexer na cena.

## Minhas decisões

- Chance: bom 45%, ruim 45%, curinga 10%.
- **Chuva de meteoros fica fora do sorteio** até existir o desenho do meteoro (o spec manda perguntar ao usuário).
- O relógio só anda com o jogo ativo (`GameplayGate.IsActive`). O primeiro evento é aos 60 s. O nome fica 2 s na tela.
- Congelar usa o congelamento do item Freeze que já existe (boss leva a metade). Ímã = `XpGemPool.CollectAll`. Banquete = 5 `LootKind.Meat` num círculo de 2 unidades.
- Promoção = os 3 comuns mais perto do herói, via `WorldPopulationManager.PromoteToMiniBoss` (entrega 2).
- Teleporte: ponto caminhável a 15–30 unidades do herói (`WorldSpawnUtility.TryGetSpawnPosition`).
- Roleta: 1 carta da mesma mistura do baú, aplicada direto; o nome na tela vira "Roleta: <carta>".
- Encolher/Gigantes valem para os comuns e mini bosses vivos e para os que nascerem durante o efeito; bosses ficam de fora. A escala do transform cresce junto com os colliders de ataque.
- Limpeza: os comuns visíveis são desativados (`SetActive(false)`, continuam contando como vivos, então não nascem outros no lugar) e voltam um a um em 10 s, fora da tela.
- Boss duplo usa a lista `RunSettings.bossOrder` (tier = o tier atual da mistura da run).

## Review Focus

1. Evento com duração ainda ativo quando a run termina ou o herói morre — os estáticos zeram no começo da próxima run (domain reload OFF).
2. Dois efeitos de tamanho seguidos (Encolher e depois Gigantes) — a escala volta sempre à original, sem acumular.
3. Limpeza com monstro desativado quando a run acaba ou ele é reposicionado — nada de erro; reativação só se ainda existir.
4. Tela de cartas aberta (jogo pausado) durante a contagem — a contagem e o tique param; o tique não fica preso tocando.
5. Run em outro mapa — nenhum objeto do The Void, nenhum texto, nenhum tique.

---

### Task 1: The Void no catálogo e no popup

**Files:** `MapCatalog.cs`, `UiStrings.cs`, tabela "UI Text" + CSV, `MapCatalogTests.cs`

**Interfaces:** Produces `MapModifiers.randomEvents`; `UiStrings.MapBonusVoidEvents` ("Every 60 s a random event happens. Some help you" / "A cada 60 s acontece um evento aleatório. Alguns ajudam você"), `UiStrings.MapDebuffVoidEvents` ("Others make the run harder" / "Outros deixam a run mais difícil").

- [ ] **Step 1:** Teste `The_Void_has_random_events_and_always_night` (`randomEvents` só no The Void; `alwaysNight` continua) e `The_Void_popup_lists_events` (Bonus = [MapBonusVoidEvents]; Debuffs = [MapDebuffNight, MapDebuffVoidEvents]). Trocar o teste antigo `The_Void_is_only_always_night`.
- [ ] **Step 2:** Rodar — FAIL (não compila).
- [ ] **Step 3:** Implementar; sincronizar textos e pt-BR.
- [ ] **Step 4:** `MapCatalogTests` + `PopupRichTextTests` — PASS.
- [ ] **Step 5:** Commit `feat(mapas): The Void com eventos aleatórios no catálogo e no popup`.

### Task 2: Regras puras dos eventos

**Files:** Create `Assets/Scripts/Core/Run/VoidEventRules.cs`; Test `Assets/Tests/EditMode/VoidEventRulesTests.cs`

**Interfaces (Produces):**
- `enum VoidEvent { Freeze, Clear, UltimateCharge, Magnet, SkyChest, Fury, FreeShift, DoubleGold, Feast, Shrink, DoubleBoss, Swift, Giants, NoHeal, Promotion, Regen, Meteors, Teleport, Roulette }` (só acrescentar no fim)
- `enum VoidEventKind { Good, Bad, Wild }`; `VoidEventKind KindOf(VoidEvent e)`
- `const float Interval = 60f, CountdownSeconds = 5f, NameSeconds = 2f`
- `float DurationOf(VoidEvent e)` — Freeze 5, Fury 15, FreeShift 10, DoubleGold 30, Shrink 20, Swift 20, Giants 20, NoHeal 15, Regen 20, Clear 10, DoubleBoss 10 (intervalo do 2º), resto 0.
- `bool Enabled(VoidEvent e)` — false só para Meteors.
- `VoidEvent Pick(VoidEvent? last, float kind01, float pick01)` — kind01 < 0,45 bom; < 0,9 ruim; senão curinga; dentro do grupo, sorteio uniforme entre os habilitados ≠ last.
- `int CountdownNumber(float secondsToEvent)` — 5..1 nos 5 s finais (`CeilToInt`), 0 fora.
- `LocString NameOf(VoidEvent e)` — chaves `ui.void.<snake>` (Task 4 cria os textos; aqui só o mapeamento, ex.: `ui.void.teleport`).

- [ ] **Step 1: Testes:** `Kinds_follow_the_spec` (10 bons, 7 ruins, 2 curingas); `Pick_never_repeats_and_respects_kind` (para kind01 0,1/0,5/0,95 e vários pick01, o resultado é do grupo certo, habilitado e ≠ last); `Meteors_is_never_picked`; `Countdown_shows_5_to_1` (5→5, 4,2→5, 4→4, 0,1→1, 0→0, 6→0); `Durations_follow_the_spec`.
- [ ] **Step 2:** FAIL (não compila). **Step 3:** Implementar. **Step 4:** PASS. **Step 5:** Commit `feat(mapas): regras dos eventos do The Void`.

### Task 3: Efeitos com duração e os ganchos

**Files:** Create `Assets/Scripts/Core/Run/VoidEventState.cs`; Modify `HeroDamage.cs` + `HeroDamageRules.cs` (SelfInfo `voidFury` ×1,5), `HeroController.cs` (`Heal` não cura com Sem cura; Shift: `ResetTimeRemaining` todo frame com Shift livre), `XpGemPool.cs` (gold ×2 com Ouro em dobro), `EnemyController.UpdateExternalSlow` (`ai.maxSpeed *= VoidEventState.MonsterSpeed`); Test `VoidEventStateTests.cs`, `HeroDamageRulesTests.cs`.

**Interfaces (Produces):** `static class VoidEventState { void Start(VoidEvent e, float seconds); void Tick(float dt); bool Active(VoidEvent e); float MonsterSpeed {get;} /* 1,5 com Swift */; float GoldFactor {get;} /* 2 com DoubleGold */; void Reset(); }` — `Reset` em `SubsystemRegistration` e no começo da run.

- [ ] **Step 1: Testes:** `Effect_lasts_its_seconds_then_ends`; `Swift_speeds_monsters_by_half`; `Double_gold_doubles`; `Reset_clears_everything`; em HeroDamageRulesTests `Void_fury_adds_50_percent`.
- [ ] **Step 2:** FAIL. **Step 3:** Implementar estado + ganchos. **Step 4:** PASS. **Step 5:** Commit `feat(mapas): efeitos com duração dos eventos do The Void`.

### Task 4: Diretor, contagem, tique e os eventos simples

**Files:** Create `Assets/Scripts/World/VoidEventDirector.cs`; Modify `UiStrings.cs` (19 nomes + "Roulette: {0}"), tabela + CSV; `XpGemPool.FreezeAllEnemies` vira `public static`; `HeroCards` ganha `CardDefinition GrantRandomCard()`.

**Interfaces:** Consumes Tasks 1–3, `PromoteToMiniBoss`/`AliveCommons` (entrega 2). Produces `VoidEventDirector` (padrão do `SkyCardDropper`: `SubsystemRegistration` + `OnDayStart`; só com `randomEvents`). `Update` com `GameplayGate.IsActive`: soma o tempo; `CountdownNumber` > 0 → texto mostra o número e `BossCountdown.Set(this, true)`; aos 60 s → `BossCountdown.Set(this, false)`, executa o evento sorteado, mostra o nome 2 s e esconde o texto. Jogo pausado → `BossCountdown.Set(this, false)` (o loop já pausa sozinho, mas o diretor não pode deixar o tique preso). `OnDestroy` → `BossCountdown.Set(this, false)`. Texto: `TMP_Text` achado pelo nome `The_Void_Timer_Event` (inclusive inativo); sem texto, os eventos acontecem do mesmo jeito.
Eventos desta task: Freeze, UltimateCharge (`AddUltimateEnergyPercent(100)`), Magnet, Feast, Fury, FreeShift, DoubleGold, NoHeal, Swift, Regen (2% da vida máxima por segundo nos monstros vivos), Promotion, Teleport, Roulette.

- [ ] **Step 1: Play (eval):** run no The Void pelo Main_Menu; pôr o relógio do diretor em 54 s → em 1 s o texto mostra "5" e `BossCountdown.Any` = true; forçar cada evento da lista por reflexão e conferir o efeito (congelados, energia cheia, carnes no chão, `VoidEventState.Active`, mini bosses +3, herói a 15–30 unidades, carta nova na build). Screenshot da contagem e do nome. Heartlands: sem diretor. Antes: FAIL (não compila).
- [ ] **Step 2:** Implementar. **Step 3:** Rodar o eval — tudo acima, sem erros. **Step 4:** Commit `feat(mapas): eventos do The Void com contagem e tique`.

### Task 5: Eventos de tamanho, Limpeza, Baú do céu e Boss duplo

**Files:** Modify `VoidEventDirector.cs`, `SkyCard.cs` (modo baú: sem atração; ao cair, instancia o `chestPrefab` do `WorldChestSpawnManager`; o sprite que cai é o do baú), `WorldBossSpawnManager.cs` (`public EnemyController SpawnExtraBoss(BossDefinitionSO d)` = `SpawnBoss` + `GameEvents.BossGroupSpawned`), `WorldPopulationManager.cs` (lista de mini bosses para os efeitos de tamanho).

- [ ] **Step 1: Teste puro** em `VoidEventRulesTests`: `Double_boss_falls_back_to_previous_tier` — `PickDoubleBoss(IReadOnlyList<int> tiers, int tier, float r1, float r2, out int a, out int b)` devolve 2 índices diferentes do tier; com só 1 no tier, o 2º é do tier anterior; sem nenhum, -1.
- [ ] **Step 2:** FAIL → implementar → PASS.
- [ ] **Step 3: Play (eval):** forçar Shrink (escala ×0,5, vida ×0,5, volta ao fim), Giants (×1,5, volta ao fim), Shrink seguido de Giants (escala final = original), Clear (comuns visíveis inativos, voltam em 10 s, bosses ficam), SkyChest (sombra + baú no chão), DoubleBoss (2 bosses, o 2º 10 s depois). Suíte inteira.
- [ ] **Step 4:** Commit `feat(mapas): eventos de tamanho, limpeza, baú do céu e boss duplo`.
