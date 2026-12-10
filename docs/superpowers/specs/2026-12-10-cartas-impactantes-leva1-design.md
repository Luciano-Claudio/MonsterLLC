# Cartas impactantes — 1ª leva (design)

Data: 2026-12-10 · Branch: `druid` (antes do merge na main)

## Por que

Dados da alpha: o Ranger é escolhido em ~90% das runs. Os jogadores dizem que as cartas boas combinam com ele.
Contagem do catálogo: as 5 cartas de Projétil (persegue, divide, quica, maior, mais rápida) **mudam como o ataque
funciona**; Barbarian e Druid Feral só ganham cartas de defesa (3 Tank, 2 Size); Druid Floresta tem 1 carta; o Mage
Imolação tem 9 de DoT, mas nenhuma muda o ataque. O usuário: "o jogo fica menos cansativo quando o player vê mudanças
grandes" — e isso só existe pro Ranger.

## Objetivos, não-objetivos, anti-objetivos

- **Objetivo:** cartas que mudam o que o jogador VÊ e como joga, para os heróis que estão sem: Barbarian e Druid Feral
  (corpo a corpo) primeiro, depois Druid Floresta e Mage.
- **Objetivo:** cada carta serve também para heróis futuros (Gunslinger, Assassin, Rogue, Paladin, Cleric, Shaman…).
- **Não-objetivo:** mexer no Ranger. Nada de nerf ("se os players se divertem mais com ele, mantenho e deixo os outros
  tão divertidos quanto").
- **Anti-objetivo:** carta que só aumenta número. Carta que exige arte nova grande (preferência: reaproveitar arte ou
  separar uma camada).
- **Anti-objetivo:** a Arma Desperta ficar roubada em outros heróis — por isso, só Barbarian por enquanto.

## Abordagens consideradas

- **Escolhida — reaproveitar o PetController** para os companheiros (Arma Desperta; Clone depois): prefab novo com o
  próprio Animator e 4 hitboxes, nascendo por um invocador leve ligado ao nível da carta. IA, coleira e teleporte já
  aprovados pelo usuário em 2026-12-08.
- Descartada — classe nova de companheiro: repetiria IA/coleira/teleporte.
- Descartada — armas espelhando o golpe do Barbarian (opção B): bonito, mas não resolve "preciso estar colado".
  O usuário escolheu A (como pet).

## A 1ª leva (7 cartas + Rugido do Feral padrão)

Valores redondos, por nível (regra do projeto). Os números são **chamadas minhas** — ajustar depois do teste com os amigos.
Ícones provisórios até o usuário desenhar. Textos em EN + PT-BR (Content tables).

### 1. Arma Desperta — Barbarian (decidido pelo usuário)

- Tipo Upgrade, `heroId = Barbarian`, sem tag. Níveis 1–4: **nível = número de armas** (até 4).
- Arte: `Assets/Sprites/Heros/Barbarian/Awakend/` — Attack 192×128 (mesma grade do ataque do Barbarian), Walk 128×128,
  Idle 128×128 (4 quadros). Linhas SE, SW, NE, NW como todos os heróis.
- IA de pet (PetController): boss > menos vida perto > mais perto; coleira 7/14.
- **Eventos de dano e hitboxes: copiar literalmente** os do ataque do Barbarian (mesmos quadros, mesmas posições) —
  instrução do usuário.
- Dano por golpe = **40% do golpe do Barbarian** (60% menor), seguindo as cartas de dano do herói. Aplica o mesmo efeito
  da especialização: Sangramento (Sede de Sangue) ou Rachadura (Terremoto).
- Aparece/some com a fumaça do Assassin (`Smoke_Bomb_Appear` / `Smoke_Bomb_Disappear`, 4 primeiros quadros).
- Cartas de pet (Matilha, Vínculo Primal, Fúria Compartilhada…) **não** afetam as armas.

### 2. Clone — todos (ideia do usuário)

- Item geral. Aparece com a fumaça do Assassin (4 primeiros quadros do Smoke_Bomb_Appear).
- Cópia translúcida do herói por **8 s**; espera **40/35/30/25/20 s** (nível 1–5). Mesmo dano do herói.
- **Decidido pelo usuário (opção B): o Clone é um pet temporário.** Anda e caça sozinho com a IA dos pets
  (boss > menos vida perto > mais perto, coleira), usando as animações do próprio herói (idle/walk/attack, 4 direções).
- Ataca com o primário do herói, no alcance dele: Barbarian e Druid Feral de perto (hitboxes do golpe);
  Ranger (flecha), Mage (chama) e Druid Floresta (vinha) param a distância e atiram. Cada herói liga o próprio ataque
  ao clone; heróis futuros fazem o mesmo quando forem ativados.
- Some com a fumaça do Assassin (`Smoke_Bomb_Disappear`) ao fim dos 8 s. Monstros não miram nele (como os pets).
- Cartas de pet não afetam o Clone (é "pet" só no comportamento).

### 3. Avatar — todos (ideia do usuário)

- Item geral. A cada **30 s**, o herói cresce até **4× o tamanho** (0,5 s crescendo), brilhando dourado, por
  **6/7/8/9/10 s** (nível 1–5), com **+50% de dano**. Ataques crescem junto (o tamanho já leva a área, como no Feral).
- Usa o fator de tamanho que já existe (`CardSizeFactor`) com um multiplicador temporário.

### 4. Abismo — corpo a corpo

- Item. Marcador novo **Corpo a corpo** (`SpecTag.Melee = 512`) nas especializações do Barbarian (as 2) e no Primal Fury.
- A cada **8 s**, puxa os monstros num raio de **4/5/6/7/8** (nível 1–5) até ~1,5 de distância do herói. Bosses e
  mini bosses não são puxados. Visual: `Vfx_Shockwave` encolhendo.

### 5. Massa Bruta — Tank

- Atributo (Stat), tag Tank. Dano +1% para cada 5% de vida máxima ACIMA da base do herói (teto +100%).
  Ex.: +200% de vida → +40% de dano. Transforma a vida enorme do Feral em ataque.

### 6. Rugido do Abismo — padrão do Druid Feral (NÃO é carta)

- Decisão do usuário (2026-12-10): o Feral está muito mais fraco que os outros, então isso vira o comportamento
  normal do Rugido (Shift) desde o começo da run.
- O Rugido puxa os monstros num raio de 6 até perto do urso e atordoa **1 s**. Bosses e mini bosses: não são puxados,
  atordoam metade (0,5 s).

### 7. Rastro de Chamas — DoT

- Item, tag Dot (Mage Imolação, Barbarian Sede de Sangue, futuros).
- Andando, a cada 1 unidade percorrida nasce uma poça de fogo: a **parte do chão** da ultimate do Mage
  (`Explossion_Full_Effect`, sem o projétil) em tamanho menor (~30%). Dura 3 s. Quem pisa pega Fogo:
  **10/15/20/25/30%** do dano do herói por segundo (nível 1–5).

### 8. Bosque Sagrado — Druid Floresta

- Upgrade, `heroId = Druid`, tag Heal. Níveis 1–3.
- Parado por 2 s, a cada 3 s brotam **1/2/3** vinhas (`Vine` do Druid, dano normal da vinha) nos monstros mais próximos
  num raio de 6. Andou, para.

## Próximas levas (ideias aprovadas na conversa, fora desta leva)

- **Cajado Desperto** (Mage e Druid) — o usuário está desenhando a arte; mesmo sistema da Arma Desperta.
- **Ultimate Automática** (atributo: ultimate sai sozinha a cada X s, sem energia), **Ultimate em Leque** (+1 projétil
  da ultimate), **Ultimate Estilhaçada** (projétil da ultimate se divide) — Barbarian, Ranger, Mage, Rogue futuro.
- **Corte em Onda**, **Golpe Fantasma**, **Pisada Sísmica** (1ª carta do marcador Terremoto), **Revide**,
  **Couraça Explosiva**, **Teleporte Explosivo**, **Fogos de Artifício**, **Coruja Desperta**.

## Restrições

- Unity 6000.3.8f1, URP 2D, pixel art PPU 8. Assets mexidos pela API do Unity; backup + git diff antes de salvar prefab/cena.
- Regras puras em `Assets/Scripts/Core/...` com testes EditMode (TDD); efeitos de carta em `Assets/Scripts/Player/Cards/`.
- Valores de carta redondos por nível. Testar no Play a partir do Main_Menu.
- Estáticos zerados entre Plays (domain reload OFF).

## Fica para quem constrói

- Nomes de classes/arquivos, como o invocador conversa com o HeroCards, o shader/cor exata do brilho do Avatar e do
  Clone translúcido, e os textos finais em EN (o usuário reescreve o PT-BR à mão).
