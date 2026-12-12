# Sons que faltam — levantamento de 2026-12-09

Situação hoje: os **67 sons** do `SoundLibrary` têm áudio, as **8 músicas** (menu, run 1/2, noite, boss, Divine God,
vitória, derrota) e os **2 ambientes** (dia/noite) também. O que falta é som para o que foi feito **depois** do
sistema de som (2026-12-02) e para alguns pontos que ficaram de fora desde o começo.

Como ler: cada linha tem o **evento**, o que toca **hoje**, o **som que eu aconselho** e o **nome da entrada** que eu
criaria no `SoundLibrary` (você só arrasta o arquivo). Tudo curto (0,1–1 s) salvo onde diz "loop".
Prioridade: **A** = coisa nova e muito visível (fazer antes da próxima build), **B** = melhora bastante, **C** = capricho.

---

## 1. Tutor (novo)

| Prio | Evento | Hoje | Som aconselhado | Entrada |
|---|---|---|---|---|
| A | Popup do tutor abre | nada | "puf" de papel/pergaminho abrindo ou um sino curto de taverna | `TutorOpen` |
| A | Texto sendo digitado | nada | **loop** de "tec-tec" / murmúrio de voz estilo RPG (1–2 s que emende sem corte). Toca só enquanto digita e corta na hora no toque que completa | `TutorType` |
| B | Popup fecha | nada | o mesmo do abrir, mais grave/curto | `TutorClose` |
| — | Sim / Não | clique genérico da interface | já está bom (UiConfirm / UiCancel) | — |

## 2. Pets (novo)

| Prio | Evento | Hoje | Som aconselhado | Entrada |
|---|---|---|---|---|
| A | Fênix ataca | nada | bater de asas + chiado de fogo | `PetPhoenixAttack` |
| A | Urso morde/ataca | nada | rosnado curto + mordida | `PetBearAttack` |
| B | Elemental de Sangue ataca | nada | "splash" líquido grosso | `PetBloodAttack` (herói fora da alpha) |
| A | Fênix aparece (invocação do Mage) | nada | "fwoosh" de chama acendendo + pio | `PetPhoenixSummon` |
| — | Urso aparece | assobio do Ranger | já está bom | — |
| B | Pet some (herói morreu) | nada | "puf" de fumaça | `PetVanish` |
| B | Pet teleporta de volta (longe demais) | nada | mesmo "puf" de fumaça, mais baixo | `PetVanish` |
| B | Vínculo Vital cura o herói (a cada 10 golpes) | som de cura genérico | já serve; se quiser próprio: sino suave | — |
| C | Fúria Compartilhada liga (Ultimate) | nada | rugido curto dos pets | `PetFury` |

Obs.: com a carta Matilha podem existir até 4 pets — o ataque precisa de limite de vozes (eu deixaria no máximo 2 ao mesmo tempo).

## 3. Mapas-desafio (novo)

| Prio | Evento | Hoje | Som aconselhado | Entrada |
|---|---|---|---|---|
| A | Ashlands: carta começa a cair do céu | nada | assobio descendente (whoosh agudo → grave) | `SkyCardFall` |
| A | Ashlands: carta toca o chão | nada | "thud" leve + brilho mágico | `SkyCardLand` |
| — | Ashlands: herói pega a carta | abrir baú | serve, mas um brilho próprio é melhor | `SkyCardPick` (C) |
| B | Ashlands: monstro pega a carta e vira mini boss | som de mini boss aparecendo | já está bom | — |
| A | Meteoro: aviso (círculo vermelho/sombra) | nada | zumbido grave crescendo / fogo assobiando | `MeteorFall` |
| A | Meteoro: impacto | explosão da bola de fogo do Mage | impacto de pedra + fogo, mais pesado que a bola de fogo | `MeteorImpact` |
| B | Random: mapa sorteado aparece ("Random: Badlands") | nada | roleta parando + "ding" | `MapReveal` |
| C | Badlands/Dreadwood: escolha de carta do começo | o mesmo da tela de cartas | já está bom | — |

## 4. Eventos do The Void (novo — 19 eventos)

