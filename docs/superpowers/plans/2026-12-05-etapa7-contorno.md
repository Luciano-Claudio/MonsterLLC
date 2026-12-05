# Etapa 7 — Contorno + aura — Plano

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** contorno de 1 px no herói e no pet, e aura pulsando em boss (vermelho) e mini boss (dourado).

**Spec:** `docs/superpowers/specs/2026-12-05-etapa7-contorno-design.md`

## Global Constraints

- Contorno de 1 px, lit, com a cor própria: não é pintado pelo flash nem pelo gelo, e herda só o alfa do sprite.
- O material só é trocado se o atual for o Sprite-Lit-Default.
- O pulso para com a pausa (`GameplayGate`).
- Prosa em pt-BR.

## Review Focus

1. **Boss que morre e volta ao pool:** a aura não pode sobrar num monstro comum reaproveitado. Se a flag desliga,
   o contorno some.
2. **Sprite com material especial:** não é trocado.
3. **Flash de dano:** a cor do sprite muda e o contorno não.

### Task 1: `OutlineRules` + testes

- `OutlineKind { Hero, Pet, Boss, MiniBoss }`.
- `ColorFor(OutlineKind) -> Color`:
  - herói (1, 0,95, 0,8, 0,8);
  - pet (1, 0,95, 0,8, 0,5);
  - boss (1, 0,25, 0,2, 1);
  - mini boss (1, 0,75, 0,25, 1).
- `Pulses(OutlineKind)`: só boss e mini boss.
- `PulseAlpha(float time)`: de 0,4 a 1, a 1 Hz.

### Task 2: Shader + `SpriteOutline` + encaixes

- Shader `MonsterLLC/Sprite-Lit-Outline`, mais o material em `Resources/Visual/SpriteLitOutline.mat`, gerado pelo
  menu `Tools/Luz/Criar material de contorno`.
- `SpriteOutline`:
  - `Apply(SpriteRenderer, OutlineKind)` e `Remove(SpriteRenderer)`;
  - MPB com `_OutlineColor`;
  - pulso no `Update`.
- Encaixes:
  - `HeroActionFx.Awake` (herói);
  - `PetController.Awake` (pet);
  - `EnemyController`: ao ligar boss ou mini boss, e ao desligar.
- Eval:
  - o shader compila;
  - herói, pet e boss recebem a cor certa;
  - material especial não é trocado;
  - `Remove` volta ao material original.

Cada task: implementar → eval → suíte → commit. No fim, o usuário testa. Sem push sem perguntar.
