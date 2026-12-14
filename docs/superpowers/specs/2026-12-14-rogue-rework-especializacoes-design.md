# Rogue — rework das especializações (Dançarino de Lâminas "bumerangue e shurikens" × Bombardeiro "100% bombas")

Data: 2026-12-14. Conversa com o usuário, depois dos reworks do Ranger, Mage e Druid. Decisões do usuário: o **pulso
some 100%** ("muito feio a animação das shurikens girando e dando dano com o trigger"); a spec de sangramento vira
**Dançarino de Lâminas** (EN **Blade Dancer**), de **projétil**, não mais DoT: ataque = **bumerangue** que vai reto e
volta, Ultimate = **várias shurikens teleguiadas** no estilo do projétil do Cleric; o **Bombardeiro** fica 100% bombas:
ataque igual, Ultimate = **bomba gigante arremessada**, Shift = **mini bombas dos lados da trajetória** (nem atrás nem
na frente). Arte e ícones são do usuário. Os números são propostas minhas (marcados 🔢), recalibrados com o robô depois
da revisão dos heróis.

## Por quê

- O primário do Bloodletter (e a Ultimate do Bombardeiro) é o pulso: área girando em volta do Rogue, dano por trigger
  10×/s. É feio e é o motivo de o Rogue estar "extremamente terrível".
- O veneno do Bloodletter é o formato fraco antigo (50% do golpe por 3 s) — sai junto com o DoT.
- O Bombardeiro mistura bomba (primário) com pulso (Ultimate); a identidade não fecha.

## Objetivos

- **Dançarino de Lâminas** = lâminas que voam e voltam: bumerangue no primário, chuva de shurikens teleguiadas na
  Ultimate, Cambalhota que combina com o bumerangue (ele volta para onde o Rogue **está**).
- **Bombardeiro** = tudo explode: bomba em leque (primário), bomba gigante (Ultimate), mini bombas na Cambalhota.

## Fora do escopo

- Ids internos das specs (`rogue_bloodletter`, `rogue_bombardier`) **não mudam** — só o nome que aparece.
- Cambalhota do Dançarino: continua como está.
- Primário do Bombardeiro (bomba em leque, `RogueRules.FanAngles`, `BombCount`): continua como está.
- Números finais (balanceamento com o robô).
- Perks antigos em `Assets/Settings/Perks/Rogue/` (sistema antigo).

## Não pode acontecer

- Sobrar qualquer pedaço do pulso em jogo (área girando, cartas `rogue_pulse_*` oferecidas, textos falando em pulso).
- O bumerangue ficar perdido no mapa: se o Rogue morrer, trocar de spec ou a run acabar, ele some; se demorar demais
  para voltar, some também.
- Um monstro levar vários golpes do mesmo bumerangue na mesma passada (só 1 na ida e 1 na volta).
- Mini bombas caírem atrás ou na frente da Cambalhota (só dos lados).
- Mexer no comportamento ou no balanceamento do Cleric ao reaproveitar o projétil dele.
- Commitar edições do usuário: `Rogue.prefab` tem 1 linha removida por ele (não commitada) e os clipes
  `Clone_RogueBloodletter/*.anim` estão sendo editados por ele.

## Abordagem escolhida

**A) Reaproveitar o que existe.** Bumerangue e shurikens = **um script novo pequeno do Rogue** (`RogueBlade`, modos
bumerangue / teleguiada / estilhaço) — atualizado em 2026-12-14: como as shurikens agora **voltam ao clone**, o
`ClericProjectile` (que some no impacto e usa o modelo de reserva de dano do Cleric) deixou de servir; adaptá-lo
arriscaria o Cleric. O teleguiado reaproveita as regras de espalhar alvos da `Volley` (Ranger). Bomba gigante,
bombinhas e mini bombas = a bomba que já existe (`RogueBomb`) com tamanho/alcance diferentes.

Descartadas:
- **B) Projétil genérico com "modos"** (reto/volta/teleguiado): reescreveria o teleguiado do Cleric, que já funciona e
  já foi balanceado — risco no Cleric sem ganho agora.
- **C) Bumerangue como projétil comum que inverte a direção:** a volta iria para onde o Rogue **estava**, matando a
  combinação "lança, rola, ele vem atrás".

## Arte (do usuário)

