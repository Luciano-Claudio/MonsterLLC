# Run de ~15 min com dois relógios — design (SUBSTITUÍDO)

> Descartado em 2026-12-08: ver `2026-12-08-bosses-por-tier-barbarian-itens-design.md`.

Data: 2026-12-07. Aprovado na conversa (ideias do usuário + feedback da alpha).

## Por que

Feedback de três amigos na alpha:

- "6 chefões na tela ao mesmo tempo, matei só 1 em 7 minutos" (recebido 2x). Hoje nasce 1 boss por minuto em
  horário fixo, vivo ou não o anterior; com o enrage, quem não mata o primeiro fica com uma pilha de bosses cada
  vez mais fortes.
- "Muito longa, no minuto 14 eu já queria sair" e "ficou a mesma coisa depois de um tempo". Com 25 bosses para
  10 tiers, cada tier de monstros dura uns 2,5 min e a tela muda pouco.
- Icaro: a horda fica na frente e o boss não é atingido. O usuário também sentiu que o boss é lento e fica pra
  trás da horda.

## Objetivos

1. Nunca mais de 1 boss vivo ao mesmo tempo (fora mini bosses, que também param durante o boss).
2. Partida de uns 15 min para quem joga bem; quem tem dificuldade leva mais, sem limite de tempo.
3. A tela muda mais rápido: tier novo de monstros a cada boss.
4. O boss chega até o herói e é atingível; ignorá-lo para sempre é impossível.
5. Mais escolhas de carta por minuto e ouro compensando a partida mais curta.

## Não objetivos

- Eventos de horda (anel, manada, enxame), dungeons, combos: ficam para depois do teste.
- Mexer nos 7 heróis inativos.
- Mudar a vida/dano base por tier (MonsterScaling): a escala já é por tier, não por tempo.

## Anti-objetivos (falha mesmo que "funcione")

- Herói colado no boss ficar intocável pela horda (o desvio não pode virar esconderijo).
- Boss "atacando" mais rápido que a própria animação (parece bug).
- Monstros presos em parede/bolsão por causa do desvio (bug antigo, ver ChaseProgress).
- Valores quebrados (regra do projeto: números redondos).

## Abordagens consideradas

| Abordagem | Como | Troca |
|---|---|---|
| A. Limite de bosses vivos | Cronograma fixo; com 2 vivos o próximo espera | Simples, mas a horda continua crescendo durante a luta e ainda pode haver 2 bosses |
| B. Bosses mais fracos | Só nerf de vida/enrage | Não muda a regra: quem trava volta a acumular |
| **C. Dois relógios (escolhida)** | Relógio real (tela, dia/noite) + relógio dos bosses (bosses, horda, mini bosses) que congela com boss vivo | Resolve o acúmulo e a horda crescente durante a luta; a partida passa a ter duração variável |

O usuário escolheu C, com 1 boss por tier sorteado e todas as mudanças de boss abaixo.

## O design

### 1. Dois relógios

- **Relógio real** (`RunElapsed` de hoje): nunca para. Controla dia/noite (60 s dia + 30 s noite, como hoje),
  a luz, o tempo de sobrevivência do Game Over, o enrage (tempo vivo do boss) e a telemetria.
- **Relógio dos bosses** (novo, ex.: `BossClock`): avança junto com o real, mas **fica parado enquanto houver
  um boss vivo**. Controla: nascimento dos bosses, curva da horda (`HordeCurve`), mistura de tiers
  (`TierShares`/`CurrentTier`), mini bosses e o tier da música (`SoundHooks`).
- Baús (`WorldChestSpawnManager`): **chamada minha**, ficam no relógio real (são recompensa por tempo, não
  dificuldade).
- A limpeza do amanhecer (`HordeCull`) continua igual: usa noite/dia do relógio real e a meta atual da horda.

### 2. Bosses: 1 por tier, sorteado

- 10 bosses por partida: um por tier, do 1 ao 10, em ordem.
- O boss de cada tier é sorteado entre os bosses daquele tier, no começo da partida.
- Tier 8 (Balrog) e tier 10 (Divine God) têm um só boss: sem sorteio. Tier 7 tem 2: sorteio normal.
- O Divine God é sempre o boss final. Matá-lo vence a partida (como hoje).
- Os bosses não sorteados continuam como mini bosses (os mini bosses já são ex-bosses do tier), **bem
  nerfados**: vida 20% da do boss do tier (8× o melee, como hoje) e dano cortado de 1,5× para **1×** o melee do
  tier (`MiniBossDamageFactor`). Mantêm os ataques de boss. (Pendente: usuário pode pedir vida 15%, 6×.)
- `RunSettings.bossOrder` (25 espaços) vira uma lista de bosses por tier (o sorteio sai dela). A validação
  "esperado 25" muda para "pelo menos 1 boss em cada tier 1–10".
- Somem as duas ideias anteriores que dependiam de vários bosses no mesmo tier (vida crescente dentro do tier e
  mover o Dark_Channeler para 2º do tier 4).

### 3. Ritmo

- Intervalo de **75 s no relógio dos bosses** entre bosses (o boss N nasce aos N × 75 s do relógio dos bosses;
  o 1º aos 1:15, o Divine God aos 12:30).
- Como o relógio congela durante cada luta, o tempo real = 12:30 + soma das lutas. Quem mata em ~15 s fecha
  perto dos 15 min.
- Troca de tier da horda: mantém a regra de hoje (começa quando nasce o boss do tier) com rampa de **60 s**
  (hoje 90 s, maior que o novo intervalo). A rampa corre no relógio dos bosses, então acontece depois da luta.