Em vez de 19 sons, aconselho **3 "anúncios"** que tocam junto com o nome do evento na tela, pelo tipo do evento:

| Prio | Evento | Hoje | Som aconselhado | Entrada |
|---|---|---|---|---|
| A | Anúncio de evento **bom** — 10: Freeze, Clear, Ultimate Charged, Magnet, Sky Chest, Fury, Free Shift, Double Gold, Feast, Shrink | depende (alguns têm Frost/Ultimate/Stat Item, a maioria nada) | acorde mágico subindo, brilhante | `VoidEventGood` |
| A | Anúncio de evento **ruim** — 7: Double Boss, Swift, Giants, No Healing, Promotion, Regeneration, Meteor Shower | nada | acorde grave/dissonante, "tum" de tambor | `VoidEventBad` |
| A | Anúncio de evento **curinga** — 2: Teleport, Roulette | teleporte do Mage / escolher carta | glitch/estática do vazio | `VoidEventWild` |
| — | Contagem 5..1 antes do evento | tique do relógio do boss | já está bom | — |
| C | Fim de evento com duração (ex.: 15 s acabando) | nada | "whoosh" reverso curto | `VoidEventEnd` |

Os sons específicos que já tocam (Frost no Congelar, Ultimate no Ultimate cheia etc.) continuam tocando depois do anúncio.

## 5. Telas e interface

| Prio | Evento | Hoje | Som aconselhado | Entrada |
|---|---|---|---|---|
| A | Tela de especialização abre | nada | igual ao "cartas abrem", mas mais solene | `SpecOpen` |
| A | Especialização escolhida | clique genérico | "golpe" de confirmação épico (espada/selo) | `SpecPick` |
| B | Passar o mouse numa carta | nada (a entrada `CardHover` existe mas **nunca é tocada**) | "fsst" de papel bem baixo | `CardHover` (já existe, só ligar) |
| B | Resumo da run (contagem de tempo/bosses/gold) | só a música de vitória/derrota | "tic" por número subindo + "ding" final | `SummaryTick` |
| C | Tela de loading | nada | — (silêncio é aceitável) | — |

## 6. Monstros e bosses (de fora desde o começo)

Hoje os monstros só têm som ao **tomar dano** e ao **morrer** (genéricos), e os bosses só ao **nascer** e **morrer**.
Nenhum ataque de monstro ou boss faz som.

| Prio | Evento | Som aconselhado | Entrada |
|---|---|---|---|
| B | Monstro corpo a corpo ataca | "swish" curto e baixo (com limite de vozes, a horda é grande) | `EnemySwing` |
| B | Monstro atira projétil (arqueiro, caster) | "pew" mágico/flecha baixo | `EnemyShoot` |
| B | Projétil de monstro acerta o herói | já coberto pelo "herói machucado" | — |
| B | Ataque especial de boss (Dragão, Lich, Dark Channeler, Serpente, Rato Rei, Xamã Orc, Ancient Danger Leader, Divine God) | um "carregar" grave antes do golpe + o golpe; pode começar com 1 par genérico para todos | `BossCharge`, `BossSlam` |
| C | Um som próprio por boss | depois, se quiser identidade | `Boss<Nome>…` |
| C | Mãe Slime se dividindo / Orc Rider soltando o goblin | "splorch" / grito | `SlimeSplit`, `OrcDrop` |

## 7. Estados no herói

| Prio | Evento | Hoje | Som aconselhado | Entrada |
|---|---|---|---|---|
| B | Herói atordoado (Stun do meteoro) | nada | "dóing" de pancada + passarinhos curtos | `HeroStun` |
| B | Herói preso na teia/gelo | nada | "estalo" de gelo / teia esticando | `HeroTrapped` |
| C | Herói pegando fogo / envenenado / sangrando | nada | chiado leve **só ao começar** (não em loop) | `HeroBurn`, `HeroPoison` |
| — | Proteção depois de pausa (herói pisca) | nada | — (silêncio é melhor) | — |

## 8. Cartas com efeito visual e sem som

