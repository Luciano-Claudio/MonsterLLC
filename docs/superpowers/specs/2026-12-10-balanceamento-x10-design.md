# Balanceamento ×10 — design (modo "fácil")

Data: 2026-12-10 · Branch: `feedback` · Feedback da alpha 0.3

## 1. Por quê

Duas queixas dos jogadores da alpha:

- **Números pequenos.** "+30% de 2 de dano" não diz nada ao jogador. Multiplicar tudo por 10 serve para trabalhar com números legíveis. Não é para mudar o equilíbrio.
- **A parede.** Várias pessoas disseram "tá impossível passar daqui" por volta do tier 8. Um jogador com 1,5k de vida morreu na hora, sem nenhum boss vivo: foi a horda, com muitos projéteis no mesmo segundo.

O jogo hoje é divertido porque o jogador **se sente roubado**: fica forte rápido e limpa tudo. Isso tem que continuar. A dificuldade deve aparecer nos tiers 6 a 10, sem virar parede e sem virar trivial.

O que estamos montando é o **modo "fácil"**. Um sistema de dificuldades diferente (não só fácil/médio/difícil) virá depois e fica fora deste trabalho.

## 2. Metas

| Loja permanente do jogador | Onde ele costuma chegar |
|---|---|
| 0 (começou agora) | Morre no tier 7–8, às vezes vê o 9 |
| Alguns atributos (~1/3 a 1/2 dos níveis, focando nos mais fortes) | Zera, mas sofre nos tiers 9–10 |
| Loja cheia | Zera com folga; o Divine God é o único momento tenso |

- Ninguém morre "num quadro" por causa da horda.
- O 1º boss é bem mais fraco que hoje, e a subida é gradual.
- Tiers altos: monstros com **mais vida e menos dano**.
- Os 5 heróis ativos ficam próximos em dano. O Druid hoje tem ~1/4 do DPS dos outros.
- As curas voltam a ser **% da vida por segundo**, sem deixar ninguém imortal.

**Antimetas.** Qualquer uma destas é fracasso, mesmo que "funcione":

- Um jogador com 0 de loja zerar o jogo.
- Alguém ganhar o "primeiro a zerar" antes de o balanceamento estar pronto (ver o Divine God, seção 7).
- Uma build de cura ficar parada no meio da horda sem perder vida.
- O jogo perder a sensação de "estou roubado" nos tiers 1–5.

## 3. Abordagem escolhida

Consideramos três abordagens:

1. **Proteção contra insta-kill.** Regras que impedem a horda de matar o herói num instante.
2. **Curva de poder por tempo.** Monstros e bosses viram proporções do poder esperado do jogador em cada minuto, medidas em segundos (tempo para matar, % da vida perdida por segundo) e não em golpes.
3. **As duas juntas.**

**Escolhida: a 3.** A proteção acaba com o insta-kill e serve de rede de segurança mesmo se a conta da curva errar. A curva cuida da subida gradual, do 1º boss mais fraco e dos tiers altos com mais vida e menos dano. A curva é a solução principal.

A primeira versão da proteção era uma trava **invisível** (no máximo 25% da vida perdida por segundo) e foi descartada. Jogador que descobre uma trava escondida se sente enganado ("preferia nem saber"). Ela foi trocada pelo que o gênero usa e o jogador conhece: **piscada visível após o golpe** (Vampire Survivors, Terraria) e **proteção contra golpe único com a vida cheia** (Risk of Rain 2). Detalhes na seção 8.

Medir em "golpes para matar / golpes que aguenta" foi descartado. No meio da horda o que mata é quantos golpes chegam por segundo, e o número de variáveis tornava essa métrica fácil de quebrar.

## 4. ×10

- Dano base e vida base de **todos** os heróis (os 5 ativos e os 7 inativos), monstros, mini bosses e bosses ×10.
- Também ×10: todo valor **fixo** de dano ou vida que não seja %. Exemplos: espinhos, dano por segundo de status e poças de monstro, dano fixo de cartas. O construtor deve levantar a lista completa (varredura por campos de dano/vida em prefabs, SOs e `RunSettings`).
- Valores em % (cartas, loja) não mudam por causa do ×10.
- XP, gold e tempos (recargas, durações, intervalos de boss) **não** mudam por causa do ×10 *(decisão minha: o ×10 é só para dano e vida)*.
- As curas fixas viram % (seção 9), então saem do ×10.

