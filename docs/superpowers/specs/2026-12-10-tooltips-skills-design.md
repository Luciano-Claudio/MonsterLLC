# Tooltips das skills no HUD — design

Data: 2026-12-10 · Branch: `feedback` · Origem: feedback da alpha 0.3 ("colocar descrições na ultimate, attack primary e shift, quando o player passar o mouse por cima ver a descrição do que faz detalhadamente").

## Intenção
O jogador passa o mouse no ícone do ataque básico, do Shift ou da Ultimate e vê o que a skill faz **e os números dela agora** (com cartas e loja). Pedido do David: "pro cara ver o aumento" — pegar uma carta tem que mudar um número visível.

## Metas
- Tooltip nas 3 skills do HUD, para os 5 heróis ativos (Barbarian, Ranger, Mage, Druid, Rogue) nas 2 especializações de cada.
- Texto descritivo por skill + linhas de números lidos ao vivo, na hora do hover.
- EN + pt-BR; o usuário reescreve o pt-BR pela planilha `Traducao/textos-ptbr.csv`.

## Não-metas
- Controle (gamepad): sem tooltip por enquanto (não há hover).
- Heróis inativos (Cleric, Paladin, Gunslinger, Assassin, Blood_Mage).
- Tooltip na tela de escolha de especialização.

## Anti-metas
- Número errado na caixa (pior do que não mostrar). Cada número sai da MESMA conta que a skill usa.
- Valor fixo no texto: o ×10 (feito depois) mudaria tudo. Números sempre lidos na hora.

## Abordagens
1. Cada herói descreve tudo — exato, mais código repetido.
2. Regra genérica pra todos — pouco código, erra o específico (pulso, bombas, Coruja).
3. **Misto (escolhido pelo usuário)** — base genérica (recarga do primário e do Shift, custo de Energia da Ultimate) + cada herói acrescenta as linhas que são dele (dano, área, duração, quantidade), reaproveitando as contas que já existem (ex.: `Rogue.PulseNumbers`).

## Como fica
- **Hover:** componente novo nos 3 botões do `SkillsHUDUI` (mesmo padrão do `HudCardHoverUI`), mostra `PopupController.ShowSimple` com título = nome da skill, descrição = texto + linhas de números.
- **Dados:** `HeroController` ganha `virtual void DescribeSkill(int slot, List<SkillStatLine> lines)` (slot 0 primário, 1 Shift, 2 Ultimate). A base adiciona a linha de recarga/custo; heróis sobrescrevem e somam as deles. `SkillStatLine` = rótulo (chave de tradução) + valor já formatado.
- **Ordem dos slots segue o HUD**, não o código: no Bombardier o slot 0 é a bomba (os ícones já trocam).
- **Textos:** chave `skill.<specId>.<slot>.name` e `.desc` (specId = id da especialização, ex. `rogue_bombardier`); quando as 2 specs têm a mesma skill, cada spec tem sua chave mesmo assim (texto pode citar o efeito da spec, ex.: "envenena"). Rótulos comuns (`Damage`, `Area`, `Cooldown`, `Energy cost`, `Duration`, `Count`) em `UiStrings`.
- **Formato dos números:** dano pelo `LargeNumberFormatter.Format`; segundos com 1 casa ("1,2 s"); área/raio em % do base ("Área 130%") — unidade de mundo não diz nada ao jogador.

## Linhas por skill (guia; o construtor confirma lendo o código de cada skill)
- Dano: toda skill que causa dano direto.
- Área (%): skills com área (pulso, explosão, terremoto, chama).
- Duração (s): pulso, Coruja, Fúria, camuflagem, chama.
- Quantidade: bombas, flechas, vinhas, projéteis da Ultimate.
- Recarga (s) no primário e no Shift; custo de Energia na Ultimate.

## Decidido pelo construtor (minhas chamadas)
- Textos em EN e pt-BR escritos por mim; o usuário revisa.
- Popup reaproveitado (`ShowSimple`), sem arte nova.
- Testes: regra pura de formatação das linhas (EditMode) + eval em Play passando o mouse nos 3 ícones de cada herói/spec, conferindo que toda skill tem título, texto e ao menos 1 número, e que pegar uma carta de dano muda o número.
