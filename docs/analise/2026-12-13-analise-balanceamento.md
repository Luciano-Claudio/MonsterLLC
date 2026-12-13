# Análise de balanceamento — heróis × monstros (2026-12-13)

## Como foi medido

Todos os testes usaram a loja permanente zerada, o mapa Heartlands e Auto Play ligado (ataque, Shift e Ultimate). O seu save foi preservado.

1. **Bancada (DPS real):** o herói fica parado e os bonecos não andam nem atacam. Os bonecos são Goblins com 50 milhões de vida, reabastecida todo frame. O dano vem do resumo da run (tudo o que tirou vida: golpe, DoT, pets, clones, Ultimate e itens), medido em 20 s de jogo.
   - **1 alvo:** um boneco a 1,5 de distância.
   - **Cercado:** 20 bonecos espalhados num anel de 1 a 3 de distância.
   - **Duas builds:**
     - **Base:** sem nenhuma carta.
     - **Máxima padrão:** todas as cartas de upgrade do herói/spec no máximo, Dano Geral 10/10 e Vida Geral 10/10. Mais o mesmo pacote para todos:
       - 6 itens: Deadeye Lens, Razor Crown, Echo Fang, Executioner's Mark, Shattered Fortune e Colossus Heart, todos 5/5;
       - 4 atributos: Critical Fever, Endless Hunger, Titan's Tribute e Survivor's Legacy.
2. **Teste do Dano Geral:** o DPS contra 1 alvo sem cartas e depois só com o Dano Geral 10/10, que deveria multiplicar por cerca de 13,8×.
3. **Runs "parado":** 20 runs (10 heróis × 2 specs) com cartas escolhidas ao acaso. O Auto Play **não anda**, então isso mede "quanto tempo o herói aguenta parado no meio da horda".
4. **Runs "imortais":** 10 runs (1 spec por herói) de até 25 min, também com cartas ao acaso. Quando a vida cai abaixo de 40%, o teste enche a vida e anota quanto teve que repor. Assim se mede a vida máxima, o DPS e as cartas ao longo do tempo. A regra só não salva quem leva um golpe maior que 40% da vida máxima, e isso já é um dado.
5. **Contas:** com as tabelas reais dos prefabs (vida e dano por tier), as regras de enrage, a "piscada" de proteção e o cronograma da run.

**Limites:** 1 run por configuração tem variação grande. "Cartas ao acaso" é pior que um jogador escolhendo, e "parado" é pior que um jogador andando. Os números contam a forma do problema, não o valor exato para um jogador bom.

---

## 1. Regras do jogo que mandam na sobrevivência

- **Piscada:** depois de um golpe direto, o herói fica 0,4 s sem levar outro golpe direto. Isso dá um teto de **2,5 golpes por segundo**, com qualquer quantidade de monstros. DoT e poças atravessam a piscada.
- **Golpe único:** com a vida cheia, um golpe tira no máximo 90% da vida máxima.
- **Ritmo dos monstros:** comuns atacam a cada ~2,0 s (0,5 golpe/s cada) e bosses a cada 2,5 s (0,4 golpe/s).
  - Por isso, com **5 ou mais monstros encostados o dano recebido já está no teto**. Mais monstros não aumentam o dano direto.
- **Enrage:** o monstro vivo há mais de 60 s ganha **+25% de dano** e **+10% de velocidade de ataque** a cada 15 s.
  - A velocidade de ataque tem teto de 2×, mas o dano não tem teto.
  - Um boss vivo há 2 min bate ~3,4× mais forte por segundo; com 3 min, ~6×.
- **Cronograma:** 1º boss em 1:00, depois um a cada 2:40. Fica assim: T1 1:00, T2 3:40, T3 6:20, T4 9:00, T5 11:40, T6 14:20, T7 17:00, T8 19:40, T9 22:20 e Divine God em 25:00. A horda troca de tier 90 s antes de cada boss.

### Monstros por tier (média dos prefabs)