## 5. Como os bônus iguais se acumulam

| Atributo | Regra nova | Hoje |
|---|---|---|
| **Vida (% de itens, stats, upgrades)** | Cada "+X%" vale sobre a **vida total atual** (multiplica). Com 800 de vida, +10% dá +80. | Os % dos itens somam e valem sobre a base (+10% dava ~+12) |
| Dano | Multiplica o total | Igual |
| Área, tamanho, velocidade de animação | Soma sobre a base | Igual |
| Velocidade de movimento | Soma sobre a base *(decisão minha, igual área/tamanho)* | Igual |
| Chance de crítico | Soma pontos (5% base + cartas), **teto 100%**. Deadeye Lens passa de +5% para **+12% por nível** (~65% no nível 5); os ~100% só combinando com stat de crítico | Sem teto; Lens +5%/nível |
| Dano crítico | Soma à base: 2× + 25% por nível da Razor Crown (3,25× no nível 5) | Igual |
| Recarga e redução de dano recebido | Cada uma vale sobre **o que sobra** ("−15%" = ×0,85 do atual), sem piso nem teto *(decisão minha: hoje a 5ª carta vale mais que a 1ª)* | Soma pontos, piso de recarga 20%, teto de redução 75% |

Com a vida multiplicando, os valores de vida por nível dos itens (hoje +10%/nível em **todo** item) precisam ser recalibrados dentro da curva (seção 6). Também hoje todo item dá vida, inclusive os de dano, e por isso a build de dano tem quase metade da vida da build de vida. A recalibragem deve deixar a diferença entre as builds clara.

## 6. Curva de poder (o núcleo)

### 6.1 Builds de referência

O balanceamento é **por build, não por herói**. A simulação usa três builds, todas com os upgrades do herói e os gerais no máximo quando "fechadas":

- **Build de dano (projétil):** itens e stats de dano e crítico.
- **Build de DoT:** itens e stats de DoT (Blight Crucible, Ashen Hourglass, Withering Eye, Cursed Diadem, Affliction Heart, Plague Herald…).
- **Build de vida:** itens e stats de vida, defesa e cura.

Cada uma é simulada com os três perfis de loja da seção 2 (0, parcial, cheia).

### 6.2 Progressão do jogador

Medida em jogo hoje:

- Um Barbarian tinha 1,5k de vida aos 10:36.
- Um jogador chegou ao nível máximo, com todos os itens 5/5, aos 21:40.
- Ou seja, a build fica quase fechada no tier 5–6 e depois o herói **para de crescer**, enquanto os monstros seguem ×1,5 por tier. Essa é a parede.

A curva deve tratar isso. Os monstros não podem seguir crescendo no mesmo ritmo depois que o jogador para de crescer; a partir daí, a dificuldade sobe só pelos alvos de 6.3. Espalhar a progressão das cartas até mais tarde também é permitido, se o construtor achar necessário.

Tabela de referência de hoje (números atuais, sem ×10). A loja e o mapa Badlands ficam fora; o DPS é só o ataque básico num alvo, 1/recarga. Usar só para calibrar.

| Tier | Build de dano: Barbarian / Ranger / Mage / Druid / Rogue (DPS / vida) | Build de vida: Barbarian (DPS / vida) |
|---|---|---|
| 1 | 5/85 · 12/42 · 9/34 · 3/51 · 7/40 | 4/92 |
| 4 | 162/682 · 360/341 · 270/273 · 81/409 · 216/318 | 51/1.203 |
| 6 | 601/1.515 · 1.336/758 · 1.002/606 · 301/909 · 802/707 | 129/3.221 |
| 8+ | 896/1.932 · 1.992/966 · 1.494/773 · 448/1.159 · 1.195/902 | 171/4.347 |

### 6.3 Alvos em segundos

Valem para o perfil de loja **parcial**. Os perfis 0 e cheio são conferidos contra a tabela da seção 2. Números propostos; o construtor ajusta dentro das metas.

