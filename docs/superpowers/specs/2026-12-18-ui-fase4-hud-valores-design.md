# UI fase 4 — HUD com os valores escondidos + HUD reorganizado (design curto)

Pedido do usuário em 2026-12-18 (correção da fase 3): os amigos querem ver a evolução DURANTE o jogo, no HUD, sem
pausar. "Pode fazer como você decidir; se ficar ruim, eu ajusto." Ícones: o usuário decide depois.

## O que entra
1. **Fileira de valores acima da vida.** Um "chip" (ícone + número) por valor que o jogador NÃO vê em outro lugar:
   Dano, Chance de crítico, Dano crítico, Armadura, Escudo, Recarga, Velocidade, Área, Regeneração, Roubo de vida,
   Ímã, XP, Ouro. Não entram vida nem projéteis (já aparecem).
   - Sempre visíveis: Dano, Crítico, Armadura, Recarga, Velocidade. Os outros só quando saem do padrão
     (ex.: Escudo > 0, Dano crítico ≠ 200%), para o começo da run não ficar cheio.
   - O número muda ao vivo (armadura sobe/desce com Multidão, Última Resistência etc.); o chip pisca ao subir.
   - Hover: popup com o total e uma linha por fonte — cada carta (nome + nível + quanto dá), loja, base,
     especialização, efeitos ligados agora.
   - Ícones num array serializado do componente (o usuário troca no Inspector). Padrão: ícone de uma carta do
     mesmo atributo.
2. **HUD reorganizado** (estava tudo amontoado na faixa de baixo; Atributos saía metade da tela):
   - Canto inferior esquerdo: vida no canto (margem 24) e a fileira de valores logo acima.
   - Canto superior esquerdo: ouro e, embaixo dele, o painel de Atributos.
   - Centro de baixo: itens + mochila + barra de XP (como estão). Canto inferior direito: Ultimate + Skills.
3. Sai a barra de efeitos da fase 3 (vira parte do chip de Armadura). Pausa → Build/Status e carta "atual → novo"
   ficam.

## Abordagens
- (A, escolhida) Chips montados por código a partir de um componente `HudStatStripUI` posto na cena (ícones no
  Inspector); layout do HUD mexido na cena pelo Editor (o usuário ajusta à mão depois).
- (B) Tudo por código em Play — descartado: o usuário quer ajustar o HUD e os ícones no Editor.
- (C) Painel único "ficha" sempre aberto — descartado: ocupa tela; o pedido é ícones pequenos.

## Regras
- Os números saem das mesmas contas do combate (HeroStatSnapshot/HeroController da fase 3).
- A `_TestScene` tem uma edição do usuário (espaçamento do Menu_Esc): commitar só os pedaços do HUD.
- Textos pt-BR pela planilha.
