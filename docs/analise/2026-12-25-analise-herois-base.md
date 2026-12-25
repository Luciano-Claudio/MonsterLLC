# Análise dos heróis no modo base (sem atributos, máximo de projéteis)

Data: 2026-12-25. Pedido do usuário depois que um amigo não passou dos 14 minutos de Rogue no 1º mapa, mesmo com a loja cheia.

## Como foi medido

- **Monstros:** uma run real no Heartlands (1º mapa), acelerada 6×, com o herói invulnerável e sem Maldição. A cada 30 s foram anotadas a vida e o dano de todos os monstros vivos, e cada boss e mini boss quando nasceu (`.superpowers/tools/evals/analise-monstros.cs`).
- **Heróis:** bancada com bonecos de 50 milhões de vida, DPS real em 20 s, com o Auto Play ligado (ataque, Sobrevivência e Ultimate; `.superpowers/tools/evals/analise-herois.cs`).
  - **Sem atributos:** a loja está zerada e nenhuma carta de dano, vida, velocidade, crítico etc. foi dada.
  - **Máximo de projéteis:** Arma Lendária no nível 5 (é o projétil, martelo, bala ou lâmina de cada herói) e TODAS as cartas de quantidade do herói/spec no máximo: projéteis, pets, invocações, lobos, revoada, sombras, bombinhas.
  - `DPS 1` = dano por segundo em 1 alvo. `DPS 20` = dano por segundo somado em 20 bonecos em volta (área).
- **Subir de nível não dá atributo** (só abre a tela de cartas). Então, no modo base, o dano e a vida do herói são OS MESMOS do minuto 0 ao 25. O que muda com o tempo são os monstros.

## 1. Os monstros minuto a minuto (Heartlands)

| Tier | Minutos | Vida de um comum | Dano por golpe | Boss do tier | Vida do boss | Dano do boss |
|---|---|---|---|---|---|---|
| T1 | 0:00–3:30 | 35 | 17 | Mother Slime Green (1:00) | 360 | 31 |
| T2 | 3:00–6:00 | 113 | 38 | Rat People Royalty (3:40) | 1.270 | 68 |
| T3 | 5:30–8:30 | 336 | 76 | Wise Orc (6:20) | 3.951 | 117 |
| T4 | 8:00–11:30 | 1.524 | 184 | Ritual Guard (9:00) | 19.422 | 373 |
| T5 | 11:00–14:00 | 3.438 | 306 | Spectre (11:40) | 35.771 | 528 |
| T6 | 13:30–16:30 | 6.423 | 612 | Ancient Danger Leader (14:20) | 109.629 | 1.216 |
| T7 | 16:00–19:30 | 8.162 | 688 | Dragon (17:00) | 114.275 | 1.317 |
| T8 | 19:00–22:00 | 10.525 | 1.186 | Balrog (19:40) | 180.000 | 1.900 |
| T9 | 21:30–24:30 | 16.613 | 1.301 | Ambuster (22:20) | 247.492 | 3.275 |
| T10 | 24:00–25:00 | 23.419 | 1.283 | — | — | — |

- Do T1 ao T9 a vida de um comum sobe **×469** e o dano **×74**. No modo base o herói não sobe nada.
- O salto mais duro é **T5 → T6 (13:30–14:00)**: o dano do comum DOBRA (306 → 612) e o boss do T6 tem **3× a vida** do boss do T5 (35.771 → 109.629) e bate 1.216. É exatamente onde seu amigo parou.
- A noite não muda o dano: ela só traz mais monstros.
- Os comuns atacam a cada 2,5 s (mesmo valor em todos os tiers).

## 2. Os heróis (fixos a run inteira no modo base)