| Tier | Build de dano: tempo para matar um comum | Build de dano: tempo para matar o boss | Build de dano cercada: % da vida perdida/s (sem cura) |
|---|---|---|---|
| 1–3 | ≤ 0,5 s (1 golpe) | ~5 s (1º boss bem mais fraco que hoje) | ≤ 8% |
| 4–5 | ≤ 0,7 s | ~8 s | ~10% |
| 6–7 | ~0,8 s | ~11 s | ~15% |
| 8 | ~1 s (1–3 golpes contando DoT) | ~14 s | ~20% |
| 9 | ~1,5 s | ~17 s | ~25% |
| 10 | ~2 s | Divine God, ver seção 7 | ~25% |

A coluna de % perdida por segundo já conta a piscada da seção 8: no cerco, chegam no máximo ~2,5 golpes por segundo.

- **Build de vida:** leva ~2,2× mais tempo para matar e perde ~1/3 da vida por segundo em relação à de dano. Assim ela aguenta o cerco muito mais tempo, mas ainda vai caindo.
- **Build de DoT:** chega no mesmo tempo total para matar que a de projétil, com parte do dano vindo depois.
- **Velocidade dos monstros:** +20% no tier 10 em relação ao tier 1, crescendo de forma linear (~2,2% por tier). *Decisão minha sobre o arredondamento: o pedido foi "+2% por tier, +20% no tier 10".* **Atenção:** hoje a velocidade vai de 2,5 (tier 1) a 4,0 (tier 10). Com a regra nova, o tier 10 fica em ~3,0, ou seja, ~25% mais lento que hoje.
- O enrage dos bosses e o ×1,15 da noite ficam como estão.

### 6.4 Heróis

- O DPS base do ataque básico (num alvo, sem cartas) dos 5 heróis ativos fica dentro de ±20% entre eles. **Druid**: buff grande.
- A vida base continua diferente entre os heróis (Barbarian mais alta, Mage mais baixa), em ×10.
- Os 7 heróis inativos só recebem o ×10, sem balanceamento.

## 7. Divine God (provisório, até o jogo estar balanceado)

- **Qualquer golpe dele mata na hora.** Ignora a piscada, a proteção contra golpe único, escudo, redução de dano, imunidades e a Última Brasa *(decisão minha, senão a Última Brasa salvaria uma vez)*.
- **Vida:** ~20 tiros do Ranger no nível máximo, com build de dano fechada e loja cheia. O "tiro" conta o dano médio já com crítico, num alvo, sem DoT *(decisão minha)*. Grande, mas sem parecer imortal.

## 8. Proteção contra insta-kill (visível)

Nada aqui é escondido. As duas regras seguem convenções do gênero que o jogador já conhece, e o jogo mostra quando elas agem.

### 8.1 Piscada após o golpe

- Quando um golpe, projétil ou contato tira vida do herói, ele **pisca por ~0,4 s**. Durante a piscada, outros golpes, projéteis e contatos não acertam.
- O herói continua andando, atacando e usando o Shift normalmente durante a piscada.
- DoT (queimadura, veneno etc.) e poças no chão **continuam** tirando vida durante a piscada e **não** a iniciam *(decisão minha: senão o DoT "consumiria" a proteção sem dar chance ao jogador)*.
- Escudo que absorve o golpe inteiro, sem tirar vida, também não inicia a piscada *(decisão minha)*.
- O valor de 0,4 s é o ponto de partida. A curva (seção 6) é calibrada contando com ele.
- Uma carta ou upgrade da loja que aumente a piscada (como o Parm Aegis do Vampire Survivors) é uma boa ideia futura, mas fica fora deste trabalho.

### 8.2 Proteção contra golpe único (como o Risk of Rain 2)

- Se o herói está com a **vida cheia** (100%), um golpe sozinho não tira mais de **90% da vida máxima**. Ele sobrevive com 10%.
- Só vale com a vida cheia. Com 99% ou menos, o golpe tira o que tirar.
- **Ataques com vários projéteis passam por ela.** Cada projétil é um golpe separado: o primeiro pode ser cortado em 90%, e os outros tiram o resto. Para isso, os projéteis **do mesmo disparo** de um monstro ignoram a piscada que o próprio disparo iniciou *(decisão minha: sem isso, a piscada bloquearia o segundo projétil e a proteção nunca seria vencida, o contrário do que foi pedido)*.

### 8.3 Exceções e resumo

