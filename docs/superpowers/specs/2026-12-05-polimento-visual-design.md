# Polimento visual — roteiro de etapas

Data: 2026-12-05. Status: aguardando aprovação do usuário.

## Intenção

O jogo já está bonito, e os Weather_Effects resolveram o maior problema: a tela vazia, com só monstros vindo.
Ainda incomoda principalmente a **iluminação**, e falta vida na tela em geral. Meta do usuário: "o jogo mais
bonito de todos". Não existe um ponto único a resolver, e sim muitas melhorias somadas.

Este documento é o **roteiro**. Cada etapa ganha um design curto e um plano próprios quando for começar, como
foi com cada mapa nos Weather_Effects. Os valores finais (cores, intensidades, quantidades) são calibrados com o
usuário jogando.

## Metas

Todos os itens abaixo foram aprovados pelo usuário ("achei tudo foda").

## Fora do escopo

- **Morte com dissolve**: a animação de morte dos monstros já faz isso.
- **"Poof" na morte**: pelo mesmo motivo.
- UI e menus.

## Anti-metas (falha mesmo que "funcione")

- **Borrar a pixel art.** Bloom, distorção e brilho não podem deixar a imagem embaçada. O usuário já rejeitou
  um overlay de tela cheia que embaçava (sandstorm).
- **Cair o FPS na horda.** Tudo que é por monstro (sombra, partícula, luz, marca no chão) precisa de pool e de
  um teto de quantidade.
- **Perder legibilidade no combate.** Efeito nenhum pode esconder monstro, projétil inimigo ou aviso de ataque.
- **Brigar com o que já existe.** Isso vale para o flash branco de dano, o ciclo dia/noite
  (`DayNightLightController`) e os Weather_Effects de cada mapa.

## Restrições técnicas

- Unity 6000.3.8f1, URP 17.3 com renderer 2D (`Assets/Settings/Renderer2D.asset`), domain reload OFF.
- Pixel art com PPU 8. Pixel Perfect Camera em 640x360 com Cinemachine.
- Os sprites já usam Sprite-Lit-Default e existe um Light2D global de dia/noite. Luzes pontuais são baratas.
- O pós-processamento está **desligado** na câmera (`m_RenderPostProcessing: 0`), e nenhuma cena tem Volume.
- Os objetos do mapa entram por pedaço (`ChunkTerrainGenerator` + `EnvironmentPropSO`), ocultos ou reativados
  conforme o streaming.
- Cenas e prefabs só são editados pela API do Unity, com backup e diff. Evals rodam em preview scene.
- Testar sempre a partir do Main_Menu. Commit por etapa. Perguntar antes de cada push.

## Abordagem

Foram consideradas 3 formas de organizar o trabalho:

| Opção | Como é | Por que não (ou por que sim) |
|---|---|---|
| Tudo de uma vez | Uma entrega grande | Impossível calibrar visualmente; um erro contamina tudo |
| Começar pela luz | Atacar a dor principal primeiro | Atrasa a vitória rápida das sombras, que não dependem da luz |
| **Etapas em ordem de dependência (escolhida)** | Sombras primeiro, depois luz/pós, depois o que brilha ou depende da luz, e o contorno por último | Cada etapa é testada e commitada antes da próxima; o que depende da luz é calibrado sobre a luz final |

## Etapas

### 1. Sombras em elipse
- Elipse escura em pixel art (sem borrão) embaixo de herói, pet e monstros.
- O tamanho acompanha cada bicho.
- Voadores ganham a sombra afastada do corpo, para parecer altura.

### 2. Luz + pós-processamento (base)
- Volume global ligado na câmera.
- Ajuste de cor **por mapa**: 5 perfis, casados com o `WeatherKind` de cada mapa.
- Vinheta leve. Bloom com limite alto, só no que brilha de verdade.
- Luzes 2D pontuais em:
  - fogo do Mage, projéteis e explosões;
  - faíscas do Ashlands;
  - lava pulsando;
  - rachaduras roxas pulsando no The Void.
- Monstro queimando solta luz laranja e fagulhas.

### 3. Noite com clima
- Tochas e fogueiras como objetos raros do mapa, usando a arte existente em
  `Assets/Sprites/Enviroment/Dwarven/Ilumination` e em `Dungeon/Torch` e `Dungeon/Candle`.
- Elas acendem a luz 2D sozinhas quando vira noite (`GameEvents.OnDayNightPhaseChanged`).
- Vagalumes brilhando à noite no Heartlands.
- Raios de luz entre as árvores no Heartlands e no Dreadwood.

### 4. Partículas de ação + rastros
- Poeira nos pés ao andar e no dash.
- Faíscas no acerto.
- Rastro no dash e em alguns projéteis.
- Tudo com pool.

### 5. Suco do combate
- Hit stop de 2–3 quadros nos golpes fortes.
- Marcas no chão (gosma ou sangue na cor do monstro) que somem em alguns segundos.
- Aviso de spawn: rachadura ou fumaça antes do monstro surgir.
- Congelado: tom azulado e cristais.
- XP e moedas com brilho, e rastro quando o ímã puxa.
- Level-up com onda de choque e raio de luz no herói.
- Herói tomando dano: tremida de cor rápida, e vinheta vermelha pulsando com HP baixo.

### 6. Ambiente vivo
- Arbustos e grama balançando com o vento (shader), e com mais força quando alguém passa.
- Corvos que levantam voo quando o herói chega perto. Morcegos no Dreadwood.
- Pegadas que somem na areia (Badlands) e na lama (Dreadwood).
- Poças com ondinhas na chuva (Dreadwood).
- Pedrinhas flutuando no The Void.
- Ar tremendo de calor sobre a lava no Ashlands.

### 7. Contorno
- Contorno no herói e no pet: Shader Graph Sprite Lit, que continua reagindo à luz e convive com o flash
  branco de dano.
- Aura colorida pulsando em elite e boss, reaproveitando o mesmo shader.

## Decisões minhas (o usuário pode mudar)

- **Ordem 1→7.** A luz vem cedo porque é a dor principal e porque tudo que brilha depende dela. O contorno vem
  por último para ser calibrado sobre a luz final. O ambiente vivo vem depois do combate porque é o menos
  sentido durante a horda.
- **Luz e noite separadas (2 e 3).** A 2 é a base que todo o resto usa; a 3 é conteúdo novo no mapa.
- **Sombras em elipse no lugar de ShadowCaster2D.** Sombra projetada com horda e visão de cima fica estranha
  e é pesada.

## O que fica para cada etapa decidir

Valores exatos, quantidades e tetos de performance, onde cada coisa é criada no código, e quais efeitos usam
partícula da Unity e quais usam um componente próprio, como foi no clima.
