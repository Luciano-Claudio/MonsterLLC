# Etapa 6 — Ambiente vivo — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** os 6 itens do design: vegetação balançando, corvos e morcegos, pegadas, poças, pedrinhas e calor na
lava.

**Architecture:**
- Regras puras em `AmbientRules`, no `Core/Visual`.
- **Vegetação:**
  - shader `MonsterLLC/Sprite-Lit-Sway`, cópia do Sprite-Lit-Default com balanço no vértice;
  - `SwayingPlant`, adicionado no spawn do prop;
  - `PlantPushSystem` cuida do empurrão e do relógio do vento, que para com a pausa.
- **Bichos, pegadas, poças e pedrinhas:** um componente `AmbientLife`, criado pelo `WeatherEffects.Begin` conforme
  o clima e destruído junto com os outros efeitos.
- **Calor:** dentro do `LavaGlow`, que já acha a lava.

**Spec:** `docs/superpowers/specs/2026-12-05-etapa6-ambiente-vivo-design.md`

## Global Constraints

- Pixel inteiro (PPU 8), sem borrão.
- Tetos:
  - 3 bandos de até 4 bichos;
  - 40 pegadas;
  - 10 poças;
  - 16 pedrinhas;
  - o calor usa o pool de 256 da etapa 4.
- Pausa congela, incluindo o vento do shader (`_AmbientTime` global, avançado só com `GameplayGate.IsActive`).
- Nada de collider, nada de luz nova.
- **Camadas de desenho no chão** (Foreground, ordem):
  - pedrinha −40;
  - pegada −92;
  - anel da poça −93;
  - poça −94.
- Prosa em pt-BR.

## Review Focus

1. **Prop escondido e reativado pelo streaming:** a planta se registra e se desregistra no `OnEnable`/`OnDisable`.
2. **Dynamic batching de sprite:**
   - o shader calcula em espaço de mundo, com base e altura por planta (MaterialPropertyBlock);
   - funciona com ou sem batch.
3. **Run reiniciada no mesmo Play:** o `AmbientLife` é destruído e recriado pelo `WeatherEffects`, e as texturas
   são liberadas no `OnDestroy`.
4. **Bando que já fugiu:** não volta enquanto a área estiver na tela; volta quando a área sai e entra de novo.

### Task 1: `AmbientRules` + testes

- `SwayOffsetPx(float height01, float time, float phase, float pushPx)`:
  - `floor((sin(time·1,6 + phase)·1 + push)·clamp01(h) + 0,5)`;
  - zero na base.
- `PushToward(float push, float target, float dt)`:
  - sobe até o alvo em 0,1 s;
  - volta a 0 em 0,4 s (`MaxPushPx` = 2).
- `CellRoll(Vector2Int cell, int seed, int channel) -> float [0,1)`, determinístico.
- `CellPoint(Vector2Int cell, float cellSize, int seed, int channel) -> Vector2`, dentro da célula.
- `RippleFrame(float time, float phase) -> int`: 0..2, ou −1 no intervalo.
- `ShouldFlee(float dist)`: menos de 4.
- `BobPx(float time, float phase)`: ±2 em ~3 s.

### Task 2: Vegetação

- Shader, mais o material em `Resources/Ambient/SpriteLitSway.mat`.
- `EnvironmentPropSO.sways`, mais o menu `Tools/Ambiente/Marcar vegetação que balança` (`Vegetation_*`).
- `ChunkTerrainGenerator`: `if (prop.sways) SwayingPlant.Attach(instance)`.
- Eval: a planta anexada usa o material de balanço com MPB; o empurrão sobe com alguém perto e volta.

### Task 3: `AmbientLife` — bandos

- Corvo procedural:
  - 8x6 px;
  - 2 quadros pousado e 2 batendo asa.
- Morcego:
  - `BatFlyIdle` via `Resources/Ambient/AmbientArt.asset`, gerado por menu;
  - silhueta escura.
- Bandos: célula de 24 u, chance 0,25, até 3 perto da câmera.
- Fuga:
  - quando `ShouldFlee`;
  - velocidade 7 em diagonal, para longe;
  - some em 3 s.

### Task 4: `AmbientLife` — pegadas, poças, pedrinhas

- **Pegadas:**
  - 1 a cada 0,35 u andados, alternando o lado ±1 px;
  - vida 3 s;
  - areia (0,55, 0,42, 0,3, 0,6) e lama (0,12, 0,1, 0,08, 0,7).
- **Poças:**
  - célula de 6 u, chance 0,12;
  - ovais de 12x6 ou 16x8;
  - anel em 3 quadros a cada 0,7 s.
- **Pedrinhas:**
  - célula de 5 u, chance 0,3;
  - 3 formatos, de 2 a 4 px;
  - sombra de 3x1;
  - `BobPx`.

### Task 5: Calor na lava

- Em cada bloco de lava ativo, a cada ~0,25 s, uma linha ondulada de 4 pixels subindo:
  - velocidade 0,8;
  - vida 0,8 s;
  - cor (1, 0,75, 0,45, 0,3).

Cada task: implementar → eval → suíte → commit. No fim, pedir ao usuário para testar mapa por mapa. Sem push sem
perguntar.