| Herói — spec | Vida base | Vida com as cartas de projétil | Redução de dano | DPS 1 (base → projéteis) | DPS 20 (base → projéteis) |
|---|---|---|---|---|---|
| Barbarian — Earthquake | 900 | 1.149 | 30% | 43 → **46** | 428 → **440** |
| Barbarian — Awakened Blades | 600 | 766 | 0% | 49 → **125** | 628 → **1.497** |
| Ranger — Crimson Arrow | 300 | 383 | 0% | 153 → **61** | 972 → **698** |
| Ranger — Beastmaster | 300 | 300 | 0% | 104 → **197** | 518 → **1.928** |
| Mage — Immolation | 240 | 306 | 0% | 105 → **103** | 769 → **837** |
| Mage — Phoenix Pact | 240 | 240 | 0% | 107 → **367** | 333 → **1.195** |
| Druid — Verdant Grace | 360 | 360 | 0% | 72 → **77** | 3.244 → **3.847** |
| Druid — Primal Fury | 720 | 720 | 0% | 35 → **40** | 356 → **370** |
| Rogue — Blade Dancer (bumerangue) | 280 | 357 | 0% | 190 → **201** | 2.213 → **4.980** |
| Rogue — Bombardier | 280 | 280 | 0% | 146 → **409** | 3.752 → **9.251** |
| Cleric — Penance | 320 | 320 | 0% | 43 → **42** | 416 → **847** |
| Cleric — Benediction | 320 | 320 | 0% | 104 → **108** | 1.313 → **1.860** |
| Paladin — Divine Aegis | 500 | 500 | 0% | 135 → **172** | 2.283 → **4.803** |
| Paladin — Judgment | 500 | 500 | 0% | 164 → **213** | 1.229 → **3.544** |
| Gunslinger — Deadeye | 300 | 300 | 0% | 110 → **214** | 301 → **503** |
| Gunslinger — Hellfire | 300 | 300 | 0% | 95 → **197** | 172 → **300** |
| Assassin — Executor | 280 | 280 | 0% | 17 → **14** | 187 → **204** |
| Assassin — Shadow | 280 | 280 | 0% | 22 → **17** | 529 → **506** |
| BloodMage — Sacrifice | 260 | 260 | 0% | 71 → **86** | 91 → **149** |
| BloodMage — Summoner | 260 | 260 | 0% | 125 → **232** | 712 → **1.839** |

Algumas cartas de quantidade também dão vida (por isso a coluna "com as cartas"). As próximas tabelas usam a build de projéteis.

## 3. Quantos golpes de um monstro comum matam o herói

Vida do herói ÷ dano de um golpe comum (já com a redução de dano). **Negrito = morre em 1 golpe** (menos de 1,0).

