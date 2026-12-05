# Etapa 5 — Suco do combate

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md`.

## Intenção

Cada golpe, morte, coleta e level-up deve ser **sentido**:

- um tranco curto nos golpes que importam;
- o chão guardando a luta por alguns segundos;
- o loot chamando atenção;
- o perigo de vida baixa visível sem olhar a barra.

Tudo sem esconder a horda e sem derrubar o FPS.

## O que já existe (levantado)

- **Golpe do herói:** `HeroDamage.Direct` → evento `OnDirectHit`. O `HeroHit` traz `crit`, `killed`, alvo
  (boss/mini boss) e habilidade (Primary/Secondary/Ultimate).
- **Pausa:** é só uma flag (`TimeManager.PauseBy`, `GameplayGate`). O `Time.timeScale` fica sempre em 1.
- **Spawn:** a horda nasce **sempre fora da tela** (`WorldPopulationManager`, anel de spawn). Bosses e mini
  bosses nascem pelo `WorldBossSpawnManager` e pelo spawn de mini boss.
- **Ice:** o status já toca o clipe de gelo por cima do monstro (`StatusEffectController`). O flash de dano do
  monstro pinta o sprite de branco e volta para a cor original.
- **XP e moedas:** o `XpGemPool` cuida do ímã (gema `attracted`) e da coleta por distância, sem collider.
- **Level-up:** `GameEvents.OnHeroLeveledUp`, logo antes da tela de cartas, que pausa o jogo.
- **Vida do herói:** `GameEvents.OnHealthChanged`. O Volume de pós por mapa (`MapPostProcess`) já tem Vignette.
- **Partículas:** `PixelBurstPool` da etapa 4, com 256 partículas de pixel.

## Decisões (minhas, o usuário pode mudar)

### 1. Hit stop (tranco)

- O jogo inteiro congela por poucos quadros (`Time.timeScale` 0, contado em tempo real) e volta.

| Golpe | Duração |
|---|---|
| Golpe que **mata boss ou mini boss** | 0,1 s |
| Primeiro acerto da **Ultimate** | 0,05 s |
| **Crítico** em boss ou mini boss | 0,033 s (2 quadros) |

- **Intervalo mínimo de 0,4 s** entre trancos. Críticos em sequência não viram engasgo.
- Monstro comum não dá tranco, porque na horda seria constante.
- **Nunca** durante pausa, tela de cartas ou menu.

### 2. Marca no chão quando o monstro morre

- Fica uma mancha de 6 a 12 px, desenhada por código com 8 formatos irregulares. Some em degraus em ~4 s.
- **A cor vai pela família do monstro**, pelo nome do prefab. Não dá para ler a cor dos sprites em tempo real.

  | Família | Mancha |
  |---|---|
  | Slime | gosma verde, azul na Blue |
  | Esqueleto, fantasma, lich | pó cinza |
  | Golem, pedra | cascalho marrom |
  | Fogo (Imp, Diablo, Balrog) | cinza preta |
  | Void, sombra | roxo |
  | Resto | sangue vermelho-escuro |

- Pool de **48 manchas**, recicladas da mais velha. Morte fora da tela não gasta mancha.
- Desenho por baixo das criaturas e acima da sombra.

### 3. Aviso de spawn: **só boss e mini boss** (mudança no roteiro)

- A horda nasce fora da tela, então ninguém veria o aviso.
- Onde o boss ou mini boss surge: **rachadura no chão + fumaça**. A rachadura é desenhada por código e some em
  3 s; a fumaça usa o pool de pixels.
- Não atrasa o spawn: os horários dos bosses continuam os mesmos.

### 4. Congelado

- Com Ice ativo, o monstro fica **azulado** (0,6, 0,8, 1). O clipe de gelo que já existe continua por cima,
  fazendo o papel dos cristais.
- De vez em quando sai um brilho branco de 1 px.
- O flash branco de dano volta para o azulado, não para a cor normal, enquanto o gelo durar.

### 5. XP e moedas

- **Brilho:** cada gema na tela pisca 1 px branco de vez em quando, sem luz própria, por FPS.
- **Rastro no ímã:** gema puxada deixa pixels na cor dela (XP verde-azulado, moeda dourada).
  - O teto é o próprio pool de partículas.
  - Com muitas gemas puxadas ao mesmo tempo, só algumas deixam rastro por quadro.

### 6. Level-up

- **Onda de choque:** um anel de pixels claros saindo do herói.
- **Raio de luz:** uma coluna de luz suave (Light2D Sprite, Multiply) sobre o herói, com faíscas subindo, por
  ~0,8 s.
- O level-up abre a tela de cartas, que pausa o jogo. O efeito nasce congelado por trás das cartas e termina
  quando o jogo volta.

### 7. Herói tomando dano + vida baixa

- **Dano:** o herói pisca **vermelho** por 0,1 s no lugar do branco atual, que quase não aparece.
- **Vida abaixo de 30%:**
  - a vinheta da tela fica **vermelha e pulsando** devagar (1 vez por segundo), mais forte quanto menor a vida;
  - acima de 30%, volta à vinheta normal do mapa.
  - A vinheta usa uma cópia do perfil de pós em runtime, nunca altera o asset.

## Anti-metas

- Efeito escondendo monstro ou ataque inimigo. Manchas e rastros ficam por baixo, são pequenos e duram pouco.
- Hit stop frequente a ponto de travar o jogo.
- Queda de FPS: tudo com pool e teto, nada de luz por gema ou por mancha.
- Mexer no asset do perfil de pós em runtime: o Editor salvaria a mudança.

## Fora do escopo

- Os outros 7 heróis.
- Sons novos: o sistema de som é outra etapa.
- Arte nova: tudo é desenhado por código.

## Testes

- Regras puras:
  - quando dar hit stop e por quanto tempo, com o intervalo mínimo;
  - cor da mancha por nome;
  - formato da mancha determinístico;
  - força da vinheta pela vida;
  - cor base com e sem gelo.
- Evals:
  - hit stop restaura o `timeScale` para 1;
  - pool de manchas com teto de 48;
  - vinheta mexe só na cópia do perfil;
  - gelo e flash voltam para a cor certa.
- Calibração final com o usuário jogando.
