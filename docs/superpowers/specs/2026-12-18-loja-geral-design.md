# Loja geral de upgrades permanentes — design

Data: 2026-12-18 · Branch: semana-build · Etapa 1 da reforma de UI/UX

## Por quê

Feedback de jogadores: os upgrades permanentes deveriam valer para a conta, não para cada herói. Hoje quem
troca de herói "perde" o que comprou e precisa comprar tudo de novo (loja cheia ≈ 53.600 de ouro **por herói**).
Junto, a tela da loja sai de dentro da escolha de herói (onde o popup "Jogar / Upgrades do Herói" cortava a
2ª fileira de heróis) e ganha entrada própria no menu principal.

## Decisões do usuário

- Loja **única**, vale para todos os heróis.
- Os 10 upgrades "de arma" (1 por herói) viram **1 upgrade geral**, que cada herói usa do seu jeito.
- **5 níveis para todos** (Mage e Barbarian sobem de 3 para 5).
- Druid Fúria Primal: o bônus é o **tamanho do urso**.

## O que muda para o jogador

### Menu principal
Novo botão **Upgrades** entre "Novo Jogo" e "Configurações". A escolha de herói perde o botão
"Upgrades do Herói": clicar no herói leva direto ao Jogar.

### Tela "Upgrades Permanentes"
```
┌─ Upgrades Permanentes ────────────────────────────── [Voltar] ─┐
│                                        │                        │
│  [Dano  ][Vida  ][Armad.][Regen.]      │  (ícone grande)        │
│  [Cooldn][Carga U][Custo U][Veloc.]    │  DANO        Nv 2/5    │
│  [Ímã   ][Cresc.][Sorte ][Ganânc.]     │  Agora: +40% de dano   │
│  [Maldiç][Revivê][Reroll][ARMA ★]      │  Próximo: +60%         │
│   cada quadrado: ícone + ●●○○○ + preço  │  [ COMPRAR  300 ⛁ ]   │
│                                        │  [Desligar]            │
│  ouro: 12.9k            [Reembolsar tudo] (pequeno, com confirmação)│
└─────────────────────────────────────────────────────────────────┘
```
- Grade 4×4 com os 16 upgrades, todos visíveis sem rolagem. Cada quadrado mostra nível (bolinhas) e preço.
- Painel fixo à direita com o selecionado: efeito **agora → próximo** em número, botão Comprar dourado,
  Ligar/Desligar (já existe hoje).
- O upgrade **Arma Lendária** mostra no painel a tabela dos 10 heróis (abaixo).
- Reembolsar tudo: botão pequeno no rodapé, pede confirmação, devolve 100% (igual hoje).
- Visual: conteúdo em fundo escuro afundado dentro da moldura, botão principal dourado, tamanhos de fonte fixos
  (sem auto-size), tudo em português. Reaproveita as molduras e ícones atuais.

### Arma Lendária (novo, substitui os 10 upgrades de arma)
5 níveis. Cada nível dá, conforme o herói em jogo:

| Herói | Por nível | No máximo |
|---|---|---|
| Ranger | +1 flecha | +5 |
| Mage | +10% de área da chama | +50% |
| Barbarian — Lâminas Despertas | +1 ricochete da espada | +5 |
| Barbarian — Terremoto | +5% de tamanho do herói | +25% |
| Druid — Verdant | +1 vinha | +5 |
| Druid — Fúria Primal | +5% de tamanho do urso | +25% |
| Rogue — Bombardeiro | +1 bomba | +5 |
| Rogue — Dançarino de Lâminas | +1 bumerangue | +5 |
| Cleric | +1 Raio Sagrado | +5 |
| Paladin | +1 Martelo | +5 |
| Gunslinger | +1 bala (Fogo Infernal: +1 leque) | +5 |
| Assassin | +1 lâmina | +5 |
| Blood Mage | +1 projétil de sangue | +5 |

Os efeitos são os mesmos de hoje; só passam a ler um nível único.

### Os 15 gerais
Os mesmos de hoje, com os mesmos efeitos e níveis máximos: Dano, Vida Máxima, Armadura, Regeneração,
Cooldown, Carga da Ultimate, Custo da Ultimate, Velocidade, Ímã, Crescimento, Sorte, Ganância, Maldição,
Revivê, Reroll. (Os 10 heróis já tinham todos esses — nenhum herói ganha atributo novo.)

## Preços

Hoje maxar a loja de **um** herói custa ~53.600. A loja geral vale para os 10 de uma vez, então os preços sobem.
**Proposta: ×3 em todos** (loja inteira ≈ 165.000 = o preço de maxar 3 heróis hoje). Exemplos:

| Upgrade | Hoje (por herói) | Novo (geral) |
|---|---|---|
| Dano, Vida, Armadura, Arma Lendária | 50 · 100 · 300 · 500 · 1.000 | 150 · 300 · 900 · 1.500 · 3.000 |
| Cooldown, Carga/Custo da Ultimate, Ímã | 100 · 200 · 500 | 300 · 600 · 1.500 |
| Velocidade, Regeneração | 50 · 100 · 300 | 150 · 300 · 900 |
| Crescimento, Ganância, Reroll | 100 · 200 · 500 · 1.000 · 2.000 | 300 · 600 · 1.500 · 3.000 · 6.000 |
| Sorte | 100 · 200 · 500 · 1.000 | 300 · 600 · 1.500 · 3.000 |
| Maldição | 500 · 1.000 · 2.000 · 5.000 · 10.000 | 1.500 · 3.000 · 6.000 · 15.000 · 30.000 |
| Revivê | 10.000 | 30.000 |

O multiplicador é uma decisão de balanceamento: ×2 deixa mais fácil, ×3 mantém o "zerar exige grind".

## Saves antigos

Na primeira vez que o jogo novo abre um save antigo:
1. Soma todo o ouro gasto em upgrades, em todos os heróis, e **devolve** para o ouro do jogador.
2. Zera os upgrades por herói e grava o save no formato novo (marcado com versão, para nunca devolver duas vezes).
3. O jogador recompra na loja geral do jeito que quiser.

## Fora desta etapa
- Reforma da escolha de herói/mapa (lista + detalhe fixo) e do loading — próxima etapa.
- Informação na run (cartas antes → depois, barra de efeitos, pausa "Build"), HUD, configurações, resumo.

## O que fica para quem implementar
- Formato do save novo (lista única de níveis + versão) e a conversão do antigo, com testes.
- Leitura dos bônus na run passa a ser por conta, não por herói; a Arma Lendária resolve o efeito pelo herói
  e pela especialização em jogo.
- Tela nova montada por ferramenta do Editor (mesmo padrão das telas atuais), conferida por screenshot.
- Textos novos em EN e PT-BR no fluxo de localização de sempre.
