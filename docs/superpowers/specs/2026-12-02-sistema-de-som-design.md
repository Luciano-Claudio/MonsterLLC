# Sistema de som — design (2026-12-02)

## Por quê

O jogo está mudo e o alpha para os amigos se aproxima (roadmap: som é a última etapa antes da alpha com 3 heróis).
O usuário separou as músicas em `Assets/Sound/Music` com regras claras. Também separou dois pacotes de efeitos e
ambiente (`Assets/Sound/16bit`, 382 sons com até 3 variações; `Assets/Sound/ogg`, 214 sons de RPG medieval) e pediu
que eu escolhesse o melhor som para cada lugar. O usuário se declarou leigo em som, então as escolhas técnicas
(volumes, filtros, limites) são minhas, documentadas aqui para ele poder trocar depois.

**Limitação honesta:** eu não ouço áudio. As escolhas vêm do nome do arquivo (descritivo nesses pacotes) e de medidas
de cada clipe feitas no Unity: duração, pico, RMS (volume médio), tempo de ataque, "brilho" (cruzamentos por zero) e
volume no início/fim (loop). O usuário ouve no jogo e troca o que não gostar — toda escolha fica num único asset.

## Objetivos / não objetivos

- Música com transições suaves (crossfade + filtro passa-baixa) seguindo as regras do usuário.
- Efeitos sonoros (SFX) e ambiente nos momentos de jogo, sem poluição numa horda de 300 monstros.
- Tudo trocável sem código: um asset `SoundLibrary` com cada som, volume e limites.
- **Não:** menu de opções com sliders de volume (fica para depois; os volumes por categoria já existem no asset).
- **Não:** os 7 heróis desligados (só Barbarian, Ranger, Mage).
- **Não:** passos (em jogo de horda viram ruído).

## Música (regras do usuário)

| Faixa | Quando toca |
|---|---|
| `Menu` | todo o Main Menu, inclusive loja permanente e seleção de herói |
| `Run1` / `Run2` | durante a run. Alternam: quando uma acaba, entra a outra (crossfade). Se a música da run for interrompida (noite, boss), ao voltar entra **a outra** (nunca a mesma de antes) |
| `Night` | enquanto for noite |
| `Boss` | enquanto houver um boss vivo |
| `Divine_God` | enquanto o Divine God estiver vivo |
| `Victory` / `Defeat` | ao vencer / perder a run (tocam uma vez) |

**Prioridade (minha proposta):** Victory/Defeat > Divine_God > Boss > Night > Run. Ex.: boss nascendo de noite toca
`Boss`; quando ele morre e ainda é noite, volta `Night`.
**Mini-boss não troca a música** (minha proposta: eles aparecem sozinhos e sem aviso, a troca ficaria constante).

**Transições (minha escolha técnica):**
- Crossfade entre duas fontes de áudio. A faixa que sai **abaixa o volume e fica abafada** (filtro passa-baixa de
  22 kHz até ~700 Hz); a que entra faz o caminho inverso. Isso soa como "a música indo embora", mais natural que só
  baixar o volume.
- Durações: 2,5 s normal; 1,5 s para Boss/Divine_God (mais urgente); 1 s para Victory/Defeat.
- Run1↔Run2: o crossfade começa 3 s antes do fim da faixa, para não ter silêncio.
- **Pausa** (menu de pausa, cartas, baú): a música fica abafada (~1200 Hz) e um pouco mais baixa; volta ao despausar.
  É o padrão de jogos do estilo e combina com o congelamento das animações já feito.
- Depois de Victory/Defeat: silêncio até voltar ao menu, onde volta `Menu`.
- Música em `Streaming` (não carrega a faixa inteira na memória).

## Ambiente

Uma fonte em loop, bem baixa, só durante a run: `ambience_forest` de dia e `ambience_wind` à noite (crossfade de 4 s).
Os loops do `16bit` são de ficção científica (`Reactor-Pulse`, `Deep-Engine-Room`, `Alien-Night`) e não combinam com o
mundo. No menu, só a música.

