# Weather_Effects do Badlands — tempestade de areia

Data: 2026-12-05 · Status: **SUBSTITUÍDO** — implementado e rejeitado no jogo pelo usuário ("muito alaranjado, deixa
tudo sem ser nítido"; nem a versão sem fundo resolveu). A sprite tem fundo laranja ~35% cobrindo o ladrilho inteiro.

## O que ficou no lugar (2026-12-05, aprovado)
- `WeatherKind.Arid` no Badlands: luz global quente (`DayNightLightController.aridDayColor` (1, 0.87, 0.68) /
  `aridNightColor` (0.55, 0.38, 0.52)) — multiplica as cores, não embaça — + `DriftingDust`: 40 grãos de 1–2 px
  cor de areia clara andando com o vento (-6, -1.5) u/s em volta da câmera, Foreground 1001.
- `TiledWeatherOverlay` fica no projeto pra chuva (Rain_Left tem fundo transparente).

## Design original (histórico)

## Intenção
Tempestade de areia por cima do mundo e abaixo da UI no Badlands, usando `Sandstorm_Left.png` (16 quadros
32x32, ladrilho sem costura, laranja ~35%). Tiled puro vira papel de parede; a versão B quebra a repetição.

## Abordagens
- Tiled puro (1 camada) — rejeitado: grade visível, filtro uniforme.
- Esticar a sprite — rejeitado: pixel maior que o resto do jogo.
- **B (escolhida):** 2 camadas tiled defasadas + rolagem com o vento + rajadas + névoa leve, sem shader.

## Como funciona
- `MapCatalog.WeatherOf("Badlands") = WeatherKind.Sandstorm`.
- Componente genérico `TiledWeatherOverlay` (reaproveitável pra chuva), criado em runtime pelo `WeatherEffects`:
  - Camadas = SpriteRenderer em modo Tiled cobrindo a câmera + 1 ladrilho de folga (nº par de ladrilhos), centro
    alinhado à fase do padrão no mundo (o padrão anda com o vento, não gruda na tela), posição em 1/8 de unidade.
  - Quadros trocados em código a 12 fps (equivale ao Animator, mas permite defasar quadros por camada).
  - Camada 1: rolagem (-2,-1) u/s, alpha 1, quadro +0. Camada 2: rolagem (-4,-2) u/s, alpha 0.8, quadro +8,
    deslocamento (13,7) px.
  - Névoa: retângulo cor (240,170,90) alpha 40/255 cobrindo a câmera.
  - Rajadas: 4 manchas suaves laranja (24 u, alpha 0.18) andando a (-5,-2.5) u/s, dando a volta na área da câmera.
  - Sorting layer Foreground, ordens 1001–1004 (acima das nuvens 1000, abaixo da UI).
- Continua à noite (escurece com a luz). Só visual, sem efeito de gameplay.
- Valores ajustáveis no Inspector do `Weather_Effects`.
