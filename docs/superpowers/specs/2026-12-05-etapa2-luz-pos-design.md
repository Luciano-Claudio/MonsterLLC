# Etapa 2 — Luz + pós-processamento

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md`.

## Intenção

A iluminação hoje é "chapada": uma luz global única, igual na tela toda, que só troca de cor entre dia e noite.
O usuário quer:

- (A) cor que **muda ao longo da partida**;
- (B) cor que **muda pelo espaço do mapa**;
- **luz própria** em explosões e projéteis de fogo.

## Situação atual (levantada)

- `DayNightLightController` faz crossfade de 5 s entre 2 estados (dia/noite) quando recebe o evento
  `OnDayNightPhaseChanged`. Os tons variam por `WeatherKind`.
- O ciclo dura 90 s (60 s de dia + 30 s de noite, `RunSettings`), cerca de 17 ciclos na run de 25 min. O
  The Void é sempre noite.
- Já existem Light2D pontuais ligadas:
  - "Light" nos 13 heróis;
  - alguns projéteis: tocha do Goblin Raider, Fire_Ball, Fire_Draco, Diablo, Imp, Winged, Wind, bomba do Rogue
    e o projétil da ultimate do Barbarian.
- Todas usam o estilo Multiply. Com a luz global em 1,0 de dia, elas **quase não aparecem**, e isso é parte
  do "chapado".
- Pós-processamento: desligado na câmera. Não há Volume. O HDR está desligado no URP.

## Abordagens consideradas

### (A) Ao longo do tempo

| Opção | Resumo | Decisão |
|---|---|---|
| **Gradiente contínuo pela fração do ciclo** | A luz é calculada a cada quadro a partir da posição dentro do ciclo de 90 s | **Escolhida**: variação constante, sem saltos |
| Mais eventos com crossfade | Amanhecer, entardecer etc. como eventos novos de 5 s | Mais código espalhado; fica parado entre os eventos |

### (B) Pelo espaço

| Opção | Resumo | Decisão |
|---|---|---|
| **Grade em volta da câmera** | Luzes grandes e fracas em posições fixas do mundo (hash da célula), recicladas conforme a câmera anda — mesmo padrão das sombras de nuvem (`CloudShadowRules`) | **Escolhida**: barata (~10 luzes), não toca na geração de chunks |
| Por chunk, no gerador | O gerador coloca as manchas como props | Mexe no streaming, que é sensível |
| Só pós-processamento | Gradientes e vinheta | Não é espacial de verdade |

## Decisões (minhas, o usuário pode mudar)

### 1. Ciclo com 4 momentos

O dia de 60 s vira **amanhecer** (dourado), **dia** (neutro) e **entardecer** (laranja/rosado), seguidos da
**noite** (azulada). As transições são suaves e calculadas pela fração do ciclo.

- Cada mapa tem a sua paleta dos 4 momentos (5 `WeatherKind`).
- The Void: noite fixa, como hoje.
- O cálculo vive numa regra pura (`DayCycleRules`), com testes.
- O crossfade por evento sai: a cor passa a ser função do tempo da run.

### 2. Luz global do dia em ~0,85, em vez de 1,0

Sem isso, nenhuma luz pontual ou mancha aparece de dia. O pós-processamento compensa o leve escurecimento com
contraste e exposição.

### 3. Fogo e explosões com luz "Additive"

O estilo Additive brilha por cima mesmo de dia, sem escurecer o resto.

- Vale para as Light2D dos projéteis de fogo e para projéteis de fogo sem luz, como a fireball e a chama do
  Mage.
- Explosões ganham um **clarão** curto: acende e apaga em ~0,3 s, com cor por tipo.
- Os clarões vêm de um pool, com **teto de luzes simultâneas** por causa da horda.

### 4. Manchas de luz no mapa

Luzes grandes, fracas e suaves espalhadas pelo mundo por hash, com cor por mapa:

- Heartlands: clareiras quentes.
- Dreadwood: frias.
- Ashlands: avermelhadas.
- Badlands: douradas.
- The Void: roxas.

São fixas no mundo: andar pelo mapa mostra contraste.

### 5. Lava pulsando

Os blocos de terreno com lava ganham uma luz alaranjada que pulsa devagar. É uma luz por bloco de células, com
teto, para não acender centenas.

### 6. Pós-processamento

- Volume global com **perfil por mapa**: cor e contraste, white balance e vinheta leve.
- **Bloom com limite alto**, para só o que a luz Additive deixa acima de 1 brilhar. A pixel art comum nunca
  borra.
- Exige **ligar o HDR** no URP e o pós-processamento na câmera (`_TestScene` e Main_Menu).

## Anti-metas

- Imagem borrada ou "lavada".
- Overlay de tela cheia que embaça (já rejeitado no sandstorm).
- Queda de FPS na horda. Por isso há teto de luzes e pool.
- Noite tão escura que esconde monstros.

## Fora do escopo (outras etapas)

- Tochas, fogueiras, vagalumes e raios de luz: etapa 3.
- Status com luz (monstro queimando): etapa 5.
- Cor reagindo a eventos (boss, HP baixo): etapa 5.
- Contorno: etapa 7.

## Testes

- Regras puras:
  - momento do ciclo e mistura das cores pela fração;
  - posição e intensidade das manchas pelo hash da célula (determinístico);
  - envelope do clarão;
  - agrupamento de lava em blocos com teto.
- Evals em preview scene para os componentes.
- Calibração final das cores com o usuário jogando, mapa por mapa, como foi no clima.

## Ordem de execução sugerida

1. HDR, pós e Volume por mapa, com luz global a 0,85.
2. Ciclo com 4 momentos.
3. Fogo, explosões e clarões.
4. Manchas no mapa.
5. Lava.

Cada passo é testável sozinho pelo usuário.