## Efeitos sonoros — estratégia

- **Ações dentro do mundo** (golpes, flechas, magia, moedas, baú, cliques): pacote `ogg`, som "real" de fantasia.
- **Eventos de jogo** (crítico, boss, alertas, vida baixa, recompensas): os melhores do `16bit`, mais "de jogo".
- **Horda:** sons que tocam dezenas de vezes por segundo (acerto e morte de monstro, gema) são **curtos** (< 0,4 s),
  têm **variações sorteadas**, **variação de tom** (±5%), **limite de vozes ao mesmo tempo** e **intervalo mínimo**.
  Ex.: o `enemy_death` do `ogg` dura 1,4 s, longo demais para isso — a morte comum usa o `Arcade-K-O` (0,3 s).
- **Volume:** os dois pacotes têm volumes diferentes (16bit ~5 dB mais alto). Cada som recebe um volume que iguala o
  RMS medido a um alvo por categoria, para nada "pular" no meio do jogo.
- Sons 2D (sem posição no espaço): a câmera é fixa no herói e tudo que importa está na tela.

## Escolhas de SFX

Formato: momento → som (variações). Prioridade ★★★ essencial, ★★ importante, ★ refinamento.

### Heróis
| Momento | Som | Por quê |
|---|---|---|
| Barbarian — golpe primário | `axe_swing_01/02` + `Throw-Slam` (impacto no chão) | golpe de machado que racha o chão: balanço + pancada grave (0,26 s) ★★★ |
| Barbarian — Shift (fúria) | `magic_buff_01..03` | buff de dano/velocidade ★★★ |
| Barbarian — Ultimate (salto) | `Boss-Explosion` na aterrissagem | impacto grave e curto (0,7 s) ★★★ |
| Ranger — tiro | `bow_shot_01..04` | 4 variações, ataque instantâneo ★★★ |
| Ranger — Shift (camuflagem) | `Secret-Shimmer` | brilho suave de "sumir" ★★★ |
| Ranger — Ultimate (8 facas) | `Sharp-Slice` | corte agudo ★★★ |
| Mage — chama (primário) | `magic_fire_cast_01..03` | fogo crepitando (1,1 s), 1 por ciclo ★★★ |
| Mage — Shift (teleporte) | `magic_teleport_01/02` | ★★★ |
| Mage — Ultimate (bola de fogo) | `Fireball` (lançar) + `magic_explosion_01/02` (explodir) | ★★★ |
| Flecha/faca acertando | `arrow_hit_01/02` | ★★ |
| Herói levando dano | `player_hurt_01..03` (no máx. 1 a cada 0,25 s) | grunhido curto (0,32 s) ★★★ |
| Escudo absorvendo dano | `Shield-Block` | ★★ |
| Vida baixa (< 25%) | `Low-Health-Pulse` repetindo | batimento (1,2 s) ★★ |
| Morte do herói | `player_death_01/02` | ★★★ |
| Ultimate carregada | `skill_ready_01` | ★★ |

### Monstros e bosses
| Momento | Som | Por quê |
|---|---|---|
| Monstro levando dano | `Enemy-Hit` (máx. 4 juntos) | o mais curto (0,1–0,17 s), não polui ★★★ |
| Crítico | `Critical-Hit` | ★★★ |
| Monstro morrendo | `Arcade-K-O` (máx. 4 juntos) | "pop" de nocaute grave e curto (0,3 s) ★★★ |
| Mini-boss aparecendo | `enemy_growl_01/02` | rugido grave ★★ |
| Mini-boss morrendo | `enemy_death_large_01/02` | ★★ |
| Mímico se revelando | `Monster-Alert` | ★★ |
| Aviso "faltam 5 s" do boss | `Danger-Warning` | alarme curto (0,4 s) ★★★ |
| Boss nascendo | `Boss-Appears` | ★★★ |
| Boss morrendo | `Boss-Defeated` + `Boss-Explosion` | ★★★ |
| Bomba/caveira explodindo | `Small-Explosion` / `Big-Explosion` | ★★ |