- `Assets/Sprites/Heros/Rogue/Attack/Boomerang.png` — 4 quadros 16×16 (`Boomerang_0..3`), animação de giro.
- `Assets/Sprites/Heros/Rogue/Attack/Shuriken_projectile.png` — 4 quadros 7×7 (`Shuriken_projectile_0..3`), giro.
- Os 4 quadros de cada um são **uma animação** (giro em loop); o projétil não rotaciona pela direção.
- Ícones em `Assets/Sprites/UI/UI_On_Game/Heros_Skills/Rogue/`:

  | Spec | Ataque | Ultimate | Shift |
  |---|---|---|---|
  | Dançarino de Lâminas | `Attack_BladeDance.png` | `Ult_BladeDance.png` | `Shift.png` |
  | Bombardeiro | `Attack_Bombardier.png` | `Ult_Bombardier.png` | `Shift.png` |

  `Attack_BladeDance`/`Attack_Bombardier` são os antigos `Attack.png`/`Ult.png` renomeados (mesmo guid — o ícone das
  specs no seletor continua apontando para eles). O truque de hoje (Bombardeiro troca o ícone do ataque com o da
  Ultimate) sai: cada spec mostra o seu par.
- Animação do corpo (2026-12-14, pedido do usuário; clipes já criados e commitados):
  - Os antigos `attack_start`/`attack_end` (+ `walk_`) do pulso viraram `ult_blade_start/end_*` e
    `walk_ult_blade_start/end_*` em `Assets/Animation/Heros/Rogue/BladeDance/` (mesmo guid).
  - **Bumerangue (herói):** `attack_boomerang_start_*` = start **sem os 2 últimos quadros** (6) e
    `attack_boomerang_end_*` = end **sem o 1º quadro** (4); idem `walk_boomerang_start/end_*`. Eventos no último
    quadro: start → `AnimationAttackStartEndEvent`, end → `AnimationAttackEndEvent` (nomes podem mudar no código).
  - **Clone** (`Clone_RogueBloodletter/`): `ult_blade_start_*` (8, evento `AnimationCloneUltimateEvent`),
    `ult_blade_end_*` (5, `AnimationAttackEndEvent`), `attack_boomerang_start_*` (6, `AnimationAttackHitEvent`),
    `attack_boomerang_end_*` (4, `AnimationAttackEndEvent`). Falta ligar no controller do clone.
  - **Bombardeiro:** nada muda — `ult_*`/`walk_ult_*` (arremesso da bomba) servem para o ataque e a Ultimate.

## Dançarino de Lâminas — bumerangue e shurikens

- **Nome:** EN "Blade Dancer", pt-BR "Dançarino de Lâminas". Etiquetas: `Projectile|UltProjectile` (2050), sem `Dot`.
- **Sem veneno:** `ApplyBloodletterPoison` sai.
- **Primário — bumerangue:** toca `boomerang_start`; o bumerangue sai no fim dele e o Rogue fica livre (anda/para,
  como no pulso de hoje). Quando o **último** bumerangue volta, toca `boomerang_end` e o ataque fecha (cooldown começa
  aí). Se voltar durante a Cambalhota, o end espera ela acabar (como o `attackEndPending` de hoje). Vai reto na direção da mira até o alcance **8** 🔢, para e volta **perseguindo a posição
  atual do Rogue**; some ao chegar nele. Atravessa todo mundo; cada monstro leva no máximo **1 golpe na ida e 1 na
  volta**, cada golpe = **100%** 🔢 do dano do primário. Velocidade **10** 🔢. Vida máxima **4 s** 🔢 (rede de
  segurança). Cartas de projétil = **mais bumerangues em leque** (mesmo `FanAngles` das bombas). Tamanho do sprite e do
  colisor sobem com as cartas de área.
- **Ultimate — chuva de shurikens:** solta **8** 🔢 shurikens teleguiadas (projétil do Cleric), cada uma num monstro
  **diferente** quando dá, prioridade **boss > mini boss > mais perto**. Dano por shuriken **150%** 🔢 do dano da
  Ultimate. Feita pelo **clone** (regra de hoje: Ultimate por clone, exceto Bombardeiro; usuário confirmou
  2026-12-14): o clone toca `ult_blade_start` e solta as shurikens no fim dele; cada shuriken acerta **3** 🔢 monstros
  em sequência (teleguiada, um diferente por vez) e **volta para o clone que a soltou**; quando todas voltam, o clone
  toca `ult_blade_end` e some. O clone do Dançarino também lança bumerangue no ataque (`attack_boomerang_start/end`).
- **Cambalhota:** igual a hoje.
- **Loja "Explosivos":** continua dando **+10% de tamanho por nível**, agora no bumerangue (antes no pulso).

## Bombardeiro — 100% bombas

