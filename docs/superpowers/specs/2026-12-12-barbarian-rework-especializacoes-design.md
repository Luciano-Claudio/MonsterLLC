# Barbarian — rework das especializações (Terremoto tank × Lâminas Despertas DPS)

Data: 2026-12-12. Aprovado pelo usuário na conversa (números propostos por mim e aprovados).

## Por quê

Quando o usuário criou o Barbarian, a ideia era: **Terremoto** = tank e **Sede de Sangue** = DPS. Isso nunca
saiu do papel. Hoje as duas especializações são "golpe de espada + um dano contínuo": a Rachadura no Terremoto e
o Sangramento na Sede de Sangue. Elas compartilham a mesma Fúria, a mesma Ultimate e quase todas as cartas. As duas
têm até a etiqueta `Tank` (tags 2960 e 2705), por isso recebem as mesmas cartas gerais. Resultado: jogar uma ou
a outra dá a mesma sensação.

O Barbarian é o único herói corpo a corpo do jogo, então um tank de verdade faz sentido nele.

## Objetivos

- **Terremoto** sobrevive porque **controla** a horda (Rachadura que prende) e porque **aguenta** (menos dano
  recebido, mais vida). O dano que ele causa **não** cai.
- **Lâminas Despertas** (nome novo da Sede de Sangue) mata por **quantidade de espadas**. A Arma Desperta vira a
  mecânica principal: começa com 1 espada e chega a 5.
- Cada especialização recebe só as cartas que fazem sentido para ela.

## Fora do escopo

- A Ultimate (Lâminas Trovejantes) e a cura da Fúria (3% por monstro atingido, até 3) continuam iguais nas duas.
- As 3 megas do Badlands (`badlands_barbarian_*`) continuam gerais: só mexem em dano, recarga e tamanho.
- O id interno `barbarian_bloodlust` **não muda**. Só o nome mostrado muda. Isso evita quebrar save e referências.
  Decisão minha.

## Não pode acontecer

- O DPS ficar com qualquer resto de Sangramento: no golpe, nas Lâminas Trovejantes, nas espadas, no Sangramento
  Perfurante, ou em cartas de DoT.
- O Terremoto ganhar espadas, ou a carta Arma Desperta aparecer para ele.
- Boss ou mini boss ficarem travados de vez pela Rachadura.

## Abordagem escolhida

Controle com a Rachadura e um pouco de couraça para o tank. Exército de espadas para o DPS: as espadas caçam
sozinhas com a IA nova de pets (tela inteira) e ficam mais fortes por quantidade e dano. Alternativas descartadas:

- Tank só por couraça: seria um número invisível, e o jogador não sentiria a diferença.
- Espadas atacando só junto com o golpe do herói: param quando o herói para.

## Terremoto (tank)

- **Rachadura que prende:** monstro dentro da fenda anda **50% mais devagar**; boss e mini boss, **25%**. A
  lentidão é reaplicada enquanto ele está na fenda (`EnemyController.ApplyExternalSlow`, que decai sozinho).
- **Atordoamento:** o golpe que abre a fenda atordoa os monstros **comuns** atingidos por **0,5 s**
  (`StatusEffectType.Stun`). Boss e mini boss não são atordoados.
- **Couraça:** **-30% de dano recebido** e **+50% de vida máxima**, permanentes enquanto a especialização estiver
  ativa. Somam com o que a Fúria já dá (`GetConditionalDamageReductionPercent` e
  `GetConditionalMaxHealthBonusPercent`).
- **Cartas:**
  - fica com `barbarian_primary_area` (área da Rachadura);
  - **Fenda Pesada** (nova): +10% de lentidão por nível, 3 níveis, chegando a 80% (boss: metade);
  - **Pele de Pedra** (nova): -5% de dano recebido por nível, 4 níveis, chegando a -50% somado à couraça.
- **Etiquetas:** `Tank | Earthquake | Melee | Size | UltProjectile`.

## Lâminas Despertas (DPS)

- **Começa com 1 espada flutuante** (Arma Desperta). A carta `barbarian_awakened_weapon` vira **exclusiva** desta
  especialização: +1 espada por nível, até **5 espadas** (1 de início + 4 de carta).
- **Dano de cada espada:** sobe de **40% para 60%** do dano do herói.
- **Fúria:** enquanto a Fúria dura, as espadas atacam **50% mais rápido**.
- **Sem dano contínuo:** sem Sangramento no golpe, nas Lâminas Trovejantes, nas espadas e no Sangramento
  Perfurante. Também não há Rachadura nesta especialização.
- **Carta nova:** **Lâminas Afiadas**, +20% de dano das espadas por nível, 5 níveis.
- **Etiquetas:** `Melee | Size | UltProjectile` (sai `Tank` e sai `Dot`).

## Textos (EN + pt-BR)

- Nome: "Awakened Blades" / "Lâminas Despertas". Descrições das duas especializações reescritas para o papel
  novo.
- Cartas novas com textos no padrão das outras, valores redondos.
- O usuário revisa o pt-BR na planilha `Traducao/textos-ptbr.csv`, como sempre.

## Para quem for construir decidir

- Como empurrar a velocidade das espadas na Fúria (por exemplo, `PetController.ApplyMultipliers` nas espadas
  vivas a cada mudança da Fúria).
- Ícones das cartas novas: provisórios, reaproveitando os ícones de habilidade do Barbarian.
