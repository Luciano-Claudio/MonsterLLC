# Etapa 4 — Partículas de ação + rastros

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md`.

## Intenção

Hoje andar, acertar e atirar não deixam nada no mundo. Esta etapa dá peso às ações do herói:

- poeira nos pés;
- faíscas no acerto;
- rastro nos projéteis e nos movimentos rápidos.

Fica tudo em pixel art, sem borrão e sem derrubar o FPS na horda.

## O que já existe (levantado)

- **Heróis da alpha:** Barbarian, Ranger e Mage. **Nenhum tem dash.** O equivalente é o Shift de cada um:
  - Barbarian: buff de dano e velocidade;
  - Mage: teleporte, que viaja como um projétil (`MageTeleportProjectile`);
  - Ranger: camuflagem, que não é movimento.
- **Dano em monstro:** `EnemyController.TakeDamage` é o ponto único. Ele já separa tique de DoT
  (`IsDotTickNow`) de golpe.
- **Projéteis:** flechas do Ranger (`HeroProjectile` com pool), fireball do Mage (`MageFireball`, que já tem
  luz) e teleporte do Mage.
- **Partículas por código:** `DriftingDust` (sprites de 1 px, unlit, paleta). Não há nenhum `ParticleSystem`
  nem `TrailRenderer` no projeto.

## Decisões (minhas, o usuário pode mudar)

### 1. Tudo num sistema próprio de pixels, com pool (`PixelBurstPool`)

- Sem `ParticleSystem`/`TrailRenderer`. O `TrailRenderer` desenha faixa lisa e borrada, que briga com a pixel
  art.
- Cada partícula é um sprite de 1 a 2 px que anda, cai e some em degraus de alfa.
- Há um pool global com **teto de 256 partículas vivas**. Passou do teto, recicla a mais velha.
- A regra (velocidade, gravidade, vida, degraus) fica numa classe pura testável.

### 2. Poeira nos pés

- **Só o herói.** Monstros ficam de fora por FPS.
- Andando: 2 a 3 grãos a cada ~0,25 s, saindo para trás e para os lados dos pés e caindo rápido.
- A cor depende do mapa:

  | Mapa | Cor da poeira |
  |---|---|
  | Heartlands | terra |
  | Badlands | areia |
  | Dreadwood | lama escura |
  | Ashlands | cinza |
  | The Void | roxa apagada |

- **Arrancada do Shift do Barbarian:** uma nuvem maior nos pés quando ativa.
- **Teleporte do Mage:** uma nuvem na saída e outra na chegada.

### 3. Rastro de "fantasma" no movimento rápido

- Enquanto o Shift do Barbarian está ativo, o herói deixa **cópias do próprio sprite**: 3 a 4 por vez, tingidas
  e fracas, que somem em ~0,2 s. É o "rastro de dash" clássico, feito com a arte do próprio herói.

### 4. Faíscas no acerto

- Em todo golpe que acerta um monstro, saem 3 a 5 faíscas. **Não** saem em tique de DoT, porque viraria chuva de
  faísca com sangramento ou fogo.
- As faíscas são brancas e amarelas, unlit (aparecem à noite), curtas (~0,15 s) e saem na direção oposta à do
  herói.
- **Teto:** 1 explosão de faíscas por monstro a cada 0,1 s, para hordas não virarem confete.

### 5. Rastro nos projéteis

| Projétil | Rastro |
|---|---|
| Flecha do Ranger | 3–4 px claros atrás da flecha |
| Fireball do Mage | brasas laranja que caem e apagam |
| Teleporte do Mage | faísca roxa ou azul ao longo do caminho |

Projéteis de monstro ficam de fora, para não poluir a leitura do que é perigo.

## Anti-metas

- Borrão ou brilho espalhado sobre a pixel art.
- Partícula escondendo monstro ou ataque inimigo: são poucas, pequenas e curtas.
- Queda de FPS na horda: teto global de 256, faísca limitada por monstro e nada nos monstros andando.

## Fora do escopo

- Hit stop, marcas no chão e brilho do XP: ficam para a etapa 5.
- Os outros 7 heróis, como o dash do Rogue e do Assassin: depois da alpha.
- Arte nova: tudo é desenhado por código, pixel a pixel.

## Testes

- Regras puras:
  - vida e degraus de alfa da partícula;
  - escolha do slot quando o pool enche;
  - limite de faísca por monstro;
  - cor da poeira por mapa;
  - cadência da poeira (só com o herói andando).
- Evals:
  - pool nunca passa de 256;
  - golpe solta faísca e tique de DoT não;
  - rastro de fantasma só com o Shift ativo.
- Calibração final com o usuário jogando os 3 heróis.