- `HordeCurve`: **sem compressão.** Os pontos de hoje ficam iguais, só passam a ser lidos no relógio dos bosses.
  Os minutos 1–7 ficam com a quantidade recém-aprovada e o teto de 150 chega ~13 min, junto do Divine God. O
  ritmo fica mais frenético pelo tier (monstros de tier novo mais cedo), não pela quantidade. Os multiplicadores
  de noite continuam por número da noite (relógio real).

### 4. Boss mais rápido e que chega

- Velocidade base dos bosses: **+25%**.
- Velocidade de alcance: longe do herói (mais de 10 de distância, ~fora da tela), o boss anda **2×**; perto, volta
  à velocidade normal. Não soma com o enrage de forma multiplicativa além disso: o alcance só vale fora da luta.

### 5. Monstros desviam do boss

- Os monstros comuns tratam a área em volta do boss/mini boss (raio de partida **4**) como caminho ruim: contornam
  a área para chegar ao herói em vez de atravessar.
- **Chamada minha (como):** desvio por direção (empurra a direção de perseguição para a tangente da área), não
  recálculo de A* por frame; o A* de hoje continua só para quem está preso.
- O desvio **desliga a até 3 de distância do herói**: herói colado no boss continua sendo cercado pela horda.
- Monstros que já estão dentro da área saem dela pelo caminho mais curto.

### 6. Enrage sem limite

Conta o tempo vivo do boss (relógio real), como hoje.

- Velocidade: a partir de **30 s** vivo, **+10% a cada 15 s**, sem limite.
- Dano: a partir de **60 s** vivo, **+25% a cada 15 s** (hoje a cada 30 s), sem limite.
- Velocidade de ataque: a partir de **60 s** vivo, **+10% a cada 15 s**, até o teto da animação (o ataque nunca é mais rápido que a
  animação dele tocando no máximo a **2×**).
- O enrage precisa ser visível: tom avermelhado crescendo no boss (sem contorno, que foi rejeitado no herói).

### 7. XP e ouro

- XP: **não cortar às cegas.** O XP por monstro triplica a cada tier e os tiers chegam 2× mais rápido, então o
  herói já ganha XP bem mais rápido; um corte grande pode bater o nível 60 cedo e acabar as escolhas no fim.
- Regra de aceite: **em cada tier, o herói chega ao boss pelo menos no mesmo nível de hoje.** Medir com Auto Play
  + telemetria (uma partida nas regras antigas, uma nas novas, mesmo herói), comparando o nível no nascimento de
  cada boss. A tabela `HeroLevelRules` só fica mais barata onde o herói chegar mais fraco (esperado: primeiros
  níveis), em múltiplos de 5 e sem nunca ficar mais barata que o nível anterior.
- Ouro: `goldPerCoin` de 1 para **2** (partida ~40% mais curta).
- Os valores são ponto de partida para o próximo teste com os amigos.

### 8. HUD

- Contador: tempo real decorrido (mm:ss), sem fim fixo (passa de 15:00 normalmente).
- Barra do topo: progresso dos bosses (relógio dos bosses / 12:30), que para durante a luta, com o texto
  "Boss N/10". O sinal do próximo boss (`BossSignTimelineUI`) continua mostrando só o próximo.
- Depois do Divine God nascer, a noite fica travada como hoje.

## O que deixa de existir

- 25 espaços fixos de boss e "1 boss por minuto" em horário fixo.
- Fim da partida cravado aos 25:00 (`runSeconds` deixa de ser o fim; o fim é matar o Divine God ou morrer).
- `ClockPaused` (relógio parado aos 25:00 com o Divine God vivo): o relógio real nunca para.

## Fica para quem implementa

- Nomes e onde mora o relógio dos bosses (provavelmente no `DayTimer`, ao lado do `RunElapsed`).
- Como o sorteio fica reproduzível nos testes (semente).
- Ajuste fino da forma do desvio, desde que respeite as regras da seção 5.
- Atualizar os testes que assumem 25 bosses/25 min (RunSchedule, HordeCurve, DayTimer, BossSign).

## Em aberto (parado em 2026-12-07, retomar daqui)

Design aprovado; o plano de implementação ainda NÃO foi escrito. Antes dele, o usuário vai responder:

1. **Calibragem por tier (correção da conta de XP):** cada tier dura ~metade do tempo de hoje, então o herói mata
   ~metade dos monstros por tier e ganha ~metade do XP por tier, chegando ~30% menos níveis em cada tier
   (ex.: nível 30 → 21 no tier 6). O corte de 30% não basta: o custo de XP provavelmente cai perto da metade no
   começo da tabela. Proposta: tarefa de calibragem ANTES de mexer em números (Auto Play + telemetria, regras
   antigas x novas, mesmo herói; comparar nível no nascimento de cada boss e o tier da morte).
2. **Ouro:** em vez de `goldPerCoin` 1→2 (ganha mais ouro por hora e fecha a loja permanente rápido), subir
   `goldDropChance` de 20% para 30% para manter o mesmo ouro por partida. Decidir o alvo: ouro por partida igual
   ou maior que hoje.
3. **Cartas que crescem por tempo** (por segundo/minuto de partida) rendem menos na partida curta: varrer o
   catálogo e decidir caso a caso (as que crescem por abate/acerto não mudam).
4. **Nível 60 antes do Divine God:** a calibragem precisa confirmar que o herói não bate o máximo cedo.

Notas para o plano: `WorldPopulationManager` usa `RunSeconds` também para o número da noite (`NightNumberAt`),
que tem que continuar no relógio real; o roster de mini bosses é `EnemyDefinitionSO` e os bosses são
`BossDefinitionSO` (precisa de uma lista da partida com prefab+tier); bosses-como-mini-boss passam por
`PrepareMiniBoss` (tira isBoss), mas comportamentos próprios (Mother Slime dividindo, Dark_Channeler) precisam
ser conferidos em Play.
