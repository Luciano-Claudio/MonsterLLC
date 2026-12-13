# Druid — rework das especializações: plano de implementação

> **Para agentes:** SUB-SKILL OBRIGATÓRIA: superpowers:executing-plans (execução nativa) ou
> superpowers:subagent-driven-development. Passos com caixinha (`- [ ]`).

**Objetivo:** Primal Fury vira "tanque de impacto" (sem veneno, golpes +50%, Cabeçada que puxa e atordoa, Couro
Grosso) e Verdant Grace vira "veneno e fungos" (vinha 40% + veneno 100%/4 s, Folhas no mesmo veneno, Coruja que
solta fungos caçadores).

**Arquitetura:** números em `DruidRules` (classe pura, EditMode). Fungo num componente próprio e leve
`DruidFungus` (sem `PetController`, sem etiqueta Pet), com clipes e controller montados por um builder de Editor no
molde do `RangerWolfPetBuilder`. A puxada da Cabeçada reaproveita `HeroStateCardEffects.PullAround` com um
overload de duração. Couro Grosso entra na redução condicional do Druid (`GetConditionalDamageReductionPercent`),
somada à do Rugido com teto. Cartas, etiquetas e textos por eval na API do Unity, nunca YAML à mão.

**Stack:** Unity 6000.3.8f1 (domain reload OFF), C#, NUnit EditMode, ferramentas em `.superpowers/tools/`
(`rc.sh`, `edittest-filter.sh <Classe>`, `edittests.sh`, `play-from-menu.sh`).

**Spec:** `docs/superpowers/specs/2026-12-14-druid-rework-especializacoes-design.md`

## Restrições globais

- Conversa em pt-BR; textos do jogo em EN + pt-BR, pt-BR revisado pelo usuário em `Traducao/textos-ptbr.csv`.
- Ids `druid_primal_fury` e `druid_verdant_grace` **não mudam**; etiquetas continuam 656 (`Tank|Size|Melee`) e
  1089 (`Dot|Heal|Prefab`).
- Sprites do fungo em `Assets/Sprites/Heros/Druid/Shift/Fungus/` (PPU 8, já fatiados): **1ª linha = `e`, 2ª linha =
  `w`** (`Attack` 9+9, `Idle` 20+20, `Jump` 6+6; `Die` 11, uma direção).
