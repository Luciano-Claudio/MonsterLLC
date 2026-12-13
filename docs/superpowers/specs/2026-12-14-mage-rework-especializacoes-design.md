# Mage — rework das especializações (Immolation "a queima estoura" × Phoenix Pact "a Fênix é o dano")

Data: 2026-12-14. Conversa com o usuário: depois do Ranger, seguir para o Mage. Ele escolheu a **Fênix como dano
principal** no Pacto, aprovou a Combustão da Immolation, a chama que orbita e a Revoada, e decidiu o Shift do
Pacto: as Fênix **somem** quando o Mage teleporta e **reaparecem com o clipe `summon` delas, cada uma explodindo**.
Na Immolation, o fim do Shift também tem explosões. Visual das explosões: **a explosão da bola de fogo do Mage nas
duas specs**. Os números são propostas minhas (marcados 🔢) e serão recalibrados com o robô depois da revisão dos
heróis.

## Por quê

Hoje as duas specs usam o mesmo kit (lança-chamas, teleporte, bola de fogo). A Immolation só faz tudo queimar; o
Pacto só põe uma Fênix ajudante do lado (e a queima fica só na Ultimate). É o mesmo problema que o Ranger tinha: um
efeito passivo, não um jeito de jogar. Além disso a queima é fraca (50% do dano do Mage por segundo, 3 s): o golpe
já mata o monstro comum antes de a queima contar. O Mage entra na **passada de DoT**: golpe mais fraco, queima
mais forte, e um Shift que transforma a queima em dano.

## Objetivos

- **Immolation** vive da queima: espalha fogo, e o Shift **detona** a queima de quem está perto.
- **Phoenix Pact** vive das Fênix: elas são o dano principal, o Shift vira um "bombardeio" de Fênix renascendo e
  a Ultimate chama mais Fênix.
- Cada spec tem o próprio Shift (o mesmo teleporte, com fim diferente); o Pacto tem também a própria Ultimate.
- As duas usam a explosão da bola de fogo do Mage (`Ultimate/Projectile/Explosion`) em tamanhos diferentes.

## Fora do escopo

- Ids internos das specs (`mage_immolation`, `mage_phoenix_pact`) **não mudam** (save e referências).
- Números finais de dano (fase de balanceamento, robô `bot-runs.cs`).
- Arte nova: tudo reaproveita clipes que já existem.
- Os outros heróis de DoT (Hellfire, Bloodletter, Druid, Cleric, Blood Mage Sacrifício): cada um na sua revisão.

## Não pode acontecer

- O dano da chama do Mage virar "por segundo": continua **por animação** (3 pedaços), fogo a 16 fps casado com o
  corpo.
- O Shift do Pacto não fazer nada quando não há Fênix viva (começo da run ou todas sumidas).
- Fênix ficar invisível/parada para sempre se o teleporte for interrompido (morte, troca de spec, fim de run).
- O Pacto aplicar queima no primário (a queima é identidade da Immolation; no Pacto só a explosão do Shift e a
  Ultimate não queimam — ver abaixo).
- Chamas orbitando acumularem sem teto e derrubarem o FPS (há teto).

## Abordagem escolhida

As duas specs mantêm o **teleporte** como Shift (mesmas animações `teleport_start`/`teleport_end` e o projétil de
viagem), e o que muda é o **que acontece na chegada**. Peças reaproveitadas: explosão da bola de fogo do Mage,
clipe `summon` da Fênix (`Passiva/Phoenix/summon`), clipe `summonpet` do Mage (Ultimate por clone, no molde da
Matilha do Ranger: `clonePrefabFeral` no `CompanionSummoner` + `PetSummoner.SpawnTemporary` com prefab), efeito de
chamas orbitando (clipe Fire dos status, raio 2–9, ±3 rad/s — o usuário amou), `LightFlashPool` (cor `Fire`).

Descartadas para o visual das explosões: a bomba do Rogue (é a cara do Rogue) e o misto com `Vfx_DotExplosion`
(o usuário escolheu a bola de fogo nas duas). Descartado para o Pacto: o Mage continuar dano principal com a Fênix
de ajudante (o usuário escolheu a Fênix como dano principal, para as specs ficarem realmente diferentes).

## Immolation — "a queima estoura"

- **Primário (passada de DoT):** o lança-chamas causa **40%** 🔢 do dano direto de hoje (continua por animação, 3
  pedaços) e aplica uma queima de **100%** 🔢 do dano do Mage por segundo (hoje 50%) por **4 s** 🔢 (hoje 3 s). A
  queima não acumula pilhas (diferente do Crimson): aplicar de novo renova a duração.
- **Shift — Combustão:** o teleporte de sempre. Na chegada:
  - Todo monstro **queimando** num raio de **4** 🔢 em volta do ponto de chegada leva **na hora** o dano que ainda
    faltava da queima (dps × segundos restantes) **×1,5** 🔢, e a queima dele acaba.
  - Cada monstro detonado mostra a **explosão da bola de fogo, pequena** 🔢, e um clarão `Fire`.
  - O fogo **se espalha**: cada detonação acende queima nova nos monstros sem queima num raio de **1,5** 🔢 dela
    (esses não são detonados nesta Combustão — sem reação em cadeia).
  - Sem nenhum monstro queimando no raio, o teleporte funciona normal (gasta a recarga, é um teleporte).
- **Passiva — Brasas:** monstro que **morre queimando** solta **1 chama** que orbita o Mage por **5 s** 🔢 (o efeito
  de chamas orbitando). Cada chama acende queima nos monstros que toca. Teto de **8** 🔢 chamas ao mesmo tempo
  (a nova além do teto renova a mais velha).