| Herói — spec | T1 (0:00–3:30) | T2 (3:00–6:00) | T3 (5:30–8:30) | T4 (8:00–11:30) | T5 (11:00–14:00) | T6 (13:30–16:30) | T7 (16:00–19:30) | T8 (19:00–22:00) | T9 (21:30–24:30) |
|---|---|---|---|---|---|---|---|---|---|
| Barbarian — Earthquake | 93,8 | 43,4 | 21,7 | 8,9 | 5,4 | 2,7 | 2,4 | 1,4 | 1,3 |
| Barbarian — Awakened Blades | 43,8 | 20,2 | 10,1 | 4,2 | 2,5 | 1,3 | 1,1 | **0,6** | **0,6** |
| Ranger — Crimson Arrow | 21,9 | 10,1 | 5,1 | 2,1 | 1,3 | **0,6** | **0,6** | **0,3** | **0,3** |
| Ranger — Beastmaster | 17,1 | 7,9 | 4,0 | 1,6 | **1,0** | **0,5** | **0,4** | **0,3** | **0,2** |
| Mage — Immolation | 17,5 | 8,1 | 4,0 | 1,7 | 1,0 | **0,5** | **0,4** | **0,3** | **0,2** |
| Mage — Phoenix Pact | 13,7 | 6,3 | 3,2 | 1,3 | **0,8** | **0,4** | **0,3** | **0,2** | **0,2** |
| Druid — Verdant Grace | 20,6 | 9,5 | 4,8 | 2,0 | 1,2 | **0,6** | **0,5** | **0,3** | **0,3** |
| Druid — Primal Fury | 41,2 | 19,0 | 9,5 | 3,9 | 2,4 | 1,2 | 1,0 | **0,6** | **0,6** |
| Rogue — Blade Dancer (bumerangue) | 20,4 | 9,4 | 4,7 | 1,9 | 1,2 | **0,6** | **0,5** | **0,3** | **0,3** |
| Rogue — Bombardier | 16,0 | 7,4 | 3,7 | 1,5 | **0,9** | **0,5** | **0,4** | **0,2** | **0,2** |
| Cleric — Penance | 18,3 | 8,5 | 4,2 | 1,7 | 1,0 | **0,5** | **0,5** | **0,3** | **0,2** |
| Cleric — Benediction | 18,3 | 8,5 | 4,2 | 1,7 | 1,0 | **0,5** | **0,5** | **0,3** | **0,2** |
| Paladin — Divine Aegis | 28,6 | 13,2 | 6,6 | 2,7 | 1,6 | **0,8** | **0,7** | **0,4** | **0,4** |
| Paladin — Judgment | 28,6 | 13,2 | 6,6 | 2,7 | 1,6 | **0,8** | **0,7** | **0,4** | **0,4** |
| Gunslinger — Deadeye | 17,1 | 7,9 | 4,0 | 1,6 | **1,0** | **0,5** | **0,4** | **0,3** | **0,2** |
| Gunslinger — Hellfire | 17,1 | 7,9 | 4,0 | 1,6 | **1,0** | **0,5** | **0,4** | **0,3** | **0,2** |
| Assassin — Executor | 16,0 | 7,4 | 3,7 | 1,5 | **0,9** | **0,5** | **0,4** | **0,2** | **0,2** |
| Assassin — Shadow | 16,0 | 7,4 | 3,7 | 1,5 | **0,9** | **0,5** | **0,4** | **0,2** | **0,2** |
| BloodMage — Sacrifice | 14,9 | 6,9 | 3,4 | 1,4 | **0,9** | **0,4** | **0,4** | **0,2** | **0,2** |
| BloodMage — Summoner | 14,9 | 6,9 | 3,4 | 1,4 | **0,9** | **0,4** | **0,4** | **0,2** | **0,2** |

## 4. Quantos golpes do boss do tier matam o herói

Mesma conta com o dano do boss. **Negrito = morre em 1 golpe.**

