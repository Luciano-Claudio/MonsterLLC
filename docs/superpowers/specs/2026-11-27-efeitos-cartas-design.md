# Efeitos visuais das cartas — design

Data: 2026-11-27. Etapa do roadmap até a alpha: **animações e efeitos dos itens e atributos** (depois do catálogo e
da loja permanente; antes do sistema de som). Escopo: só os 3 heróis da alpha (Barbarian, Ranger, Mage).

## Por quê

O usuário quer que as cartas **apareçam na tela**: hoje muitas funcionam "invisíveis" (só número). O ponto de partida
é o efeito das **chamas girando em volta do herói** que ele adorou no teste de densidade (2026-11-20, spec D9 Seção
7.3). Regra do projeto: reaproveitar animações que já existem (inclusive dos 7 heróis desligados e dos bosses), sem
arte nova.

## Regras gerais (decididas pelo usuário)

- Efeitos que só enfeitam **não têm collider**. Quando um efeito precisa acertar monstros, o acerto é **por distância**
  (consulta), nunca por física.
- **Marcas** (Trophy Hunter, Golden Momentum) ficam numa **área própria acima do monstro**, separada do espaço dos
  status (Fire, Bleeding, Poison...). Assim não disputam lugar com os status reais.
- Animação de **cura de verdade** (oração do Cleric) só aparece quando o herói realmente se cura, para não confundir.
- Fora de escopo: Gravebound Plate, Stormstep Boots, raízes, bomba de fumaça, chuva de folhas (o usuário não gostou).

## 1. Cartas novas

### 1.1 Cinder Halo (substitui o Ironroot Core)

- Chamas orbitando o herói. Receita do teste de densidade: cada chama toca o clipe `Fire` de
  `Assets/Animation/Status/Status.controller` em loop; raio sorteado entre 2 e 9; velocidade angular sorteada entre
  -3 e 3 rad/s (gira para os dois lados); ângulo inicial sorteado.
- **Monstro que toca uma chama pega o status Fire** (queimadura), por distância. Barbarian e Ranger passam a incendiar.
- Continua dando vida máxima por nível, como todo item.
- *Calls meus, para ajustar no teste:* chamas por nível 3/5/7/9/12; dano do Fire = o mesmo do status Fire do Mage
  (fração do dano do herói por segundo); a mesma chama não reaplica no mesmo monstro em menos de 0,5 s.
- Sem tag de especialização (aparece para os 3 heróis).

### 1.2 Geada (item novo, 31º)

- Acertos diretos têm chance de **congelar** o monstro por um instante (status Ice, que já existe:
  `Status/Ice.anim`). Monstro congelado não anda nem ataca.
- *Calls meus:* chance 4/6/8/10/12% por nível; congela 1 s; bosses congelam metade do tempo. Nome provisório
  "Frostbite Charm" (inglês, como as outras cartas).
- Sem tag de especialização. Precisa de ícone (o usuário desenha) e entra no catálogo.

## 2. Só visual (cartas que já funcionam)

Não mudam números, só ganham efeito na tela.

| Carta | O que aparece | Sprite/clipe que já existe |
|---|---|---|
| Affliction Heart | explosão em volta do monstro a cada 8 ticks de DoT | explosão da bomba do Rogue |
| Echo Fang | o golpe repetido aparece como um corte extra no monstro | mil lâminas do Assassin |
| Shattered Fortune | o 2º golpe do crítico aparece como um impacto | impacto do tiro do Gunslinger |
| Executioner's Mark | monstro abaixo de 30% leva um raio divino ao ser acertado | Divine Wrath do Divine God |
| Everliving Heart, Reaper's Feast, Wellspring Chalice, Crimson Pact | brilho de cura no herói quando cura de verdade | oração de cura do Cleric |
| Last Ember | ao te salvar: explosão de fogo em volta do herói | explosão da Ultimate do Mage |
| Plague Herald | o DoT "pula" do monstro morto para os vizinhos, visível | o status do DoT que espalhou |
| Soul Furnace | cada abate solta uma gotinha que voa até o herói | sangue flutuante do Blood Mage |

*Call meu:* nas cartas de cura que curam o tempo todo (Everliving Heart regenera a cada segundo), o brilho aparece
no máximo 1 vez a cada poucos segundos, para não ficar piscando.

## 3. Atributos reformulados

Os números são chute para ajustar no teste.

| Atributo | Hoje | Novo |
|---|---|---|
| **Adrenaline Rush** | abaixo de 25% de vida: +30% de velocidade por 3 s (recarga 10 s) | abaixo de 25%: **onda de choque** que empurra os monstros perto e dá **Stun 1,5 s** (clipe Stun nos monstros); +40% de velocidade por 4 s; recarga 20 s. Efeito: impacto do Ancient Danger Leader em volta do herói |
| **Golden Momentum** | velocidade ao pegar loot | mantém a velocidade; a cada 50 coletas, **pulso dourado** que marca os monstros perto. Monstro marcado **solta 1 moeda garantida** ao morrer. Marca: clipe `Status_Gold` **em loop**, na área de marcas |
| **Trophy Hunter** | +5% de dano contra bosses por boss morto (até +50%) | conta **mini-bosses também**; máximo **+100%**. Todo boss que aparece fica **marcado por 10 s** e toma **+25% de dano de tudo**. Marca: ícone **parado** (1º quadro do Word of Pain), na área de marcas |
| **Survivor's Legacy** | +5% de ganho de Ultimate por boss morto (até +50%) | conta **mini-bosses também**; matar um boss **enche 25% da Ultimate na hora**. Efeito: clipe **Heal dos status tingido de azul** no herói (não é cura) |
| **Spirit Link** | Shift dá 5% de Ultimate | Shift dá **10%** e faz **raios caírem em volta do herói**: clipe **Shock** dos status, vários, em pontos sorteados a distâncias diferentes (receita das chamas). Monstros perto de onde um raio cai tomam **Stun bem curto, sem dano** |

*Calls meus:* Spirit Link solta 8 raios num raio de 2 a 7 do herói, Stun de 0,3 s; Golden Momentum marca até 10
monstros num raio de 6.

## 4. O que fica para quem implementa

- A "área de marcas" acima do monstro: um filho novo no prefab base dos monstros (via API da Unity, com git diff
  antes/depois), acima do filho Status; mostra no máximo 1 marca (Gold vence Trophy? — decidir no plano; os dois raramente
  coincidem, porque Trophy é só em boss).
- Efeitos soltos (chamas, raios, explosões) entram na fila de objetos reaproveitados (`HeroProjectilePool` ou uma
  fila igual), para não voltar o custo de criar objeto que acabamos de tirar.
- Seguir o precedente mais próximo de cada efeito (memória: procurar no bestiário antes de construir).

## Abordagens consideradas

- **Efeitos por partículas da Unity:** descartado — fugiria do pixel art e exigiria arte nova.
- **Efeitos com collider (física):** descartado pelo usuário — o teste de densidade mostrou 500 colliders a 1 FPS;
  acerto por distância é o padrão.
- **Escolhido:** reaproveitar clipes e sprites existentes, sem collider, dentro da fila de objetos.
