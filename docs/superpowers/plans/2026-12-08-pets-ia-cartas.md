# Pets: IA nova, invocação do Mage e 4 cartas — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pet que foca (boss/mini boss > menos vida perto > mais perto), não se perde do herói, ataca mais do que anda; Mage nunca trava na invocação; 4 cartas novas de pet.

**Architecture:** Decisões puras em `Assets/Scripts/Core/Heroes/` (asmdef Core, testadas em EditMode); `PetController`/`PetSummoner`/heróis só consultam as regras. Cartas novas = valores novos no FIM de `CardStat` + assets em `Assets/Settings/Cards/` + entrada no `CardCatalog`.

**Tech Stack:** Unity 6000.3.8f1, C#, NUnit EditMode, Unity CLI (`unity command script eval`, `recompile`), `bash .superpowers/tools/edittests.sh`.

**Spec:** `docs/superpowers/specs/2026-12-08-pets-ia-cartas-design.md`

## Global Constraints
- Prosa, comentários e commits em pt-BR; commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; push só com confirmação.
- `CardStat`: só ACRESCENTAR no fim (valor serializado como número).
- Números redondos. Matilha: +1 pet na hora ao pegar, +1 a cada 240 s depois, teto 4 pets no total, dano cheio. Mordida Ardente: 3 s, 0,2 por nível (5 níveis) do dano do golpe por segundo. Vínculo Vital: 0,02 por nível (5 níveis). Fúria Compartilhada: ×1,5 por 5 s.
- IA: reavaliar a cada 0,25 s; "perto do pet" = 3; coleira 7 (volta ×1,5), reaparece a 14; velocidade do pet ≥ a do herói.
- Prefab/cena/asset via API do Unity com backup em `Temp/bak_*`; nunca salvar cena com edição desconhecida; `Main_Menu.unity` e `_TestScene.unity` têm edições do usuário — fora dos commits salvo confirmação.
- Testar no Play a partir do Main_Menu; suíte só quando há código novo.

## Review Focus
- Alvo que morre DURANTE o golpe do pet (Die tocando, IsDead true) — pet não fica batendo em cadáver nem trava `isAttacking`.
- Herói muito rápido (cartas de velocidade no máximo) — pet acompanha e nunca fica fora da tela por mais de um instante.
- Matilha pega com 4 pets já em campo (Segunda Fênix + base…) — não invoca acima de 4.
- Invocação durante a chama "infinita" (nível 10) + dano no Mage — Mage não trava.
- Run nova depois de uma run com Matilha — contagem e relógio da Matilha zeram.

---

### Task 0: Fechar a linha de upgrades (pendente)
**Files:** já modificados — `Assets/Scripts/Player/HeroCards.cs`, `Assets/Scripts/UI/BuildPanelUI.cs`, `Assets/Scripts/Core/Cards/BuildView.cs`, `Assets/Localization/UI Text*.asset`, `Traducao/textos-ptbr.csv`; `_TestScene.unity` (2 linhas do Label + Row_Upgrades do usuário).
- [ ] Suíte verde (`bash .superpowers/tools/edittests.sh`).
- [ ] Play: pegar 2+ upgrades, abrir a tela de cartas → Row_Upgrades mostra ícone + nível; trocar tema pra Gold → Background_Build vira `Gold/Shop_UI_1`.
- [ ] Commit sem a cena; perguntar ao usuário se a `_TestScene` entra.

### Task 1: `PetTargetRules` (regra pura)
**Files:** Create `Assets/Scripts/Core/Heroes/PetTargetRules.cs`; Test `Assets/Tests/EditMode/PetTargetRulesTests.cs`
**Interfaces — Produces:**
- `public struct PetTargetCandidate { public Vector2 position; public float health; public bool isBossOrMini; public bool alive; }`
- `public static int PetTargetRules.Pick(IReadOnlyList<PetTargetCandidate> c, Vector2 petPos, Vector2 ownerPos, float chaseRadius, int currentIndex)` → índice ou -1. Filtra `alive` e distância ao DONO ≤ chaseRadius. Ordem: boss/mini mais perto do pet → menor `health` entre os a ≤ `NearPetRadius` (3) do pet → mais perto do pet. Mantém `currentIndex` se ainda válido e nenhum candidato de prioridade MAIOR existir (boss aparecendo troca; "menos vida" não troca alvo comum válido).
- `public enum PetLeash { Free, Return, Teleport }`; `public static PetLeash PetTargetRules.Leash(float distToOwner)` — >14 Teleport, >7 Return, senão Free. Constantes `NearPetRadius=3f, ReturnDistance=7f, TeleportDistance=14f, ReturnSpeedMultiplier=1.5f, RetargetInterval=0.25f`.
- `public static float PetTargetRules.Speed(float petSpeed, float heroSpeed, PetLeash leash)` = max(petSpeed, heroSpeed) × (Return ? 1,5 : 1).
- [ ] Testes (RED por erro de compilação): `Boss_no_raio_ganha_de_tudo`, `Menos_vida_perto_do_pet_ganha_do_mais_perto`, `Fora_do_raio_do_dono_ou_morto_nao_conta`, `Alvo_atual_valido_fica_ate_aparecer_boss`, `Alvo_atual_morto_troca`, `Coleira_7_volta_14_teleporta`, `Velocidade_nunca_abaixo_do_heroi_e_volta_mais_rapido`, `Lista_vazia_devolve_menos_um`.
- [ ] Implementar; testes verdes (`--filter PetTargetRulesTests`).
- [ ] Commit `feat(pet): regra de alvo e coleira do pet`.