| Herói — spec | T1 (0:00–3:30) | T2 (3:00–6:00) | T3 (5:30–8:30) | T4 (8:00–11:30) | T5 (11:00–14:00) | T6 (13:30–16:30) | T7 (16:00–19:30) | T8 (19:00–22:00) | T9 (21:30–24:30) |
|---|---|---|---|---|---|---|---|---|---|
| Barbarian — Earthquake | 52,95 | 24,14 | 14,03 | 4,40 | 3,11 | 1,35 | 1,25 | **0,86** | **0,50** |
| Barbarian — Awakened Blades | 24,71 | 11,26 | 6,55 | 2,05 | 1,45 | **0,63** | **0,58** | **0,40** | **0,23** |
| Ranger — Crimson Arrow | 12,35 | 5,63 | 3,27 | 1,03 | **0,73** | **0,31** | **0,29** | **0,20** | **0,12** |
| Ranger — Beastmaster | 9,68 | 4,41 | 2,56 | **0,80** | **0,57** | **0,25** | **0,23** | **0,16** | **0,09** |
| Mage — Immolation | 9,87 | 4,50 | 2,62 | **0,82** | **0,58** | **0,25** | **0,23** | **0,16** | **0,09** |
| Mage — Phoenix Pact | 7,74 | 3,53 | 2,05 | **0,64** | **0,45** | **0,20** | **0,18** | **0,13** | **0,07** |
| Druid — Verdant Grace | 11,61 | 5,29 | 3,08 | **0,97** | **0,68** | **0,30** | **0,27** | **0,19** | **0,11** |
| Druid — Primal Fury | 23,23 | 10,59 | 6,15 | 1,93 | 1,36 | **0,59** | **0,55** | **0,38** | **0,22** |
| Rogue — Blade Dancer (bumerangue) | 11,52 | 5,25 | 3,05 | **0,96** | **0,68** | **0,29** | **0,27** | **0,19** | **0,11** |
| Rogue — Bombardier | 9,03 | 4,12 | 2,39 | **0,75** | **0,53** | **0,23** | **0,21** | **0,15** | **0,09** |
| Cleric — Penance | 10,32 | 4,71 | 2,74 | **0,86** | **0,61** | **0,26** | **0,24** | **0,17** | **0,10** |
| Cleric — Benediction | 10,32 | 4,71 | 2,74 | **0,86** | **0,61** | **0,26** | **0,24** | **0,17** | **0,10** |
| Paladin — Divine Aegis | 16,13 | 7,35 | 4,27 | 1,34 | **0,95** | **0,41** | **0,38** | **0,26** | **0,15** |
| Paladin — Judgment | 16,13 | 7,35 | 4,27 | 1,34 | **0,95** | **0,41** | **0,38** | **0,26** | **0,15** |
| Gunslinger — Deadeye | 9,68 | 4,41 | 2,56 | **0,80** | **0,57** | **0,25** | **0,23** | **0,16** | **0,09** |
| Gunslinger — Hellfire | 9,68 | 4,41 | 2,56 | **0,80** | **0,57** | **0,25** | **0,23** | **0,16** | **0,09** |
| Assassin — Executor | 9,03 | 4,12 | 2,39 | **0,75** | **0,53** | **0,23** | **0,21** | **0,15** | **0,09** |
| Assassin — Shadow | 9,03 | 4,12 | 2,39 | **0,75** | **0,53** | **0,23** | **0,21** | **0,15** | **0,09** |
| BloodMage — Sacrifice | 8,39 | 3,82 | 2,22 | **0,70** | **0,49** | **0,21** | **0,20** | **0,14** | **0,08** |
| BloodMage — Summoner | 8,39 | 3,82 | 2,22 | **0,70** | **0,49** | **0,21** | **0,20** | **0,14** | **0,08** |

## 5. Segundos para matar UM monstro comum (alvo único)

Vida do comum ÷ DPS 1. **Negrito = mais de 30 s** (o comum bate 12 vezes nesse tempo).