### Loot
| Momento | Som | Por quê |
|---|---|---|
| Gema de XP | `Gem-Pickup`, **tom sobe** a cada gema seguida (até +1 oitava) | clássico do gênero ★★★ |
| Moeda | `coin_01..04` | ★★★ |
| Bolsa de ouro | `coin_pile_01/02` | ★★ |
| Dado de reroll | `Bone-Rattle` | chocalho = dado rolando ★★ |
| Item de atributo | `Rare-Gem` | ★★ |

### Subir de nível, cartas, baú e vendedor
| Momento | Som | Por quê |
|---|---|---|
| Level up | `levelup_01..03` | fanfarra de fantasia ★★★ |
| Cartas aparecendo | `ui_menu_open_01/02` | ★★ |
| Passar o mouse numa carta | `ui_hover_01..03` | ★ |
| Escolher carta | `Power-Up` (atributo raro: `Key-Item-Found`) | ★★★ |
| Reroll das cartas | `Board-Shuffle` | embaralhar ★★ |
| Baú abrindo | `chest_open_01/02` + `Treasure-Chest` | rangido + recompensa ★★★ |
| Vendedor | `Arrival-Chime` | sino de chegada ★★ |

### Efeitos das cartas
| Momento | Som |
|---|---|
| Cura (qualquer carta, loja) | `Health-Refill` ★★ |
| Escudo ganho / quebrado | `magic_shield_01/02` / `Shard-Burst` ★★ |
| Last Ember / Ressurreição | `Extra-Life` ★★ |
| Frostbite (congelar) | `magic_ice_hit_01/02` ★★ |
| Spirit Link (raios) | `magic_lightning_hit_01/02` ★ |
| Executioner's Mark | `Heavy-Beam` ★ |
| Affliction Heart (explosão de DoT) | `Small-Explosion` ★ |
| Thornwake (espinhos) | `Needle-Impact` ★ |
| Soul Furnace (gotinha) | `Soft-Speck` ★ |

### Interface e momentos da run
| Momento | Som |
|---|---|
| Clique / passar o mouse | `ui_click_01..03` / `ui_hover_01..03` ★★★ |
| Confirmar / voltar | `ui_confirm_01/02` / `ui_cancel_01/02` ★★ |
| Comprar na loja / sem ouro | `ui_purchase_01` + `coin_purse_01` / `ui_error_01/02` ★★★ |
| Abas | `ui_tab_01/02` ★ |
| Pausar | `Pause-Chime` ★★ |
| Início da run | `Round-Start` ★★ |
| Troca de tier da horda | `Wave-Incoming` ★★ |

## Arquitetura (decidida por mim — o usuário delegou o "como")

- `SoundLibrary` (ScriptableObject em `Resources`): lista de entradas `id → clipes[], volume, variação de tom,
  máx. vozes, intervalo mínimo, categoria`; mais as 8 músicas, os 2 ambientes, volumes por categoria
  (Música, Efeitos, Interface, Ambiente) e os tempos de transição.
- `AudioManager`: objeto criado sozinho no início do jogo, sobrevive à troca de cena (menu → run). Tem uma fila fixa de
  fontes de áudio para SFX (sem criar objetos durante o jogo) e respeita os limites de cada entrada.
- `MusicDirector`: decide a faixa a cada quadro pelas regras acima e faz os crossfades com filtro. Duas fontes de
  música + uma de ambiente.
- Os sons são disparados pelos eventos que o jogo já tem (`GameEvents`, eventos de animação dos heróis, acertos e mortes
  em `HeroDamage`/`EnemyController`), com o mínimo de código novo em cada ponto.
- Testes: regras puras (prioridade de música, alternância Run1/Run2, limite de vozes, subida de tom da gema) em
  EditMode; evals no Editor para conferir que cada momento toca o som certo.

## Deixado para o construtor

Volumes finos, os momentos exatos dos eventos de animação e a ordem de implementação.
