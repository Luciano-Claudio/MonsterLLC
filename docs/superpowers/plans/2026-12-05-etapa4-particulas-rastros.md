# Etapa 4 — Partículas de ação + rastros — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** poeira nos pés do herói, fantasma no Shift do Barbarian, faíscas no acerto e rastro nos projéteis do herói,
tudo em pixels por código com pool.

**Architecture:**
- `PixelBurstPool` é um pool global com no máximo 256 partículas de 1–2 px. Cada partícula tem velocidade,
  gravidade, vida e alfa em degraus. A lógica fica em `PixelFxRules`, no `Core`.
- `HeroActionFx` é adicionado pelo `HeroController` ao próprio herói e cuida da poeira e do fantasma.
- O `EnemyController.TakeDamage` solta as faíscas.
- Um componente `PixelTrail` vai nos 3 projéteis do herói.

**Tech Stack:** Unity 6000.3.8f1, URP 2D, NUnit.

**Spec:** `docs/superpowers/specs/2026-12-05-etapa4-particulas-rastros-design.md`

## Global Constraints

- Sem `ParticleSystem`/`TrailRenderer`. Posições presas ao pixel (PPU 8).
- Tetos:
  - 256 partículas vivas; ao encher, recicla a mais velha;
  - faísca: 1 explosão por monstro a cada 0,1 s;
  - fantasma: 4 cópias.
- **Pausa congela as partículas.** Avançam só com `GameplayGate.IsActive`.
- **Camadas de desenho:**
  - poeira na Foreground, ordem −50 (acima da sombra −100, abaixo das criaturas);
  - faísca e rastro na Foreground, ordem 1001, unlit.
- Nenhuma cena ou prefab editado: tudo é criado em runtime.
- Prosa em pt-BR.

## Review Focus

1. **Run reiniciada no mesmo Play (domain reload OFF).** O pool sobrevive ou é recriado sem partículas presas.
   O estático é zerado no `OnDestroy`.
2. **Projétil reaproveitado pelo pool.** O rastro não desenha uma linha do lugar antigo para o novo: cada
   partícula é solta, sem ligação entre elas.
3. **Herói morto ou parado contra uma parede.** Nada de poeira com o herói parado: usa a velocidade real
   (`HeroController.Velocity`), não só a tecla.
4. **Tique de DoT.** Não solta faísca (`IsDotTickNow`).
5. **Golpe que mata.** Solta faísca antes do `Die`.

---

### Task 1: `PixelFxRules` + `PixelBurstPool`

**Files:**
- Create: `Assets/Scripts/Core/Visual/PixelFxRules.cs`
- Test: `Assets/Tests/EditMode/PixelFxRulesTests.cs`
- Create: `Assets/Scripts/World/PixelBurstPool.cs`

**Interfaces:**
- `PixelFxRules.AlphaStep(float t01) -> float`: degraus 1, 2/3 e 1/3, terminando em 0 (`ceil((1−t)·3)/3`).
  Fora de [0,1): 0.
- `PixelFxRules.PickSlot(float[] age, float[] life) -> int`: primeiro com `age >= life`; se não houver, o de
  maior `age`.
- `PixelFxRules.CanEmit(float now, float last, float interval) -> bool`: `now − last >= interval`.
- `PixelFxRules.DustColor(WeatherKind) -> Color`:

  | Mapa | Cor |
  |---|---|
  | Heartlands | terra (0,55, 0,42, 0,28) |
  | Arid | areia (0,85, 0,72, 0,5) |
  | Rain | lama (0,32, 0,27, 0,2) |
  | Volcanic | cinza (0,45, 0,43, 0,42) |
  | VoidFog | roxo apagado (0,45, 0,35, 0,55) |

- `PixelBurstPool.Emit(Vector2 pos, Vector2 vel, float gravity, float life, Color color, int sizePx, bool front)`:
  - estático, cria o pool sob demanda;
  - `front` = ordem 1001 unlit; senão poeira, ordem −50 lit.
- `PixelBurstPool.Burst(Vector2 pos, int count, Vector2 dir, float spread, float speed, float gravity, float life, Color color, bool front)`.
- `PixelBurstPool.ActiveCount`.