| Tier | Vida comum | Golpe comum (médio / maior) | Vida do boss | Golpe do boss |
|---|---|---|---|---|
| 1 | 37 | 18 / 24 | 360–450 | 31–39 |
| 2 | 114 | 36 / 50 | 1,1k–1,3k | 68 |
| 3 | 342 | 76 / 107 | 1,8k–5,7k | 117–156 |
| 4 | 1.520 | 181 / 238 | 15,7k–21,8k | 307–373 |
| 5 | 3.515 | 308 / 750 | 35,8k–55k | 528–624 |
| 6 | 6.382 | 616 / 800 | 76,7k–110k | 992–1.216 |
| 7 | 8.178 | 691 / 896 | 114k–126k | 1.243–1.317 |
| 8 | 10.400 | 1.203 / 1.548 | 180k | 1.900 |
| 9 | 15.200 | ~1.265 / 1.680 | 192k–247k | 1.627–3.275 |
| 10 | 24.050 | 1.320 / 1.680 | 210k | 2.400 |

Do T1 ao T6 (minuto ~15), o **golpe do monstro cresce ×34** e a **vida dele ×170**.

---

## 2. Dano dos heróis

### 2.1 Dano base (sem cartas)

| Herói | Spec | Vida | Dano do status | DPS 1 alvo | DPS cercado (20) |
|---|---|---|---|---|---|
| Barbarian | Terremoto | 900 | 40 | 41–45 | 408 |
| Barbarian | Lâminas Despertas | 600 | 40 | 51–55 | 769 |
| Ranger | Crimson Arrow | 300 | 30 | 36 | 59 |
| Ranger | Beastmaster | 300 | 30 | 51 | 386 |
| Mage | Imolação | 240 | 40 | 28 | 247 |
| Mage | Pacto da Fênix | 240 | 40 | 47–50 | 233 |
| Druid | Verdant Grace | 360 | 40 | 37 | 258 |
| Druid | Primal Fury | 720 | 60 | 54–57 | 448 |
| Rogue | Bloodletter | 280 | 40 | **120–122** | **1.809** |
| Rogue | Bombardier | 280 | 40 | 24 | 500 |
| Cleric | Penance | 320 | 40 | 43 | 44 |
| Cleric | Benediction | 320 | 40 | 24 | 22 |
| Paladin | Divine Aegis | 500 | 40 | 35–40 | 741 |
| Paladin | Judgment | 500 | 40 | 37–39 | 729 |
| Gunslinger | Deadeye | 300 | 40 | **16–20** | 72 |
| Gunslinger | Hellfire | 300 | 40 | **18** | 68 |
| Assassin | Executor | 280 | 50 | **17** | 41 |
| Assassin | Shadow | 280 | 50 | 18–20 | 356 |
| Blood Mage | Sacrifício | 260 | 40 | 24 | **27** |
| Blood Mage | Summoner | 260 | 40 | 73 | 710 |

### 2.2 Dano médio ao longo da run

Vem das runs imortais, com cartas ao acaso. Cada célula mostra **DPS real entregue** / vida máxima / cartas pegas.

| Herói | min 1 | min 3 | min 5 | min 7 | min 9 | min 12 | min 15 |
|---|---|---|---|---|---|---|---|
| Barbarian (Lâminas) | 39 / 720 / 4 | 114 / 889 / 10 | 310 / 984 / 14 | 707 / 1.064 / 17 | 1.483 / 1.334 / 18 | 1.294 / 1.460 / 20 | 1.584 / 1.575 / 24 |
| Ranger (Crimson) | 25 / 331 / 4 | 128 / 383 / 9 | 290 / 422 / 13 | 614 / 489 / 22 | † 8:28 | | |
| Mage (Imolação) | 29 / 363 / 4 | 109 / 363 / 10 | **0** / 363 / 12 | 0 | 0 | | |
| Druid (Verdant) | 71 / 432 / 4 | 118 / 476 / 8 | 267 / 476 / 11 | 428 / 630 / 14 | 1.052 / 630 / 14 | 1.159 / 630 / 15 | 1.365 / 630 / 16 |
| Rogue (Bloodletter) | 32 / 370 / 5 | 105 / 408 / 11 | 391 / 450 / 15 | 1.153 / 473 / 20 | **8.386** / 521 / 26 | † 11:57 | |
| Cleric (Penance) | 25 / 461 / 4 | 100 / 461 / 9 | 49 / 484 / 11 | 53 / 484 / 12 | † 8:25 | | |
| Paladin (Aegis) | 51 / 525 / 4 | 100 / 695 / 10 | 197 / 804 / 14 | 496 / 804 / 16 | 460 / 804 / 16 | 507 / 804 / 17 | 549 / 804 / 17 |
| Gunslinger (Deadeye) | 43 / 378 / 5 | 28 / 438 / 10 | 223 / 459 / 13 | 363 / 482 / 15 | † 8:16 | | |
| Assassin (Executor) | 32 / 336 / 4 | 33 / 370 / 9 | 84 / 389 / 13 | 110 / 389 / 14 | † 7:52 | | |
| Blood Mage (Summoner) | 36 / 273 / 4 | 89 / 301 / 10 | 343 / 379 / 13 | 605 / 398 / 16 | † 8:03 | | |