- **Ultimate:** bola de fogo por clone, igual a hoje (explode e deixa rastro de fogo); o rastro aplica a queima
  nova.
- **Etiquetas:** `Dot | UltProjectile` (como hoje).

## Phoenix Pact — "a Fênix é o dano"

- **Primário:** o lança-chamas causa **50%** 🔢 do dano direto de hoje e **não queima**. As Fênix passam a bater
  **250%** 🔢 do dano do Mage (hoje 100%, `heroDamageShare`). Continua **1 Fênix** fixa no começo.
- **Shift — Renascer:** o teleporte de sempre, e as Fênix vão junto:
  - Quando o Mage começa o teleporte, **todas as Fênix fixas somem** (sem animação de morte; apagam com um puf de
    fumaça do `HeroActionFx.Cloud`).
  - Na chegada, cada Fênix **reaparece em volta do Mage** (espalhadas em círculo, raio ~1,5 🔢) tocando o clipe
    **`summon`** dela, e no meio do summon **explode**: explosão da bola de fogo **média** 🔢, raio **2** 🔢, dano
    **300%** 🔢 do dano da Fênix (cartas de pet valem). A explosão **não queima**.
  - Sem Fênix viva (ainda não chamada): o Shift **chama a Fênix na hora** na chegada, com a mesma explosão.
  - Teleporte interrompido (morte, troca de spec, fim da run): as Fênix voltam na hora, sem explosão.
- **Ultimate — Revoada** (substitui a bola de fogo nesta spec): o clone toca o **`summonpet`** do Mage e **2 Fênix
  temporárias** 🔢 surgem (cada uma com o clipe `summon` e uma explosão média de chegada). Duram **10 s** 🔢, caçam
  na tela inteira e batem como as fixas. Mesmo molde da Matilha do Beastmaster (pets temporários somem ao trocar de
  spec).
- **Etiquetas:** `Pet` (sai `UltProjectile`, porque a Ultimate não solta mais projétil; não tem `Dot`).

## Cartas

**Gerais do Mage (as 2 specs):** `mage_primary_area`, `mage_primary_cooldown`, `mage_primary_duration`,
`mage_shift_anim_speed`, `mage_shift_cooldown`, `mage_ultimate_cooldown`, `mage_ultimate_anim_speed`.

**Só Immolation:** `mage_ultimate_area` (área da bola de fogo; passa a exigir `Dot`).

**Só Phoenix Pact** (etiqueta `Pet`): `mage_pet_attack_speed`, `mage_pet_cooldown`, `mage_pet_size` (como hoje).

**Novas:**
- **Dano Primário do Mage** (as 2 specs): ×1,2 por nível, 5 níveis (= ×2,5), igual ao Ranger, Gunslinger e
  Assassin (o Mage ainda não tem).
- **Combustão Voraz** (Immolation): +50% no multiplicador da detonação por nível, 3 níveis (×1,5 → ×3).
- **Brasas Vivas** (Immolation): +4 chamas no teto por nível, 3 níveis (8 → 20).
- **Ninho de Fênix** (Pacto): +1 Fênix fixa por nível, 2 níveis (1 → 3).
- **Revoada Maior** (Pacto): +1 Fênix na Revoada por nível, 3 níveis (2 → 5).

Valores redondos, por nível. Ícones provisórios, reaproveitando os ícones das habilidades do Mage.

## Loja

O Mage **já tem** carta única: `perm_flame_area` (área da chama). Continua valendo nas 2 specs; nada novo na loja.

## O que sai

- A queima em "tudo" da Immolation de hoje vira a regra nova (primário + rastro da Ultimate + Brasas).
- No Pacto, a queima na Ultimate some junto com a bola de fogo (a Revoada não queima).
- Perks antigos ligados à Fênix e ao teleporte (`MagePerkIds`: Segunda Fênix, Fênix Vingativa, Chama Residual,
  Renascimento…): quem constrói confere se ainda há algo vivo usando cada um e não quebra os que estiverem vivos.

## Textos (EN + pt-BR)

- Descrições das 2 specs e os 3 nomes de habilidade de cada uma reescritos (Immolation: Flamethrower / Combustão /
  Fireball; Pacto: Flamethrower / Renascer / Revoada).
- Tooltips por spec no `DescribeSkill`, como no Ranger. Ícones próprios do Shift e da Ultimate do Pacto pelo
  `ActionIconOverrideChanged` (o usuário escolhe os sprites no Inspector).
- Cartas novas no padrão das outras; o usuário revisa o pt-BR na planilha `Traducao/textos-ptbr.csv`.

## Para quem for construir decidir

- Como "esconder" a Fênix durante o teleporte sem quebrar a IA dela (desligar renderer + IA vs. desativar o objeto)
  e como garantir que ela volta em qualquer interrupção.
- O momento exato da explosão dentro do clipe `summon` (evento no meio do clipe ou tempo fixo).
- Como ler os "segundos restantes" e o dps da queima de cada monstro no `StatusEffectController` para a Combustão.
- O tamanho das explosões e do clarão (conferir por screenshot em preview scene).
- O clone da Revoada: `summonpet` é 1 clipe sem direção, usar o mesmo clipe nas 4 direções
  (`Clone_MagePhoenixPact`, no molde do `Clone_RangerBeastmaster`), com o evento que solta as Fênix no meio.
- As chamas das Brasas: componente próprio de dano por contato (o efeito de chamas orbitando original não tem
  collider).
