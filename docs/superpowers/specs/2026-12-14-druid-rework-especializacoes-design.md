# Druid — rework das especializações (Primal Fury "tanque de impacto" × Verdant Grace "veneno e fungos")

Data: 2026-12-14. Conversa com o usuário, depois dos reworks do Ranger e do Mage. Diferente dos dois, o Druid **já**
tem specs com jogo próprio (urso corpo a corpo × humano com vinhas). O que falta é afiar a identidade de cada uma e
passar o veneno para o formato novo. Decisões do usuário: **o urso perde o veneno** (sem ficar fraco), **a Cabeçada
puxa os monstros para o centro do impacto** (área muito maior e puxão muito mais forte que o Rugido, com
atordoamento), e **a Coruja solta fungos** (arte dele, já fatiada) que caçam monstros e espalham veneno. Os números são
propostas minhas (marcados 🔢), recalibrados com o robô depois da revisão dos heróis.

## Por quê

- O veneno do Druid ainda é o formato fraco (50% do golpe por segundo, 3–4 s): o golpe mata antes de o veneno contar.
- O urso envenena com todo golpe, mas a spec dele não tem a etiqueta `Dot`: nunca recebe as cartas gerais de DoT. O
  veneno fica no meio do caminho e embaralha a identidade (tanque × veneno).
- A Coruja é o único Shift do jogo que não faz nada contra os monstros.
- O Druid não tem carta própria de dano do primário (os heróis de referência têm), e "mais cartas de tanque para o
  Feral" está pendente desde 2026-12-10.

## Objetivos

- **Primal Fury** = tanque de impacto: bate forte, puxa e segura os monstros, aguenta. Sem veneno.
- **Verdant Grace** = veneno e cura: golpe fraco, veneno forte (passada de DoT) e a Coruja que solta fungos.
- O urso **não pode ficar mais fraco** do que hoje: o veneno que sai vira dano na hora.

## Fora do escopo

- Ids internos das specs (`druid_primal_fury`, `druid_verdant_grace`) **não mudam**.
- Rugido do urso, Folhas (exceto o veneno), forma do urso e da coruja: continuam como estão.
- Números finais (balanceamento com o robô).
- Etiquetas das specs: continuam `Tank|Size|Melee` (656) e `Dot|Heal|Prefab` (1089).

## Não pode acontecer

- O urso ficar sem dano: tirar o veneno sem compensar.
- Boss ou mini boss serem puxados pela Cabeçada (mesma regra do Rugido e do Abismo).
- Fungos acumularem sem fim e derrubarem o FPS (há teto de vivos e tempo máximo de vida).
- Fungo receber cartas de pet ou contar como pet (o usuário pediu: sem etiqueta Pet).
- Fungo ficar parado para sempre sem alvo.

## Abordagem escolhida

Fungos num **script próprio e leve** (`DruidFungus`), não no sistema de pets: só pular até o alvo, atacar e contar 3,
com animações só `e`/`w`. Controller dos 4 clipes montado por script de Editor (molde do `RangerWolfPetBuilder`). O
`PetController` foi descartado: é feito para 4 direções diagonais, hitbox de ataque e cartas de pet, e mexer nele arrisca
a Fênix e o urso. A puxada da Cabeçada reaproveita `HeroStateCardEffects.PullAround` (a mesma do Rugido).

## Primal Fury — tanque de impacto

- **Sem veneno:** a garra e a Cabeçada não envenenam mais (`ApplyFeralPoison` sai do urso).
- **Compensação:** garra e Cabeçada **+50%** 🔢 de dano direto.
- **Cabeçada puxa:** no impacto (onde o urso para), puxa os monstros comuns de um raio de **12** 🔢 (o dobro do Rugido)
  até o centro, em **0,2 s** 🔢 (o Rugido leva 0,3 s), e atordoa. Atordoamento **2 s** 🔢 (o Rugido atordoa 1 s; a
  Cabeçada já atordoava 2 s, então continua "um pouco mais" que o Shift). Boss e mini boss: sem puxão, atordoamento
  pela metade (regra de hoje). A rachadura no chão continua.
- **Cartas novas:**
  - **Garras Afiadas** — dano da garra ×1,2 por nível, 5 níveis (= ×2,5), como os outros heróis.
  - **Couro Grosso** (tanque) — +10% de redução de dano por nível, 3 níveis (10% → 30%) 🔢.

## Verdant Grace — veneno e fungos

- **Vinhas (passada de DoT):** golpe **40%** 🔢 do de hoje e veneno de **100%** 🔢 do dano do Druid por segundo, por
  **4 s** 🔢 (hoje 50%/3 s).
- **Folhas (Ultimate):** o veneno passa para o mesmo formato forte (100%/s, 4 s) 🔢.
- **Coruja + fungos:** enquanto a Coruja voa, solta **1 fungo a cada 0,5 s** 🔢 no ponto onde está; no máximo **8 vivos**
  🔢 (o mais velho some quando nasce um além do teto).
  - Arte do usuário em `Assets/Sprites/Heros/Druid/Shift/Fungus/` (PPU 8, já fatiada): `Idle` (20 quadros por linha),
    `Jump` (6), `Attack` (9) — **1ª linha = `e`, 2ª linha = `w`** — e `Die` (11, uma direção só).
  - **Caça:** procura o monstro vivo mais perto num raio de **8** 🔢, preferindo quem **não** está envenenado (espalhar);
    vai até ele **pulando** (`jump_e`/`jump_w` pelo lado do alvo).
  - **Ataque:** perto o bastante, toca `attack_e` (monstro à direita) ou `attack_w` (à esquerda) e o veneno entra **na
    hora**, sem hitbox (o mesmo veneno forte das vinhas).
  - Depois de envenenar **3 monstros**, toca o `die` e some.
  - Sem alvo: fica no `idle`. Vida máxima **10 s** 🔢: passou disso, toca o `die` e some.
  - Sem etiqueta Pet e sem cartas de pet; não toma dano (monstros não atacam fungo).
- **Carta nova:** **Esporos** (Verdant) — +1 monstro envenenado por fungo antes de morrer, 3 níveis (3 → 6) 🔢.

## Cartas

- Cartas de veneno do urso que só fazem sentido com veneno: quem constrói confere (hoje não há carta do Feral com
  `Dot`, então nada deve mudar).
- Novas: **Garras Afiadas** e **Couro Grosso** (só Primal Fury, etiqueta `Melee`), **Esporos** (só Verdant, etiqueta
  `Dot`). Valores redondos, por nível; ícones provisórios dos ícones de habilidade do Druid.
- Loja: o Druid já tem a carta "Natureza" (`DruidRules`: vinha a mais na Floresta, tamanho no Feral). Nada novo.

## Textos (EN + pt-BR)

- Descrição das 2 specs e das habilidades mudadas: garra (sem veneno), Cabeçada (puxa), vinhas e Folhas (veneno forte),
  Coruja (fungos). O usuário revisa o pt-BR na planilha `Traducao/textos-ptbr.csv`.
- Tooltips por spec no `DescribeSkill`.

## Para quem for construir decidir

- Velocidade e altura do pulo do fungo (o pulo é visual; o movimento pode ser linear enquanto o `jump` toca).
- Distância de ataque do fungo e o tamanho (conferir por screenshot em preview scene ao lado do Druid).
- Como o fungo lê "envenenado" (`StatusEffectController.IsEffectActive(Poison)`).
- Fungos somem ao trocar de spec, na morte do Druid e no fim da run.
- Onde guardar a redução de dano do Couro Grosso (há redução do Rugido; somar sem passar de um teto sensato).