† = morreu mesmo com a regra de encher a vida, por um golpe maior que 40% da vida máxima.

### 2.3 Dano máximo (build máxima padrão)

| Herói / Spec | Vida | Dano base efetivo | DPS 1 alvo | DPS cercado (20) |
|---|---|---|---|---|
| Rogue Bombardier | 7.493 | 551 | 22.209 | **395.948** |
| Blood Mage Summoner | 6.958 | 1.372 | 22.420 | 203.699 |
| Rogue Bloodletter | 7.493 | 551 | 9.152 | 171.770 |
| Barbarian Lâminas | 16.056 | 827 | 5.252 | 79.263 |
| Ranger Beastmaster | 8.028 | 414 | 10.290 | 52.073 |
| Gunslinger Deadeye | 8.028 | 1.372 | **24.588** | 48.301 |
| Gunslinger Hellfire | 8.028 | 1.372 | 18.819 | 43.131 |
| Assassin Shadow | 7.493 | 1.715 | (inválido*) | 40.847 |
| Barbarian Terremoto | 24.084 | 827 | 2.103 | 36.179 |
| Assassin Executor | 7.493 | 1.715 | 3.000 | 36.188 |
| Druid Primal Fury | 19.267 | 827 | 2.899 | 32.594 |
| Druid Verdant Grace | 9.634 | 551 | 2.026 | 28.744 |
| Ranger Crimson Arrow | 8.028 | 414 | 10.314 | 22.764 |
| Blood Mage Sacrifício | 6.958 | 1.372 | 17.357 | 21.493 |
| Paladin Aegis / Judgment | 13.380 | 551 | ~1.000 | ~20.500 |
| Mage Pacto da Fênix | 6.422 | 551 | 1.573 | 10.687 |
| Mage Imolação | 6.422 | 551 | (inválido*) | 4.823 |
| **Cleric Penance / Benediction** | 8.563 | 551 | **119–154** | **~1.600** |

\* Com o herói preso no lugar, o Shift de teleporte/sombra quebrou a medição contra 1 alvo.

Sem matar nada, o Endless Hunger e o Executioner's Mark não ativam nos bonecos. Em jogo real, a build máxima bate até ~2× mais.

---

## 3. Vida

| Herói | Vida base | Vida média (run com cartas ao acaso) | Vida máxima (build padrão) | Com loja cheia (×2) |
|---|---|---|---|---|
| Barbarian Terremoto | 900 | — | 24.084 | ~48k |
| Barbarian Lâminas | 600 | 720 (1 min) → 1.064 (7) → 1.575 (15) | 16.056 | ~32k |
| Druid Primal Fury | 720 | — | 19.267 | ~38k |
| Paladin | 500 | 525 → 804 (5 min) → **804 até o fim** | 13.380 | ~27k |
| Druid Verdant | 360 | 432 → 630 (7 min) → 630 | 9.634 | ~19k |
| Cleric | 320 | 461 → 484 | 8.563 | ~17k |
| Ranger / Gunslinger | 300 | ~350 → ~485 (7–8 min) | 8.028 | ~16k |
| Rogue / Assassin | 280 | ~350 → ~400–520 | 7.493 | ~15k |
| Blood Mage | 260 | 273 → 398 (7 min) | 6.958 | ~14k |
| Mage | 240 | 363 (parada desde o min 1) | 6.422 | ~13k |

Com cartas ao acaso, **a vida só cresce ~1,5× a 2,5× nos primeiros 15 minutos**. O golpe do monstro cresce ×34 no mesmo período.

---

## 4. Sobrevivência

### 4.1 Contra X monstros comuns encostados

