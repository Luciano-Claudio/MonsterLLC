# Etapa 6 — Ambiente vivo

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md`.

## Intenção

O mapa parecer vivo mesmo quando não há luta: vegetação que respira com o vento, bichos que reagem ao herói, chão
que guarda o passo, e um detalhe de clima próprio em cada bioma. Tudo discreto: é o pano de fundo da horda, nunca a
frente.

## O que já existe (levantado)

- **Mapas e clima:** `MapCatalog.WeatherOf`:
  - Heartlands = CloudShadows;
  - Badlands = Arid;
  - Dreadwood = Rain;
  - Ashlands = Volcanic;
  - TheVoid = VoidFog.
- **Vegetação:** props `Vegetation_1..14` (`EnvironmentPropSO`), instanciados por pedaço no
  `ChunkTerrainGenerator` (linha ~1325), com Sprite-Lit-Default. A grama do chão é tile (RuleTile), não prop.
- **Shader:** o fonte do Sprite-Lit-Default do URP 17.3 está no PackageCache. Dá para copiar e acrescentar o
  balanço no vértice, sem Shader Graph.
- **Morcegos:** o bestiário já tem a arte `Monsters/Floor1/Bat/BatFlyIdle.png`.
- **Corvos:** **não há arte de corvo no projeto.**
- **Chuva:** `RainSplashes` (respingos) e `ThunderFlash` já existem no Dreadwood.
- **Lava:** `LavaGlow` já acha os blocos de lava em volta da câmera (amostrando os tilemaps), com pool.
- **Partículas:** `PixelBurstPool` da etapa 4 (256 pixels, alfa em degraus, pausa congela).

## Decisões (minhas, o usuário pode mudar)

### 1. Vegetação balançando

- Shader `MonsterLLC/Sprite-Lit-Sway`: cópia do Sprite-Lit-Default com a parte de cima do sprite deslocada para
  os lados:
  - em **pixels inteiros** (sem borrão), 0–1 px de vento;
  - mais forte no topo, zero na base;
  - fase pela posição no mundo, para as plantas não balançarem juntas.
- **Empurrão:** herói ou monstro a menos de 1 unidade da planta faz ela dobrar até 2 px para o lado oposto e
  voltar suave em ~0,4 s. Isso é passado por planta (MaterialPropertyBlock), só para as perto da câmera.
- Só nos props de vegetação: marcados por um campo novo `sways` no `EnvironmentPropSO`, ligado nos
  `Vegetation_*` por um comando de menu.
- A grama de tile não balança: tile não tem como dobrar sozinho sem refazer o tilemap.

### 2. Corvos (Heartlands, Badlands) e morcegos (Dreadwood)

- Bandos de 2–4 pousados em pontos raros do mapa: no máximo 3 bandos perto da câmera.
- Herói a menos de 4 unidades: levantam voo em diagonal para longe, batendo asas, e somem fora da tela. O bando
  volta a existir quando a área sai e entra de novo na tela.
- **Morcegos:** clipe `BatFlyIdle` do bestiário, menor, só sprite, sem collider e sem IA.
- **Corvos:** **sem arte.** Proposta: corvo de 6–8 px desenhado por código (2 quadros pousado e 2 batendo asa,
  preto com bico escuro). Se você tiver ou preferir comprar uma arte de corvo, eu troco depois.

### 3. Pegadas (Badlands na areia, Dreadwood na lama)

- O herói deixa marquinhas de 2x1 px a cada passo, alternando o pé:
  - areia: marrom-escuro claro;
  - lama: quase preto.
- Pool de 40. Somem em degraus em 3 s.
- Só o herói: com a horda, o chão viraria borrão.

### 4. Poças na chuva (Dreadwood)

- Poças ovais escuras, de 8–16 px, desenhadas por código, em pontos fixos do mundo (sorteados por célula, sempre
  as mesmas no mesmo lugar). No máximo 10 perto da câmera.
- Ondinhas: anel de 1 px que abre e some a cada ~0,7 s em cada poça.

### 5. Pedrinhas flutuando (TheVoid)

- Pedrinhas roxo-escuras de 2–4 px, desenhadas por código, subindo e descendo devagar (2 px, ~3 s), com uma
  sombrinha embaixo. No máximo 16 perto da câmera, em pontos fixos do mundo.

### 6. Calor sobre a lava (Ashlands)

- **Versão leve (escolhida):** sobre os blocos de lava que o `LavaGlow` já acha, linhas de 1 px laranja-claras,
  quase transparentes, subindo em zigue-zague e sumindo em degraus.
- **Distorção de verdade** (o fundo "tremendo") exigiria a textura da câmera no renderer 2D e um shader de tela.
  Fica de fora: é pesada e encosta no "overlay que embaça", que você já rejeitou.

## Anti-metas

- Bicho ou pedra parecendo monstro: sem collider, cores apagadas, pequenos.
- Queda de FPS: tudo com pool e teto, só perto da câmera, nada de luz nova.
- Pegada ou poça escondendo aviso de ataque: tudo fica no chão, abaixo das criaturas.

## Fora do escopo

- Os outros 7 heróis.
- Som: os bichos voando ganham som na etapa de som.
- Grama de tile balançando.

## Testes

- Regras puras:
  - deslocamento do balanço em pixels inteiros e zero na base;
  - empurrão some com o tempo;
  - pontos fixos por célula determinísticos;
  - ciclo do anel da poça;
  - quando o bando levanta voo.
- Evals:
  - vegetação marcada usa o material de balanço;
  - pools respeitam os tetos;
  - bando levanta com o herói perto.
- Calibração final com o usuário jogando, mapa por mapa.
