# Barbarian — rework das especializações: plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: superpowers:executing-plans (execução nativa, como no Blood Mage) ou
> superpowers:subagent-driven-development. Passos com caixinha (`- [ ]`).

**Objetivo:** Terremoto vira tank (Rachadura que prende e couraça) e Sede de Sangue vira **Lâminas Despertas**,
um DPS de espadas flutuantes sem nenhum dano contínuo.

**Arquitetura:** os números ficam numa classe pura `BarbarianSpecRules`, com testes de EditMode. O `Barbarian.cs`
lê essa classe. A `GroundCrack` reaplica a lentidão em quem está dentro dela. O `CompanionSummoner` passa a dar
1 espada de início no DPS. Cartas, textos e etiquetas mudam por eval na API do Unity, nunca editando YAML à mão.

**Stack:** Unity 6000.3.8f1 (domain reload OFF), C#, NUnit EditMode, ferramentas em `.superpowers/tools/`.

**Spec:** `docs/superpowers/specs/2026-12-12-barbarian-rework-especializacoes-design.md`

## Restrições globais

- Tudo em pt-BR na conversa; textos do jogo em EN + pt-BR. O pt-BR é revisado pelo usuário na planilha.
- Barbarian usa **espada**: nunca escrever "machado" ou "axe".
- Valores de carta redondos: 10%, 5%, 20%.
- O id `barbarian_bloodlust` **não muda**; só o nome mostrado.
- Branch `barbarian-rework`, criada a partir de `blood-mage` (precisa da IA de pets nova).
- Commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Nunca `git stash`.
  Nunca commitar edições do usuário: monster prefabs/anims, `Main_Menu.unity`, `RunSettings.asset`, `Icons.png`,
  `ChakraPetch*`, `Rogue.prefab`, `cleric_penance`, `paladin_*`, `Clone_Rogue*`.
- Prefab: backup em `.superpowers/backup/` e `git diff` antes de salvar.
- Suíte completa só quando o código mudou. Testes em Play só na Task 6 (mudança grande, liberado pelo usuário).
- Linha de CSV que já existe: trocar no lugar antes de `L10nSpreadsheet.Export()`.

## Foco da revisão

1. Boss e mini boss na Rachadura: lentidão de 25% (até 40% com Fenda Pesada no máximo) e **nunca** atordoados.
2. Trocar de especialização no meio da run (Terremoto ↔ Lâminas): as espadas somem no Terremoto, a couraça some
   no DPS e não sobra lentidão.
3. Sobrar algum Sangramento no DPS: golpe, Lâminas Trovejantes, `ApplyCompanionHit`, Sangramento Perfurante.
4. Couraça somada à Fúria Protetora e às cartas gerais de armadura sem passar de 100% (o `TakeDamage` já limita;
   conferir).
5. Fúria acabando com as espadas ainda rápidas: a velocidade tem que voltar a 1×.

---

### Task 1: Regras puras + CardStats

**Arquivos:**
- Criar `Assets/Scripts/Core/Heroes/BarbarianSpecRules.cs`
- Criar `Assets/Tests/EditMode/BarbarianSpecRulesTests.cs`
- Modificar `Assets/Scripts/Core/Cards/CardDefinition.cs`: acrescentar `CrackSlow, StoneSkin, BladeDamage` **no
  fim** do enum `CardStat`.

**Interfaces produzidas (`BarbarianSpecRules`):**
- `const string EarthquakeId = "barbarian_earthquake", BladesId = "barbarian_bloodlust"`
- `const float TankDamageReductionPercent = 30f, TankMaxHealthBonusPercent = 50f`
- `const float StunSeconds = 0.5f, BladeShare = 0.6f, FuryBladeSpeed = 1.5f`
- `const int MaxBlades = 5`
- `float SlowFraction(float cardSlow, bool bossOrMini)`: 0,5 + cartas, no máximo 0,8; boss = metade.
  Devolve a fração de lentidão; o multiplicador de velocidade é `1 - fração`.
- `float StoneSkinPercent(float cardSum)`: `cardSum × 100` (a carta vale 0.05 por nível).
- `int BladeCount(bool blades, int cardLevel)`: DPS = `min(1 + nível, 5)`; Terremoto = 0.
- `float BladeDamage(float cardSum)`: `1 + cardSum` (o multiplicador das Lâminas Afiadas).