Tempo até morrer (s), sem cura e sem redução. Conta: vida ÷ (golpes por segundo × golpe médio). Os golpes por segundo são min(2,5; X × 0,5). A vida usada é a média das runs naquele minuto.

| Momento | Vida média | 1 monstro | 3 monstros | 5 ou mais |
|---|---|---|---|---|
| Início (T1) | 356 (base) | 40 s | 13 s | 7,9 s |
| Min 7 (T3) | 593 | 15,6 s | 5,2 s | 3,1 s |
| Min 9 (T4) | 822 | 9,1 s | 3,0 s | 1,8 s |
| Min 12 (T5) | 965 | 6,3 s | 2,1 s | 1,25 s |
| Min 15 (T6) | 1.003 | 3,3 s | 1,1 s | **0,65 s** |

**O que o modelo previa** (`BalanceModel.TargetLossPerSecond`): cercado, o herói deveria aguentar 12,5 s no T1–3, 10 s no T4–5 e 6,7 s no T6–7. **A realidade é de 2 a 10× menos.**

Por herói, no início (T1, 5+ monstros):

| Herói / spec | Aguenta |
|---|---|
| Mage | 5,3 s |
| Blood Mage | 5,8 s |
| Rogue / Assassin | 6,2 s |
| Ranger / Gunslinger | 6,7 s |
| Cleric | 7,1 s |
| Druid Verdant | 8 s |
| Paladin | 11 s |
| Barbarian Lâminas | 13 s |
| Druid Primal Fury | 16 s (+50% de redução no Rugido) |
| Terremoto | 28,6 s (com −30%) |

### 4.2 Contra o boss (sozinho)

Dano por segundo do boss = golpe × 0,4, sem enrage. O tempo para matar usa o DPS médio das runs no minuto.

| Boss | Hora | Golpe | Aguenta só o boss (vida média) | Golpe único / vida | Tempo para matar (DPS médio) | Meta do modelo |
|---|---|---|---|---|---|---|
| T1 | 1:00 | 31–39 | ~30 s | 9% | ~10 s | 5 s |
| T2 | 3:40 | 68 | ~18 s | 14% | ~10 s | 5 s |
| T3 | 6:20 | 117–156 | ~11 s | 26% | 4–10 s (Cleric: 36–114 s) | 5 s |
| T4 | 9:00 | 307–373 | ~6 s | 45% | 11–40 s (Cleric: 5–7 min) | 8 s |
| T5 | 11:40 | 528–624 | ~4 s | 62% | 30–45 s | 8 s |
| T6 | 14:20 | 992–1.216 | ~2,3 s | **~120% (1 golpe mata)** | 50–200 s | 11 s |

Nas runs imortais, quem morreu entre 7:50 e 9:00 morreu por golpe de boss T3/T4 já com enrage. O boss estava vivo havia mais de 1 minuto: o golpe do Giant de 130 virou 293, mais de 40% da vida do Ranger.

### 4.3 Parado no meio da horda (runs "parado", cartas ao acaso)

| Spec | Aguentou |
|---|---|
| Terremoto | 7:39 |
| Beastmaster | 6:33 |
| Primal Fury | 6:05 |
| Shadow | 2:17 |
| Lâminas Despertas | 2:07 |
| Paladin (as duas specs) | ~1:52 |
| Crimson Arrow | 1:49 |
| Executor | 1:34 |
| Summoner | 1:29 |
| Verdant Grace | 1:24 |
| Bombardier | 1:08 |
| Bloodletter, Penance e o Mage nas duas specs | 0:50–0:54 |
| Deadeye | 0:44 |
| Benediction | 0:38 |
| Hellfire | 0:29 |
| Sacrifício | 0:27 |

Nos primeiros minutos, quem mais tirou vida foi sempre o **Goblin Sapper** (explosão) e o **fogo no chão**.

---

## 5. Discrepâncias e por que estão assim

### 5.1 Os monstros crescem muito mais rápido que o herói, a principal

- **O que acontece:**
  - Do T1 ao T6, o golpe do monstro sobe ×34 e a vida ×170.
  - Com cartas ao acaso, o herói chega ao minuto 15 com ~1,5–2,5× de vida e ~15–40× de DPS.
  - No minuto 9, o comum do T4 tem 1.520 de vida e a meta é matá-lo em 0,7 s, o que pede ~2.200 de DPS num alvo. Quase todos estão entre 50 e 1.500 de DPS **total**.
  - Os monstros sobram, a horda acumula (100 → 300 vivos), o enrage liga e o herói derrete.