Levantado no código (`HitCardEffects`, `HeroStateCardEffects`, `DotCardEffects`). Já têm som: Explosão de DoT, Raio de
Execução, Alma (kill), Espinhos, Vínculo Espiritual, Congelar (Frostbite), escudos, vida extra, cura.
Sem som próprio:

| Prio | Cartas | Som aconselhado | Entrada |
|---|---|---|---|
| B | Eco da Presa, Segundo Impacto (crítico), Overkill — **golpe extra** | eco metálico curto do golpe | `CardExtraHit` |
| B | Eco da Morte / Espalhar DoT — **DoT pula pra outro monstro** | "fsss" de veneno/fogo se espalhando | `DotSpread` |
| B | Adrenalina, Última Resistência, Fortaleza em Movimento, Ímpeto Implacável — **estado ligou** | "power up" curto (sino + respiração) — 1 som para todos | `CardBuffOn` |
| C | Febre Crítica (acumula), Quebra-Multidão, Cicatrizes de Batalha (acumula) | "tic" baixo por acúmulo | `CardStack` |
| C | Halo de Brasas (Cinder Halo) | brasa estalando bem baixo ao acertar | `CinderHalo` |
| — | Chamado de Meteoros (item) | usa o meteoro | coberto pelo `MeteorFall`/`MeteorImpact` |

## 9. Capricho (C)

| Evento | Som aconselhado | Entrada |
|---|---|---|
| Passos do herói | 2–4 variações por chão (grama/areia/pedra), bem baixo | `Footstep` |
| Ambiente por mapa (hoje 1 dia + 1 noite para todos) | Badlands: vento seco; Dreadwood: floresta sinistra; Ashlands: fogo/brasas; The Void: zumbido/vazio | `AmbienceBadlands`… (loop) |
| Música por mapa | só se quiser — hoje run1/run2 servem para todos | — |
| Virada dia → noite | "sino"/uivo curto além da troca de música | `NightFalls` |

## 10. Depois da alpha

Os 7 heróis desligados (Druida, Rogue, Clérigo, Paladino, Gunslinger, Assassino, Blood Mage) não têm **nenhum** som de
ataque/habilidade/ultimate. Cada um vai precisar de ~4–5 (ataque, impacto, Shift, Ultimate, extra), como o
Barbarian/Ranger/Mage têm hoje.

---

## Resumo do que eu faria antes da próxima build (prioridade A, 14 sons)

`TutorOpen`, `TutorType`, `PetPhoenixAttack`, `PetBearAttack`, `PetPhoenixSummon`, `SkyCardFall`, `SkyCardLand`,
`MeteorFall`, `MeteorImpact`, `VoidEventGood`, `VoidEventBad`, `VoidEventWild`, `SpecOpen`, `SpecPick`
— mais `MapReveal`, `CardHover` (só ligar) e `TutorClose` se der tempo.

**Feito (2026-12-09):** as 16 entradas acima já existem no `SoundLibrary` com som **provisório** (cópia de um som
existente) e já tocam no jogo — é só trocar o arquivo de áudio em cada entrada. `CardHover` também já toca ao passar o
mouse nas cartas.

**Revisão dos provisórios (2026-12-09):** em vez de cópia de outro som do jogo, cada entrada agora usa um arquivo
próprio, escolhido da biblioteca `Assets/Sound` (nenhum repete som que já toca em outro lugar). Com variantes, o jogo
sorteia entre elas.