| Herói — spec | T1 (0:00–3:30) | T2 (3:00–6:00) | T3 (5:30–8:30) | T4 (8:00–11:30) | T5 (11:00–14:00) | T6 (13:30–16:30) | T7 (16:00–19:30) | T8 (19:00–22:00) | T9 (21:30–24:30) |
|---|---|---|---|---|---|---|---|---|---|
| Barbarian — Earthquake | 0,8 | 2,5 | 7,3 | **33,1** | **74,7** | **139,6** | **177,4** | **228,8** | **361,2** |
| Barbarian — Awakened Blades | 0,3 | 0,9 | 2,7 | 12,2 | 27,5 | **51,4** | **65,3** | **84,2** | **132,9** |
| Ranger — Crimson Arrow | 0,6 | 1,8 | 5,5 | 25,0 | **56,4** | **105,3** | **133,8** | **172,5** | **272,3** |
| Ranger — Beastmaster | 0,2 | 0,6 | 1,7 | 7,7 | 17,5 | **32,6** | **41,4** | **53,4** | **84,3** |
| Mage — Immolation | 0,3 | 1,1 | 3,3 | 14,8 | **33,4** | **62,4** | **79,2** | **102,2** | **161,3** |
| Mage — Phoenix Pact | 0,1 | 0,3 | 0,9 | 4,2 | 9,4 | 17,5 | 22,2 | 28,7 | **45,3** |
| Druid — Verdant Grace | 0,5 | 1,5 | 4,4 | 19,8 | **44,6** | **83,4** | **106,0** | **136,7** | **215,8** |
| Druid — Primal Fury | 0,9 | 2,8 | 8,4 | **38,1** | **85,9** | **160,6** | **204,0** | **263,1** | **415,3** |
| Rogue — Blade Dancer (bumerangue) | 0,2 | 0,6 | 1,7 | 7,6 | 17,1 | **32,0** | **40,6** | **52,4** | **82,7** |
| Rogue — Bombardier | 0,1 | 0,3 | 0,8 | 3,7 | 8,4 | 15,7 | 20,0 | 25,7 | **40,6** |
| Cleric — Penance | 0,8 | 2,7 | 8,0 | **36,3** | **81,9** | **152,9** | **194,3** | **250,6** | **395,5** |
| Cleric — Benediction | 0,3 | 1,0 | 3,1 | 14,1 | **31,8** | **59,5** | **75,6** | **97,5** | **153,8** |
| Paladin — Divine Aegis | 0,2 | 0,7 | 2,0 | 8,9 | 20,0 | **37,3** | **47,5** | **61,2** | **96,6** |
| Paladin — Judgment | 0,2 | 0,5 | 1,6 | 7,2 | 16,1 | **30,2** | **38,3** | **49,4** | **78,0** |
| Gunslinger — Deadeye | 0,2 | 0,5 | 1,6 | 7,1 | 16,1 | **30,0** | **38,1** | **49,2** | **77,6** |
| Gunslinger — Hellfire | 0,2 | 0,6 | 1,7 | 7,7 | 17,5 | **32,6** | **41,4** | **53,4** | **84,3** |
| Assassin — Executor | 2,5 | 8,1 | 24,0 | **108,9** | **245,6** | **458,8** | **583,0** | **751,8** | **1.186,6** |
| Assassin — Shadow | 2,1 | 6,6 | 19,7 | **89,7** | **202,2** | **377,8** | **480,1** | **619,1** | **977,2** |
| BloodMage — Sacrifice | 0,4 | 1,3 | 3,9 | 17,7 | **40,0** | **74,7** | **94,9** | **122,4** | **193,2** |
| BloodMage — Summoner | 0,2 | 0,5 | 1,4 | 6,6 | 14,8 | 27,7 | **35,2** | **45,4** | **71,6** |

## 6. Segundos para limpar um grupo de 20 comuns (área)

20 × vida do comum ÷ DPS 20. **Negrito = mais de 60 s.**

