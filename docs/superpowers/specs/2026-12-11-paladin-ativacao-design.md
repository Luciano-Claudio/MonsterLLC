# Ativação do Paladin (design)

Data: 2026-12-11 · Branch: `paladin`, a partir da main (59973ab8) · Precedentes: `2026-12-11-cleric-ativacao-design.md`,
`docs/superpowers/plans/2026-12-11-cleric-ativacao.md`, `2026-12-10-rogue-ativacao-design.md`.

## Por que

Roteiro pós-alpha: trazer os heróis inativos de volta, um por vez. Depois do Druid, Rogue e Cleric, vem o Paladin — o
herói tanque. As 2 especializações (nomes da etapa 4) puxam para lados diferentes: uma defensiva (bolha) e uma de
controle (Stun).

## Como o Paladin é hoje (código)

- Primário: **martelo arremessado** (`PaladinHammer`): voa reto (velocidade 12, alcance 10), acerta o 1º monstro e
  explode (raio 2, metade do dano). Código de leque para 1–5 martelos (`hammerCount`, `GetHammerAngles`).
- Shift: **golpe de escudo** nos 4 lados (4 hitboxes), dano 1×, empurrão 4, Stun 2 s; imune durante a animação.
- Ultimate: **espadas orbitando** (`PaladinOrbitingBlades`), 2 espadas, 5 s, dano 2×. Não para o herói.
- Passiva (todos): escudo de 200 de vida a cada 30 s, absorve o golpe inteiro que o quebra; texto azul "bloqueado".
- Todo dano sai por `enemy.TakeDamage` direto (sem cartas, sem resumo, sem hit stop).
- Prefab: dano 30, vida 500. Sem `CompanionSummoner`, sem `Clone_Paladin`. Clipes `walk_attack_*` (8 direções) já
  existem. Botão do Paladin inativo no menu.

## Decisões do usuário (2026-12-11)

1. **Passiva de escudo sai do kit** e vira a especialização **Divine Aegis** (opção A).
2. **Especializações:**
   - **Divine Aegis** (tags `Tank | Shield`): de tempos em tempos recebe uma **bolha de 1/4 da vida atual** que absorve
     dano.
   - **Judgment** (tag `Tank`): **os ataques aplicam Stun**.
3. **Ultimate continua como hoje** (exceção da Ultimate por clone, memória "Ultimate por clone").
4. **Loja:** o usuário criou `Content/Paladin` no Main_Menu com 16 botões; o específico é `Hammer_Button` — item
   **"Martelos"**: +1 martelo por nível (até 5), nas 2 specs.

## Abordagem (escolhida)

- **Escolhida:** o mesmo checklist de 7 partes do Druid/Rogue/Cleric, com `isAegis` setado em `ApplySpecialization`
  (como `isPenance`/`isBombardier`), reaproveitando o escudo/bolha que já existe e o Stun dos status.
- **Descartada:** manter a passiva para todos e a Aegis só melhorá-la (opção B) — specs parecidas demais.

## O que construir

1. **Dano pelo caminho certo:** martelo (acerto + explosão) e espadas = `HeroDamage.Direct(..., Primary/Ultimate,
   from: cloneSource)` + `BeginPrimaryAttack` no lançamento (seguir `RogueBomb`); golpe de escudo = `Shift`.
2. **Especializações:** `paladin_divine_aegis` (slot 0, `Tank | Shield`) e `paladin_judgment` (slot 1, `Tank`),
   catálogo, textos EN/PT-BR, `ApplySpecialization`. Botão do Paladin ativo no Main_Menu.
3. **Cartas** (`Assets/Settings/Cards/Upgrades/Paladin/`):
   - Martelo (primário): +1 Martelo (até 10), −Recarga, +Área da explosão, +Velocidade do martelo.
   - Golpe de escudo (Shift): −Recarga, +Empurrão, +Duração do Stun.
   - Espadas (Ultimate): +Espadas (2 → 4 → 8), +Velocidade de giro, +Duração, −Custo de Energia (2 cartas iguais, uma
     por ícone de spec, texto padrão "-{0} Ultimate Energy Cost").
   - Só Divine Aegis: +Tamanho da bolha.
   - Só Judgment: +Duração do Stun dos ataques.
   - Megas do Badlands: 6, 3 por spec (`badlands_paladin_{aegis,judgment}_{primary,shift,ultimate}`): +50% dano no
     martelo, −40% recarga no golpe de escudo, +50% dano nas espadas.
