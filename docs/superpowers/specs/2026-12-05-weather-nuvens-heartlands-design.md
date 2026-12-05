# Weather_Effects por mapa — começando pelas sombras de nuvem do Heartlands

Data: 2026-12-05 · Status: aguardando aprovação

## Intenção
Cada um dos 5 mapas terá um Weather_Effects próprio. O primeiro: sombras de nuvem procedurais no
Heartlands, andando devagar numa direção por cima do mundo, sempre com formatos diferentes.

## Objetivos / não-objetivos
- Objetivo: nuvens geradas por ruído (como o terreno), pintadas com a RuleTile `Clouds`
  (`Assets/Sprites/Terrian/Weather_Effects/Cloud_Shadows/Clouds.asset`, 47 regras, feita pelo usuário),
  num Tilemap que anda com o vento. Só pinta em volta da câmera (barato).
- Objetivo: estrutura "1 efeito por mapa" pronta; só o Heartlands ganha efeito agora.
- Não-objetivo: efeitos dos outros 4 mapas (vêm depois), colisão, gameplay (nuvem não muda nada no jogo).
- Anti-objetivo: tremido/pixel borrado ao andar (tem que casar com o Pixel Perfect), costura visível
  ou nuvem "piscando" ao ser repintada.

## Abordagens consideradas
- **A (escolhida pelo usuário):** Tilemap + RuleTile pintado por ruído, andando com o vento.
- B: carimbos de nuvem prontos atravessando a tela — formatos repetidos, sem fusão.
- C: shader de ruído — não usa a arte, visual borrado.

## Como funciona
- **Ruído:** célula (x,y) do "espaço da nuvem" tem nuvem se `PerlinNoise((x+seedX)*escala, (y+seedY)*escala) < cobertura`
  (mesma regra do `TerrainMask`). Seed vem do `worldSeed` da run → mesma run, mesmas nuvens.
- **Vento:** o Tilemap fica num Grid próprio que se desloca `direção * velocidade * tempo`, com a posição
  arredondada para 1/8 de unidade (PPU 8) — anda pixel a pixel, sem borrar.
- **Pintura em volta da câmera:** a cada frame calcula o retângulo de células (no espaço da nuvem) que a
  câmera vê + margem de 3 células. Quando esse retângulo muda, pinta só as faixas novas e apaga as que
  saíram (SetTilesBlock). A margem garante que a RuleTile já enxerga os vizinhos certos antes da borda
  aparecer na tela.
- **Desenho:** fica por cima de chão, props, heróis e monstros (sombra de nuvem real cobre tudo), abaixo
  da UI. Sorting layer `Foreground`, ordem alta. Opacidade vem do próprio sprite (preto ~18%).
- **Noite:** as sombras somem suavemente quando `DayTimer.IsNight` liga e voltam de dia (fade ~2 s).
  No Heartlands nunca é "sempre noite", então ficam o dia inteiro.
- **Por mapa:** `MapCatalog.WeatherOf(map)` → `WeatherKind { None, CloudShadows }`. Heartlands = CloudShadows,
  os outros = None por enquanto. Um componente `WeatherEffects` na `_TestScene` liga o efeito certo no início da run.

## Valores iniciais (ajustáveis no Inspector)
- Direção do vento: (1, 0.35) normalizada (leste, levemente pra cima) · velocidade 0.6 unidade/s
- Escala do ruído 0.06 (nuvens grandes) · cobertura 0.35 (~35% do céu)

## Decisões que tomei (corrija se quiser)
- Sombra cobre também heróis e monstros (não só o chão).
- Some à noite.
- Direção fixa no Inspector, não sorteada por run.

## Para o construtor
- Lógica pura (regra do ruído, cálculo do retângulo de células, WeatherOf) em `Assets/Scripts/Core/...` com testes EditMode.
- Mudança de cena (Grid + Tilemap + WeatherEffects) via API do Unity, com backup e diff.