| Herói — spec | T1 (0:00–3:30) | T2 (3:00–6:00) | T3 (5:30–8:30) | T4 (8:00–11:30) | T5 (11:00–14:00) | T6 (13:30–16:30) | T7 (16:00–19:30) | T8 (19:00–22:00) | T9 (21:30–24:30) |
|---|---|---|---|---|---|---|---|---|---|
| Barbarian — Earthquake | 2 | 5 | 15 | **69** | **156** | **292** | **371** | **478** | **755** |
| Barbarian — Awakened Blades | 0 | 2 | 4 | 20 | 46 | **86** | **109** | **141** | **222** |
| Ranger — Crimson Arrow | 1 | 3 | 10 | 44 | **99** | **184** | **234** | **302** | **476** |
| Ranger — Beastmaster | 0 | 1 | 3 | 16 | 36 | **67** | **85** | **109** | **172** |
| Mage — Immolation | 1 | 3 | 8 | 36 | **82** | **153** | **195** | **251** | **397** |
| Mage — Phoenix Pact | 1 | 2 | 6 | 26 | 58 | **107** | **137** | **176** | **278** |
| Druid — Verdant Grace | 0 | 1 | 2 | 8 | 18 | 33 | 42 | 55 | **86** |
| Druid — Primal Fury | 2 | 6 | 18 | **82** | **186** | **347** | **441** | **569** | **898** |
| Rogue — Blade Dancer (bumerangue) | 0 | 0 | 1 | 6 | 14 | 26 | 33 | 42 | **67** |
| Rogue — Bombardier | 0 | 0 | 1 | 3 | 7 | 14 | 18 | 23 | 36 |
| Cleric — Penance | 1 | 3 | 8 | 36 | **81** | **152** | **193** | **249** | **392** |
| Cleric — Benediction | 0 | 1 | 4 | 16 | 37 | **69** | **88** | **113** | **179** |
| Paladin — Divine Aegis | 0 | 0 | 1 | 6 | 14 | 27 | 34 | 44 | **69** |
| Paladin — Judgment | 0 | 1 | 2 | 9 | 19 | 36 | 46 | 59 | **94** |
| Gunslinger — Deadeye | 1 | 4 | 13 | **61** | **137** | **255** | **325** | **418** | **661** |
| Gunslinger — Hellfire | 2 | 8 | 22 | **102** | **229** | **428** | **544** | **702** | **1.108** |
| Assassin — Executor | 3 | 11 | 33 | **149** | **337** | **630** | **800** | **1.032** | **1.629** |
| Assassin — Shadow | 1 | 4 | 13 | **60** | **136** | **254** | **323** | **416** | **657** |
| BloodMage — Sacrifice | 5 | 15 | 45 | **205** | **461** | **862** | **1.096** | **1.413** | **2.230** |
| BloodMage — Summoner | 0 | 1 | 4 | 17 | 37 | **70** | **89** | **114** | **181** |

## 7. Segundos para matar o boss do tier

Vida do boss ÷ DPS 1. **Negrito = mais de 3 minutos**, mais que o intervalo entre bosses (2:40).

| Herói — spec | T1 (0:00–3:30) | T2 (3:00–6:00) | T3 (5:30–8:30) | T4 (8:00–11:30) | T5 (11:00–14:00) | T6 (13:30–16:30) | T7 (16:00–19:30) | T8 (19:00–22:00) | T9 (21:30–24:30) |
|---|---|---|---|---|---|---|---|---|---|
| Barbarian — Earthquake | 8 | 28 | 86 | **422** | **778** | **2.383** | **2.484** | **3.913** | **5.380** |
| Barbarian — Awakened Blades | 3 | 10 | 32 | 155 | **286** | **877** | **914** | **1.440** | **1.980** |
| Ranger — Crimson Arrow | 6 | 21 | 65 | **318** | **586** | **1.797** | **1.873** | **2.951** | **4.057** |
| Ranger — Beastmaster | 2 | 6 | 20 | 99 | **182** | **556** | **580** | **914** | **1.256** |
| Mage — Immolation | 3 | 12 | 38 | **189** | **347** | **1.064** | **1.109** | **1.748** | **2.403** |
| Mage — Phoenix Pact | 1 | 3 | 11 | 53 | 97 | **299** | **311** | **490** | **674** |
| Druid — Verdant Grace | 5 | 16 | 51 | **252** | **465** | **1.424** | **1.484** | **2.338** | **3.214** |
| Druid — Primal Fury | 9 | 32 | 99 | **486** | **894** | **2.741** | **2.857** | **4.500** | **6.187** |
| Rogue — Blade Dancer (bumerangue) | 2 | 6 | 20 | 97 | 178 | **545** | **569** | **896** | **1.231** |
| Rogue — Bombardier | 1 | 3 | 10 | 47 | 87 | **268** | **279** | **440** | **605** |
| Cleric — Penance | 9 | 30 | 94 | **462** | **852** | **2.610** | **2.721** | **4.286** | **5.893** |
| Cleric — Benediction | 3 | 12 | 37 | 180 | **331** | **1.015** | **1.058** | **1.667** | **2.292** |
| Paladin — Divine Aegis | 2 | 7 | 23 | 113 | **208** | **637** | **664** | **1.047** | **1.439** |
| Paladin — Judgment | 2 | 6 | 19 | 91 | 168 | **515** | **537** | **845** | **1.162** |
| Gunslinger — Deadeye | 2 | 6 | 18 | 91 | 167 | **512** | **534** | **841** | **1.157** |
| Gunslinger — Hellfire | 2 | 6 | 20 | 99 | **182** | **556** | **580** | **914** | **1.256** |
| Assassin — Executor | 26 | 91 | **282** | **1.387** | **2.555** | **7.831** | **8.162** | **12.857** | **17.678** |
| Assassin — Shadow | 21 | 75 | **232** | **1.142** | **2.104** | **6.449** | **6.722** | **10.588** | **14.558** |
| BloodMage — Sacrifice | 4 | 15 | 46 | **226** | **416** | **1.275** | **1.329** | **2.093** | **2.878** |
| BloodMage — Summoner | 2 | 5 | 17 | 84 | 154 | **473** | **493** | **776** | **1.067** |