### Task 2: `PetController` usa a regra
**Files:** Modify `Assets/Scripts/Enemies/PetController.cs`; Modify `Assets/Scripts/Player/Heroes/HeroController.cs` (getter público `public float CurrentMoveSpeed => EffectiveMoveSpeed;`).
**Interfaces — Consumes:** Task 1.
- Retarget a cada `RetargetInterval`: monta candidatos de `Physics2D.OverlapCircleAll(owner, chaseRadius)` com tag Enemy → `EnemyController` (dedup; `alive = !IsDead`, `isBossOrMini = IsBoss || IsMiniBoss`, `health` = vida atual — expor `public float CurrentHealth => stats.health;` no EnemyController se não existir). Buffers reaproveitados (zero GC por frame).
- Ataque: se a hitbox da direção do monstro mais próximo já encosta em algum monstro vivo (`hitbox.IsTouching` com qualquer collider Enemy, ou distância ≤ contactRange a qualquer candidato), para e ataca virado pra ele — não só o alvo.
- Coleira: `Leash(distToOwner)`; Return → larga alvo e vai ao dono com `Speed(...)`; Teleport → posição = dono + offset do `teleportPoint` (ou dono) + `PixelBurstPool.Burst` cinza (fumaça, 8 px) na saída e na chegada; larga alvo.
- Velocidade: `Speed(moveSpeed, hero.CurrentMoveSpeed, leash)`.
- [ ] Recompilar; suíte verde.
- [ ] Play (Ranger Beastmaster e Mage Phoenix Pact): boss a 4 → pet vai no boss; herói anda rápido 20 s → pet nunca >14 por mais de 1 frame (eval amostrando distância); monstro teletransportado (WorldPopulationManager) → pet larga. Screenshot.
- [ ] Commit `feat(pet): IA foca boss/menos vida, coleira e acompanha o herói`.

### Task 3: Mage não trava na invocação
**Files:** Create `Assets/Scripts/Core/Heroes/MageActionRules.cs`; Test `Assets/Tests/EditMode/MageActionRulesTests.cs`; Modify `Assets/Scripts/Player/Heroes/Mage.cs:224-236`.
- Primeiro reproduzir no Play: Mage Phoenix Pact, `mage_primary_duration` nível 10 via eval, pedir invocação e disparar DamageTrigger no mesmo frame → registrar se `isAttacking` fica true > 5 s. Anotar no ledger.
- `public static bool MageActionRules.FailsafeExpired(bool isPrimaryFlame, int extraCycles, float elapsed, float maxDuration, float cycleSeconds)` — limite infinito SÓ quando `isPrimaryFlame && extraCycles == PrimaryDuration.Infinite`; senão `elapsed >= maxDuration + (isPrimaryFlame ? extraCycles*cycleSeconds : 0)`.
- Mage: flag `isSummoningPet` (true em UpdatePetSummon, false no fim/failsafe); `isPrimaryFlame = isAttacking && !isSummoningPet && <ação atual é o primário>` (usar o flag que já marca o primário em andamento).
- [ ] Testes: `Invocacao_expira_mesmo_com_chama_infinita`, `Chama_infinita_nao_expira`, `Chama_com_ciclos_extras_soma_ciclos`. RED → verde.
- [ ] Play: repetir a reprodução → Mage livre em ≤3 s.
- [ ] Commit `fix(mage): invocação do pet nunca trava com chama infinita`.

