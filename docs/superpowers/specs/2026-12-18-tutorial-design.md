# Tutorial novo (fase 6 da UI / ponto 6 da semana da build)

## Por quê
Feedback do alpha: muita gente não entendeu o Auto Play (Primário, Sobrevivência e Ultimate automáticos). O tutor
(líder da guild num popup com Sim/Não e digitação) não fala do Auto Play e pausa o jogo para tudo. Pedido do
usuário: remover o tutor e pôr tutoriais melhores, bonitos, principalmente sobre o Auto Play.

## O que o jogador vê
1. **Toggle "Tutorial"** na tela de mapas (último passo antes da run). Vem ligado na primeira vez; o jogo lembra
   a escolha (pref `tutorial_enabled`). Desligado = nenhum tutorial nem aviso na run.
2. **Tutorial guiado no começo da run** (depois da especialização, antes das cartas do começo), jogo pausado.
   A tela escurece e só a peça explicada fica acesa, com moldura dourada e um cartão de texto ao lado.
   Clique/tecla/botão do controle avança; botão "Pular" encerra. Contador "1/5".
   1. **Toggles de Auto** (só os 3 quadradinhos Primário/Sobrevivência/Ultimate acesos) — o herói usa tudo
      sozinho; desligue o que quiser usar na mão.
   2. **Botões das habilidades** (Primário, Shift, Ultimate) — teclas embaixo de cada um; a Ultimate enche
      matando monstros.
   3. **Chips de valores** — crítico, armadura, velocidade…; passe o mouse para ver de onde vem cada bônus.
   4. **Barra de XP + itens/atributos** — subiu de nível, escolhe carta; a build aparece aqui.
   5. **Mapa** (sem peça acesa, cartão no centro) — a fala do mapa que já existe (texto do usuário).
3. **Boss**: na câmera de revelação do boss (já existente), a câmera FICA no boss enquanto a explicação está
   aberta (tela escurecida em volta do boss, cartão embaixo). Se for noite (o 1º boss casa com a 1ª noite), a
   noite vem como 2ª página no mesmo cartão — boss primeiro. Divine God usa a mesma tela com a fala dele.
4. **Noite sozinha**: se a noite chegar sem boss, espera 3 s (tempo de jogo) por um boss; sem boss, vira aviso.
   No The Void não fala da noite.
5. **Avisos curtos** (sem pausar, topo da tela abaixo do tempo, ~5 s, entram e saem deslizando): cartas,
   mercador, baú, ultimate pronta, dado, mini boss, vida baixa, evento do Void. Uma vez por run cada.
   Textos = as falas curtas que já existem (ui.tutor.*), revisadas pelo usuário.

## Removido
TutorDirector, TutorSession, TutorTyping, Tutor_Popup (cena), falas `ui.tutor.intro` e `ui.tutor.skip`.

## Abordagem
- Regras puras no Core (testáveis): `TutorialPrefs` (liga/desliga), `TutorialRun` (o que já apareceu na run,
  regra boss→noite com espera de 3 s, fila de avisos), `SpotlightMath` (retângulo do buraco a partir de vários
  retângulos + margem, preso na tela).
- `TutorGate` continua: segura as cartas do começo até o tutorial guiado fechar (Druid/Ranger/pets esperam igual).
- Overlay na CENA (`UI_On_Game/Tutorial_Overlay`, editável pelo usuário): 4 painéis escuros em volta do buraco,
  moldura dourada pulsando, cartão (arte `Menu_Stats_11` do antigo popup) com texto, contador, "Próximo" e
  "Pular"; aviso (`Tutorial_Toast`) com a mesma arte em escala menor.
- Câmera do boss: `BossEncounterCameraController` espera `TutorialHold.Camera` ficar falso antes de voltar.
- Toggle: clonado de um toggle existente do menu, no `Map_Painel`.

## Fora do escopo
Textos novos em pt-BR são minha primeira versão; o usuário reescreve pela planilha. Sem tutorial por herói.