## 8. Leitura

**O muro é o dano dos monstros, não a vida deles.**
- No modo base, a partir do **T4 (8:00)** quase todo herói morre com 2 golpes de um comum.
- A partir do **T6 (13:30)** quase todos morrem com 1 golpe de um comum. Só aguentam mais de um o Barbarian Earthquake (2,7 golpes), o Barbarian Awakened Blades (1,3) e o Druid Primal Fury (1,2). Um herói de 240–360 de vida contra um golpe de 612 não tem o que fazer, mesmo com DPS sobrando.
- O Rogue Blade Dancer (bumerangue, a spec do seu amigo): 357 de vida contra 612 por golpe no T6 e 1.216 do boss do T6. É a morte do minuto 14.

**Conta da loja nova** (Dano e Vida em 40% por nível, até +200%, decididos hoje): a vida vira 3×.
- Rogue Blade Dancer: 357 → ~1.070. Aguenta 1,7 golpes de um comum do T6 e 0,88 do boss. Ainda é muito pouco no T7–T9 (0,82 golpe de um comum do T9).
- O dano 3× leva o comum do T6 de 32 s para ~11 s em alvo único (Rogue Blade Dancer).
- Ou seja, a loja cheia sozinha empurra a parede uns 2 tiers, do T6 para o T8. Do T8 em diante ainda depende das cartas de vida e dano da run.

**Diferença entre heróis (DPS 1 com projéteis):**
- Mais fortes: Rogue Bombardier, Mage Phoenix Pact, Blood Mage Summoner, Gunslinger Deadeye/Hellfire e Paladin Judgment.
- Mais fracos: Assassin (as duas specs), Druid Primal Fury, Cleric Penance e Barbarian Earthquake.
- O Barbarian Earthquake compensa com a maior vida (1.149 e 30% de redução). Os outros não têm compensação.

## 9. Avisos sobre a medição

- **Assassin:** DPS muito baixo na bancada (14–22). Ele é corpo a corpo de mobilidade, e parado diante de bonecos o Auto Play quase não ataca (`atk=False` no diagnóstico). Conferir em jogo antes de mexer.
- **Ranger Crimson Arrow:** o DPS com projéteis saiu MENOR que o base (61 × 153). Provável ruído das pilhas de sangramento contra boneco que não morre. Remedir.
- **Gunslinger Hellfire:** a spec de área fez menos dano em 20 bonecos que a Deadeye (300 × 503). Vai contra a pendência "Hellfire = área".
- **Blood Mage Sacrifice:** o mais fraco em área (149). O dano depende de sangramento e de vida gasta, e a bancada não reproduz bem isso.
- **Mini boss:** dois mini bosses nasceram com tier baixo fora de hora: Goblin King T1 aos 6:42 e Cave Troll T3 aos 17:33 e 23:03, com 3.040 de vida contra 8.000+ do comum do T7. Parece bug (o mini boss não pega o tier da hora). Vale olhar.
- A soma de 20 bonecos não conta o dano desperdiçado em quem já morreu. Contra comuns de pouca vida, a área real é um pouco menor.
