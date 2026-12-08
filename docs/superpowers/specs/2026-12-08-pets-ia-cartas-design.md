# Pets: IA nova, invocação do Mage e 4 cartas (2026-12-08)

## Por quê
Feedback da alpha: o pet "some", "se perde que o player nem sabe onde ele tá", "é burro, não foca, anda mais do
que ataca", e "o summon do pet com o Mage bugou tudo". Vale para Fênix (Mage), Urso (Ranger) e Elemental de
Sangue — todos usam `PetController`.

## Causas encontradas (código)
- Alvo travado até o monstro ser destruído; monstro deixado para trás é teletransportado pra frente do herói
  (D9.4) e o pet atravessa o mapa atrás dele. Nenhum limite de distância do herói durante a perseguição.
- Pet anda a 3,5; herói com cartas de velocidade é mais rápido → fica pra trás.
- Só ataca o alvo travado e só a 0,6 do centro; ignora monstro encostado; mira em monstro já morrendo.
- Mage: com a duração da chama no nível 10 ("infinita") o timer de segurança fica desligado pra TODA ação,
  inclusive a invocação → evento de fim perdido = Mage travado pra sempre (a confirmar no Play).

## IA nova (decidido)
- Reavalia o alvo a cada 0,25 s, só entre monstros VIVOS perto do herói (raio de perseguição atual).
- Prioridade (pedido do usuário): 1) boss/mini boss no raio; 2) o de MENOS vida perto do pet (até 3 unidades);
  3) o mais próximo do pet. Troca só quando o alvo atual morreu, saiu do raio, foi teletransportado, ou apareceu
  um de prioridade maior (sem ficar trocando a cada frame).
- Golpe acerta qualquer monstro no alcance da hitbox, não só o alvo; parado e atacando quando há monstro no alcance.
- Coleira: a mais de 7 do herói larga o alvo e volta 1,5× mais rápido; a mais de 14 (fora da tela) reaparece ao
  lado do herói (fumaça de pixels).
- Velocidade do pet nunca abaixo da do herói.
- Regra pura e testável: `PetTargetRules` (Core) — escolha do alvo e decisão da coleira.

## Invocação do Mage (decidido)
- Timer de segurança volta a valer para tudo que não é a chama do primário; só a chama "infinita" fica sem limite.
- Reproduzir no Play antes de corrigir (invocar com chama nível 10, tomar dano durante a invocação).

## Cartas (escolhidas pelo usuário; números = proposta minha, redondos)
Só aparecem com especialização de pet (tag Pet), igual às cartas de pet que já existem.
| Carta | Tipo | Efeito |
|---|---|---|
| Matilha (Pack) | Atributo | Ao pegar: +1 pet na hora. Depois, +1 pet a cada 4 min (contados a partir de quando pegou), até 4 pets no total. Pet extra com dano CHEIO. |
| Mordida Ardente (Searing Bite) | Item, 5 níveis | Golpe do pet aplica o DoT do pet (Fênix: Fogo; Urso e Elemental de Sangue: Sangramento) por 3 s, 20/40/60/80/100% do dano do golpe por segundo. Entra nas cartas de DoT. |
| Vínculo Vital (Vital Bond) | Item, 5 níveis | Herói cura 2/4/6/8/10% do dano causado pelo pet. |
| Fúria Compartilhada (Shared Fury) | Atributo | Usar a Ultimate dá +50% de dano aos pets por 5 s. |

Fora: Investida e Guardião (precisam de animação nova). Instinto de Caça virou parte da IA.

## Calls meus (corrigir se discordar)
- Matilha (ajuste do usuário): +1 pet na hora ao pegar, depois +1 a cada 4 min; pet extra com dano cheio (o da Segunda Fênix continua metade).
- Ícones das 4 cartas: reaproveitar ícones existentes da folha Icons; o usuário troca depois se quiser.
- Textos EN + PT-BR na planilha (Traducao/textos-ptbr.csv), revisão do PT-BR pelo usuário.
