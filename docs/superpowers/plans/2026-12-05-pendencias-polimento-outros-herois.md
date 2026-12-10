# Pendências do polimento visual para os outros 7 heróis

Data: 2026-12-05. Origem: as 7 etapas do roteiro `docs/superpowers/specs/2026-12-05-polimento-visual-design.md`,
feitas só para os 3 heróis da alpha (Barbarian, Ranger, Mage).

Heróis que faltam: **Assassin, Blood Mage, Cleric, Druid, Gunslinger, Paladin, Rogue**.

Este documento serve para planejar o polimento de cada um quando ele voltar a ficar ativo. Para cada etapa, há
duas listas:
- **Já vale para qualquer herói:** o que funciona sem mexer em nada;
- **Falta por herói:** o que foi ligado à mão nos 3 heróis da alpha.

---

## Etapa 1 — Sombras em elipse

**Já vale para qualquer herói:**
- Os 10 heróis e os 3 summons com corpo (Phoenix, Bear e Blood Elemental) já têm a `Shadow` com `BlobShadow` no
  prefab.

**Falta por herói:**
- Nada no corpo.
- **Conferir:** projéteis grandes que andam rente ao chão, como o martelo do Paladin e a bomba do Rogue. Eles
  ficariam melhores com sombra, mas hoje nenhum projétil tem. Se entrar, usar `Tools/Sombras/Aplicar` como
  precedente.

## Etapa 2 — Luz + pós

**Já vale para qualquer herói:**
- Pós por mapa, ciclo de luz, luz guardiã e lava.
- Clarões das cartas de DoT e de adrenalina (`DotCardEffects`, `HeroStateCardEffects`).

**Falta por herói** (precedente: `MageFireball` com `FireLight.Attach` e `LightFlashPool.Flash`):

| Herói | O que deveria brilhar (proposta) |
|---|---|
| Rogue | A explosão da bomba **já tem** clarão (`RogueBomb`). Falta só a luzinha do pavio no voo, se fizer sentido. |
| Gunslinger | Clarão curto no cano a cada tiro e no impacto (`impactVfxPrefab`). |
| Paladin | Martelo com luz quente fraca no voo; clarão `HotWhite` no impacto. |
| Cleric | Projétil com luz clara; clarão suave nas curas. |
| Blood Mage | Luz vermelha fraca no projétil, na onda de choque e no Blood Orb. Usar Multiply suave, nunca Additive forte (ver a memória da tocha do Goblin). |
| Druid | Luz verde fraca na rachadura do chão e nas vinhas. |
| Assassin | Nada, por ser um herói "das sombras". No máximo, o lampejo do dash. |

## Etapa 3 — Noite

**Já vale para qualquer herói:** fogos, vagalumes e raios de luz são do mapa.

**Falta por herói:** nada.

## Etapa 4 — Partículas de ação + rastros

**Já vale para qualquer herói:**
- Poeira nos pés ao andar (`HeroActionFx`, pela velocidade real).
- Faíscas no acerto: ficam no `EnemyController.TakeDamage`, então valem para todo dano.

**Falta por herói:**
- **Fantasma no deslocamento:** hoje é só do Barbarian (`HeroActionFx`, `if (hero is Barbarian) TickShift`).
  - O Assassin tem dash (`AssassinDashProjectile`, o herói fica invisível). Vale um rastro do projétil do dash, ou
    um fantasma na saída e na chegada.
  - Generalizar o `TickShift` para uma lista de heróis, ou para um bool no herói (`HasDashGhost`), em vez de mais um
    `is`.
- **Nuvem de poeira (`HeroActionFx.Cloud`):** hoje sai no teleporte do Mage (saída e chegada) e no começo do Shift
  do Barbarian. Candidatos:
  - saída e chegada do dash do Assassin;
  - rachadura do Druid;
  - pouso do martelo do Paladin.
- **Rastro nos projéteis (`PixelTrail`):** hoje está em `HeroProjectile` (flecha), `MageFireball` e
  `MageTeleportProjectile`. Faltam:

  | Projétil | Cor sugerida |
  |---|---|
  | `AssassinDashProjectile` / `AssassinThousandBladesProjectile` | cinza-azulado |
  | `BloodMageProjectile` | vermelho-sangue, com gravidade leve (pinga) |
  | `ClericProjectile` | branco-dourado |
  | `PaladinHammer` | dourado |
  | `RogueBomb` | fagulha do pavio (laranja, gravidade positiva) |
  | Gunslinger | o tiro é instantâneo (impacto direto): talvez só um risco de 1 quadro, não rastro |

