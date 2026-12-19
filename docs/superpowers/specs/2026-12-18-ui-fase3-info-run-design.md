# UI fase 3 — informação na run (design curto)

Aprovado pelo usuário em 2026-12-18 ("Pode seguir assim, pode implementar!"). Branch `semana-build`.

## Por quê
Feedback: na run falta saber o que as cartas fazem, quanto de crítico/defesa o herói tem, e quando um efeito
condicional (armadura por monstro perto etc.) está ligado. A run é cheia demais para um painel fixo.

## O que entra
1. **Carta antes → depois.** Carta que o herói já tem mostra o valor "atual → novo" no lugar do ganho do
   próximo nível (ex.: "+20% → 30% de Recuo do Shift"), números em dourado. A linha "Nv 2 → 3" já existe.
   Carta nova continua "NOVO" + valor do 1º nível.
2. **Barra de efeitos ativos.** Ícones pequenos logo abaixo da barra de vida, só dos efeitos condicionais
   LIGADOS agora, cada um com o número atual (ex.: armadura por monstro perto "12%"). Hover mostra a carta.
   Fonte: `HeroStateCardEffects.ExtraReductionParts` (Multidão, Última Resistência, Cicatrizes, Fortaleza).
3. **Pausa → Build.** Botão novo na pausa abre a MESMA janela de abas do resumo do fim da run, com os números
   da run até agora, e uma 1ª aba nova **Status** (ficha do herói): vida máxima, dano, chance de crítico,
   dano crítico, redução de dano, regeneração, velocidade, área, recarga, projéteis, ímã, XP, ouro, roubo de
   vida. Cada número sai da MESMA conta do combate (a conta vira um ponto só, usado pelos dois), com teste.
4. **Hover do HUD**: já existe (`HudCardHoverUI`), nada a fazer.

## Abordagens
- (A, escolhida) Montar a barra, o botão Build e a aba Status **por código em Play**, reaproveitando o
  `RunSummaryScreen` da cena. A `_TestScene` tem edições do usuário não commitadas — não pode ser salva.
- (B) Editar a cena pelo Editor — descartado pelo motivo acima.
- (C) Janela nova separada para a pausa — descartado: o usuário pediu a mesma janela do resumo.

## Regras
- Textos em pt-BR pela planilha (UiStrings + sync); fonte sem ✓.
- Não commitar a `_TestScene` nem os arquivos do usuário.
- Fase 4 (HUD limpo) vai reposicionar a barra — aqui ela só fica abaixo da vida.
