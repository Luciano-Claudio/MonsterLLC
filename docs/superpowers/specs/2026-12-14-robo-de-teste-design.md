# Robô de teste que anda (projeto 1 do rebalanceamento) — design curto

**Data:** 2026-12-14 · **Aprovado pelo usuário:** "Aprovado, pode construir o robô"

## Por quê

O rebalanceamento (caminho C, 2026-12-13) precisa medir o herói real a cada minuto (cartas, dano, vida, até onde chega) nas 3 metas da loja:
- **Loja zerada:** o jogador médio chega ao minuto 15 com dificuldade.
- **Loja 3/3/3/3** (Dano, Vida, Regen e a carta única): zerar é possível, mas não trivial.
- **Loja cheia:** zera com folga.

O Auto Play parado exagera a dificuldade: não junta monstros nem desvia (crítica do usuário). O robô anda como um jogador razoável.

## Metas / não-metas

- **Meta:** ferramenta de TESTE. Eval em `.superpowers/tools/evals/` (fora do git), sem mudar código do jogo.
- **Não-meta:** virar parte do Auto Play do jogador ("só como ferramenta de teste por enquanto").
- **Anti-meta:** mexer no save do usuário. Usar sempre um perfil de teste (`PermanentGold.UseFileForTests`) e voltar a null no fim.

## Abordagens consideradas

| Abordagem | Situação |
|---|---|
| Auto Play parado (o que existe) | Já descartada: exagera a dificuldade |
| Robô dentro do Auto Play do jogo | Descartada pelo usuário por enquanto |
| **Robô externo que escreve o movimento do herói a cada quadro (escolhida)** | Zero código de jogo; ajustável sem recompilar |

## Comportamento

- **Fugir:** vida < 40% ou 4+ monstros a até 1,5 unidade. Direção = soma de (herói − monstro) / distância², com os monstros a até 6 unidades.
- **Caçar:** no resto do tempo, ir até o centro do grupo mais denso por perto e parar a ~4 unidades dele. Perto disso, andar de lado (orbitar) para não ficar parado.
- **Obstáculo:** se a direção bate num collider sólido a 1 unidade, girar de 30 em 30° até achar saída.
- **Ataques:** primário, Ultimate e Shift no automático (Auto Play existente).
- **Cartas ("jogador razoável"):**
  1. Subir uma carta que já tem.
  2. Senão, uma de dano ou de vida.
  3. Senão, uma ao acaso.
  - Spec: o slot da combinação.

## Bateria

- **Heróis:** Gunslinger, Assassin e Blood Mage, as 2 specs de cada.
- **Loja:** zerada, 3/3/3/3 e cheia.
- **Repetições:** 2 runs por combinação (36 no total), Heartlands, velocidade 4×.

**Saída:**
- uma linha a cada 15 s: tempo, nível, cartas, vida máx/atual, dano por segundo dos últimos 15 s, kills, monstros vivos e tier;
- um resumo por run: minuto da morte ou zerou, e segundos por carta.

**Calibração antes da bateria:** 2–3 runs comparadas com o que o usuário vê jogando. Se divergir muito, ajustar o robô primeiro.

## Fica a critério de quem constrói

- Raios e limiares exatos (🔢).
- Como achar "o grupo mais denso".
- Como montar a loja de teste (o perfil de teste com níveis).
