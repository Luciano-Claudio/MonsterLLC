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

Pedido do usuário (2026-12-09): **textos curtos, nada de conversa longa**. Cada fala cabe em 1–2 linhas.

| Quando | EN | PT (rascunho) |
|---|---|---|
| Introdução (Yes/No) | "Portal trips always make people queasy. I'm your Tutor. Turn my tips off now, or put up with me all run. Keep my tips?" | "Viagem de portal sempre dá enjoo. Eu sou o Tutor. Desligue minhas dicas agora ou me aguente a run toda. Quer as dicas?" |
| Mapa — Heartlands | "Let's see where that drunk wizard sent you... Heartlands. The easy one. Enjoy it." | "Vamos ver onde aquele mago bêbado te mandou... Heartlands. O fácil. Aproveite." |
| Mapa — Badlands | "Let's see where that drunk wizard sent you... Badlands. Tough monsters, so take a MEGA card." | "Vamos ver onde aquele mago bêbado te mandou... Badlands. Monstros duros, então leve uma carta MEGA." |
| Mapa — Dreadwood | "Let's see where that drunk wizard sent you... Dreadwood. Fast monsters, weak healing. Grab a Stat card." | "Vamos ver onde aquele mago bêbado te mandou... Dreadwood. Monstros rápidos, cura fraca. Pegue uma carta de Stat." |
| Mapa — Ashlands | "Let's see where that drunk wizard sent you... Ashlands. Cards fall from the sky. Beat the monsters to them." | "Vamos ver onde aquele mago bêbado te mandou... Ashlands. Cai carta do céu. Pegue antes dos monstros." |
| Mapa — The Void | "Let's see where that drunk wizard sent you... The Void?! Eternal night and random events. Good luck." | "Vamos ver onde aquele mago bêbado te mandou... The Void?! Noite eterna e eventos aleatórios. Boa sorte." |
| 1ª tela de cartas | "Pick ONE card. Upgrades boost skills, Stats boost you, Items add tricks." | "Escolha UMA carta. Upgrades fortalecem habilidades, Stats fortalecem você, Itens dão truques novos." |
| Mercador | "A friend of mine is selling stuff. Follow the arrow, bring gold." | "Um amigo meu está vendendo coisas. Siga a seta e leve gold." |
| Baú | "A chest! Could be loot... or a Mimic. Careful." | "Um baú! Pode ter coisa boa... ou ser um Mimic. Cuidado." |
| 1º boss | "A boss! Kill it fast, it gets angrier with time." | "Um boss! Mate rápido, ele fica mais bravo com o tempo." |
| 1ª noite (não no The Void) | "Night. Darker for you, not for them." | "Anoiteceu. Mais escuro pra você, não pra eles." |
| Ultimate cheia | "Ultimate ready! Show them who's boss." | "Ultimate pronta! Mostre quem manda." |
| 1º dado de reroll | "A reroll die! Use it to swap cards you don't like." | "Um dado de reroll! Use para trocar cartas que não gostar." |
| 1º mini boss | "Mini boss. Tougher than the rest, don't get cornered." | "Mini boss. Mais forte que o resto, não se deixe encurralar." |
| Vida abaixo de 30% (1ª vez) | "You look awful. Eat the meat monsters drop." | "Você está péssimo. Coma a carne que os monstros deixam." |
| 1º evento do The Void (na contagem) | "Hear that ticking? Something's coming." | "Ouviu o tique-taque? Algo vem aí." |
| Divine God | "The Divine God. Kill it and the run is yours." | "O Divine God. Mate ele e a run é sua." |

O Random não tem fala própria: fala o mapa sorteado (usuário cortou o extra do gold).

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
