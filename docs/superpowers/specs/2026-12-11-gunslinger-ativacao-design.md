# Ativação do Gunslinger — design

Data: 2026-12-11. Branch: `gunslinger` (a partir da main 6afd7951). Precedentes: Paladin e Cleric
(`2026-12-11-paladin-ativacao-design.md`, `2026-12-11-cleric-ativacao-design.md`) e o checklist de 7 partes.

## Por quê

O Gunslinger é o próximo herói inativo a voltar. O medo do usuário é que ele fique **fraco**: hoje tudo nele é alvo
único e instantâneo (hitscan), num jogo com 300 monstros na tela, e quase nenhuma carta de projétil vale para ele.
Objetivo: **bonito e divertido agora**, com as duas specs mudando de verdade o jeito de jogar (como Druid, Paladin,
Barbarian). Balanceamento fino fica para depois do teste.

## Metas, não-metas, anti-metas

- **Meta:** as cartas de projétil que já existem (Prisma Estilhaçado, Ricochete, Núcleo de Gravidade, Amuleto
  Perfura-Vento, Olho do Predador, Magnetita, "+1 projétil" etc.) funcionam no Gunslinger, **sem itens exclusivos**.
- **Meta:** Deadeye e Hellfire jogam diferente (longe/linha vs. perto/fogo).
- **Não-meta:** arte nova. Mesmos sprites e animações (Attack_Start → Attack_Shoot em loop → Attack_End).
- **Anti-meta:** spec que só troca número (as duas "quase iguais"). Herói que precisa de carta exclusiva para
  ser viável.

## Abordagens consideradas

1. **Manter hitscan e compensar** (perfuração, ricochete próprio, cartas exclusivas) — fiel, mas exige cartas
   próprias e não casa com as de projétil.
2. **Balas viram projéteis pequenos e muito rápidos** (quase instantâneos) que, ao acertar, soltam o efeito no
   chão que o hitscan solta hoje — **ESCOLHIDA** (usuário juntou 1 e 2: aparência de tiro instantâneo, regras de
   projétil). Todas as cartas de projétil passam a valer.
3. Uma spec hitscan e outra projétil — descartada: só metade das cartas valeria para uma delas.

"+1 projétil" no Hellfire (que atira um leque):
- A) +1 balinha no leque — descartada (pouco ganho).
- **B) +1 leque inteiro (o leque é disparado mais uma vez na rajada) — ESCOLHIDA pelo usuário.** "Se ficar
  roubado a gente balanceia depois."

## As duas specs (decididas pelo usuário)

Tags: **Deadeye = `Projectile`**; **Hellfire = `Projectile | Dot`** (tiram a tag `Hitscan` da tabela da Etapa 4).

### Deadeye — rifle (longe, poucos tiros, fortes)
- **Primário:** 1 bala por repetição da rajada (`shotCount`), alcance maior, dano base. A bala **atravessa** monstros
  (perfuração inicial: 3 monstros — chamada minha). +1 projétil = +1 bala na rajada.
- **Crítico como identidade:** +10% de chance de crítico própria da spec (chamada minha).
- **Shift:** **tiro carregado** único, grande, que atravessa tudo em linha reta (sem limite de perfuração), dano 3x
  (chamada minha) + o recuo de hoje.
- **Ultimate:** a de hoje (tiros que sempre acertam o monstro mais próximo), todos **críticos**.

### Hellfire — escopeta de fogo (perto, muitas balinhas, queima)
- **Primário:** cada repetição da rajada dispara um **leque de 5 balinhas** (abertura ~40°, chamada minha). O leque
  inteiro soma **1,5x** o dano de uma bala do Deadeye (cada balinha = 0,3x). **Recarga +50%** e **alcance pela
  metade** em relação ao Deadeye. +1 projétil = **+1 leque inteiro** (opção B).
- Cada balinha aplica **Fogo (DOT)**; o efeito de impacto no chão vira uma **pocinha de fogo** curta (2 s, chamada
  minha) que queima quem pisa.
- **Shift:** o de hoje (rajada de pelotas + recuo), com Fogo.
- **Ultimate:** o clone gira atirando **leques de fogo em volta** (8 direções por volta, chamada minha).
- **Auto Play:** raio de ataque menor (acompanha o alcance pela metade).

## O que construir (checklist de 7 partes)

1. **Projétil + dano pelo caminho certo:** bala = projétil do pool (`HeroProjectilePool`, mesmo esquema do
   `HeroProjectile`), pequeno e muito rápido; no acerto chama `HeroDamage.Direct(alvo, dano, Primary/Shift/Ultimate,
   from: cloneSource)` com `BeginPrimaryAttack` no disparo, e solta o `impactVfxPrefab` no ponto. O raycast
   (`FireHitscanShot`) sai. Cartas de projétil se ligam pela tag `Projectile` (conferir como Ranger/Cleric
   aplicam Prisma/Ricochete/Gravidade/Perfura-Vento nos próprios projéteis e repetir).
