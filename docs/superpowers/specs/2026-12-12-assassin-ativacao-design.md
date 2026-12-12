# Ativação do Assassin — design

Data: 2026-12-12. Branch: `assassin` (a partir da main 0d5e9e09). Precedentes: Gunslinger
(`2026-12-11-gunslinger-ativacao-design.md`), Paladin e Cleric, e o checklist de 7 partes
(memória `project_hero_perk_wiring_status`).

## Por quê

O Assassin é o penúltimo herói inativo. Ele tem o mesmo problema que o Gunslinger tinha: não tem duas specs que
mudem o jeito de jogar. O usuário quer que cada spec **mude o jogo**, como no Druid, no Paladin e no Gunslinger
(Deadeye × Hellfire). Objetivo: **bonito e divertido agora**. O balanceamento fino fica para depois do teste.

## Como ele é hoje (conferido no código)

- **Ataque (Deadly Dash):** o Assassin fica parado e invisível no lugar. Uma lâmina (`AssassinDashProjectile`)
  sai, **acerta 1 vez em área onde para** (nada no caminho) e volta. Ele reaparece quando todas voltam. Enquanto as
  lâminas voam, ele fica **imune** (`isDashInvisible`), e os monstros, bosses inclusive, perseguem a lâmina mais
  perto (`HeroDecoys`).
- **Mais lâminas:** `dashProjectileCount` de 1 a 5, em leque simétrico de 75° em 75°. Com 5 lâminas, quase fecha
  um círculo (−150° a +150°).
- **Shift:** teleporte igual ao do Mage, até 5 unidades na direção da mira.
- **Ultimate (forma sombria):** 10 s com o primário virando Thousand Blades (2× o dano, **sem recarga**).
  `IsPlayerUntargetable`: monstros comuns e mini bosses perdem o herói, só o **boss** continua vendo. Hoje ele fica
  **imune a dano** a forma inteira.
- Sem cartas próprias, sem specs, sem loja própria, sem sons.

## Mudanças na base (valem para as duas specs; decisão do usuário)

1. **A Ultimate deixa de dar imunidade.** Ele só fica invisível. As transições de entrada e saída continuam
   imunes, porque são animações curtas em que ele não age.
2. **Boss e mini boss enxergam o Assassin invisível.** Hoje só o boss enxerga. Na Ultimate ele precisa fugir dos
   dois.

O resto da base fica igual, por decisão minha: teleporte, imunidade só enquanto as lâminas voam, Thousand Blades
sem recarga, `stealthDuration` 10 s. A Ultimate continua transformando o próprio herói, sem clone; ele é a exceção
da regra "Ultimate por clone", já anotada na memória.

## Abordagens consideradas

- **Dupla 1: Executor × Sombra. ESCOLHIDA pelo usuário.** Uma spec mira e escolhe a vítima; a outra usa posição e
  engano. As duas reaproveitam o que existe: lâmina de ida e volta, iscas (`HeroDecoys`) e teleporte.
- **Dupla 2: Ceifador × Dançarino.** Descartada. O Ceifador saltaria de monstro em monstro com o herói se movendo
  de verdade: termina sempre no meio da horda e esbarra no travamento ao mover o herói entre pedaços do mapa
  (memória `feedback_teleport_loaded_chunks`). O Dançarino joga parecido demais com o Assassin de hoje.
- **Spec de veneno.** Descartada: é a identidade do Rogue Bloodletter.

## As duas specs

Marcas (tags):
- **Executor = `Projectile`.** Pega as cartas gerais de projétil.
- **Sombra = `Prefab`.** Solta objetos no mapa: as sombras. **Não** pega as cartas gerais de projétil; o sorteio
  dela é de área e controle.

Ids: `assassin_executor` e `assassin_shadow`. Nomes em pt-BR: "Executor" e "Sombra".

### Executor: escolhe a vítima e acaba com ela

- **Ataque, a estocada:** cada lâmina vai **reta e longa**, com o dobro do alcance de hoje 🔢, e **acerta pelo
  caminho**, atravessando até 3 monstros 🔢. É uma mudança na lâmina: hoje ela só acerta em área no fim. Depois
  volta como hoje.
  - **Lâminas extras** (carta "+1 lâmina" e item da loja) **não abrem leque**. A 1ª vai na direção da mira. Cada
    extra **escolhe sozinha** outro monstro dentro do alcance, preferindo o **mais ferido** em % de vida, e sem
    repetir alvo. Se não houver alvo, ela sai em leque como hoje.
  - **Execução:** um monstro comum que fica **abaixo de 15% da vida** 🔢 depois do golpe morre na hora. Boss e mini
    boss **não** são executados: tomam **2× o dano** 🔢 da estocada.
- **Teleporte, golpe pelas costas:** igual ao do Mage. Se houver um monstro perto do ponto mirado (raio 1,5 🔢), ele
  surge **atrás desse monstro** e golpeia na hora, com 1× o dano do ataque 🔢 e com execução. **Se o golpe matar,
  a recarga do teleporte zera.**
- **Ultimate:** invisível por 10 s com Thousand Blades. No Executor **todo golpe é crítico** e a execução sobe para
  **30%** 🔢. Boss e mini boss continuam vindo.
- **Cartas gerais de projétil:** valem na estocada (Olho do Predador, Ricochete, Prisma Estilhaçado, Núcleo de
  Gravidade, Perfura-Vento, Magnetita). **Só a lâmina principal volta.** Os estilhaços e o ricochete vão só de ida
  e somem, sem gerar filhos, como as filhas da bala do Gunslinger.