- Etiquetas: continua `Projectile` (2). Ultimate feita pelo próprio Rogue (sem clone), como hoje.
- **Primário:** igual a hoje (bomba em leque, cresce com cartas de projétil e com a loja "Explosivos").
- **Ultimate — bomba gigante:** arremessada pelo Rogue no ponto mirado (mesmo arremesso e mira automática de hoje,
  `TryAutoBombAim`). Tamanho **4×** 🔢 (o tamanho da bomba da Ultimate do Bloodletter de hoje), dano **4×** do dano da
  Ultimate (o `bombDamageMultiplier` de hoje). Ao explodir, **se estilhaça em 6** 🔢 bombinhas em círculo (mecânica da
  carta Estilhaçada), cada uma **100%** 🔢 do dano da Ultimate, raio normal.
- **Shift — Cambalhota com mini bombas:** durante o rolamento, solta **3 pares** 🔢 de mini bombas espaçados ao longo
  da trajetória; em cada par, uma à **esquerda** e uma à **direita** da direção do rolamento, a **1,5** 🔢 de distância
  da linha. Pavio **0,5 s** 🔢, raio **1,5** 🔢, dano **100%** 🔢 do primário. O empurrão da Cambalhota passa a jogar os
  monstros **para os lados** (perpendicular à trajetória, para o lado em que o monstro já está), na direção das bombas.

## Cartas

| Spec | Carta | Efeito | Origem |
|---|---|---|---|
| Dançarino | Bumerangue Largo | +15% tamanho, 10 níveis | `rogue_pulse_area` reaproveitada |
| Dançarino | Bumerangue Rápido | -15% cooldown, 4 níveis | `rogue_pulse_cooldown` reaproveitada |
| Dançarino | Longo Alcance | +10% alcance, 10 níveis | `rogue_pulse_duration` reaproveitada |
| Dançarino | Gume Afiado | dano do primário ×1,2/nível, 5 níveis | nova |
| Dançarino | Mais Shurikens | +2 shurikens/nível, 4 níveis (8 → 16) 🔢 | nova (Ult) |
| Dançarino | Lâmina Ricocheteante | +1 monstro por shuriken/nível, 3 níveis (3 → 6) 🔢 | nova (Ult) |
| Dançarino | Shurikens Afiadas | dano da Ultimate ×1,2/nível, 5 níveis | `rogue_pulse_ult_damage` reaproveitada |
| Dançarino | Chuva Rápida | -15% cooldown da Ultimate, 4 níveis | `rogue_pulse_ult_cooldown` reaproveitada |
| Bombardeiro | (primário) | igual a hoje | `rogue_bomb_area/cooldown/projectiles` |
| Bombardeiro | Bomba Gigante | área, cooldown e velocidade do arremesso | `rogue_bomb_ult_*` passam para o Bombardeiro |
| Bombardeiro | Mais Estilhaços | +2 bombinhas/nível, 3 níveis (6 → 12) 🔢 | nova (Ult) |
| Bombardeiro | Rastro Explosivo | +1 par de mini bombas/nível, 3 níveis (3 → 6) 🔢 | nova (Shift) |
| Ambas | Cambalhota | igual a hoje | `rogue_shift_*` |

- `rogue_pulse_ult_duration` **sai** (não há mais duração de Ultimate).
- Cartas reaproveitadas ganham título/descrição novos; o arquivo pode manter o id (cartas não vão para o save).
- **Cartas das Badlands** (`badlands_rogue_*`): títulos e textos falam em pulso/veneno — reescrever para bumerangue,
  shurikens, bomba gigante e mini bombas; o efeito (+50% dano, -40% cooldown etc.) fica.
- Valores redondos; ícones das cartas novas = os ícones de habilidade novos.

## Auto Play

- Bumerangue: mira no maior grupo ao alcance (`BestClusterIndex`), senão no mais perto.
- Shurikens: mesma regra de "quero a Ultimate" de hoje (multidão ou boss perto).
- Bomba gigante: mira automática de hoje.
- Cambalhota: regra de fuga de hoje (as mini bombas saem de graça).

## Textos (EN + pt-BR)

- Spec Dançarino: EN "Blade Dancer" / pt-BR "Dançarino de Lâminas"; descrição nova das duas specs; nomes e tooltips das
  habilidades (`DescribeSkill`). O usuário revisa o pt-BR na planilha `Traducao/textos-ptbr.csv`.

## Para quem for construir decidir

- Como o bumerangue guarda "já acertou na ida/na volta" (dois conjuntos por bumerangue).
- Se o clipe de giro vira Animator de 1 estado ou um ciclador de sprite simples (o que o jogo já usa para projéteis).
- Escala visual do bumerangue e da shuriken ao lado do Rogue (conferir por screenshot em preview scene).
- O que fazer com o filho `RoguePulseArea` no prefab e o script dele (remover; a edição do prefab exige backup e
  `git diff` antes/depois por causa da linha do usuário).
- `RogueRules.EnergyMultiplier` (4× no Bloodletter por causa do DoT): manter até o robô medir.
