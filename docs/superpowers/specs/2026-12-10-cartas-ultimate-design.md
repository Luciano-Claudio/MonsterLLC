# Cartas de Ultimate — 2ª leva (design)

Data: 2026-12-10 · Branch: `druid` · Continua `2026-12-10-cartas-impactantes-leva1-design.md` ("Próximas levas").

## Por que

Mesma meta da 1ª leva: cartas que mudam o que o jogador VÊ, não só números. A Ultimate é o momento mais
visível de cada herói, e hoje as cartas dela são só área, velocidade, recarga e (Barbarian) + lâminas.

## Decisões do usuário (2026-12-10)

- **Ultimate Automática:** Ultimate EXTRA de graça a cada X s; a Ultimate normal por energia continua igual.
- **Ultimate em Leque:** +1 projétil da Ultimate por nível, aberto em leque.
- **Ultimate Estilhaçada:** quando o projétil da Ultimate ACERTA um monstro, solta 3 estilhaços menores em leque.

## As 3 cartas

### 1. Ultimate Automática (Item, todos os heróis, sem tag)

- `item_auto_ultimate`, stat novo `AutoUltimate`, nível 1–5, +vida por nível como os outros itens (10%).
- A cada **40/35/30/25/20 s** de jogo, o herói solta a própria Ultimate sozinho, sem gastar nem zerar energia.
- Mira: a mesma da Ultimate do Auto Play (`AutoPlayUltimateAim`). Se o herói estiver no meio de um golpe, espera
  acabar; se a Ultimate não puder sair agora (`CanUseUltimate` falso, Ultimate com duração já ativa, morto,
  preso), espera e tenta no frame seguinte. O relógio só volta a contar depois que ela sai.
- Vale para o Druid (Folhas na Floresta, Cabeçada no Feral).
- Clone: não usa (o clone já tem energia própria).

### 2. Ultimate em Leque (Item, tag `UltProjectile`)

- Reaproveita o stat que o Barbarian já usa (`ProjectileCount` com habilidade Ultimate — carta
  `barbarian_ultimate_projectiles`). Cartas novas: `ranger_ultimate_fan`, `mage_ultimate_fan`, +1 por nível, nível 1–5
  (mesmo máximo da do Barbarian).
- **Mage:** 1 + nível bolas de fogo, abertas em leque de **15°** entre elas, centradas na mira. Cada uma com dano cheio
  (igual às lâminas extras do Barbarian). A Trindade (perk antigo) continua como está.
- **Ranger:** cada uma das 8 direções solta 1 + nível facas, abertas **10°** entre elas em volta da direção.
- Barbarian: nada novo (já tem).

### 3. Ultimate Estilhaçada (Item, tag `UltProjectile`)

- Cartas novas: `barbarian_ultimate_shatter`, `ranger_ultimate_shatter`, `mage_ultimate_shatter`; stat novo
  `UltimateShatter`, nível 1–5.
- Ao acertar um monstro, o projétil da Ultimate solta **3 estilhaços** em leque (−30°, 0°, +30° da direção dele),
  cada um com **25/30/35/40/50%** do dano daquele acerto, na metade do tamanho.
- Estilhaço nunca se divide de novo e não acerta o monstro que gerou ele.
- **Barbarian:** estilhaços são lâminas (`HeroProjectile`) menores.
- **Ranger:** estilhaços são facas (`RangerKnife`) menores; caem no chão como as outras.
- **Mage:** a bola de fogo explode ao acertar; os 3 estilhaços são bolas de fogo menores saindo do ponto da explosão.

## Correção do usuário (2026-12-10)

- Leque e Estilhaçada são **itens** (`item_ultimate_fan`, `item_ultimate_shatter`, +10% de vida por nível), não upgrades
  por herói. Tag nova `UltProjectile` (Ultimate solta projétil): Barbarian, Ranger, Mage. No Barbarian o Leque soma
  lâminas junto com a Thunder Storm. Rogue (bomba) entra quando for criado; Gunslinger (hitscan) não. Ver
  `docs/superpowers/plans/2026-12-05-pendencias-polimento-outros-herois.md`.

## Chamadas minhas (ajustar depois do teste)

- Números acima (40→20 s, 15°, 10°, 25→50%, metade do tamanho).
- Leque e Estilhaçada também valem na Ultimate do clone (o clone usa o mesmo código da Ultimate do herói).
- O redutor de 25% por rajada no boss (flechas do Ranger) NÃO vale para a Ultimate.
- Ícones provisórios (reaproveitar os de Ultimate existentes) até o usuário desenhar. Textos EN + PT-BR.

## Restrições

- Regras puras em `Assets/Scripts/Core/...` com testes EditMode (TDD); assets pela API do Unity.
- Valores redondos por nível. Teste em Play a partir do Main_Menu. Estáticos zerados entre Plays.