### Sombra: a horda nunca sabe onde ele está

- **Ataque:** mantém o **círculo** de hoje (1 → 5 lâminas, 75° em 75°), com **75% do alcance** 🔢 e o mesmo acerto em
  área no fim. **Onde cada lâmina para, nasce uma sombra do Assassin que fica 2 s** 🔢. Os monstros **comuns** vão
  atrás das sombras (são iscas, via `HeroDecoys`). Boss e mini boss **ignoram** as sombras.
- **Teleporte, sombra explosiva:** igual ao do Mage. No ponto de saída fica uma sombra que **explode depois de 2 s**
  🔢, com 2× o dano do ataque 🔢 num raio de 2 🔢. A horda que correu para ela toma a explosão.
- **Ultimate:** invisível por 10 s com Thousand Blades. Na Sombra, as sombras **golpeiam** quem estiver encostado,
  1 vez por segundo, com 50% do dano do ataque 🔢. A horda luta contra as sombras enquanto ele foge do boss.
- **Limite de sombras vivas:** 12 🔢. A mais velha some quando nasce uma nova. Isso evita explosão de objetos com o
  ataque sem recarga da Ultimate (lição do Hellfire: medir em Play quantas nascem juntas).

## Loja permanente

- 15 itens comuns + 1 específico: **"Lâminas" ("Blades") = +1 lâmina**, que cada spec lê do seu jeito (mais
  vítimas no Executor, círculo mais cheio na Sombra), como "Balas" no Gunslinger.
- Teto: 5 lâminas no total (base 1 + cartas + loja), o mesmo `dashProjectileCount` de hoje.
- **Pendência do usuário:** a aba do Assassin ainda não existe no menu (só `Assassin` e `Assassin_Card`). O usuário
  cria os botões; o nome do botão das Lâminas vem dele. O `Assassin_Card` liga junto.

## Cartas (~26)

Números redondos, tabela por nível (memória `feedback_round_numbers`). Texto padrão na carta de custo de Energia:
"-{0} Ultimate Energy Cost" / "-{0} de Custo de Energia da Ultimate".

**Das duas specs:**
`assassin_blades` (+1 lâmina), `_cooldown`, `_blade_speed`, `_range`, `_shift_cooldown`, `_teleport_range`,
`_ult_duration`, `_primary_damage`, `_ult_damage`, e `_ult_cost_executor` / `_ult_cost_shadow` (iguais, cada uma
com o ícone da Ultimate da sua spec).

**Só Executor:**
- `_execute_threshold`: +5% por nível (15 → 20 → 25%).
- `_pierce`: +1 monstro atravessado.
- `_boss_damage`: dano em boss e mini boss.
- `_backstab_damage`: dano do golpe do teleporte.

**Só Sombra:**
- `_shadow_duration`: +1 s.
- `_explosion_damage`.
- `_explosion_area`.
- `_shadow_slow`: lentidão em quem encosta na sombra.
- `_shadow_count`: +1 sombra por ataque.

**Megas do Badlands** (`badlands_assassin_*`):
- **Executor:**
  - primário: execução vale em mini boss abaixo de 10%;
  - Shift: teleporte com 2 cargas;
  - Ultimate: cada execução na Ultimate soma +1 s à forma sombria.
- **Sombra:**
  - primário: ao sumir, cada sombra solta 1 lâmina no monstro mais perto;
  - Shift: o teleporte deixa 3 sombras explosivas;
  - Ultimate: as sombras da Ultimate explodem quando a forma acaba.

## Auto Play

- **Executor:** mira no monstro **mais ferido** dentro do alcance; boss e mini boss têm prioridade quando estão no
  alcance. O Shift sai quando há alvo de execução ou um mini boss perto do ponto mirado.
- **Sombra:** mira no lado **mais cheio**. O Shift sai quando está cercado (3+ monstros perto, como o Gunslinger).
- Na Ultimate das duas: **foge** de boss e mini boss, porque agora eles o veem.

## Sons e visual (provisórios)

- Sons novos com arquivos ainda não usados de `Assets/Sound`: estocada, execução, golpe pelas costas, nascer da
  sombra, explosão da sombra.
- Visual:
  - execução com um clarão curto e um número de dano diferente;
  - sombra = sprite do próprio Assassin, escuro e meio transparente;
  - explosão com o `HeroActionFx` / `LightFlashPool` que já existem.
  - Sem luz forte (memória `feedback_additive_lights_wash_out`).

## O que fica para o construtor

- Como a lâmina passa a acertar pelo caminho no Executor (varredura por quadro, como a `GunslingerBullet`, mantendo
  ida e volta e o acerto em área do fim só na Sombra).
- Sprite e animação da sombra a partir do que o Assassin já tem.
- Valores marcados 🔢: ajustáveis no teste.
- Precedentes: plano do Gunslinger e do Paladin; checklist de 7 partes.

## Decisões minhas (o usuário pode corrigir)

- Sombra com a tag `Prefab`, sem cartas gerais de projétil.
- Transições da Ultimate continuam imunes; imunidade enquanto as lâminas voam continua.
- Limite de 12 sombras vivas.
- Raio de 1,5 do golpe pelas costas e os demais 🔢.
- Megas do Badlands listados acima.
