# Tutor (líder da guild) — design

Data: 2026-12-09. Pedido do usuário; ele já criou o `Tutor_Popup` (UI_On_Game, _TestScene).

## Por quê

Jogador novo não sabe o que é cada coisa (cartas, mercador, baú/mimic, boss, noite, mapas-desafio). Em vez de
uma tela de regras, o **líder da guild** fala com humor nos momentos certos, uma vez por assunto, e quem já
sabe desliga na primeira fala.

## Metas / não-metas

- Meta: cada run, depois da especialização, o tutor se apresenta e pergunta se o jogador quer as dicas.
  Depois explica cada assunto **na primeira vez que ele acontece na run**.
- Meta: textos em inglês (fonte) + pt-BR pela planilha `Traducao/textos-ptbr.csv`, como o resto do jogo.
- Não-meta: lembrar entre runs (decisão do usuário: toda run pergunta de novo) e opção no menu principal.
- Anti-meta: o tutor nunca pode fazer o jogador tomar dano/morrer por estar lendo (por isso sempre pausa) e
  nunca pode ficar preso/travar o jogo (popup sem saída, cartas que não abrem).

## Decisões do usuário

1. Aparece em toda run, logo depois de escolher a especialização, e **pausa** — antes até das cartas do
   começo do Badlands/Dreadwood.
2. 1ª fala com **Yes/No**. No = nenhuma fala mais nessa run. Yes = os botões somem e não voltam.
3. O texto aparece **digitado em tempo real, bem rápido**. 1º toque em qualquer botão (tecla, mouse ou
   controle) completa o texto; 2º toque fecha/avança. Na 1ª fala o 2º toque não fecha — tem que escolher Yes/No.
4. **Toda fala pausa** e, ao voltar, vale a proteção que já existe (`TimeManager.PauseBy(dono, forced: true)`
   → `ResumeGrace`: herói anda já, monstros parados 1 s, herói 2 s invulnerável).
5. Assuntos pedidos: o mapa ("aquele mago bêbado…"), 1ª escolha de carta (só 1; Upgrades, Stats, Itens),
   seta do mercador, seta do baú (mimic), boss, noite.

## Abordagem

Um `TutorDirector` criado por código no começo da run (mesmo padrão do `VoidEventDirector`: `OnDayStart`,
domain reload OFF), que acha o `Tutor_Popup` pelo nome (a cena não é tocada) e mostra as falas numa fila.
Regras puras (`TutorRules`: fila, "uma vez por run", estado do digitar/pular) com testes. Falas em
`UiStrings` (LocString EN) + pt-BR na tabela "UI Text".

Descartadas: falas num ScriptableObject editável (tiraria os textos do fluxo da planilha) e plugin de
diálogo (pacote novo para pouca coisa).

## Comportamento

- **Fila**: se dois assuntos acontecem juntos (ex.: noite + boss), falam um depois do outro, cada fala uma
  pausa única (a fila inteira é uma pausa só; a proteção vem quando a última fecha).
- **Uma vez por run** cada assunto. Tudo zera no começo da run.
- **Espera a vez**: o tutor não abre por cima do menu de pausa (Esc), da escolha de especialização nem da
  câmera do boss — espera eles fecharem. Exceção: a fala das **cartas abre por cima da tela de cartas**
  (o jogador lê olhando as cartas) e, enquanto o tutor está aberto, a tela de cartas não aceita clique/tecla.
- **Cartas do começo (Badlands/Dreadwood)** só abrem depois que a introdução + fala do mapa fecharem.
- **Digitação**: 60 letras/s (🔢). O texto "Press any key to skip ->" some na 1ª fala (lá só vale Yes/No).
- **Yes/No**: clique do mouse ou controle (Yes já selecionado no controle). Teclado: Enter = Yes, Esc não
  fecha o tutor (Esc continua sendo do menu de pausa, que espera o tutor fechar — ou abre por cima; ver
  "Ao construtor").

## Falas (EN = fonte; pt-BR = rascunho, o usuário reescreve pela planilha)

**Introdução (Yes/No)**
- EN: "Portal trips are always a mess, so it's fine if you feel a bit queasy. I'm your Tutor, the guild
  leader, and I'm here to help you on this trip. If you don't want my tips, turn them off now. If you don't,
  you'll have to put up with me until the end of the run. Keep my tips?"
- PT: "Essas viagens de portal sempre dão problema, tudo bem se você ficar meio enjoado. Eu sou o Tutor,
  líder da guild, e estou aqui para te ajudar nessa viagem. Se não quiser minhas dicas, desative agora. Se
  não desativar, vai ter que me aguentar até o fim da run. Quer continuar com as minhas dicas?"

**Mapa** (logo depois do Yes; começa com "Let's see where that drunk wizard teleported you this time...")
- Heartlands — EN: "...the Heartlands! Green grass, fresh air and plenty of monsters. The easy one. Enjoy it."
  PT: "...as Heartlands! Grama verde, ar fresco e muito monstro. O mais tranquilo. Aproveite."
- Badlands — EN: "...the Badlands. Monsters here have 50% more HP, so the guild is sending you a MEGA card.
  Pick it well." PT: "...as Badlands. Aqui os monstros têm 50% mais vida, então a guild te mandou uma carta
  MEGA. Escolha bem."