| Entrada | Arquivo(s) | Por quê |
|---|---|---|
| `TutorOpen` | `ogg/quest_accept_01/02` | "nova missão" — combina com o líder da guild |
| `TutorType` | `16bit/Text-Type` (loop) | tique de digitação de RPG |
| `TutorClose` | `ogg/ui_menu_close_01/02` | fechar de menu, curto |
| `PetPhoenixAttack` | `ogg/magic_fire_hit_01/02` | golpe de fogo |
| `PetBearAttack` | `16bit/Heavy-Punch` (3) | pancada pesada |
| `PetPhoenixSummon` | `16bit/Warm-Bloom` (3) | chama "florescendo" |
| `SkyCardFall` | `16bit/Falling-Motion-Burst` (3) | algo caindo do céu |
| `SkyCardLand` | `16bit/Quest-Marker-Ping` (3) | "tem coisa ali pra pegar" |
| `MeteorFall` | `16bit/Incoming-Pulse` (3) | aviso de perigo chegando |
| `MeteorImpact` | `16bit/Heavy-Boom` (3) | impacto mais pesado que as explosões do jogo |
| `VoidEventGood` | `16bit/Bright-Ascent` (3) | acorde subindo |
| `VoidEventBad` | `16bit/Low-Minor-Chord-Drop` (3) | acorde menor descendo |
| `VoidEventWild` | `16bit/Phase-Leap` (3) | salto de fase/estranho |
| `SpecOpen` | `16bit/Area-Discovered` (3) | descoberta |
| `SpecPick` | `ogg/talent_unlock_01` | desbloquear talento |
| `MapReveal` | `16bit/Map-Found` (3) | mapa encontrado |

**Lista B feita (2026-12-09)** — 11 entradas novas, ligadas no código, com provisório próprio da biblioteca:

| Entrada | Quando toca | Arquivo(s) |
|---|---|---|
| `EnemySwing` | golpe corpo a corpo de monstro comum (no frame do golpe; mordida do Rato/Aranha também) | `ogg/sword_swing_01–04` (baixo, máx. 3 ao mesmo tempo) |
| `EnemyShoot` | monstro comum atira/conjura (arqueiro, caster, Slug crescida, teia, arremesso) | `16bit/Magic-Bolt` (3) |
| `BossCharge` | boss começa um ataque (inclusive Lich, Xamã, Rato Rei, Aranha) | `ogg/magic_charge_01/02` |
| `BossSlam` | golpe/disparo de boss | `16bit/Heavy-Thump` (3) |
| `HeroStun` | herói atordoado (meteoro) — só ao começar | `16bit/Dry-Knock` (3) |
| `HeroTrapped` | herói preso na teia/gelo — só ao começar | `16bit/Trap-Trigger` (3) |
| `CardExtraHit` | golpe extra: Eco da Presa, Segundo Impacto, Overkill | `16bit/Counter-Hit` (3) |
| `DotSpread` | DoT pula pra outro monstro (1x por espalhada) | `ogg/magic_whoosh_01/02` |
| `CardBuffOn` | Adrenalina, Última Resistência, Fortaleza em Movimento, Ímpeto Implacável ligam | `16bit/Armor-Upgrade` (3), no máx. 1 por segundo |
| `PetVanish` | pet teleporta de volta (longe demais) | `16bit/Soft-Air-Puff` (3) |
| `PetBloodAttack` | Elemental de Sangue (Blood Mage) ataca | `16bit/Rubber-Splat` (3) |

Ficaram de fora: `SummaryTick` (o resumo da run mostra os números de uma vez, não tem contagem subindo para tocar
"tic"; se um dia tiver, entra) e o `PetVanish` na morte do herói (na morte o jogo silencia tudo menos o som da morte).

## Druid (ativação, 2026-12-09) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `DruidVine` | vinhas saem do chão (1x por ataque, só se nasceu alguma) | `16bit/Wood-Chip` (3) |
| `DruidClaw` | garrada do urso (no frame do golpe) | `16bit/Sword-Slash` (3) |
| `DruidOwl` | vira Coruja e volta | `16bit/Fast-Whoosh` |
| `DruidRoar` | Rugido (Shift do Feral) | `16bit/Low-Rumble` (não tem rosnado na biblioteca) |
| `DruidHeadbutt` | Cabeçada acerta | `16bit/Kick-Impact` (3) |
| `DruidLeaves` | Folhas venenosas na tela (Ultimate da Floresta) | `ogg/magic_curse_01–03` |
| `DruidTransform` | vira urso / volta a humano | `16bit/Spell-Spiral` |

