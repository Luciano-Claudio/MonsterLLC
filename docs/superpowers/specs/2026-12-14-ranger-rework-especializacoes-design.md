# Ranger — rework das especializações (Crimson Arrow "acumula e explode" × Beastmaster "comandante")

Data: 2026-12-14. Conversa com o usuário: ele escolheu começar a revisão dos heróis pelo Ranger, aprovou a direção
das duas specs, a Sangria com o orb de sangue do Blood Mage, o assobio no Shift **e** na Ultimate do Beastmaster e
as cores por spec. Os números são propostas minhas (marcados 🔢) e serão recalibrados na fase de balanceamento,
que agora vem **depois** da revisão dos heróis.

## Por quê

Hoje as duas specs jogam igual: flechas em V, Camuflagem no Shift e Knife Spin na Ultimate. A diferença é um
efeito passivo que roda sozinho (sangramento em toda flecha × um urso do lado). O padrão dos heróis "perfeitos"
(Gunslinger, Assassin, Blood Mage) é outro: cada spec tem mecânica própria, cartas que mudam o jeito de jogar e uma
Ultimate que importa. No Gunslinger, por exemplo, cada spec tem o próprio Shift.

Além disso, o DoT do jogo é fraco demais: é % do golpe (sangramento 50% do dano do Ranger/s) e o golpe já mata o
monstro comum, então o sangramento quase nunca conta. O Crimson Arrow estreia a **passada de DoT** que o usuário
pediu: golpe mais fraco, DoT mais forte e acumulável.

## Objetivos

- **Crimson Arrow** vive de sangramento: espalha, acumula pilhas e **estoura** tudo com o Shift, que também cura.
- **Beastmaster** comanda os animais: a flecha marca o alvo, o urso executa, o assobio provoca e chama a matilha.
- Cada spec tem o próprio Shift; o Beastmaster tem também a própria Ultimate.
- Cada spec tem a sua cor: **Crimson = vermelho carmesim**; **Beastmaster = verde e âmbar** (natureza).
- O Ranger ganha o que os 3 heróis de referência têm e ele não: carta própria de dano do primário e carta única
  na loja.

## Fora do escopo

- As 3 megas do Badlands (`badlands_ranger_*`) continuam gerais.
- Ids internos das specs (`ranger_crimson_arrow`, `ranger_beastmaster`) **não mudam** (save e referências).
- Os números finais de dano (fase de balanceamento).
- Os outros heróis de DoT (Hellfire, Bloodletter, Druid, Cleric, Blood Mage Sacrifício): cada um na sua revisão.

## Não pode acontecer

- A Sangria travar o Ranger (sem animação de corpo, ele continua atirando).
- O Beastmaster ficar com qualquer sangramento: flecha, Ultimate ou carta de DoT.
- Boss ou mini boss serem provocados pelo urso (provocação só em monstro comum, como a Sombra do Assassin).
- O Shift do Beastmaster não fazer nada quando o urso está morto ou ainda não veio.
- Cura da Sangria em valor absoluto que cresça sem teto com o dano (cura é em % da vida, regra do jogo).

## Abordagem escolhida

Specs com Shift próprio (e Ultimate própria no Beastmaster), montadas quase só com arte e sistemas que já existem:
`BloodOrb` (Blood Mage), `HeroDecoys` com `commonsOnly` (Sombra do Assassin), clipe `summonpet` + som
`RangerSummon` (assobio de hoje), fantasmas do `HeroActionFx` (Rugido do Druid), `LightFlashPool`, piscada "Heal"
do `StatusEffectController.FlashStatus` (Shift do Cleric) e o sistema de rastros da etapa 4. A única montagem nova
é o **lobo como pet**, a partir dos clipes do Wolf do bestiário, no molde do `Bear.controller`.

Descartadas: manter a Camuflagem em uma das specs (ela trava o herói num jogo de horda e não combina com nenhuma
das duas identidades novas); Ultimate do Beastmaster continuar Knife Spin (o usuário preferiu o assobio).

## Crimson Arrow — "acumula e explode"

- **Flechas:** continuam em V (cartas de projétil somam flechas). Cada flecha **atravessa 2 monstros** 🔢 e fica
  carmesim com rastro vermelho.
- **Golpe e sangramento (passada de DoT):** golpe com **40%** 🔢 do dano de hoje; sangramento de **100% do golpe
  novo por segundo, por 4 s** 🔢. **Acumula até 5 pilhas** 🔢 por monstro sem carta nenhuma (cada flecha soma 1
  pilha; a pilha nova renova a duração). Monstro com 5 pilhas **pulsa vermelho** ("pronto para estourar").
- **Shift — Sangria** (substitui a Camuflagem): instantânea, sem animação de corpo, recarga **8 s** 🔢.
  - Estoura o sangramento de **todos os monstros na tela**: o dano que ainda faltava sai na hora
    (dps × segundos restantes × pilhas) e o sangramento acaba.
  - Cada monstro estourado: clarão vermelho no lugar e **1 orb de sangue** (`BloodOrb`) que voa até o Ranger.
  - Cada orb cura **1% da vida máxima** 🔢, no máximo **20 orbs por Sangria** 🔢 (teto de 20%). Ao chegar, o
    Ranger pisca "Heal".
  - Sem nenhum monstro sangrando: a Sangria não gasta a recarga.
- **Ultimate:** Knife Spin, igual a hoje (por clone). As facas aplicam o sangramento novo (somam pilhas).
- **Etiquetas:** `Dot | Projectile | UltProjectile` (hoje é só `Projectile | UltProjectile`; o `Dot` entra para
  o Crimson receber as cartas gerais de DoT).

