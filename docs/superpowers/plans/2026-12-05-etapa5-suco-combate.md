# Etapa 5 — Suco do combate — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** os 7 itens do design: hit stop, manchas no chão, chegada de boss, gelo azulado, brilho e rastro do
loot, level-up, dano e vida baixa.

**Architecture:**
- Regras puras em `JuiceRules`, no `Core`.
- Componentes de runtime em `World`, criados sob demanda, sem cena nem prefab:
  `HitStop`, `GroundSplats`, `LevelUpFx`, `LowHealthVignette`.
- Os encaixes são chamadas curtas no código existente.

**Tech Stack:** Unity 6000.3.8f1, URP 2D, NUnit.

**Spec:** `docs/superpowers/specs/2026-12-05-etapa5-suco-combate-design.md`

## Global Constraints

- Pausa e tela de cartas congelam os efeitos, mas não bloqueiam o hit stop de restaurar o `timeScale`.
- Tetos:
  - manchas: 48;
  - partículas: as 256 do pool da etapa 4;
  - hit stop: intervalo mínimo de 0,4 s.
- Perfil de pós: só a cópia de runtime (`volume.profile`), nunca o `sharedProfile`.
- Prosa em pt-BR.

## Review Focus

1. **`timeScale` preso em 0.** Hit stop interrompido por troca de cena, menu ou morte sempre restaura 1:
   restaura no `OnDisable`, no `OnDestroy` e pelo relógio em tempo real.
2. **Vinheta vermelha que sobra.** Ao morrer, voltar ao menu ou trocar de mapa, a vinheta volta ao normal.
3. **Gelo + flash.** O flash termina no azulado durante o gelo e na cor original depois.
4. **Muitas gemas puxadas ao mesmo tempo.** O rastro não esgota o pool: teto de emissões por quadro.
5. **Level-up em sequência** (vários níveis de uma vez). Os efeitos não se acumulam infinitamente: 1 coluna de
   luz, que é reiniciada.

---

### Task 1: `JuiceRules`

**Files:**
- Create: `Assets/Scripts/Core/Visual/JuiceRules.cs`
- Test: `Assets/Tests/EditMode/JuiceRulesTests.cs`

**Interfaces:**
- `HitStopSeconds(bool killed, bool bossLike, bool ultimateFirstHit, bool crit) -> float`:

  | Caso | Duração |
  |---|---|
  | `killed && bossLike` | 0,1 |
  | `ultimateFirstHit` | 0,05 |
  | `crit && bossLike` | 0,033 |
  | senão | 0 |

- `CanHitStop(float nowUnscaled, float lastUnscaled) -> bool`: intervalo de 0,4.
- `SplatColorFor(string monsterName) -> Color`, pelas famílias do design. Nome nulo → sangue.
- `SplatPixel(int shape, int x, int y, int size) -> bool`: mancha irregular determinística por hash; o centro é
  sempre cheio.
- `VignetteLowHealth(float health01, float time) -> float`: 0 acima de 0,3; abaixo, de 0,35 a 0,55 pulsando a
  1 Hz, mais forte quanto menor a vida.
- `IceTint` = (0,6, 0,8, 1).
- `BaseColor(Color original, bool frozen) -> Color`: `frozen` → `original * IceTint`.

- [ ] Testes → implementar → suíte → commit.

### Task 2: Hit stop

**Files:**
- Create: `Assets/Scripts/World/HitStop.cs`
- Modify: inscrição em `HeroDamage.OnDirectHit`

**Comportamento:**
- `HitStop.Request(float seconds)`.
- Ignora o pedido se:
  - `seconds <= 0`;
  - `GameplayGate` está fechado;
  - `!CanHitStop(...)`.
- Senão: `timeScale = 0`, e restaura 1 após o tempo, contado em `unscaledDeltaTime`.
- Primeiro acerto da Ultimate: o 1º `OnDirectHit` com `ability == Ultimate` a cada 1 s.

- [ ] Implementar → eval (pedir 0,05 → `timeScale` 0; avançar o relógio → 1; pedido dentro do intervalo
  ignorado) → suíte → commit.