## Rogue (ativação, 2026-12-10) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `RoguePulse` | o pulso liga (primário do Bloodletter, Ultimate do Bombardier, pulso do clone) | `16bit/Arcane-Pulse` (3) |
| `RogueBombThrow` | arremesso (1x por clique, mesmo com o leque de bombas) | `ogg/arrow_whoosh_01–02` |
| `RogueBombExplode` | cada bomba explode (filhas e estilhaços também; limite de 3 vozes) | `16bit/Bitcrushed-Boom` (3) |
| `RogueRoll` | Cambalhota (Shift) | `16bit/Dash-Start` (3) |

## Cleric (ativação, 2026-12-11) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `ClericBoltCast` | lança o Raio Sagrado (1x por disparo, mesmo com vários projéteis; clone também) | `16bit/Prism-Bell` (3) |
| `ClericBoltHit` | cada Raio Sagrado acerta um monstro | `16bit/Light-Punch` (3) |
| `ClericPrayer` | a Oração (Ultimate) dispara (1 voz, intervalo de 0,5 s) | `16bit/Distant-Choir` (3) |
| `ClericHealWave` | cada uma das 4 ondas da Reza (Shift) | `ogg/magic_heal_01–03` |

## Paladin (ativação, 2026-12-11) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `PaladinHammerThrow` | arremessa o(s) martelo(s) (1x por arremesso) | `16bit/Fast-Whoosh-variant2–3` |
| `PaladinHammerImpact` | cada martelo explode | `16bit/Heavy-Landing-Texture` (3) |
| `PaladinShieldBash` | o golpe de escudo (Shift) acerta em volta | `ogg/shield_bash_01–02` |
| `PaladinBlades` | as espadas giratórias (Ultimate) surgem | `ogg/sword_draw_01–02` |
| `PaladinBubbleUp` | a bolha da Divine Aegis surge | `16bit/Shield-Ring` (3) |
| `PaladinBubbleBreak` | a bolha quebra | `16bit/Glass-Shield` (3) |

## Gunslinger (ativação, 2026-12-11) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `GunslingerShot` | tiro do Deadeye (primário e cada tiro da Ultimate; 1x por tiro, clone também) | `16bit/Bright-Crack` (3) |
| `GunslingerChargedShot` | o Tiro Carregado do Deadeye (Shift) | `16bit/Charge-Shot` (3) |
| `GunslingerFan` | cada leque do Hellfire (primário, Shift e cada tiro da Ultimate; 1x por leque, não por balinha) | `16bit/Wide-Blast` (3) |
| `GunslingerFirePatch` | pocinha de fogo nasce no chão (2 vozes, intervalo de 0,15 s) | `16bit/Dry-Firecracker` (3) |

## Assassin (ativação, 2026-12-12) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `AssassinThrust` | estocada do Executor (1x por leva de lâminas) | `16bit/Side-Zip` (3) |
| `AssassinExecute` | execução (monstro com pouca vida morre na hora) | `16bit/K-O-Impact` (3) |
| `AssassinBackstab` | Golpe pelas Costas do Executor (Shift) | `16bit/Parry` (3) |
| `AssassinShadowSpawn` | nasce uma sombra da Sombra (volume baixo, intervalo de 0,15 s) | `16bit/Specter-Rise` (3) |
| `AssassinShadowExplode` | sombra explosiva estoura | `16bit/Vacuum-Collapse` (3) |

## Blood Mage (ativação, 2026-12-12) — provisórios

| Som | Quando toca | Arquivo (biblioteca) |
|---|---|---|
| `BloodBolt` | disparo do ataque básico (1x por leva de projéteis) | `16bit/Ion-Needle` (3) |
| `BloodCost` | Sacrifício paga vida pelo disparo (no máximo 1x a cada 0,15 s) | `16bit/Curse-Applied` (3) |
| `BloodDrain` | começa o Shift (dreno) nas duas especializações | `16bit/Dark-Ritual` (3) |
| `BloodOrbArrive` | orbe de sangue chega no herói e cura (várias juntas = intervalo de 0,1 s) | `16bit/Heart-Pickup` (3) |
| `BloodSummon` | nasce um Elemental temporário do Invocador (Shift, Ultimate, mega) | `16bit/Minor-Ritual` (3) |