- O Divine God ignora as duas regras (seção 7).
- O resumo da run continua contando o dano que **saiu da vida**. O que a proteção contra golpe único cortou e os golpes bloqueados pela piscada entram como "evitado", com fontes próprias ("Proteção de golpe único" e "Piscada") *(decisão minha)*.

## 9. Curas

Toda cura vira % da vida máxima. As cartas de gatilho viram **regeneração enquanto a condição está ativa**: matar, acertar ou atacar mais rápido não multiplica a cura, só renova a duração.

| Item | Texto | Nv 1 | Nv 2 | Nv 3 | Nv 4 | Nv 5 |
|---|---|---|---|---|---|---|
| Everliving Heart | regenera X% da vida/s (sempre) | 0,5% | 0,8% | 1,2% | 1,6% | 2% |
| Reaper's Feast | matar um monstro ativa: regenera X%/s por 3 s | 0,5% | 0,8% | 1,2% | 1,6% | 2% |
| Crimson Pact | acertar um monstro ativa: regenera X%/s por 3 s | 0,5% | 0,8% | 1,2% | 1,6% | 2% |
| Vital Bond | seus pets acertarem ativa: regenera X%/s por 3 s | 0,5% | 0,8% | 1,2% | 1,6% | 2% |
| Wellspring Chalice | usar o Shift cura X% (1× a cada 10 s, recarga própria) | 5% | 8% | 12% | 16% | 20% |

| Outra fonte | Valor |
|---|---|
| Regeneração da loja (nv 1/2/3) | 0,5% / 0,8% / 1,2% da vida/s |
| Warrior's Feast (stat) | Igual hoje: ao matar boss, 25% + escudo de 15% |
| Carne no chão | 10% da vida (hoje 4 fixo) |

- **Teto geral:** a soma das curas contínuas (tudo acima, exceto Warrior's Feast e carne) para em **8% da vida/s**. O excesso vai para "desperdiçada" no resumo.
- Curas antigas de perk (roubo de vida do Mage, regeneração fora de combate do Ranger) e a cura do Shift do Barbarian também viram % e entram no teto.
- **O nerf da cura do Shift do Barbarian** (hoje 5% por inimigo, até 25%) **continua fora deste trabalho**: ele vem depois, por pedido do usuário.
- **Conferência de "imortal":** no pior caso, todas as curas no máximo dão 8%/s contra até 25%/s de dano cercado. O jogador perde até 17%/s e só se recupera fora do cerco.

## 10. Restrições

- Valores de carta redondos (5 / 8 / 12 / 16 / 20…), com tabela por nível. Nada de 8,75%.
- Assets mudam pela API do Unity (SerializedObject), nunca editando YAML à mão.
- Textos novos e alterados em EN + pt-BR, pelo fluxo de localização (UiStrings/cartas → planilha `Traducao/textos-ptbr.csv`). O usuário revisa o pt-BR.
- Tooltips, popups e resumo leem números ao vivo, então devem sobreviver ao ×10 sem mudança.
- Sem teste em jogo para validar o balanceamento: a validação é por **simulação numérica**. O modelo fica no código, testável no EditMode, e reproduz as tabelas da seção 6. Testes automáticos continuam cobrindo as regras (piscada, proteção contra golpe único, teto de cura, regras de acúmulo, Divine God).

## 11. O que fica com o construtor

- A lista completa de valores fixos para o ×10 (seção 4).
- Os novos valores de vida por nível dos itens, a tabela de vida e dano por tier dos monstros, os fatores de boss e mini boss, e o buff exato do Druid, todos saídos da simulação dentro dos alvos da seção 6.
- Onde exatamente aplicar a piscada, a proteção contra golpe único e o teto de cura (`HeroController.TakeDamage` e `Heal*`), e como identificar "o mesmo disparo" de um monstro.
- O visual da piscada (alternar a transparência do sprite é o padrão do gênero), sem conflitar com o flash de dano que já existe.
- Se espalha a progressão das cartas ou só achata o crescimento dos monstros depois do tier 6 (seção 6.2), desde que cumpra as metas.

## 12. Fora do escopo

- Sistema de dificuldades.
- Nerf da cura do Shift do Barbarian (vem depois).
- Balancear os 7 heróis inativos (só recebem o ×10).
- Cartas novas.
