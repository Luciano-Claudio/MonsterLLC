# UI fase 2 — seleção de herói/mapa e loading (design curto)

Aprovado pelo usuário em 2026-12-18 ("Pode seguir assim, pode implementar!"). Branch `semana-build`.

## Por quê
Na escolha de herói e de mapa a 2ª fileira fica cortada (rolagem) e toda a informação mora num popup de mouse
que cobre os cards e não existe no controle. O loading é uma tela preta com barra e "Carregando...". O jogador
precisa entender o que escolhe antes da run e ver o que está carregando (estilo Minecraft).

## O que o jogador vê
- **Herói** (`Heros_Painel`): os 10 cards menores, 5×2, sem rolagem, à esquerda. À direita, painel fixo com
  retrato grande, nome, "Vida X · Dano Y", as 2 especializações (nome dourado + descrição) e a história curta.
  O painel atualiza ao passar o mouse ou o foco do controle num card; ao abrir mostra o 1º herói. Clique vai
  direto aos mapas (como hoje). O popup some.
- **Mapa** (`Map_Painel`): mesmo layout com os 6 cards (Random + 5). Painel: imagem do card, nome, história e as
  regras do mapa (mesmo texto do popup de hoje: `PopupRichText.MapDebuffs`); Random = texto do Random.
- **Loading**: fundo escuro próprio; no topo o nome do herói e o mapa ("Mapa aleatório" se Random — não
  estraga a revelação); barra que soma 4 etapas; lista das 4 etapas com ✓ nas concluídas, ● na atual e ○ nas
  próximas: Carregando a cena → Criando o herói → Gerando o mundo → Entrando no mundo; embaixo uma dica que troca
  a cada 5 s (20 dicas pt-BR, sem repetir seguida). Sem atraso artificial.

## Abordagens
1. **Painel fixo ao lado (escolhida)** — sem corte, funciona no controle, 1 clique.
2. Clique seleciona + botão Jogar — 2 cliques, o usuário já tinha pedido para tirar a confirmação.
3. Manter popup e só tirar a rolagem — continua cobrindo cards e sem controle.

## Regras
- Textos novos em EN no código (`UiStrings`) + pt-BR na tabela (fluxo L10n de sempre); dicas na planilha para o
  usuário reescrever.
- Cena só por eval, com backup e `git diff` antes/depois. Evals em Play: save de teste dentro do Play e
  restaurar o profile.json real por `cp` + `cmp` (o Play recarrega o domínio).
- Fica com o construtor: tamanhos exatos, fontes (4 tamanhos fixos), texto das dicas.