- **Por quê:**
  - As tabelas de monstro saem do `BalanceModel`, que supõe a build **70% fechada no T4 (9:00)** e 85% no T5. Ou seja: Dano Geral e Vida Geral quase 10/10 e 6 itens quase 5/5.
  - Isso dá ~100 níveis de carta. Nas runs, **aos 9 minutos o herói tem de 14 a 26 cartas**.
  - O ritmo cai muito depois do minuto 5 (1 carta a cada ~40–60 s), porque o herói mata menos e cada nível pede mais XP.
  - Mesmo um jogador perfeito, pondo as ~17 cartas só em Dano Geral, chegaria a ~×14 de dano no minuto 9. Contra o comum do T4, isso dá ~550 de DPS para a maioria dos heróis.
  - O modelo também foi calibrado com 5 heróis (Barbarian, Ranger, Mage, Druid, Rogue) e com a **loja parcial**, com +30% de dano e +20% de vida.
  - **Consequência prática:** quem passa do minuto 10 é quem **anda** (desvia, não fica cercado) e tem **loja**, não quem tem build. O jogo fica muito mais difícil sem loja e quase impossível parado.

### 5.2 Cleric e Paladin não escalam com o Dano Geral (bug)

- **Medido:** Dano Geral 10/10 multiplica o DPS por ×13 a ×17 em 16 specs. No Cleric e no Paladin, dá **×1,0**.
- **Por quê:**
  - Em `Cleric.cs:187`, o projétil é lançado com `stats.damage` puro (40).
  - Em `Paladin.cs:176`, o martelo também usa `stats.damage` puro.
  - Em `Paladin.cs:289`, o golpe de escudo também.
  - Os outros heróis passam por `Cards.Get(Primary, Damage)`, que inclui o Dano Geral. Isso também deixa de fora o "Dano +50%" das Mega Upgrades do Badlands e a loja de dano.
- **Efeito:**
  - Na build máxima, o Cleric faz ~150 de DPS num alvo. Os outros fazem de 1.000 a 25.000.
  - O boss do T4 (16–22k de vida) leva **5 a 7 minutos** para o Cleric matar. Nesse tempo, o enrage já multiplicou o dano do boss várias vezes.
  - O Paladin só chega a ~1.000 de DPS por causa dos itens de crítico, do Echo Fang e da quantidade de martelos.

### 5.3 Os heróis novos têm ~2,5× mais dano no primário

- **Gunslinger, Assassin e Blood Mage:**
  - têm cartas próprias de "Dano do Primário" (×1,2 por nível, 5 níveis = ×2,49);
  - também têm cartas próprias de dano da Ultimate e do Shift;
  - por isso o dano base efetivo deles na build máxima é 1.372–1.715.
- **Os 7 mais antigos:**
  - não têm carta própria de dano no primário, então ficam em 551 de dano base efetivo;
  - o Barbarian chega a 827, que é ×1,5 de outra fonte.
- O número de cartas próprias também varia muito:
  - **14** — Mage e Ranger;
  - **19–22** — Cleric, Paladin, Gunslinger;
  - **26–28** — Assassin e Blood Mage.
- Mais cartas próprias significa mais caminhos de poder, mas também um herói com cada carta individual mais rara no sorteio.

### 5.4 Diferença de até 80× no dano em área

- **Medido (build máxima, 20 alvos):**
  - Bombardier: 396k
  - Summoner: 204k
  - Bloodletter: 172k
  - Mage Imolação: 4,8k
  - Cleric: 1,6k
- **Por quê:**
  - Bombas do Rogue, pulso do Bloodletter e pets do Summoner multiplicam **quantidade × dano**: mais bombas/pets/projéteis × dano por acerto × alvos atingidos.
  - O fogo do Mage é por animação (3 pedaços) e numa área limitada, sem carta de quantidade.
  - O Cleric tem o bug do Dano Geral, e cada projétil só persegue 1 monstro.
- **Contra 1 alvo** a ordem muda:
  - Deadeye 24,6k, Summoner 22,4k, Bombardier 22,2k, Sacrifício 17,4k e Ranger 10,3k lideram;
  - Terremoto (2,1k), Verdant (2,0k) e Pacto da Fênix (1,6k) ficam para trás.
