# Aba Controls + controle (gamepad) — design

## Intenção
Ligar a aba Settings > Controls (Main_Menu e _TestScene): o jogador troca a tecla de cada ação clicando na
célula (abre uma caixa "aperte uma tecla"), salvo entre sessões; e o jogo passa a funcionar com controle
(gamepad), incluindo mira twin-stick e navegação de menus/cartas.

## Decidido com o usuário
- Abordagem A: "fábrica" única de `PlayerControls` — os 5 scripts que fazem `new PlayerControls()` pegam dela;
  ela aplica as teclas salvas e atualiza as cópias já abertas. Lógica dos scripts não muda.
- Mira no controle pelo analógico direito (twin-stick).
- Remover as linhas Open_Inventory e Pick_Up_Magnet (não existem mais no jogo).
- Coluna Input1 = teclado/mouse; Input2 = controle, com os padrões da tabela do usuário:
  Primary Attack = A (South), Ultimate = Y (North), Survival Skill = B (East), Interact = X (West),
  Menu = Start, Move = analógico esquerdo.

## Chamadas minhas (aceitas pelo usuário na proposta)
- Analógico direito solto: a mira segue a direção do movimento; parado, mantém a última.
- Teleporte (Mage/Assassin) e investida (Druid) no controle: alcance máximo na direção da mira.
- Usa o último dispositivo mexido (mouse mexeu → mira do mouse volta).
- Caixa de troca: Input1 aceita teclado + botões do mouse; Input2 só controle. Esc cancela.
- Tecla repetida no mesmo dispositivo: as duas ações trocam de tecla.
- Menus/cartas no controle: analógico/direcional navega, A confirma, B volta.
- Linhas Move no Input2 mostram "Left Stick" e não são clicáveis (eixo não vira botão).

## Fora do escopo
- Linha de mira na tabela (analógico direito fixo); trocar teclas 1/2/3 das cartas; ícones de botões.
