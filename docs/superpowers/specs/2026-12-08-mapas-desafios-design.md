# Mapas como desafios + card Random — desenho

Data: 2026-12-08. Status: aprovado pelo usuário em 2026-12-08.

## Por quê

Feedback de um jogador da alpha: em vez de cada mapa ser "mais forte que o anterior", cada mapa deve ter a **sua própria
regra**, com uma vantagem e um preço. Assim cada run sai diferente, e quem gosta de um mapa pode jogar só nele para
sempre. O card **Random** sorteia o mapa e paga mais gold — quem fica num mapa só ganha menos gold, por escolha.

O usuário gostou muito da ideia e quer os 4 mapas com regras claras e divertidas, no espírito de "modos de mapa" que
mudam o jogo (ganhar uma carta no começo, cartas caindo do céu, eventos aleatórios).

## Objetivos

- Heartlands continua o mapa normal, sem nenhuma regra.
- Badlands, Dreadwood, Ashlands e The Void: cada um com uma regra própria (abaixo).
- Card Random (já criado pelo usuário na UI do Map_Painel, objeto `Random_Card`) sorteia o mapa e dá +50% de gold.
- Toda regra aparece no popup do card do mapa (EN + pt-BR).

## Fora do escopo

- Novas animações de herói ou monstro. Única arte nova: o meteoro (último item da entrega 3).
- Balancear os heróis por mapa.
- Mapas novos.

## Anti-objetivos (seria fracasso mesmo funcionando)

- Picos de monstros na tela: o jogo roda em WebGL; nenhuma regra pode multiplicar o número de monstros vivos.
  Por isso "Horda" e "Escuridão" foram cortados pelo usuário.
- Um mapa virar "o difícil" que ninguém escolhe por gosto: as desvantagens antigas que se somavam saem.
- Eventos que só irritam (controles invertidos, tela tremendo).

## Restrições

- Números redondos (regra do projeto).
- Todo texto novo em EN e pt-BR (tabela Content/UI + `Traducao/textos-ptbr.csv`).
- Testar sempre começando pelo Main_Menu.
- `MapCatalog.ModifiersOf` é a fonte única dos efeitos do mapa; o popup lê dela (nunca texto fixo diferente do jogo).

## Abordagens consideradas

1. **Tudo de uma vez** — só dá para testar no fim; o The Void sozinho é maior que os outros três juntos.
2. **Três entregas jogáveis (escolhida)** — cada entrega é testável sozinha:
   1. Badlands, Dreadwood e Random (+ remover desvantagens antigas e atualizar popups);
   2. Ashlands;
   3. The Void (eventos ♻️ primeiro, meteoros por último).

O usuário aprovou as três entregas.

## As regras de cada mapa (decididas pelo usuário)

As desvantagens antigas que se somavam (Badlands +50% vida/dano e +25% velocidade, Dreadwood + cura pela metade,
Ashlands + loot some em 10 s, The Void + sempre noite) **saem todas**. Cada mapa fica só com o que está aqui.

| Mapa | Vantagem | Preço |
|---|---|---|
| Heartlands | — | — |
| Badlands | Começa a run escolhendo 1 de 3 cartas mega exclusivas do mapa (primário, Shift ou Ultimate do herói) | Monstros e bosses com +50% de vida |
| Dreadwood | Começa a run com um "Choose a card" de 3 cartas de stats | Cura pela metade; monstros e bosses +25% mais rápidos |
| Ashlands | Cartas caem do céu perto do jogador; pegar = ganha uma escolha de cartas | Se um monstro pegar a carta, ele vira mini boss |
| The Void | Eventos aleatórios bons | Eventos aleatórios ruins; sempre noite |

### Random

- Ao clicar no `Random_Card`, o jogo sorteia um dos 5 mapas (Heartlands incluído — *minha decisão*) e começa a run nele.
- Todo gold coletado na run vale +50% (arredondado pra cima — *minha decisão*). Mapas escolhidos dão o gold normal.
- O mapa sorteado precisa ficar visível para o jogador no começo da run (ex.: nome do mapa na tela) — *minha decisão*;
  o jeito exato fica com o construtor.
- Hoje `MapCatalog.TierGroupOf("Random")` cai em Heartlands; a run precisa guardar o mapa sorteado **e** o fato de
  ter sido Random (para o bônus de gold).

### Badlands e Dreadwood — "Choose a card" no começo

- Abre logo depois da escolha da especialização (*minha decisão*), usando a tela de cartas que já existe.
- Dreadwood: 3 cartas de **Stat** do pool normal do herói.
- Badlands (pedido do usuário): **9 cartas mega novas**, 3 por herói da alpha (uma por habilidade). A tela mostra
  sempre as 3 do herói da run; o jogador escolhe 1. Essas cartas só existem no Badlands, nunca aparecem em outra
  oferta, têm nível único (maxLevel 1) e somam por cima dos upgrades normais.
- Cada carta mega junta **vários bônus** — novidade no sistema de cartas (hoje 1 carta = 1 `CardStat`). Usam só
  bônus que já funcionam para o herói:

