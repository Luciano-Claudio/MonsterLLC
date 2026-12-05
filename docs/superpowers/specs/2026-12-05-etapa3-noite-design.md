# Etapa 3 — Noite com clima

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md`.

## Intenção

A noite (30 s de cada ciclo de 90 s) hoje é só "tudo mais azul e escuro". Ela deve ganhar vida própria:

- fogos espalhados pelo mapa que acendem quando escurece;
- vagalumes;
- de dia, raios de luz entre as árvores.

## O que já existe (levantado)

- **Arte:**
  - fogueira animada `Dwarven/Ilumination/FloorFireplace` (8 quadros 16x16), com uma camada de brilho `FloorFireplaceLight`;
  - tochas de chão `Dwarven/Ilumination/Torches/Fire/FloorTorchLeft/Right` (8 quadros 24x40);
  - `Dungeon/Candle` (8 quadros 8x16).
  - Tudo em PPU 8.
- **Objetos do mapa:** o gerador espalha `EnvironmentPropSO` por bioma, com espaçamento, densidade, terrenos proibidos e zona segura. É o caminho certo para os fogos não nascerem na água ou na lava.
- **Luz:**
  - `DayNightLightController` com o ciclo contínuo da etapa 2;
  - `DriftingDust` (partículas por código: paleta, cintilação, unlit) já usado em folhas, poeira e cinzas.

## Decisões (minhas, o usuário pode mudar)

### 1. Fogos como objetos do mapa (`EnvironmentPropSO` + prefab)

| Mapa | Fogo |
|---|---|
| Heartlands, Badlands, Dreadwood | **fogueira** (acampamento) |
| Ashlands | **tocha de chão** |
| The Void | **velas**, com luz roxa |

- Raros: espaçamento ~30 unidades, densidade baixa.
- Nunca nascem em água, lava ou void, nem na zona segura.
- **Sem colisão**: o herói e os monstros passam por cima. Isso não mexe na rota dos monstros (A*).
- O fogo anima sempre.
- A **luz** (Multiply, laranja suave, raio ~3, cintilando) acende proporcional à escuridão: quase nada de dia, cheia à noite.
- Segue a regra da memória: luz carregada é Multiply, com cor suave e raio pequeno.

### 2. Escuridão como número único

`NightLightRules.Darkness01(intensidadeGlobal, dia, noite)` vale 0 no dia e 1 na noite. O
`DayNightLightController` publica esse valor a cada quadro, e fogos, vagalumes e raios leem dele.

### 3. Vagalumes

- Heartlands e Dreadwood.
- Um `DriftingDust` com pontinhos **unlit** (brilham no escuro) amarelo-esverdeados, que cintilam bastante e andam devagar.
- Cerca de 30 vagalumes.
- A opacidade acompanha a escuridão: somem de dia.

### 4. Raios de luz

- Heartlands e Dreadwood, de dia.
- Até 4 **luzes 2D tipo Sprite**, com uma faixa diagonal desenhada por código em pixel art.
- Elas **clareiam o chão em faixas**: é luz, não uma imagem por cima da tela. Isso evita o "véu" que já foi rejeitado.
- Derivam devagar e aparecem e somem suavemente.
- Ficam fracas e desligam à noite.

## Anti-metas

- Borrão ou véu de tela inteira.
- Fogo que atrapalha o combate (colisão, esconder monstro).
- Queda de FPS: fogos raros, vagalumes sem luz própria, até 4 raios.

## Fora do escopo

- Arte nova.
- Corvos e morcegos: etapa 6.
- Monstro queimando com luz: etapa 5.

## Testes

- Regras puras:
  - `Darkness01` (dia 0, noite 1, meio-termo e limites);
  - piscar dos vagalumes;
  - envelope e posição dos raios.
- Evals:
  - prefab do fogo tem luz Multiply e não tem collider;
  - SO com os terrenos proibidos;
  - `DriftingDust` com opacidade global;
  - raio com cookie gerado.
- Calibração final com o usuário jogando, de dia e de noite, por mapa.
