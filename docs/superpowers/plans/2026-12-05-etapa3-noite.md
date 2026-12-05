# Etapa 3 — Noite com clima — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:**
- Fogos raros pelo mapa acendem a luz à noite.
- Vagalumes à noite e raios de luz de dia (Heartlands/Dreadwood).

**Architecture:**
- Um número único de escuridão (`NightLightRules.Darkness01`), publicado pelo `DayNightLightController`.
- Fogos são props do gerador (`EnvironmentPropSO` + prefab criado por script de Editor), copiando a estrutura
  dos props existentes: Animator + controller, camada da vegetação, sem collider.
- Vagalumes = `DriftingDust` com opacidade global.
- Raios = `Light2D` tipo Sprite com cookie gerado por código.

**Tech Stack:** Unity 6000.3.8f1, URP 2D, NUnit.

**Spec:** `docs/superpowers/specs/2026-12-05-etapa3-noite-design.md`

## Global Constraints

- Luz carregada:
  - Multiply, laranja suave (1, 0,65, 0,3), raio ≤ 3, na fonte;
  - velas do Void em roxo (0,7, 0,45, 1);
  - nunca Additive forte.
- Sem colisão nos fogos.
- Terrenos proibidos = a mesma lista de um prop de vegetação do mesmo bioma.
- Assets novos só via API do Unity. Biome profiles editados via API, com diff conferido: só entra 1 item na
  lista `props`.
- Nenhuma edição de cena.
- Evals em preview scene.
- Prosa em pt-BR.

## Review Focus

1. **Run começa à noite** (The Void sempre noite). Os fogos já nascem acesos: a luz lê `Darkness01` no
   `OnEnable` e a cada quadro.
2. **Prop oculto e reativado pelo streaming.** A luz volta com a intensidade certa: é calculada no `Update`,
   sem estado preso.
3. **Menu sem controlador.** `Darkness01` = 0 e nada quebra.
4. **Biome profile já tem o fogo** (script rodado 2x). Não duplica na lista.
5. **Raio de luz fora da tela ao trocar de mapa.** Some ao trocar para um mapa sem raios.

---

### Task 1: `NightLightRules` + publicação da escuridão

**Files:**
- Create: `Assets/Scripts/Core/Visual/NightLightRules.cs`
- Test: `Assets/Tests/EditMode/NightLightRulesTests.cs`
- Modify: `Assets/Scripts/DayCycle/DayNightLightController.cs` (`public static float Darkness01 { get; private set; }`, zerado no `OnDisable`)

**Interfaces:**
- `Darkness01(float globalIntensity, float dayIntensity, float nightIntensity) -> float`: em [0,1]; 0 com
  intensidade ≥ dia, 1 com ≤ noite; linear no meio; dia ≤ noite → 0.
- `FireflyBlink(float time, float seed) -> float`: em [0,1], piscadas curtas.

**Testes:**
- `Darkness01(0.85, 0.85, 0.45) = 0`;
- `(0.45, 0.85, 0.45) = 1`;
- `(0.65, 0.85, 0.45) = 0.5`;
- `(1.2, …) = 0`;
- `(0.1, …) = 1`;
- `(0.5, 0.4, 0.6) = 0`;
- `FireflyBlink` sempre em [0,1] e não constante.

- [ ] Testes → implementar → suíte → commit.

### Task 2: Fogos do mapa

**Files:**
- Create: `Assets/Scripts/World/NightFireLight.cs` (no prefab: luz = base × `Darkness01` × cintilação)
- Create: `Assets/Editor/Visual/NightFirePropsSetup.cs` (menu `Tools/Luz/Criar fogos noturnos`)
- Create (via API):
  - clipes, controllers e prefabs em `Assets/Prefabs/Terrian/Props/NightFires/`;
  - `EnvironmentPropSO` em cada pasta `TerrianDefinitionSO` do bioma.
- Modify (via API): os 5 `BiomeProfile_*.asset` (lista `props`).

**Prefabs:**

| Prefab | Biomas | Arte | Luz | Prop |
|---|---|---|---|---|
| `NightFire_Campfire` | Tier1, Tier2-3, Tier4-5 | `FloorFireplace` 8 quadros, 10 fps + filho com `FloorFireplaceLight` | raio 3 | spacing 30, density 0,15 |
| `NightFire_Torch` | Tier6-8 | `FloorTorchLeft` | raio 2,5, no topo (y ≈ 3,5) | spacing 26, density 0,15 |
| `NightFire_Candles` | Tier9 | `Candle` | roxa, raio 2 | spacing 24, density 0,15 |

- Camada de desenho: a mesma da vegetação do bioma.
- `canSpawnInSafeZone` = false.

**Eval:**
- cada prefab: Animator com controller, Light2D Multiply, `NightFireLight`, **0 colliders**;
- cada bioma: 1 SO novo na lista;
- rodar 2x → continua 1.

- [ ] Implementar → eval → diff dos biome profiles (só adição) → suíte → commit.

### Task 3: Vagalumes

**Files:**
- Modify: `Assets/Scripts/World/DriftingDust.cs` (`public float globalAlpha = 1f`, multiplica a opacidade)
- Modify: `Assets/Scripts/World/WeatherEffects.cs` (config `fireflies` em CloudShadows e Rain; a cada Tick,
  `globalAlpha = DayNightLightController.Darkness01`)

**Config:**
- count 30;
- vento (0,3, 0,2), wobble 1,2;
- unlit;
- flicker 0,9, flickerSpeed 3;
- paleta (1, 0,95, 0,5) e (0,75, 1, 0,45);
- bigChance 0,1.

**Eval:** DriftingDust com `globalAlpha` 0 → todos os renderers com alpha 0; com 1 → alpha da config.

- [ ] Implementar → eval → suíte → commit.

### Task 4: Raios de luz

**Files:**
- Create: `Assets/Scripts/Core/Visual/LightRayRules.cs`
- Test: `Assets/Tests/EditMode/LightRayRulesTests.cs`
- Create: `Assets/Scripts/World/LightRays.cs` (criado pelo `DayNightLightController` no `HandleHeroSpawned`)

**Interfaces:**
- `LightRayRules.StripeAlpha(int x, int y, int w, int h) -> float`: faixa diagonal (45°), centro 1, borda 0,
  em 3 degraus (pixel art), sem borrão.
- `LightRayRules.Strength(float t01) -> float`: `= WeatherAnimRules.FadeEnvelope`.

**LightRays:**
- até 4 Light2D Sprite, Multiply, intensidade 0,35 × (1 − `Darkness01`) × `Strength`;
- cookie 32x96 gerado uma vez;
- vida 8–14 s cada;
- posição aleatória perto da câmera;
- deriva 0,2 u/s;
- só Heartlands e Dreadwood.

**Testes:**
- `StripeAlpha` no centro = 1;
- canto oposto à faixa = 0;
- só valores em {0; 0,33; 0,66; 1}.

- [ ] Testes → implementar → eval (Ensure 2x com mapas diferentes) → suíte → commit.
- [ ] Pedir ao usuário para testar de dia e de noite. Sem push sem perguntar.