### Task 3: Manchas no chão

**Files:**
- Create: `Assets/Scripts/World/GroundSplats.cs`
- Modify: `EnemyController.Die` (`GroundSplats.Spawn(pos, name, width)`)

**Comportamento:**
- 8 texturas geradas uma vez, de 12 px, com `SplatPixel`.
- Pool de 48 SpriteRenderers, camada Foreground, ordem −90, material lit.
- Alfa 0,8 em degraus (`PixelFxRules.AlphaStep`) ao longo de 4 s.
- Morte fora da câmera: não cria mancha.

- [ ] Implementar → eval (60 spawns → 48 ativas; avançar 4 s → 0) → suíte → commit.

### Task 4: Chegada de boss e mini boss

**Files:**
- Modify: `WorldBossSpawnManager` (depois do `Instantiate`) e o spawn de mini boss no `WorldPopulationManager`
- Create: `Assets/Scripts/World/BossArrivalFx.cs`

**Comportamento:**
- `BossArrivalFx.Play(Vector2 pos)` faz duas coisas:
  - rachadura: textura gerada de 32x16 px, linhas escuras ramificadas, Foreground ordem −95, sumindo em 3 s;
  - fumaça: `PixelBurstPool.Burst` com 24 grãos cinza, em círculo, vida 0,8 s.

- [ ] Implementar → eval → suíte → commit.

### Task 5: Gelo azulado

**Files:**
- Modify: `EnemyController` (cor base = `JuiceRules.BaseColor(spriteOriginalColor, ice ativo)`, aplicada fora do
  flash e no fim dele; brilho de 1 px a cada ~0,5 s enquanto congelado)

- [ ] Implementar → eval (com Ice ativo → cor azulada; flash termina no azulado; sem Ice → original) → suíte →
  commit.

### Task 6: Brilho e rastro do loot

**Files:**
- Modify: `Assets/Scripts/World/XpGemPool.cs`

**Comportamento:**
- **Brilho:** a cada quadro, no máximo 2 gemas visíveis sorteadas ganham 1 px branco (`front`), vida 0,25 s.
- **Rastro:** gemas com `attracted` emitem 1 pixel na cor do tipo a cada 0,04 s:
  - XP (0,5, 1, 0,8);
  - moeda (1, 0,85, 0,3);
  - no máximo 12 emissões por quadro.

- [ ] Implementar → eval → suíte → commit.

### Task 7: Level-up

**Files:**
- Create: `Assets/Scripts/World/LevelUpFx.cs` (inscrito em `GameEvents.OnHeroLeveledUp`, criado pelo
  `HeroActionFx`)

**Comportamento:**
- **Anel:** 32 pixels claros em círculo, velocidade 9, vida 0,35 s, `front`.
- **Coluna:**
  - 1 Light2D Sprite com cookie vertical de 16x64 gerado;
  - Multiply, cor (1, 0,95, 0,7);
  - intensidade 0,8 × envelope, por 0,8 s;
  - acompanha o herói;
  - faíscas subindo (6 a cada 0,1 s).
- Novo level-up durante o efeito: reinicia o efeito.
- O tempo só corre com `GameplayGate` aberto.

- [ ] Implementar → eval → suíte → commit.

### Task 8: Dano vermelho + vinheta de vida baixa

**Files:**
- Modify: `HeroController.TriggerDamageFlash` (cor (1, 0,35, 0,35) no lugar do branco)
- Create: `Assets/Scripts/World/LowHealthVignette.cs` (criado pelo `MapPostProcess.Ensure`)

**Comportamento:**
- Lê a vida do herói a cada quadro.
- Com `VignetteLowHealth > 0`:
  - cor vermelha (0,6, 0, 0);
  - intensidade = `max(base, valor)`.
- Senão: a cor e a intensidade originais do perfil do mapa.
- Sem herói (menu): volta ao normal.

- [ ] Implementar → eval (cópia do perfil muda; asset não muda) → suíte → commit.
- [ ] Pedir ao usuário para testar. Sem push sem perguntar.