4. **Loja permanente:** 15 comuns + **Martelos** (`PermanentStat.PaladinHammers` no FIM do enum, 5 níveis, preços
   {50,100,300,500,1000}), no `Hammer_Button`.
5. **Sons provisórios:** lançar martelo, explosão, golpe de escudo, espadas, bolha (sobe/quebra).
6. **Polimento visual** (`2026-12-05-pendencias-polimento-outros-herois.md`, seção Paladin).
7. **Teste em jogo** pelo Main_Menu nos 5 mapas × 2 specs. Play liberado (task grande).

Mais:
- **Atributos:** dano 30 → 40 (como o Cleric), vida 500. `HeroDisplayTable` e `HeroBaseStatsTests` acompanham.
- **História** (`hero.Paladin.story`, EN/PT-BR): reescrever sem a passiva de escudo para todos.
- **Auto Play:** martelo mira no monstro mais perto (padrão); golpe de escudo quando cercado; Ultimate padrão.
- **Clone (carta):** joga martelos da posição do clone; prefab ganha `CompanionSummoner` + `Clone_Paladin`.
- **Andar atacando:** conferir que `walk_attack_*` já está ligado no `Paladin.controller` (`walkableAttackStates`).

## Chamadas minhas (ajustar no teste)

- **Bolha da Aegis:** 25% da vida ATUAL no momento em que surge, a cada 30 s (mínimo 5% da vida máxima, para não
  nascer vazia com o herói quase morto). Primeira bolha após 30 s, como hoje. Carta +Tamanho: +25% por nível.
- **Shield Battery** (atributo com tag `Shield`, nunca ligado até hoje — passa a ser oferecido à Aegis): quando a
  bolha quebra, +20% da energia máxima da Ultimate.
- **Stun do Judgment:** 1 s em todo acerto do martelo (impacto e explosão) e das espadas, via
  `ApplyStatusEffectAtLeast` (não encurta Stun maior). Chefes: a regra de imunidade a controle que já existe
  (`CrowdControlLimited`).
- **Golpe de escudo:** continua com Stun 2 s nas duas specs (é do kit, não da spec).
- **Clone na Ultimate:** a Ultimate do herói não é por clone; o clone da carta, quando "ulta", lança 8 martelos em
  círculo (45° entre eles) — as espadas são filhas do herói e não dá para copiá-las no clone.
- **Auto Play do golpe de escudo:** 3+ monstros cercando (`SurroundCount`), como o teleporte do Mage usa 4.
- "+1 Martelo" até o nível 10; leque a partir de 6 martelos continua abrindo de 15° em 15°.
- Ícones das cartas novas copiados de cartas parecidas (o usuário troca à mão).

## Restrições

- Regras puras em `Assets/Scripts/Core/Heroes/PaladinRules.cs` com testes EditMode (TDD).
- Assets pela API do Unity; prefab/cena só com backup + `git diff` (memória "Save de prefab apaga edição do usuário").
  O `Main_Menu.unity` tem a loja do Paladin feita pelo usuário, não commitada — entra no commit da loja.
- Valores redondos. Estáticos zerados entre Plays. `testAlwaysOfferCards` vazio antes de merge/push/build.
- Não mexer no comportamento dos heróis prontos. Não commitar `Icons.png`(.meta), `ChakraPetch*.asset`,
  `RunSettings.asset`, `Rogue.prefab`, `cleric_penance.asset`, nem os `.anim` do clone do Rogue (edições do usuário).

## Fica com quem constrói

- Ganchos exatos do Auto Play e do clone (seguir Cleric/Rogue).
- Ordem das tarefas e o arquivo de cada regra.