### Task 4: Matilha
**Files:** Modify `Assets/Scripts/Core/Cards/CardDefinition.cs` (fim do enum: `Pack, SearingBite, VitalBond, SharedFury`); Create `Assets/Scripts/Core/Heroes/PackRules.cs`; Test `Assets/Tests/EditMode/PackRulesTests.cs`; Modify `PetSummoner.cs`, `Mage.cs`, `Ranger.cs`, `HeroCards.cs` (relógio da Matilha).
- `public static int PackRules.ExtraPets(bool hasPack, float secondsSincePicked, int otherPets, int maxPets = 4)` = hasPack ? min(1 + floor(t/240), max(0, maxPets − otherPets)) : 0. `otherPets` = base + Segunda Fênix.
- `PetSummoner`: `ExtraPets` vira soma de `HalfDamageExtras` (Segunda Fênix) + `PackExtras`; `public bool IsHalfDamage(int index)` = index ∈ [Base, Base+HalfDamageExtras). Mage/Ranger usam isso no lugar de `i >= BasePetCount`.
- Relógio: `HeroCards` guarda `PackPickedAt` (RunElapsed no Grant da carta com stat Pack; zera no HandleRunStart). Herói atualiza `PackExtras` 1×/s.
- [ ] Testes: `Sem_carta_zero`, `Na_hora_ganha_um`, `A_cada_240s_mais_um`, `Teto_4_contando_os_outros` (otherPets 2, t 999 → 2), `Ja_com_4_nao_ganha`.
- [ ] Play: Mage com Matilha → pet 2 na hora; avançar 240 s (jt) → 3. Commit `feat(cartas): Matilha`.

### Task 5: Mordida Ardente + Vínculo Vital
**Files:** Modify `PetController.cs` (`[SerializeField] StatusEffectType biteEffect`; Phoenix = Fire; Bear e BloodElemental = Bleeding (pedido do usuário) — prefabs via API com backup); Create `Assets/Scripts/Core/Heroes/PetHitRules.cs`; Test `PetHitRulesTests.cs`.
- `PetHitRules.BiteDps(float hitDamage, float searing)` = hitDamage × searing; `PetHitRules.BiteDuration = 3f`; `PetHitRules.Heal(float totalDamage, float vital)` = totalDamage × vital.
- No `AnimationAttackHitEvent`: por monstro atingido, se searing>0 → `ApplyStatusEffect(biteEffect, 3, dps)`; soma o dano e cura o herói `HealFromCard(Heal(...))`.
- [ ] Testes de valor (nível 1 e 5). Play: herói perde vida, pet bate → vida sobe; monstro mordido queima. Commit `feat(cartas): Mordida Ardente e Vínculo Vital`.

### Task 6: Fúria Compartilhada
**Files:** Modify `Assets/Scripts/Core/GameEvents.cs` (`public static event Action OnUltimateUsed` + `UltimateUsed()`), `HeroController.TryUseUltimate` (dispara depois de `UseUltimate()`), `Mage.cs`/`Ranger.cs` (assinam: se Sum(None, SharedFury) > 0 → `pet.ApplyTemporaryDamageBonus(1.5f, 5f)` em todos).
- `PetController.ApplyTemporaryDamageBonus` hoje SOBRESCREVE (conflito com Fênix Vingativa): passar a guardar o MAIOR multiplicador ativo e a maior duração restante. Regra pura `PetHitRules.MergeBonus(curMult, curLeft, newMult, newLeft)` com teste `Bonus_maior_vence_e_duracao_maior_fica`.
- [ ] Play: Ultimate → dano do pet ×1,5 por 5 s. Commit `feat(cartas): Fúria Compartilhada`.

### Task 7: Assets, catálogo e tradução
- 4 assets (via API, backup): `Assets/Settings/Cards/Stats/stat_pack.asset` (kind Stat, stat Pack, maxLevel 1), `stat_shared_fury.asset` (Stat, SharedFury, 1), `Assets/Settings/Cards/Items/item_searing_bite.asset` (Item, SearingBite, valuePerLevel 0.2, maxLevel 5, healthPerLevel 0.1 como o Primal Bond), `item_vital_bond.asset` (Item, VitalBond, 0.02, 5, healthPerLevel 0.1); todos `requiredTags` = Pet (8), heroId vazio, ícone reaproveitado da folha Icons. Adicionar ao `Assets/Resources/CardCatalog.asset`.
- Textos EN no asset (`{0}` = valor do nível); rodar `L10nContentSync` + `L10nSpreadsheet.Export` (PT-BR: Matilha, Mordida Ardente, Vínculo Vital, Fúria Compartilhada).
- [ ] `CardRulesTests`/catálogo verdes; Play: cartas aparecem só com spec de pet. Commit `feat(cartas): assets e textos das 4 cartas de pet`.

### Final
- [ ] Suíte completa; self-review do branch (sem subagente); memória `project_*` atualizada; relatório com rulings; perguntar antes de qualquer push.
