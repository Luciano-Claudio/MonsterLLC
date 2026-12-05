# Etapa 2 — Luz + pós — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:**
- A cor muda ao longo da partida (4 momentos por mapa) e pelo espaço (manchas, lava).
- Fogo e explosões têm luz própria.
- Pós-processamento por mapa, sem borrar a pixel art.

**Architecture:**
- Tudo é criado em **runtime** pelo `DayNightLightController`, que já está na cena, quando o herói nasce.
  Nenhuma cena é editada.
- Valores ajustáveis:
  - perfis de pós: assets em `Assets/Resources/PostProcess/PP_<WeatherKind>.asset`;
  - paletas do ciclo: campos do controlador;
  - manchas e lava: campos dos componentes.
- Lógica testável em regras puras no `Core`.

**Tech Stack:** Unity 6000.3.8f1, URP 17.3 2D (Light2D, Volume), NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-12-05-etapa2-luz-pos-design.md`

## Global Constraints

- Nenhuma edição de cena. Prefabs só via API (`LoadPrefabContents`/`SaveAsPrefabAsset`), com árvore limpa,
  backup e diff conferido.
- Teto de luzes simultâneas:
  - clarões de explosão: 24;
  - manchas: até 16 visíveis;
  - lava: até 12 visíveis.
- Pixel art nunca borra:
  - bloom com limite ≥ 1,0, com HDR ligado;
  - sem desfoque e sem aberração cromática nesta etapa.
- The Void: noite fixa (`MapRun.Modifiers.alwaysNight`).
- Evals em preview scene. Estáticos zerados. Assets temporários apagados.
- Prosa e comentários em pt-BR. Números redondos.

## Review Focus

1. **Run reiniciada ou outro mapa no mesmo Play.** Volume, manchas e lava trocam para o mapa novo, sem
   duplicar. Eval: chamar o setup 2x com mapas diferentes resulta em 1 Volume, perfil do mapa 2.
2. **Noite travada pelo boss final.** Mesmo com a fração do ciclo em "dia", fica noite. Teste de
   `DayCycleRules` com `forceNight`.
3. **Explosões em massa** (horda + cartas de explosão). Nunca mais de 24 clarões; o mais antigo é reciclado.
   Teste de `LightFlashRules`.
4. **Câmera andando rápido.** As manchas não piscam ao entrar ou sair da tela, porque a posição é fixa no
   mundo por hash. Teste de determinismo.
5. **Menu (Main_Menu sem o controlador).** Nada quebra se o controlador não existir. Os componentes não têm
   dependência obrigatória.

---

### Task 1: HDR + pós por mapa

**Files:**
- Create: `Assets/Scripts/World/MapPostProcess.cs`
- Create: `Assets/Editor/Visual/PostProcessProfilesSetup.cs`
- Create: `Assets/Resources/PostProcess/PP_*.asset` (5 perfis)
- Modify: `Assets/Settings/UniversalRP.asset` (HDR)
- Modify: `Assets/Scripts/DayCycle/DayNightLightController.cs`

**Interfaces:**
- `public static MapPostProcess.Ensure(WeatherKind kind)`:
  - cria ou reaproveita 1 GameObject `Map_PostProcess` com `Volume` global;
  - carrega `Resources.Load<VolumeProfile>("PostProcess/PP_" + kind)`;
  - liga `renderPostProcessing` na câmera principal (`UniversalAdditionalCameraData`).
- `PostProcessProfilesSetup.CreateAll()` (menu `Tools/Luz/Criar perfis de pós`):
  - cria os 5 perfis, se faltarem, com os valores da tabela abaixo;
  - liga `supportsHDR` no URP asset.

**Valores iniciais** (calibrados depois com o usuário):

| Perfil | Base comum | Específico |
|---|---|---|
| Todos | ColorAdjustments: exposure +0,15, contrast +10. Vignette 0,2 (smooth 0,5). Bloom: threshold 1,0, intensity 0,6, scatter 0,6 | — |
| CloudShadows (Heartlands) | — | saturation +10, temperature +5 |
| Arid (Badlands) | — | saturation +5, temperature +15 |
| Rain (Dreadwood) | — | saturation −10, temperature −10 |
| Volcanic (Ashlands) | — | saturation +5, temperature +12, tint +5 |
| VoidFog (The Void) | — | saturation −5, tint +15 |

- [ ] Eval em preview scene. Conferir:
  - `Ensure(Arid)` e depois `Ensure(Rain)` → 1 Volume só, com o perfil PP_Rain;
  - câmera de teste com post ligado;
  - HDR do URP = true.
- [ ] Implementar e ligar no `HandleHeroSpawned` do controlador.
- [ ] Suíte e commit `feat(visual): pós-processamento por mapa + HDR`.

### Task 2: Ciclo com 4 momentos

**Files:**
- Create: `Assets/Scripts/Core/Visual/DayCycleRules.cs`
- Test: `Assets/Tests/EditMode/DayCycleRulesTests.cs`
- Modify: `Assets/Scripts/DayCycle/DayNightLightController.cs`

**Interfaces:**
- `[Serializable] public struct DayPalette`:
  - cores: `dawn`, `day`, `dusk`, `night`;
  - intensidades: `dawnIntensity`, `dayIntensity`, `duskIntensity`, `nightIntensity`.
- `public static (Color color, float intensity) Evaluate(DayPalette p, float elapsed, float daySeconds, float nightSeconds, bool forceNight)`.

**Rampa.** `pos = Repeat(elapsed, day+night)`.

No dia, `f = pos/day`:

| Trecho de f | Cor |
|---|---|
| 0 → 0,2 | dawn → day |
| 0,2 → 0,75 | day |
| 0,75 → 1 | day → dusk |

Na noite, `g = (pos−day)/night`:

| Trecho de g | Cor |
|---|---|
| 0 → 0,15 | dusk → night |
| 0,15 → 0,85 | night |
| 0,85 → 1 | night → dawn |

- Misturas em smoothstep.
- `forceNight` → night puro.
- `day + night <= 0` → day.

**Testes** (com paleta de cores puras para facilitar):
- elapsed 0 → dawn;
- 30 s (f 0,5) → day;
- 60 s − ε → dusk;
- 60 + 15 s (g 0,5) → night;
- 90 s − ε → ≈ dawn;
- 120 s ≡ 30 s;
- `forceNight` em 30 s → night;
- ciclo 0 → day;
- intensidade em 30 s = dayIntensity (0,85).

**Controlador:**
- Paletas por `WeatherKind` como campos serializados.
- Valores padrão:
  - day 0,85;
  - dawn/dusk 0,75;
  - night = valor atual (0,45);
  - as cores atuais de dia/noite por mapa viram day/night;
  - dawn = mistura com dourado (1, 0,8, 0,55);
  - dusk = mistura com laranja-rosado (1, 0,62, 0,5).
- `Update` aplica `Evaluate` a cada quadro, com `GameplayGate` ativo e `DayTimer` presente:
  - `elapsed = DayTimer.RunElapsed`;
  - `forceNight = DayTimer.IsNight && fase calculada é dia`, para cobrir boss e Void.
- O crossfade por evento sai.

- [ ] Testes falhando → implementar → suíte → commit `feat(visual): ciclo com amanhecer/dia/entardecer/noite por mapa`.

### Task 3: Fogo e explosões

**Files:**
- Create: `Assets/Scripts/Core/Visual/LightFlashRules.cs`
- Test: `Assets/Tests/EditMode/LightFlashRulesTests.cs`
- Create: `Assets/Scripts/World/LightFlashPool.cs`
- Modify: os pontos de explosão encontrados com `grep` (`CardEffectsUtil.Explode`, `BurningSkullExplosionArea`,
  bomba do Rogue, explosão do Goblin Sapper, Supernova/aterrissagem do Mage, `GunslingerImpactVfx`).
- Modify (prefabs via API): Light2D dos projéteis de fogo → estilo Additive (índice 1); fireball do Mage
  ganha Light2D Additive.

**Interfaces:**
- `LightFlashRules.Envelope(float t01) -> float`: sobe até 1 em 0,15, desce até 0 em 1. Fora de [0,1] = 0.
- `LightFlashRules.PickSlot(float[] startTimes, float now, float duration) -> int`: primeiro slot livre; se
  não houver, o mais antigo.
- `LightFlashPool.Flash(Vector2 pos, Color color, float radius, float intensity, float duration = 0.3f)`:
  - estático, cria o pool sob demanda;
  - 24 Light2D pontuais Additive;
  - pool zerado no reset da run (domain reload OFF).

**Testes:**
- `Envelope(0)=0`, `Envelope(0.15)=1`, `Envelope(1)=0`, `Envelope(-0.1)=0`;
- `PickSlot` com slot livre → esse slot;
- todos ocupados → índice do menor startTime.

- [ ] Testes → implementar → ligar nos pontos de explosão → prefabs → suíte → commit
  `feat(visual): luz no fogo e clarão nas explosões`.

### Task 4: Manchas de luz no mapa

**Files:**
- Create: `Assets/Scripts/Core/Visual/LightPatchRules.cs`
- Test: `Assets/Tests/EditMode/LightPatchRulesTests.cs`
- Create: `Assets/Scripts/World/LightPatches.cs`

**Interfaces:**
- `LightPatchRules.PatchAt(int cx, int cy, int seed, float chance) -> (bool has, Vector2 offset01, float radius01, float intensity01)`:
  determinístico por hash.
- `LightPatches` (criado pelo controlador):
  - célula de 12 unidades;
  - células visíveis em volta da câmera, com o mesmo padrão de `CloudShadowRules.VisibleCells`;
  - pool de até 16 Light2D Multiply;
  - raio 5–8, intensidade 0,15–0,3;
  - cor por mapa: Heartlands quente, Dreadwood fria, Badlands dourada, Ashlands avermelhada, Void roxa.

**Testes:**
- mesmo (cx, cy, seed) → mesmo resultado;
- seed diferente → padrão diferente em ≥ 1 de 50 células;
- chance 0 → nenhuma;
- chance 1 → todas;
- `radius01` e `intensity01` em [0,1].

- [ ] Testes → implementar → eval (seed fixa, câmera parada, 2 chamadas = mesmas posições) → suíte → commit
  `feat(visual): manchas de luz pelo mapa`.

### Task 5: Lava pulsando

**Files:**
- Create: `Assets/Scripts/Core/Visual/LavaGlowRules.cs`
- Test: `Assets/Tests/EditMode/LavaGlowRulesTests.cs`
- Create: `Assets/Scripts/World/LavaGlow.cs`
- Modify: consulta de terreno no `ChunkTerrainGenerator`, se não existir uma (somente leitura).

**Interfaces:**
- `LavaGlowRules.Pulse(float time, float phase) -> float` em [0,6; 1], período 3 s.
- `LavaGlowRules.BlockOf(Vector2Int cell, int blockSize) -> Vector2Int`.
- `LavaGlow`:
  - blocos de 6x6 células em volta da câmera;
  - bloco com lava (amostra das células) ganha 1 Light2D laranja (1, 0,45, 0,15), Additive fraca, pulsando;
  - até 12.

**Testes:**
- `Pulse` dentro de [0,6; 1] e periódico (t ≡ t+3);
- `BlockOf` para células negativas (floor).

- [ ] Testes → implementar → eval → suíte → commit `feat(visual): lava pulsando com luz`.
- [ ] Pedir ao usuário para testar pelo Main_Menu, mapa por mapa, e calibrar. Sem push sem perguntar.