- Boss e mini boss nunca são puxados (`AbyssRules.ShouldPull`); atordoamento deles pela metade (`AbyssRules.BossStun`).
- Valores de carta redondos e por nível (tabela da Task 5).
- Branch `rebalanceamento`. Commit com caminhos explícitos e `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
  Nunca `git stash`. Nunca commitar edições do usuário: monster prefabs/anims, `Clone_Rogue*`, `Rogue.prefab`,
  `Goblin_King.prefab`, `ChakraPetch*`, `RunSettings.asset`, a posição no `Slug.prefab`, ícones do `Ranger.prefab`.
- Prefab/controller: backup em `.superpowers/backup/` e `git diff` antes e depois de salvar por eval.
- Evals com objeto criado: `NewPreviewScene`. Evals em Play: perfil de teste (`PermanentGold.UseFileForTests`) e
  limpar estáticos no fim.
- `testAlwaysOfferCards` vazio antes de qualquer merge/push/build. Perguntar antes de cada push/merge.
- Suíte completa só quando código mudou; Play só na Task 6.

## Foco da revisão

1. Fungos órfãos: Druid morre, troca de spec ou a run acaba com fungos vivos → todos somem (`DruidFungus.ClearAll`),
   nenhum fica caçando sem dono nem vaza para a próxima run (estático limpo).
2. Alvo do fungo morre ou é destruído no meio do pulo/ataque → o fungo procura outro (sem `MissingReference`) e esse
   alvo **não** conta nos 3.
3. Só há monstros já envenenados perto → o fungo ataca mesmo assim (preferir não envenenado não é exigir); nunca
   ataca o mesmo monstro 2 vezes.
4. Cabeçada do **clone** (carta Clone, Feral) também puxa com raio 12 e não envenena.
5. Couro Grosso + Rugido somados não passam do teto (`ThickHideCapPercent`), e Couro Grosso não vale na Verdant.

---

### Task 1: Regras puras + CardStats

**Arquivos:**
- Modificar `Assets/Scripts/Core/Heroes/DruidRules.cs` e `Assets/Tests/EditMode/DruidRulesTests.cs` (criar se não
  existir).
- Modificar `Assets/Scripts/Core/Cards/CardDefinition.cs`: acrescentar **no fim** de `CardStat`: `ThickHide,
  FungusTargets`.

**Interfaces produzidas (`DruidRules`):**
- Saem: `FeralPoison*` (na Task 3) e `VinePoison*` (na Task 4), junto com as chamadas.
- `const float FeralHitBonus = 1.5f` 🔢
- `const float HeadbuttPullRadius = 12f, HeadbuttPullSeconds = 0.2f, HeadbuttStun = 2f` 🔢
- `const float ThickHidePercentPerLevel = 10f` (a carta guarda 0.1/nível), `ThickHideCapPercent = 80f` 🔢
- `float DamageReductionPercent(bool feral, bool roaring, float roarPercent, float thickHideSum)` = Verdant 0; Feral
  `min(cap, (roaring ? roarPercent : 0) + thickHideSum × 100)`
- `const float VineHitShare = 0.4f, PoisonPerSecond = 1f, PoisonSeconds = 4f` 🔢
- `float PoisonDps(float baseDamage)` = `max(0, baseDamage) × PoisonPerSecond`
- `const float FungusInterval = 0.5f, FungusSeekRadius = 8f, FungusLifetime = 10f; const int FungusMaxAlive = 8,
  FungusBaseTargets = 3` 🔢
- `int FungusTargets(float cardSum)` = 3 + `RoundToInt(cardSum)`
- `int PickFungusTarget(IReadOnlyList<float> distances, IReadOnlyList<bool> poisoned, float radius)`: índice do mais
  perto **não** envenenado dentro do raio; se nenhum, o mais perto envenenado dentro do raio; nenhum → -1.

- [ ] **Step 1: testes (vermelho):** `DamageReductionPercent(false, true, 50, 0.3f)=0`; `(true,false,50,0.3f)=30`;
  `(true,true,50,0.3f)=80`; `(true,true,50,0)=50`; `PoisonDps(40)=40`, `(-1)=0`; `FungusTargets(0)=3`, `(3)=6`;
  `PickFungusTarget({2,1,5},{false,true,false},8)=0`; `({1,3},{true,true},8)=0`; `({9},{false},8)=-1`; `({},{},8)=-1`.
- [ ] **Step 2:** `rc.sh` → falha por símbolos ausentes (as constantes antigas ficam nesta task).
- [ ] **Step 3:** implementar.
- [ ] **Step 4:** `edittest-filter.sh DruidRulesTests` → verde.
- [ ] **Step 5:** commit `feat(druid): regras das especializações novas`.

### Task 2: Fungo — clipes, prefab e componente

**Arquivos:**
- Criar `Assets/Editor/DruidFungusBuilder.cs` (menu `Tools/Cards/Build Druid Fungus`), no molde do
  `RangerWolfPetBuilder`:
  - clipes em `Assets/Animation/Heros/Druid/Fungus/`: `idle_e`/`idle_w` (Idle 0–19 / 20–39, loop),
    `jump_e`/`jump_w` (Jump 0–5 / 6–11, loop), `attack_e`/`attack_w` (Attack 0–8 / 9–17, sem loop), `die` (Die
    0–10, sem loop); 12 fps 🔢; **sem** Animation Events.
  - `Fungus.controller` com os 7 estados de mesmo nome (sem transições; o script toca por nome), default `idle_e`.
  - `Assets/Prefabs/Heros/Druid/Fungus.prefab`: `SpriteRenderer` (sorting layer/ordem copiados do `Vine.prefab`),
    `Animator` com o controller, `DruidFungus`. **Sem collider** (monstro não ataca fungo).
- Criar `Assets/Scripts/Player/Heroes/DruidFungus.cs`:
  - `public static IReadOnlyList<DruidFungus> Alive`; `public static void ClearAll()` (destrói todos e limpa a lista).
  - `public void Launch(float poisonDps, int targets, float hopSpeed)`.
  - Laço por estado: **procurar** (a cada 0,2 s, `DotCardEffects.Nearby(pos, FungusSeekRadius, null, lista)` →
    `PickFungusTarget` com `IsEffectActive(Poison)`, ignorando os já atacados) → **pular** até o alvo
    (`jump_e`/`jump_w` pelo `x` do alvo, movimento linear em `hopSpeed`) → a ~0,6 🔢 dele, **atacar**
    (`attack_e`/`attack_w`, `ApplyStatusEffect(Poison, PoisonSeconds, poisonDps)` **na hora**, conta 1, espera o
    tamanho do clipe) → repetir. Alvo morto/destruído no caminho → volta a procurar sem contar. Sem alvo → `idle_e/w`
    (lado do último movimento).
  - Contou `targets` ou passou `FungusLifetime` → `die` e `Destroy` no fim do clipe (sai de `Alive` na hora em que
    começa a morrer: não conta no teto).
- [ ] **Step 1:** rodar o builder por eval; screenshot em preview scene do fungo ao lado do Druid (tamanho coerente
  com o herói; `idle_e` e `idle_w` virados para lados opostos). Ajustar a escala do prefab se preciso.
- [ ] **Step 2:** `rc.sh` sem erros; commit `feat(druid): fungo caçador (clipes, prefab e componente)`.

### Task 3: Primal Fury — sem veneno, golpe forte, Cabeçada que puxa, Couro Grosso

**Arquivos:** `Player/Heroes/Druid.cs`, `Player/Cards/HeroStateCardEffects.cs`.

- `HeroStateCardEffects.PullAround(Vector2 center, List<EnemyController> targets, float seconds)` (o atual chama este
  com `AbyssRules.PullSeconds`).
- `ApplyClawHits`: dano × `FeralHitBonus`; sem `ApplyFeralPoison`. `HeadbuttDamage` × `FeralHitBonus`. Remover
  `ApplyFeralPoison` e `DruidRules.FeralPoison*`.
- `ApplyHeadbuttHits(from)`: dano e knockback como hoje nos atingidos pela hitbox; depois, no centro do impacto
  (`from`), `Nearby(from, HeadbuttPullRadius)` → `PullAround(from, lista, HeadbuttPullSeconds)` → Stun
  `HeadbuttStun` (boss/mini boss: `BossStun(HeadbuttStun)`, sem puxão). Vale para o urso e para o `CloneUltimate`
  (Foco 4). `headbuttStunDuration` sai (vira `DruidRules.HeadbuttStun`).
- `GetConditionalDamageReductionPercent() => DruidRules.DamageReductionPercent(isFeral, roarRemaining > 0f,
  roarDamageReductionPercent, Cards.Sum(CardAbility.None, CardStat.ThickHide))`.
- [ ] **Step 1:** `rc.sh` sem erros; `edittest-filter.sh DruidRulesTests` verde.
- [ ] **Step 2:** commit `feat(druid): Primal Fury — sem veneno, Cabeçada puxa, Couro Grosso`.

### Task 4: Verdant Grace — veneno forte e Coruja com fungos

**Arquivos:** `Player/Heroes/Druid.cs`, `Player/Heroes/Vine.cs`.

- `Vine.Launch(...)` ganha `float poisonDps`; `AnimationVineHitEvent` usa `PoisonSeconds`/`poisonDps`; `DruidRules.VinePoison*` saem.
- `SpawnVinesOn`: dano da vinha × `VineHitShare` (Verdant); `poisonDps = PoisonDps(EffectsBaseDamage)` (mesmo para o
  clone).
- Folhas: `leavesPoisonDuration`/`leavesPoisonDamagePercent` saem; `CastLeaves` aplica
  `PoisonDps(UltimateBaseDamage)` por `PoisonSeconds`.
- Coruja: `[SerializeField] GameObject fungusPrefab`; enquanto `isOwlForm` e Verdant, a cada `FungusInterval` nasce
  um fungo na posição do Druid (pai `HeroController.HerosContainer`), `Launch(PoisonDps(EffectsBaseDamage),
  FungusTargets(Cards.Sum(None, FungusTargets)), velocidade 🔢)`; acima de `FungusMaxAlive` o mais velho de `Alive`
  é destruído na hora.
- `DruidFungus.ClearAll()` em `ApplySpecialization`, `OnHeroDeath` e `OnDisable` (Foco 1).
- `Druid.prefab`: `fungusPrefab` ligado por eval (backup + diff).
- [ ] **Step 1:** `rc.sh` sem erros.
- [ ] **Step 2:** commit `feat(druid): Verdant Grace — veneno forte e fungos da Coruja`.

### Task 5: Cartas, textos e tooltips

**Por eval** `.superpowers/tools/evals/druid-rework-assets.cs` (padrão de `mage-rework-assets.cs`):

- **Textos das specs** (`spec.<id>.desc`, habilidades):
  - Primal Fury: "Become the bear for the whole run: heavy claws, Roar and a Headbutt that drags enemies in. Tank
    and size cards." / "Vire o urso a run inteira: garras pesadas, Rugido e uma Cabeçada que puxa os inimigos.
    Cartas de tanque e tamanho." Descrições de Claws/Headbutt sem veneno; Headbutt cita o puxão e o atordoamento.
  - Verdant Grace: "Fight in human form: poisonous vines, an Owl that drops hunting fungi and poisonous Leaves.
    Healing cards." / "Lute em forma humana: vinhas venenosas, uma Coruja que solta fungos caçadores e Folhas
    venenosas. Cartas de cura." Owl cita os fungos.
- **Cartas novas** em `Assets/Settings/Cards/Upgrades/Druid/`, `heroId` "Druid", ícones provisórios dos ícones de
  habilidade do Druid:

  | id | EN | pt-BR | ability / stat | valor/nível | níveis | etiquetas |
  |---|---|---|---|---|---|---|
  | `druid_feral_primary_damage` | "Sharp Claws" / "+{0} Claw Damage" | "Garras Afiadas" / "+{0} de Dano da Garra" | Primary / Damage | 1.2 | 5 | requer `Melee` |
  | `druid_feral_thick_hide` | "Thick Hide" / "+{0} Damage Reduction" | "Couro Grosso" / "+{0} de Redução de Dano" | None / ThickHide | 0.1 | 3 | requer `Melee` |
  | `druid_forest_spores` | "Spores" / "+{0} Enemies per Fungus" | "Esporos" / "+{0} Inimigos por Fungo" | None / FungusTargets | 1 | 3 | requer `Dot` |

- Conferir que nenhuma carta com `heroId` "Druid" do Feral requer `Dot` (spec: nada deve mudar).
- `CardText.IsPlainNumber` inclui `FungusTargets`; `ThickHide` sai em % ("+10%"). Testes em `CardTextTests`:
  `Druid_spores_are_plain` (vermelho antes) e `Druid_thick_hide_is_percent`.
- Catálogo, `L10nContentSync`, pt-BR e `L10nSpreadsheet.Export()`; linhas de CSV existentes trocadas no lugar antes
  do export.
- `Druid.DescribeSkill`: Feral → Cabeçada (raio do puxão, atordoamento), garra sem veneno, Rugido com Couro Grosso
  somado; Verdant → vinha (veneno/s, duração), Coruja (fungos, inimigos por fungo, teto), Folhas (veneno/s).
- [ ] **Step 1:** `rc.sh`; `edittest-filter.sh CardTextTests` vermelho → implementar → verde.
- [ ] **Step 2:** rodar o eval; checar por eval (padrão `mage-cards-check.cs`): a Primal Fury nunca vê carta `Dot` nem
  Esporos; a Verdant nunca vê Garras Afiadas nem Couro Grosso.
- [ ] **Step 3:** commit `feat(druid): cartas, textos e tooltips do rework`.

### Task 6: Teste em jogo + suíte

Eval `.superpowers/tools/evals/druid-rework.cs` pelo Main_Menu, Heartlands, Auto Play, primeiro Primal Fury depois
Verdant:

- **Primal Fury:** garra = 1,5× o golpe antigo e 0 veneno nos atingidos; Cabeçada: comuns num raio 12 chegam perto do
  centro em ≤ 0,3 s e ficam atordoados 2 s; boss/mini boss não se movem; clone da carta Clone puxa também; redução com
  Couro Grosso nível 3 = 30% fora do Rugido e 80% (teto) no Rugido.
- **Verdant:** vinha = 40% do golpe antigo; veneno = dano do Druid/s por 4 s; Folhas no mesmo veneno; Coruja de 5 s →
  ~10 fungos nascidos, nunca mais de 8 vivos; cada fungo envenena até 3 distintos e some; sem monstros perto fica
  `idle` e some em 10 s.
- **Troca de spec / morte no meio da run:** 0 fungos vivos.
- 0 erros no console; save real intacto (`cmp`).
- [ ] **Step 1:** rodar e ler o resultado.
- [ ] **Step 2:** `edittests.sh` completo (só os 3 BagTests conhecidos falhando).
- [ ] **Step 3:** commit; memória do rework do Druid; relatório em pt-BR com clipes, cartas e números concretos.