## Etapa 5 — Suco do combate

**Já vale para qualquer herói:**
- Herói piscando vermelho ao tomar dano (`HeroController.TriggerDamageFlash`).
- Vinheta de vida baixa.
- Onda e coluna de luz no level-up (`LevelUpFx`, criado pelo `HeroActionFx`).
- Manchas no chão, chegada de boss, gelo azulado e brilho/rastro do loot.

**Falta por herói** (o mais importante desta lista):
- **Hit stop (tranco):** só dispara por `HeroDamage.OnDirectHit`. Hoje só passam pelo `HeroDamage.Direct`:
  - Barbarian;
  - Mage (incluindo `MageAttackHitbox` e `MageFireball`);
  - Ranger (`HeroProjectile`, `RangerArrow`, `RangerKnife`).
- **Os outros 7 heróis não chamam `HeroDamage.Direct`.** Ao ligar cada um:
  - migrar o dano direto dele para `HeroDamage.Direct`, marcando `ability` certo (Primary, Secondary ou
    Ultimate). Isso também é exigido pela ligação das cartas e perks; ver a memória "Hero perk wiring status";
  - o "1º acerto da Ultimate" depende do `ability == Ultimate`. Ultimate com vários projéteis (martelos do
    Paladin, Thousand Blades do Assassin) já está coberta pela janela de 1 s do `HeroActionFx`.

## Etapa 6 — Ambiente vivo

**Já vale para qualquer herói:**
- Pegadas, empurrão da vegetação (camada `Player`) e corvos/morcegos fugindo.

**Falta por herói:**
- **Conferir:** se o herói tem `Collider2D` na camada `Player`. Sem isso, a vegetação não dobra quando ele passa.
- **Summons** (Phoenix, Bear, Blood Elemental, vinhas do Druid): hoje não empurram a vegetação nem espantam bando.
  - Se quiser, incluir a camada deles no `PlantPushSystem` (`moverMask`).
  - Para os bandos, considerar o pet como "herói perto" no `AmbientLife`.
- **Pegadas:** seguem só o herói. Herói que fica invisível (Assassin no dash) talvez **não** deva deixar pegada
  enquanto invisível.

## Etapa 7 — Contorno e aura

**Já vale para qualquer herói:** aura de boss e mini boss.

**Falta por herói:** nada. O contorno no herói e no pet foi testado e **rejeitado pelo usuário** (2026-12-05):
não propor de novo.

---

## Checklist rápido ao ativar um herói

1. `HeroDamage.Direct` em todo dano direto, com o `ability` certo, para ter hit stop.
2. Luz nos golpes que brilham (`FireLight` / `LightFlashPool`), sempre fraca e Multiply quando for luz carregada.
3. `PixelTrail` nos projéteis do herói.
4. Nuvem (`HeroActionFx.Cloud`) e/ou fantasma nos deslocamentos especiais.
5. Conferir o collider na camada `Player` (vegetação) e decidir sobre pegadas em estados invisíveis.
6. Testar pelo Main_Menu nos 5 mapas.

## Tags das especializações (cartas)

Ao criar as especializações de cada herói, conferir as tags que as cartas pedem (`SpecTag`).

- **`UltProjectile`** (2026-12-10) — Ultimate que solta projétil. É ela que libera os itens **Ultimate em Leque** e
  **Ultimate Estilhaçada**. Hoje: Barbarian, Ranger e Mage (todas as especializações).
  - **Rogue:** a Ultimate é a bomba (`RogueBomb`), então entra. **Detalhe pendente (usuário, 2026-12-10):** a
    especialização **Bombardeiro** vai trocar a Ultimate pelo ataque primário. Decidir com o usuário, na hora de criar o
    Rogue, se a bomba (agora no primário) e a nova Ultimate dessa especialização continuam com a tag, e ligar
    Leque/Estilhaçada no lançador certo (`SetShatter` + `UltimateCardRules.FanOffsets`).
  - **Gunslinger:** a Ultimate é uma sequência de tiros hitscan (sem projétil voando), então **não** entra — a não ser
    que a Ultimate dele mude.
  - Assassin (forma sombria), Blood Mage (anel de choque), Cleric (Oração em área) e Paladin (espadas orbitando):
    **não** entram pela Ultimate atual (conferido em 2026-12-10). Rever se alguma Ultimate mudar.