**Testes:**
- `AlphaStep(0)=1`, `AlphaStep(0.5)=2/3`, `AlphaStep(0.9)=1/3`, `AlphaStep(1)=0`;
- `PickSlot` com slot livre → esse; todos vivos → maior `age`;
- `CanEmit` com 0,05 < 0,1 → false; com 0,1 → true;
- `DustColor` diferente por mapa.

- [ ] Testes → implementar → eval: 300 emits → `ActiveCount` ≤ 256; avança, todas morrem → 0 → suíte → commit.

### Task 2: Poeira + fantasma (`HeroActionFx`)

**Files:**
- Create: `Assets/Scripts/World/HeroActionFx.cs`
- Modify: `HeroController.Awake` (`gameObject.AddComponent<HeroActionFx>()`)
- Modify: `HeroController` (`public bool IsUsingSecondaryAbility => isUsingSecondaryAbility;`)
- Modify: `Mage` (`HeroActionFx.Cloud(pos)` em `AnimationTeleportDisappearEvent` e `OnTeleportProjectileArrived`)

**Comportamento:**
- **Andando:** `GameplayGate.IsActive` e `Velocity.magnitude > 0,5`. A cada 0,25 s, 2–3 grãos nos pés:
  - saem para trás e para os lados;
  - velocidade 1,5;
  - gravidade 6;
  - vida 0,35 s;
  - cor = `DustColor` do mapa.
- **`Cloud(pos)`:** 10 grãos em círculo, velocidade 2,5, vida 0,45 s.
- **Barbarian:**
  - ao ligar o Shift (borda de subida de `IsUsingSecondaryAbility`): `Cloud`;
  - enquanto o Shift dura, a cada 0,06 s, uma cópia do sprite atual: `flipX`, mesma camada, ordem do herói −1;
  - cor (1, 0,45, 0,3, 0,5), sumindo em 0,2 s;
  - pool de 4 cópias.

- [ ] Implementar → eval (Barbarian instanciado em preview: Shift ligado → cópias aparecem; desligado → nenhuma
  nova) → suíte → commit.

### Task 3: Faíscas no acerto

**Files:**
- Modify: `Assets/Scripts/Enemies/EnemyController.cs` (`TakeDamage`, logo após `GameEvents.DamageTaken`)

**Comportamento:**
- Condições: `amount > 0`, `!IsDotTickNow()` e `CanEmit(now, lastSparkTime, 0.1)`.
- `Burst` de 4 faíscas no centro do `spriteRenderer.bounds`, na direção herói → monstro:
  - espalhamento de 70°;
  - velocidade 5;
  - gravidade 0;
  - vida 0,15 s;
  - cor branca ou amarela (1, 0,95, 0,6);
  - `front`.

- [ ] Implementar → eval (golpe → `ActiveCount` sobe; segundo golpe em < 0,1 s → não sobe) → suíte → commit.

### Task 4: Rastro nos projéteis

**Files:**
- Create: `Assets/Scripts/World/PixelTrail.cs`
- Modify: `HeroProjectile`, `MageFireball` (só na fase `Flying`) e `MageTeleportProjectile` (`Awake`:
  `AddComponent<PixelTrail>().Configure(...)`; o `Update` liga e desliga com `Emitting`)

**Interfaces:**
- `PixelTrail.Configure(Color color, float interval, float life, float gravity, int sizePx)`.
- `PixelTrail.Emitting`.

**Valores:**

| Projétil | Cor | Intervalo | Vida | Gravidade |
|---|---|---|---|---|
| Flecha | (1, 1, 0,9) | 0,02 s | 0,12 s | 0 |
| Fireball | (1, 0,55, 0,2) | 0,03 s | 0,4 s | 3 (positiva = cai) |
| Teleporte | (0,7, 0,5, 1) | 0,02 s | 0,25 s | 0 |

- [ ] Implementar → eval → suíte → commit.
- [ ] Pedir ao usuário para testar os 3 heróis. Sem push sem perguntar.