2. **Especializações:** `gunslinger_deadeye` (slot 0) e `gunslinger_hellfire` (slot 1), catálogo, textos EN/PT-BR,
   `ApplySpecialization`. Botão do Gunslinger ativo no Main_Menu.
3. **Cartas** (`Assets/Settings/Cards/Upgrades/Gunslinger/`):
   - Primário: +1 Projétil, −Recarga, +Velocidade da bala, +Alcance.
   - Shift: −Recarga, +Recuo; Deadeye: +Dano do tiro carregado; Hellfire: +Balas da rajada.
   - Ultimate: +Tiros (5 → 8 → 12), −Custo de Energia (2 cartas iguais, uma com o ícone de cada spec, texto padrão
     "-{0} Ultimate Energy Cost" / "-{0} de Custo de Energia da Ultimate").
   - Só Deadeye: +Monstros atravessados. Só Hellfire: +Duração da pocinha de fogo.
   - Megas do Badlands: 6, `badlands_gunslinger_{deadeye,hellfire}_{primary,shift,ultimate}`: +50% dano no
     primário, −40% recarga no Shift, +50% dano na Ultimate.
4. **Loja permanente:** a loja do Gunslinger **já foi montada pelo usuário** no Main_Menu (15 comuns +
   `Multishoot_Button`). Falta ligar o `Multishoot_Button` a um `PermanentStat` novo (no FIM do enum, 5 níveis,
   preços {50,100,300,500,1000} como o Paladin): +1 projétil por nível (no Hellfire, +1 leque). O Main_Menu tem
   edições do usuário não commitadas — mexer só com backup + `git diff`.
5. **Sons provisórios:** tiro, tiro carregado, leque, pocinha de fogo (arquivos não usados de `Assets/Sound`).
6. **Polimento visual** (`2026-12-05-pendencias-polimento-outros-herois.md`, seção Gunslinger): clarão curto no cano;
   `FireLight` fraca na pocinha do Hellfire.
7. **Teste em jogo** pelo Main_Menu nos 5 mapas × 2 specs.

Mais:
- **Auto Play:** Deadeye mira no monstro com mais monstros atrás em linha (aproveita a perfuração); Hellfire usa raio
  menor. Shift automático com 3+ monstros perto (o recuo tira o herói do meio).
- **Ultimate por clone:** clone parado faz a Ultimate e o herói continua andando (regra geral; não é exceção).
  Conferir `CompanionSummoner` + clone próprio no prefab (lição do Cleric).
- **Passiva:** 2x loot nas duas specs, sem mudança.
- **Andar atacando:** o primário já anda (`primaryWalkAllowed`); conferir que Shift seta `isAttacking` (lição do
  Paladin: senão o ataque automático corta o Shift pelo Any State).
- **História** (`hero.Gunslinger.story`): conferir se fala de hitscan/rajada e ajustar EN/PT-BR.

## Restrições

- Regras puras em `Assets/Scripts/Core/Heroes/GunslingerRules.cs` (dano por balinha, ângulos do leque, alcance e
  recarga por spec, alvo do Auto Play do Deadeye) com testes EditMode (TDD).
- Assets pela API do Unity; prefab/cena só com backup + `git diff` ("Save de prefab apaga edição do usuário").
- Valores redondos. Estáticos zerados entre Plays. `testAlwaysOfferCards` vazio antes de merge/push/build.
- Não mexer no comportamento dos heróis prontos. Não commitar `Icons.png`(.meta), `ChakraPetch*.asset`,
  `RunSettings.asset` (só fim de linha), `Rogue.prefab`, specs do Cleric/Paladin alteradas pelo usuário, nem os
  prefabs de monstros com ajustes de barra do usuário.
- CSV de tradução: linha existente que muda = troca cirúrgica em bytes ANTES do `L10nSpreadsheet.Export()`.

## Chamadas minhas (ajustar no teste)

Perfuração inicial do Deadeye 3; +10% crítico no Deadeye; tiro carregado 3x; leque de 5 balinhas em ~40°; pocinha
de fogo 2 s; Ultimate do Hellfire em 8 direções por volta; velocidade da bala bem alta (quase instantânea, mas
visível por 1–2 quadros); ícones das cartas novas copiados de cartas parecidas (o usuário troca à mão).

## Fica para o construtor

Como o projétil escolhe o efeito de impacto (reaproveitar `impactVfxPrefab`); onde a pocinha de fogo vive (seguir
`FlameTrailPatch`); números exatos de recarga/alcance a partir dos valores atuais do prefab.
