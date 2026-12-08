# Bosses por tier, Barbarian, cooldown, itens raros e save que sobrevive à build — design

Data: 2026-12-08. Substitui `2026-12-07-run-15min-dois-relogios-design.md` (a partida curta e os dois
relógios foram descartados depois de conversar com os amigos da alpha).

## Por que

Feedback da alpha:

- "6 chefões na tela e só matei 1 em 7 minutos" (2x). 1 boss por minuto é demais; os amigos preferem 1 a cada
  2–3 min. Diminuir o tempo da partida NÃO é bom: fica 25 min.
- Todos escolhem só Mage ou Ranger: o Barbarian precisa de buff.
- O jogo está lento: as cartas de cooldown diminuem muito pouco.
- Repetitivo: os itens raros (ímã e congelar) colocam mais coisas acontecendo. Outras ideias (eventos de horda,
  instâncias) ficam para depois.
- A cada build nova no itch.io, os amigos perdem o progresso (ouro e loja permanente).

## Não objetivos

- Dois relógios / congelar o tempo dos bosses: descartado.
- Mudar a duração da partida, a curva da horda, a tabela de XP ou o ouro: o ritmo por tier fica parecido com o
  de hoje (25 bosses → 10 bosses em 25 min, cada tier ~2,5 min), então não há o que recalibrar.
- Instâncias/dungeons e eventos de horda: em análise, fora deste pacote.
- Os 7 heróis inativos.

## Anti-objetivos

- Herói colado no boss ficar intocável pela horda por causa do desvio.
- Boss atacando mais rápido que a própria animação.
- Monstros presos em parede/bolsão por causa do desvio.
- Valores quebrados (regra do projeto: números redondos).
- Save novo apagando ou ignorando o save que o jogador já tem na build atual.

## O design

### 1. Bosses: 1 por tier, sorteado, a cada 2:30

- 10 bosses por partida, um por tier (1 a 10), em ordem, em **horário fixo a cada 150 s** (o 1º aos 2:30, o
  Divine God aos 25:00). Sem congelar o relógio.
- O boss de cada tier é sorteado entre os bosses daquele tier no começo da partida. Tier 8 (Balrog) e tier 10
  (Divine God) têm um só: sem sorteio. Tier 7 (Undead Dragon, Dragon): sorteio normal.
- O Divine God é sempre o final; matá-lo vence (como hoje). O resto da regra de fim fica como está.
- `RunSettings.bossOrder` continua sendo a lista de todos os bosses (25 hoje); o sorteio agrupa por `tier`.
  A validação "esperado 25" vira "pelo menos 1 boss em cada tier 1–10 e o tier 10 é o Divine God".
- Troca de tier da horda: mantém a regra de hoje (começa no nascimento do boss do tier, rampa de 90 s).
- `HordeCurve`, XP, ouro: sem mudança.

### 2. Mini bosses

- Ficam como estão (1 por intervalo entre bosses, 15–45 s depois do boss; com 10 bosses, ~10 por partida).
- **No máximo 2 vivos**: com 2 vivos, o próximo espera (não pula o intervalo).
- Os bosses **não sorteados** entram no sorteio de mini bosses da partida (junto do roster atual), nerfados:
  dano `MiniBossDamageFactor` de 1,5× para **1×** o melee do tier; vida 20% da do boss (8× o melee, como hoje).
  Mantêm os ataques de boss. O boss sorteado da partida nunca aparece como mini boss.
- Conferir em Play os bosses com comportamento próprio rodando como mini boss (Mother Slime dividindo,
  Dark_Channeler transformando, dragões).

### 3. Boss mais rápido, área isolada, enrage

- Velocidade base dos bosses **+25%**; longe do herói (mais de 10 de distância) anda **2×** (velocidade de
  alcance), perto volta ao normal.
- **Área isolada:** os monstros comuns tratam um raio de **4** em volta do boss e dos mini bosses como caminho
  ruim e contornam (desvio por direção, não recálculo de A* por frame; o A* de hoje continua só para quem está
  preso). O desvio **desliga a até 3 do herói**. Quem já está dentro sai pelo caminho mais curto.
- **Enrage** (tempo vivo do boss):
  - Velocidade: a partir de **30 s**, **+10% a cada 15 s**, sem limite.
  - Dano: a partir de **60 s**, **+25% a cada 15 s**, sem limite.
  - Velocidade de ataque: a partir de **60 s**, **+10% a cada 15 s**, até o teto de **2×** a velocidade da
    animação.
  - Visível: tom avermelhado crescendo no boss.

### 4. Barbarian

- Vida base: **42 → 60**.
- **Shift cura no dano direto:** durante o Shift, cada inimigo atingido por golpe direto cura **5% da vida
  máxima**, contando no máximo **5 inimigos por golpe** (até 25% por golpe). Não conta dano do terremoto
  (Ground Crack) nem do sangramento (Bleeding). Valor fixo, sem cartas que mexam nele.