- **Para o tank, isso é intencional.** Já Mage e Cleric ficam fracos nos dois cenários.

### 5.5 Começo de run muito desigual

- **Dano base contra 1 alvo:** vai de 16–20 (Gunslinger, Assassin Executor) a 120 (Bloodletter), 7×.
  - Gunslinger Hellfire tem recarga de 3 s.
  - Sacrifício faz 27 cercado.
- **Vida base:** vai de 240 (Mage) a 900 (Terremoto), 3,75×. Cercado no T1, o Mage aguenta 5,3 s e o Terremoto 28,6 s.
- Nas runs "parado", Sacrifício, Hellfire, Benediction e Deadeye morreram antes do 1º boss. Eles não matam rápido o bastante para a horda do T1 não encostar, e têm pouca vida para aguentar quando encosta.
- **Por quê:**
  - As bases ×10 aprovadas cobriram os 5 heróis do modelo.
  - Os heróis ativados depois copiaram números parecidos (40 de dano, ~300 de vida), mas com kits que dependem de cartas (contagem de projéteis, combos, sangue) para funcionar.

### 5.6 Druid Verdant Grace pode ficar imune o tempo todo

- **Visto:** a partir do minuto 4, o Druid não levou mais nenhum dano e chegou aos 25 min vivo. Mas não matou nenhum boss: sobraram 7 com 100% de vida.
- **Por quê:**
  - A Coruja deixa o Druid imune a dano e intocável a viagem inteira (`Druid.cs:808`, `IsDamageImmune`).
  - Ela dura **10 s** e a recarga é de **8 s**. Com a build máxima, dura 20 s com 4,2 s de recarga.
  - Dá para emendar um voo no outro, enquanto as vinhas causam dano sozinhas.

### 5.7 O teleporte do Mage pode levar a um bolsão sem monstros

- **Visto:** numa run, a partir de ~3:20 não havia nenhum monstro no mapa e o Mage ficou parado em segurança até o fim. Em outra, o Mage ficou com DPS 0 por 4 minutos, apanhando de longe.
- **Por quê:**
  - O spawn da horda só acontece onde há caminho até o herói (correção dos bolsões).
  - O teleporte do Shift não confere se o destino está num bolsão fechado.
  - O Mage cai num lugar onde nada nasce, ou onde ele não alcança os monstros.

### 5.8 A Slug do tier 9 tem números de outubro (bug)

- O projétil do **Bicephalous** (tier 9) cria uma **Slug** onde cai.
- A Slug tem **120 bilhões de vida e 80 bilhões de dano** por golpe. São os números da economia antiga, de antes do ×10, e ela nunca passou pelo ajuste do balanceamento.
- Ela não morre, e o 2º golpe dela mata qualquer herói (o 1º é segurado pelo teto de 90%).
- Aparece do minuto ~21 em diante e no mapa The Void. Nenhuma run de teste chegou lá.

### 5.9 Bugs menores encontrados no caminho

- **Recarga vazando entre runs:**
  - A recarga do primário é calculada quando o herói nasce, antes de as cartas da run anterior serem zeradas.
  - Na 2ª run da sessão, o herói começa com a recarga reduzida da run passada, até pegar a 1ª carta. Exemplo medido: o Ranger com 1,04 s em vez de 2,0 s.
  - Na build do jogo (itch) acontece igual.
- **Terremoto começa com vida incompleta:** o +50% de vida máxima não enche a vida atual no começo (começa com 600 de 900).

---

## 6. Resumo em números

- **Pior × melhor no fim (build máxima, cercado):** Cleric 1,6k × Bombardier 396k, uma diferença de **~250×**.
- **Pior × melhor no começo (1 alvo, sem cartas):** Gunslinger 16 × Bloodletter 122, **~7×**.
- **Vida:** base de 240 a 900 (3,75×). Média das runs no minuto 15: ~1.000. O golpe do comum no T6 é de 616 (5+ encostados matam em 0,65 s).
- **Meta do modelo × realidade:** aguentar cercado, de 2 a 10× menos. Matar o comum, de 2 a 10× mais devagar. A build aos 9 min fica em ~15–25% do que o modelo supõe (70%).