- [ ] **Step 1: testes (vermelho)**
  - `SlowFraction(0,false)=0.5`, `(0.3f,false)=0.8`, `(0.6f,false)=0.8`, `(0,true)=0.25`, `(0.3f,true)=0.4`
  - `StoneSkinPercent(0.2f)=20`
  - `BladeCount(true,0)=1`, `(true,4)=5`, `(true,9)=5`, `(false,4)=0`
  - `BladeDamage(1f)=2`
- [ ] **Step 2:** `rc.sh`; falha por falta dos símbolos.
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh BarbarianSpecRulesTests` → verde.
- [ ] **Step 5:** commit `feat(barbarian): regras das especializações tank e Lâminas`.

### Task 2: Terremoto — Rachadura que prende + couraça

**Arquivos:** `Assets/Scripts/Player/Heroes/GroundCrack.cs`, `Assets/Scripts/Player/Heroes/Barbarian.cs`

- `GroundCrack`: novo `public void SetSlow(float commonFraction, float bossFraction)`. No `Update`, depois do gate
  `GameplayGate`, para cada inimigo vivo em `overlapCount`: `ApplyExternalSlow(1 - fração, 0.2f)`. A fração de
  boss vale para `IsBoss || IsMiniBoss`.
- `Barbarian`:
  - `bloodlust` passa a se chamar `blades`. Usar `BarbarianSpecRules.BladesId`.
  - Toda fenda criada no Terremoto chama `SetSlow`, com `SlowFraction(Cards.Sum(None, CrackSlow), ...)`.
  - No golpe que abre a fenda, os monstros **comuns** atingidos recebem `StatusEffectType.Stun` por
    `StunSeconds`.
  - Os overrides existentes **somam** a couraça no Terremoto:
    - `GetConditionalDamageReductionPercent`: + `TankDamageReductionPercent` + `StoneSkinPercent`;
    - `GetConditionalMaxHealthBonusPercent`: + `TankMaxHealthBonusPercent`.
- [ ] **Step 1:** teste de regra, se faltar algum caso. O comportamento em si fica para o Play da Task 6.
- [ ] **Step 2:** implementar; `rc.sh` sem erros.
- [ ] **Step 3:** commit `feat(barbarian): Terremoto prende na Rachadura e aguenta mais`.

### Task 3: Lâminas Despertas — espadas como mecânica, sem dano contínuo

**Arquivos:** `Barbarian.cs`, `Assets/Scripts/Player/CompanionSummoner.cs`, `Assets/Scripts/Core/Heroes/CompanionRules.cs`,
`Assets/Prefabs/Heros/Barbarian/AwakenedWeapon.prefab` (por eval, com backup), `CompanionRulesTests.cs` e
`PetHitRulesTests.cs` (ajustar os valores antigos).

- `CompanionSummoner.Update`: se o herói for `Barbarian`, a quantidade de espadas vem de
  `BarbarianSpecRules.BladeCount(barbarian.IsBlades, nível da carta)`; senão continua `CompanionRules.WeaponCount`.
  Espadas acima do desejado somem (`Disappear`). Isso cobre a troca para o Terremoto.
- `CompanionRules.WeaponShare` passa a 0,6, e o prefab `AwakenedWeapon` grava `heroDamageShare: 0.6`.
  `BarbarianSpecRules.BladeShare` é a fonte; `WeaponShare` aponta para ela.
- Dano da espada × `BladeDamage(Cards.Sum(None, BladeDamage))`, aplicado com `ApplyMultipliers` nas espadas vivas
  (`OnCardsChanged`).
- Fúria: ao começar e ao acabar, as espadas recebem velocidade de ação `FuryBladeSpeed` ou 1.
- Remover todo Sangramento no DPS:
  - o sangramento do golpe (`bloodlustBleedPercentOfHit`) e o das Lâminas Trovejantes (`SetBleed`);
  - o ramo de Sangramento em `ApplyCompanionHit`: no DPS, a espada não faz nada extra;
  - o Sangramento Perfurante, que fica desligado no DPS.
- `public bool IsBlades => blades;`
- [ ] **Step 1:** ajustar os testes antigos (`WeaponShare` 40 → 60) e ver ficarem vermelhos.
- [ ] **Step 2:** implementar; `rc.sh` sem erros; `edittest-filter.sh CompanionRulesTests` e `PetHitRulesTests` verdes.
- [ ] **Step 3:** commit `feat(barbarian): Lâminas Despertas — espadas no lugar do sangramento`.

### Task 4: Especializações, cartas e textos

**Por eval** (`.superpowers/tools/evals/barbarian-rework-assets.cs`, no padrão de `bloodmage-cards.cs`):

- **Etiquetas:**
  - `barbarian_earthquake.tags` = `Tank|Earthquake|Melee|Size|UltProjectile` (2960; confirmar)
  - `barbarian_bloodlust.tags` = `Melee|Size|UltProjectile` (2688)
- **Nomes e descrições:**
  - `spec.barbarian_bloodlust.name` = "Awakened Blades" / "Lâminas Despertas"
  - `spec.barbarian_bloodlust.desc` = "You start with a floating sword that fights on its own. More swords, more damage — no bleeding." / "Você começa com uma espada flutuante que luta sozinha. Mais espadas, mais dano — sem sangramento."
  - `spec.barbarian_earthquake.desc` = "Your swing splits the ground: enemies in the crack are slowed and the hit stuns them. You take 30% less damage and have 50% more life." / "Seu golpe racha o chão: quem fica na fenda anda devagar e o golpe atordoa. Você recebe 30% menos dano e tem 50% mais vida."
- **Cartas:**
  - `barbarian_awakened_weapon`: `requiredTags = None`, `excludedTags = Tank`, para só o DPS ver.
  - `barbarian_primary_area`: `requiredTags = Earthquake`.
- **Cartas novas** em `Assets/Settings/Cards/Upgrades/Barbarian/`, `heroId` "Barbarian":

  | id | EN | pt-BR | estatística | valor/nível | níveis | etiquetas |
  |---|---|---|---|---|---|---|
  | `barbarian_crack_slow` | "Heavy Crack" / "+{0} Crack Slow" | "Fenda Pesada" / "+{0} de Lentidão da Rachadura" | `CrackSlow` | 0.1 | 3 | requer `Earthquake` |
  | `barbarian_stone_skin` | "Stone Skin" / "-{0} Damage Taken" | "Pele de Pedra" / "-{0} de Dano Recebido" | `StoneSkin` | 0.05 | 4 | requer `Tank` |
  | `barbarian_sharp_blades` | "Sharp Blades" / "+{0} Sword Damage" | "Lâminas Afiadas" / "+{0} de Dano das Espadas" | `BladeDamage` | 0.2 | 5 | exclui `Tank` |

- Catálogo, `L10nContentSync`, pt-BR e `L10nSpreadsheet.Export()`. As linhas de CSV que já existem são trocadas
  no lugar.
- [ ] **Step 1:** rodar o eval; conferir com um eval de etiquetas (no padrão de `bloodmage-cards-check.cs`):
  - nenhuma carta de Sangramento ou DoT, nem `barbarian_primary_area`, para o DPS;
  - nenhuma `barbarian_awakened_weapon` nem `barbarian_sharp_blades` para o Terremoto.
- [ ] **Step 2:** commit `feat(barbarian): cartas e textos do rework`.

### Task 5: Auto Play e textos de habilidade

- Tooltip das habilidades (`Barbarian.cs`, perto da linha 840): mostrar a lentidão no Terremoto e esconder a área
  da Rachadura no DPS.
- O Auto Play não muda: a Fúria continua usando `BarbarianWantsFury`.
- [ ] **Step 1:** `rc.sh`; commit junto com a Task 6 se for pequeno.

### Task 6: Teste em jogo + suíte

Eval `.superpowers/tools/evals/barbarian-rework.cs` pelo Main_Menu, Badlands, primeiro o DPS e depois o
Terremoto, com Auto Play:

- **Terremoto:**
  - monstro comum na fenda com velocidade a 50%; boss a 75%;
  - atordoamento no golpe só em comuns;
  - vida máxima ×1,5;
  - dano recebido -30% (comparar um `TakeDamage` de 100);
  - 0 espadas.
- **DPS:**
  - 1 espada de início; com a carta no nível 4, 5 espadas;
  - golpe da espada = 60% do herói;
  - na Fúria, velocidade da espada 1,5×, voltando a 1× no fim;
  - 0 monstros sangrando por causa do Barbarian;
  - sem couraça.
- **Troca no meio da run:** espadas a 0 e couraça ligada.
- **Cartas oferecidas:** nenhuma fora da especialização.
- 0 erros.

- [ ] **Step 1:** rodar e ler o resultado.
- [ ] **Step 2:** `edittests.sh` completo (1162 + novos, só os 3 BagTests conhecidos falhando).
- [ ] **Step 3:** commit; memória do Barbarian; relatório em pt-BR com cartas, especializações e números concretos.
