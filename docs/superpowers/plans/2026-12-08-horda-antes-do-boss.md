# Horda troca antes do boss — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (inline, escolhido pelo usuário no pacote alpha 0.2).

**Goal:** bosses a 1:00 + 2:40×n, horda do tier N completa quando o boss N nasce, T10 como horda, divisão da horda com 2 bosses vivos, Dark Channeler fora do mini boss.

**Architecture:** `RunSchedule` muda a fórmula do nascimento e das trocas (rampa termina no boss). Regra pura nova `HordeTierRules.Roll` combina a mistura do cronograma com os tiers dos bosses vivos; `WorldPopulationManager.RollRunTier` usa ela com os tiers vindos de `WorldBossSpawnManager`.

**Spec:** docs/superpowers/specs/2026-12-08-horda-antes-do-boss-design.md

## Global Constraints
- `firstBossSeconds = 60`, `bossIntervalSeconds = 160`, `tierRampSeconds = 60`, `runSeconds = 1500` (asset pela API).
- Sem alocação por frame em `HordeTierRules.Roll`.

## Review Focus
- Lista de bosses com tier vazio (-1/0) não quebra as trocas.
- 3 bosses vivos de tiers diferentes: divisão em 3.
- Boss vivo de tier mais baixo depois que o próximo já morreu: ainda divide.

---

### Task 1: Cronograma novo (RunSchedule + RunSettings)
**Files:** `RunSettings.cs` (+`firstBossSeconds`), `RunSchedule.cs`, `Resources/RunSettings.asset`, `RunScheduleTests.cs`, `BossDrawTests.cs`.
- Testes: com tiers 1..10, first 60, interval 160, ramp 60: `BossSpawnSecond(0)=60`, `(1)=220`, `(9)=1500`; `SlotsDueBy(59)=0`, `(60)=1`, `(219)=1`, `(220)=2`; `TierShares(159)` → só T1; `(190)` → T1/T2 com shareA 0,5; `(220)` → só T2; `(1470)` → T9/T10 0,5; `(1500)` → só T10; `CurrentTier(1500)=10`.
- Implementar: `BossSpawnSecond(slot) = first + slot*interval`; `SlotsDueBy` coerente; troca para o tier T começa em `BossSpawnSecond(1º slot do T) − ramp` e termina no boss; T10 incluído; nunca volta no tempo.
- Commit `feat(run): horda troca antes do boss e T10 volta como horda`.

### Task 2: Divisão com bosses vivos
**Files:** criar `Assets/Scripts/Core/AI/HordeTierRules.cs`; `WorldBossSpawnManager` (`CollectAliveBossTiers(List<int>)`); `WorldPopulationManager.RollRunTier`; teste `HordeTierRulesTests.cs`.
- `public static int Roll(int n, int tierA, float shareA, int tierB, List<int> aliveBossTiers, float random01)`.
- Testes: sem boss → cronograma; boss T3 vivo com cronograma 100% T4 → 50/50 (random 0,25 → 3, 0,75 → 4); boss T4 vivo na rampa T4→T5 → segue rampa; bosses T3 e T4 vivos com cronograma T4 → 50/50; 3 tiers → terços.
- Commit `feat(horda): divide entre os tiers dos bosses vivos`.

### Task 3: Dark Channeler fora do mini boss
**Files:** `BossDefinitionSO.cs` (`canBeMiniBoss = true`), asset do Dark Channeler (false, pela API), `WorldPopulationManager.BuildMiniBossPool`, teste de asset.
- Commit `feat(mini-boss): Dark Channeler não vira mini boss`.

### Task 4: Fechamento
Suíte verde; Play pelo Main_Menu: 1º boss a 1:00, T2 completo a 3:40, T10 no fim; memória; perguntar antes de push.