## Beastmaster — "comandante"

- **Flechas:** em V, sem sangramento. A flecha **marca** o monstro atingido por **5 s** 🔢: ele fica com **tom
  âmbar** (sem ícone novo). O urso persegue o marcado com prioridade e causa **+50%** 🔢 de dano nele. Só 1 marca
  viva por vez: a flecha nova troca a marca.
- **Shift — Rugido** (substitui a Camuflagem): o Ranger toca o **assobio** (`summonpet`, som `RangerSummon`).
  - O urso **provoca os monstros comuns** num raio de **5** 🔢 por **4 s** 🔢 (registrado em `HeroDecoys` como
    `commonsOnly`). Pets não têm vida (o urso nunca toma dano), então a provocação é só ganho; o -50% de dano
    proposto antes caiu (2026-12-14, achado ao planejar).
  - Visual: fantasmas do sprite saindo do urso, clarão **laranja** pequeno no chão e o urso em tom âmbar enquanto
    a provocação dura.
  - Urso ainda não chamado (começo da run): o assobio **chama o urso na hora** (e a provocação começa quando ele chega).
  - Recarga **10 s** 🔢.
- **Ultimate — Matilha** (substitui o Knife Spin nesta spec): o mesmo assobio, "grande", pelo clone (como as
  outras Ultimates por clone; precedente: `clonePrefabFeral` do Druid e do Rogue no `CompanionSummoner`).
  - Clarão **verde** grande em volta do clone e **3 lobos** 🔢 surgem na fumaça do "puf" dos pets.
  - Os lobos duram **10 s** 🔢, caçam na tela inteira (IA nova de pets) e respeitam a marca da flecha.
  - Cada lobo bate **50%** 🔢 do dano do urso.
- **Etiquetas:** `Pet | Projectile` (sai `UltProjectile`, porque a Ultimate não solta mais projétil; não tem `Dot`).

## Cartas

**Gerais do Ranger (as 2 specs):** `ranger_primary_area`, `ranger_primary_cooldown`, `ranger_primary_projectiles`,
`ranger_shift_cooldown`, `ranger_ultimate_cooldown`, `ranger_ultimate_anim_speed`.

**Só Crimson Arrow** (etiqueta `Dot`): `ranger_ultimate_area` (área das facas).

**Só Beastmaster** (etiqueta `Pet`): `ranger_pet_attack_speed`, `ranger_pet_cooldown`, `ranger_pet_size` (como
hoje) e `ranger_shift_anim_speed` (o assobio; a Sangria não tem animação).

**Novas:**
- **Dano Primário do Ranger** (as 2 specs): ×1,2 por nível, 5 níveis (= ×2,5), igual ao Gunslinger e ao Assassin.
- **Hemorragia** (Crimson): +1 pilha máxima de sangramento por nível, 5 níveis (5 → 10).
- **Sangria Voraz** (Crimson): +1% de cura por orb, 3 níveis (1% → 4% por orb; o teto de 20 orbs continua).
- **Matilha Maior** (Beastmaster): +1 lobo por nível, 3 níveis (3 → 6).
- **Presa Marcada** (Beastmaster): +20% de dano do urso e dos lobos no alvo marcado, 5 níveis (+50% → +150%).

Valores redondos, por nível. Ícones provisórios, reaproveitando os ícones das habilidades do Ranger.

## Loja

O Ranger **já tem** carta única: o **Multishot** (`perm_multishot`, +1 flecha por nível, teto 5), que só existe no
catálogo dele — mesmo molde de `perm_gunslinger_bullets`. A "Aljava" proposta antes caiu (2026-12-14, achado ao
planejar): a âncora "3/3/3/3" do Ranger usa o Multishot.

## O que sai

- A Camuflagem como Shift das specs, e o que ficar sem uso dela no Ranger (modo Veterano, perks antigos de
  camuflagem). Quem constrói confere se ainda há algo vivo usando esse código antes de remover.
- O sangramento por chance nas flechas (`arrowBleedChancePercent`) vira a regra fixa do Crimson.

## Textos (EN + pt-BR)

- Descrições das 2 specs e os 3 nomes de habilidade de cada uma reescritos (Crimson: Crimson Arrow / Sangria /
  Knife Spin; Beastmaster: Arrow / Rugido / Matilha).
- Cartas novas e a melhoria da loja no padrão das outras.
- O usuário revisa o pt-BR na planilha `Traducao/textos-ptbr.csv`, como sempre.

## Para quem for construir decidir

- Como guardar e somar as pilhas por monstro (o `DotStackRules` já tem pilhas; hoje `DotModifiers.MaxStacks`
  é global e vale para todos os DoTs de herói — a pilha do Crimson precisa ser própria dele).
- Como o urso e os lobos priorizam o marcado dentro da IA de pets (tela inteira, alvo disputado fica com o mais
  perto).
- O tamanho exato dos clarões e o tom âmbar/vermelho (conferir por screenshot em preview scene).
- O pet lobo: prefab e controller no molde do urso, reaproveitando os clipes do Wolf monstro (buscar primeiro o
  precedente mais próximo no bestiário).
- O clone da Matilha: o `summonpet` é 1 clipe sem direção, e o `CloneAnimatorBuilder` monta Ultimates por direção —
  usar o mesmo clipe nas 4 direções do clone do Beastmaster (`Clone_RangerBeastmaster`), com o evento que solta os
  lobos no meio do assobio.