- **Terremoto cresce com o tamanho do herói:** a fenda passa a usar o tamanho total (`CardSizeFactor`: Colossus
  Heart × Titan's Tribute × Size da loja permanente). Hoje ela só usa a Colossus Heart (`CardAttackSizeFactor`).
- **Sai a carta Wide Crack** (`barbarian_primary_area`, "+área do Ground Crack").
- **Entra o upgrade "Tamanho" do Barbarian** (carta de upgrade do herói, como as outras dele): **+10% de tamanho
  por nível, até o nível 10 (+100%)**. Aumenta o corpo, o golpe e o terremoto. (+10% foi proposta minha; o
  usuário não contestou.)
- Textos novos/alterados passam pela tabela "Content" e pela planilha PT-BR.

### 5. Cooldown

- Todas as cartas de cooldown (primário, Shift, pet de cada herói): **-20% por nível** (hoje -10%).
- Loja permanente `perm_cooldown`: **-20% por nível** (hoje -5%, até 3 níveis = até -60%).
- Atenção: o piso de cooldown é 20% (`CardBonuses.CooldownFloor`). Com -20% por nível, uma carta sozinha chega
  ao piso no nível 4; níveis acima não mudam nada. O usuário quer testar assim mesmo com os amigos.

### 6. Itens raros

- **Ímã** (drop de **0,05%** por monstro): ao pegar, puxa para o herói tudo que está no chão (gemas de XP, ouro,
  carne).
- **Congelar** (drop de **0,01%** por monstro): ao pegar, congela todos os monstros por **5 s** (mini bosses
  também); bosses por **2,5 s** (mesma regra de "metade nos bosses" da Frostbite Charm).
- Os dois usam o mesmo caminho de drop das gemas/ouro/carne (`XpGemPool`, `LootDropRules`) e precisam de um visual
  que se destaque no chão.
- Conferir a contagem de abates por partida na telemetria para saber quantos aparecem por partida (estimativa:
  1 ímã a cada 2.000 abates, 1 congelar a cada 10.000).

### 7. Save que sobrevive à build (WebGL)

- Causa: o perfil (`PermanentGold`, `profile.json`) e as preferências (`PlayerPrefs`: volume, tela, idioma,
  controles, tema) ficam em `Application.persistentDataPath`, que no WebGL é um caminho calculado a partir da URL.
  Cada build nova no itch tem URL nova → caminho novo e vazio.
- Solução: no WebGL, guardar no `localStorage` do navegador com chaves fixas e com o nome do jogo
  (`HeroShatter.profile`, `HeroShatter.prefs.<chave>`), via plugin `.jslib`. O domínio do itch não muda entre
  builds (e é compartilhado com outros jogos, por isso o prefixo). No PC/Editor continua o arquivo de hoje.
- Migração: se o `localStorage` estiver vazio e existir o arquivo da build atual, copia o arquivo para lá
  (quem jogar a primeira build com o conserto mantém o que tem nela).
- O que já se perdeu em builds antigas não volta.

### 8. Projéteis dos monstros visíveis

Os jogadores não enxergam os projéteis dos monstros e bosses. Três coisas juntas (luz descartada: luz forte apaga
os sprites, luz fraca não resolve, e dezenas de luzes pesam no WebGL):

1. **Sempre por cima dos monstros:** hoje os projéteis ficam na mesma camada dos monstros (ordem por Y), então a
   horda tampa. Passam a desenhar acima de qualquer monstro.
2. **Contorno piscando na cor de perigo:** reaproveita o contorno pulsante dos bosses (`SpriteOutline`) com um tipo
   novo `Danger`, cor **magenta**, que nada mais no jogo usa.
3. **Rastro curto** atrás do projétil (mostra a direção).

Vale para todos os projéteis de monstro/boss (`EnemyProjectile` e os especiais: bomba do Goblin Sapper, teia da
aranha, arremesso dos Rat People) e para as áreas de aviso no chão (`GroundTargetHazard`), que ganham o contorno.

### 9. Ultimate no Q

- Padrão do teclado da ultimate: botão direito do mouse → **Q** (o Q está livre). O controle não muda.
- O ícone do HUD já mostra letras (tecla pequena com "Q"). O botão direito fica sem uso.
- Quem trocou a tecla nas configurações mantém a dele ("Restaurar padrão" volta para o Q).

## Fica para quem implementa

- Onde mora o sorteio e como fica reproduzível nos testes (semente).
- Forma exata do desvio, respeitando as regras da seção 3.
- Visual do ímã e do congelar (seguir o padrão dos drops existentes).
- Atualizar os testes que assumem 25 bosses / 1 por minuto (RunSchedule, BossSign, mini bosses).