- Dreadwood — EN: "...Dreadwood. Monsters are 25% faster and healing works only half as well. Take a Stat
  card to start, you'll need it." PT: "...Dreadwood. Os monstros são 25% mais rápidos e a cura vale só a
  metade. Leve uma carta de Stat para começar, você vai precisar."
- Ashlands — EN: "...the Ashlands. Every so often a card falls from the sky. Grab it before the monsters do,
  or one of them becomes a mini boss." PT: "...as Ashlands. De tempos em tempos cai uma carta do céu. Pegue
  antes dos monstros, senão um deles vira mini boss."
- The Void — EN: "...The Void?! It's always night here and random things happen. Some help you. Some...
  don't. Good luck." PT: "...The Void?! Aqui é sempre noite e coisas aleatórias acontecem. Algumas te
  ajudam. Outras... não. Boa sorte."
- Random (acrescenta) — EN: "And since you let the wizard pick blindfolded, the guild pays you 50% more
  gold." PT: "E como você deixou o mago escolher de olhos vendados, a guild te paga 50% a mais de gold."

**Cartas** (1ª tela de cartas da run — no Badlands/Dreadwood é a do começo)
- EN: "Cards! You can only pick ONE, I know, it hurts. Upgrades make your skills stronger, Stats make YOU
  stronger, and Items give you new tricks. Choose wisely... or don't, it's your funeral."
- PT: "Cartas! Você só pode escolher UMA, eu sei, dói. Upgrades deixam suas habilidades mais fortes, Stats
  deixam VOCÊ mais forte e Itens te dão truques novos. Escolha bem... ou não, o enterro é seu."

**Seta do mercador** (1ª vez que a seta aparece)
- EN: "See that arrow? A friend of mine showed up to deliver some goods. Run to him, he sells good stuff for
  gold." PT: "Tá vendo essa seta? Um amigo meu apareceu para entregar umas coisas. Corre até ele, ele vende
  coisa boa por gold."

**Seta do baú**
- EN: "Lucky you, a chest! It can hold great things... or it can be a Mimic. A chest with teeth. Be careful."
  PT: "Que sorte, um baú! Pode ter muita coisa boa... ou pode ser um Mimic. Um baú com dentes. Cuidado."

**Boss** (1º boss da run)
- EN: "A boss! Big, angry and very rude. Kill it fast: bosses that live too long get enraged and hit even
  harder." PT: "Um boss! Grande, bravo e muito mal-educado. Mate rápido: boss que vive demais fica
  enfurecido e bate ainda mais forte."

**Noite** (1ª noite; no The Void não fala — a fala do mapa já disse)
- EN: "Night has fallen. It's darker, and the monsters don't mind at all. Keep your eyes open."
  PT: "Anoiteceu. Fica mais escuro, e os monstros não ligam nem um pouco. Fique de olho."

**Extras que eu sugeri (o usuário pode cortar)**
- Ultimate cheia (1ª vez): EN "Your Ultimate is fully charged! Use it and show them who's boss." PT "Sua
  Ultimate está carregada! Use e mostre quem manda aqui."
- 1º dado de reroll: EN "A reroll die! Didn't like the cards? Use Reroll on the card screen to draw new
  ones." PT "Um dado de reroll! Não gostou das cartas? Use o Reroll na tela de cartas para tirar outras."
- 1º mini boss na tela: EN "That one's a mini boss: tougher than the rest. Don't let it corner you." PT
  "Aquele é um mini boss: mais forte que o resto. Não deixe ele te encurralar."
- Vida baixa (1ª vez abaixo de 30%): EN "You look terrible. Monsters sometimes drop meat: eat it to heal."
  PT "Você tá péssimo. Às vezes os monstros deixam carne: coma para se curar."
- 1º evento do The Void (na contagem): EN "Hear that ticking? Something is about to happen. In The Void it's
  never boring." PT "Ouviu esse tique-taque? Algo vai acontecer. No The Void nunca é chato."
- Divine God (25:00): EN "That's the Divine God, the final boss. Kill it and the run is yours. No pressure."
  PT "Esse é o Divine God, o boss final. Mate ele e a run é sua. Sem pressão."

## Ao construtor (minhas decisões, o usuário pode mudar)

- Esc durante o tutor: ignorado pelo tutor; o menu de pausa abre normal por cima (ele já pausa) e o tutor
  continua onde estava ao fechar.
- "Qualquer botão" = qualquer tecla, botão do mouse ou do controle, menos Esc e o botão de pausa do controle.
- Mercador/baú: fala na 1ª vez que ele existe na run (seta OU já na tela) — a seta só aparece com o alvo fora
  da câmera, e um baú que nasce na tela também precisa da explicação.
- Se o `Tutor_Popup` não existir na cena, o tutor fica mudo (nada trava).
- Retrato `Tutor` já tem Animator do usuário: só fica ligado junto com o popup.
- Testes: regras puras (fila, uma vez por run, digitar/completar/pular, Yes/No) em EditMode; o resto em Play
  pelo Main_Menu, nos 5 mapas + Random.