| Herói | Primário | Shift | Ultimate |
|---|---|---|---|
| Barbarian | +50% dano, -40% recarga, +30% tamanho | +50% dano, -40% recarga, +30% vel. da animação, +30% tamanho | +50% dano, -40% recarga, +30% área, +2 projéteis, +30% tamanho |
| Ranger | +50% dano, -40% recarga, +30% área, +2 flechas | -40% recarga, +30% vel. da animação | +50% dano, -40% recarga, +30% área |
| Mage | +50% dano, -40% recarga, +30% área, +1 animação de chama | -40% recarga, +30% vel. da animação | +50% dano, -40% recarga, +30% área |

  Tamanho do Barbarian = o mesmo bônus da carta `barbarian_size` (pedido do usuário: todas as 3 dão tamanho).
  Se o Shift do Barbarian não causa dano, o "+50% dano" dele sai. Nomes e ícones das 9 cartas: a definir com o usuário.
- É uma escolha a mais; não muda as outras escolhas da run.

### Ashlands — cartas caindo do céu

- XP normal (o usuário descartou a ideia de tirar o XP).
- A cada 60 s (*minha decisão*), aparece uma sombra redonda no chão, perto do jogador. 2 s depois, a carta cai nela.
- A carta fica no chão por 15 s (*minha decisão*); depois some.
- Os monstros perto da carta **correm até ela de propósito** (proposta aceita pelo usuário) — vira uma corrida.
- Jogador pega: abre um "Choose a card" com a mesma mistura do baú (*minha decisão*).
- Monstro pega: vira mini boss do tier atual (mesma vida/dano de mini boss que o jogo já usa) e a carta some.
- A sombra é um componente reutilizável: o The Void usa a mesma para "Baú do céu" e "Chuva de meteoros".

### The Void — eventos aleatórios

- Sempre noite (pedido do usuário).
- Um evento a cada 60 s; o tempo até o próximo aparece na tela (*números minhas decisões*).
- Bons e ruins têm a mesma chance; o mesmo evento nunca sai duas vezes seguidas.
- Cada evento mostra o nome na tela quando começa (EN + pt-BR).

**Bons**

| Evento | Efeito |
|---|---|
| Congelar (usuário) | Todos os monstros vivos param por 5 s |
| Limpeza (usuário) | Os monstros da tela são **desativados** (não deletados) e voltam aos poucos, ao longo de 10 s. Bosses não somem |
| Ultimate carregada | Energia da Ultimate cheia na hora |
| Ímã | Todo o loot do mapa vai até o herói |
| Baú do céu | Um baú cai perto do jogador (mesma sombra do Ashlands) |
| Fúria | +50% de dano do herói por 15 s |
| Shift livre | Shift sem recarga por 10 s |
| Ouro em dobro | Todo gold vale 2× por 30 s |
| Banquete | 5 carnes caem ao redor do jogador |
| Encolher | Monstros com metade do tamanho e da vida por 20 s |

**Ruins**

| Evento | Efeito |
|---|---|
| Boss duplo (usuário) | Aparece um boss do tier; 10 s depois, outro. Se o tier só tiver 1 boss, o segundo é do tier anterior |
| Velozes (usuário) | Monstros +50% mais rápidos por 20 s |
| Gigantes (usuário) | Monstros 1,5× maiores, com a área de ataque crescendo junto, por 20 s |
| Sem cura | Nenhuma cura funciona por 15 s |
| Promoção | 3 monstros perto do jogador viram mini boss |
| Regeneração | Monstros recuperam 2% da vida por segundo, por 20 s |
| Chuva de meteoros | 8 sombras aparecem ao redor do jogador; 1,5 s depois cai fogo nelas. Acerta o herói **e** os monstros; os monstros desviam das sombras (pedido do usuário). Precisa do desenho do meteoro |

**Curinga**

| Evento | Efeito |
|---|---|
| Teleporte | O herói vai para um lugar aleatório e livre do mapa |
| Roleta | Ganha 1 carta aleatória, sem escolher |

## Recarga das cartas (pedido do usuário, entra na entrega 1)

As 9 cartas de recarga dos heróis da alpha (`*_primary_cooldown`, `*_shift_cooldown`, `*_ultimate_cooldown` de
Barbarian, Ranger e Mage) passam de 20% para **15% por nível**. O nível máximo continua 4. O "-40% de recarga" das
cartas mega não muda.

## O que fica com o construtor

- Onde guardar "foi Random" e o mapa sorteado (RunState / MainMenuUI.CurrentRun).
- Como transformar um monstro comum em mini boss (hoje `IsMiniBoss` só é definido no nascimento).
- Como os monstros "correm até a carta" e "desviam das sombras" (provavelmente um alvo temporário na IA de perseguição).
- Dano dos meteoros (sugestão: no herói, como um golpe forte de monstro do tier; nos monstros, uma fração da vida
  máxima, menor em bosses).
- Visual do relógio do The Void e do nome do evento na tela.
- Arte do meteoro: perguntar ao usuário se ele desenha ou se usa efeitos que já existem.
