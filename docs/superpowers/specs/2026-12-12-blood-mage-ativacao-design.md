# Ativação do Blood Mage — design

Data: 2026-12-12. Branch: `blood-mage` (a partir da main e6912fc4). Precedentes: Assassin
(`2026-12-12-assassin-ativacao-design.md`), Gunslinger, Paladin, Cleric e o checklist de 7 partes
(memória `project_hero_perk_wiring_status`).

## Por quê

O Blood Mage é o **último herói inativo**. O usuário quer duas specs que **mudem o jogo** uma da outra, como
Executor × Sombra. Objetivo: **bonito e divertido agora**. O balanceamento fino fica para depois do teste.

Junto entra um pedido do usuário que vale para o jogo todo: **os pets estão fracos e ninguém escolhe as specs de
pet** (Mage Pacto da Fênix, Ranger Mestre das Feras). Todo pet passa a bater **100% do dano do herói**.

## Como ele é hoje (conferido no código, `BloodMage.cs`)

- **Ataque:** projétil de sangue reto (`BloodMageProjectile`), de 1 a 5 em leque de 15° (mesma regra do martelo do
  Paladin). Cada um vale 1 acerto (`damageReserveMultiplier` 1). Dano 40, alcance 8, velocidade 10.
- **Shift (sugar):** pega os N monstros mais perto (N = `extractTargetCount` 1) num raio de 15, aplica o flash
  "Drain", dá dano e solta uma orb (`BloodOrb`) que volta e **cura o dano real causado**. Recarga 8 s.
  - O herói fica parado só durante a animação de sugar.
  - A animação de "consumir sangue" quando a orb chega tem trava contra repetição.
- **Ultimate:** salto e anel em 3 estágios (`BloodMageShockwave`, diâmetro 2 → 4 → 8), 5× o dano por estágio.
- **Elemental de Sangue:** prefab e arte prontos (`BloodElemental.prefab`), `PetSummoner` no prefab com
  `hasPet: 0`, `petCount: 1`.
- **Fora dos sistemas da alpha:** dano por `TakeDamage` direto (fora de `HeroDamage`), sem cartas, specs, loja,
  sons, clone ou Auto Play próprio. Não tem `CompanionSummoner` no prefab (lição do Cleric: sem ele, clone e pets
  das cartas quebram).

## Abordagens consideradas

- **Sacrifício × Invocador. ESCOLHIDA pelo usuário,** com a ideia do Vampiro dentro do Sacrifício. Uma spec joga
  no perigo, gastando a própria vida; a outra comanda um exército. Nenhum herói ativo é invocador.
- **Sacrifício × Vampiro.** Descartada: as duas giram em torno da vida e jogam parecido, e a carta geral de roubo
  de vida (Lifesteal) já encosta no Vampiro.

## As duas specs

Ids: `bloodmage_sacrifice` e `bloodmage_summoner`. Nomes: "Sacrifício"/"Sacrifice" e "Invocador"/"Summoner".

Marcas (tags), decisão minha:
- **Sacrifício = `Dot | Projectile`.** Pega as cartas de DoT e de projétil.
- **Invocador = `Pet`.** Pega as cartas de pet. **Não** pega as cartas gerais de projétil, para o sorteio dele ser
  de pet e Elemental (mesmo critério da Sombra do Assassin).

### Sacrifício: sangra a horda e se cura nela (decisão do usuário)

- **Ataque:** cada disparo **custa vida**: 🔢 2% da vida máxima por disparo, não por projétil. Cada acerto deixa o
  monstro **sangrando** (status `Bleeding`, que já existe), com 🔢 20% do dano do acerto por segundo durante 🔢 4 s.
  - **Bloqueio (usuário):** se a vida não der para pagar, ele **não ataca**. Nunca morre pelo próprio ataque.
    Proposta minha: o bloqueio entra quando a vida ficaria abaixo de 🔢 10% da máxima. Botão do ataque apagado e
    Auto Play sem atacar enquanto bloqueado.
  - O custo nunca passa pelas proteções de dano (piscada, golpe único, escudo): é perda de vida direta, sem número
    de dano vermelho no herói e sem contar como "dano sofrido" no resumo.
- **Shift (sugar):** puxa sangue de **todos os monstros na tela** de uma vez (usuário).
  - Dano de sugar: 🔢 1× o dano do ataque em cada monstro.
  - Cura por monstro (usuário: "muito pouco" × "muito mais"): **sem** sangramento 🔢 1% do dano sugado; **com**
    sangramento 🔢 100% do dano sugado.
  - Uma orb por monstro voltando até o herói, como hoje. Com muitos monstros na tela, no máximo 🔢 20 orbs; a cura
    total é a mesma, só repartida nas orbs.
  - Recarga **menor** (usuário): 🔢 4 s, metade da de hoje.
- **Ultimate:** o anel em 3 estágios de hoje. Proposta minha (aceita pelo usuário): **todo monstro acertado fica
  sangrando**. Assim, logo depois do anel, o Shift cura muito.

### Invocador: um exército de sangue (decisão do usuário)

- **Começa com 1 Elemental fixo** (o pet de hoje, `hasPet` ligado pela spec), que fica a run inteira.
- **Ataque:** o projétil de sangue normal, como hoje.
- **Shift:** suga **1 monstro só** (o mais perto), cura **mais** que o Sacrifício (🔢 200% do dano sugado) e **cria 1
  Elemental temporário** no ponto do monstro sugado.
- **Ultimate:** além do anel, invoca **vários Elementais temporários** de uma vez: 🔢 5, em volta do herói.
- **Elementais temporários** (usuário):
  - **Dano: 50%** do dano do herói. Os fixos dão 100%.
  - **Tamanho: 50% do pet original.** Com cartas que fazem o pet crescer, os temporários crescem junto.
  - Duração (proposta minha, aceita): 🔢 20 s os do Shift e 🔢 10 s os da Ultimate.
  - Limite (proposta minha, aceita): 🔢 10 temporários vivos ao mesmo tempo; o mais velho some quando nasce outro.
    Sem limite, a Ultimate sem parar travaria o jogo numa horda grande (diagnóstico de lag de 2026-12-11).
  - Mesma IA dos pets: prioridade boss > menos vida > perto (memória `project_pets_ia_cartas`).
- **Cartas de pet valem para os Elementais** (usuário): as 5 gerais de tag `Pet` que já existem (Vínculo Primal,
  Mordida Ardente, Vínculo Vital, Matilha, Fúria Compartilhada). A Mordida Ardente do Elemental já é Sangramento
  (`PetHitRules`).
  - Tamanho, velocidade e recarga do pet são cartas **por herói** (`mage_pet_*`, `ranger_pet_*`). O Blood Mage
    ganha as suas: `bloodmage_pet_size`, `_pet_attack_speed`, `_pet_cooldown`, que valem para fixos e temporários.
  - Matilha dá pets fixos extras. Com o buff, eles também batem 100%.
- **Elementais temporários nascem sem animação de invocar no herói.** O `PetSummoner` de hoje trava o herói numa
  animação por pet; isso vale só para o fixo.

## Buff de todos os pets (usuário)

- `PetHitRules.HeroDamageShare` de 0,5 para **1,0**: todo pet fixo bate 100% do dano do herói.
- Vale para a Fênix do Mage, o pet do Ranger e os pets **extras** da Matilha
  (`PetSummoner.IsHalfDamage`, hoje metade disso). Ou seja, todo pet fixo bate 100%.
- A única exceção são os **Elementais temporários** do Invocador, com 50%.
- O Clone e a Arma Desperta têm fatia própria e **não mudam**.

## Loja permanente

- 15 itens comuns + 1 específico. Proposta minha: **"Sangue"/"Blood" = +1 projétil**, que as duas specs usam
  (mais sangramento no Sacrifício, mais dano no Invocador), como "Balas" e "Lâminas".
- **Pendência do usuário:** criar a aba do Blood Mage no menu e o botão; o nome do botão vem dele. O card do Blood
  Mage liga junto.

## Cartas (~26)

Números redondos, tabela por nível (memória `feedback_round_numbers`). Carta de custo de Energia com o texto
padrão, uma por spec com o ícone de cada Ultimate.

- **Das duas specs:** +1 projétil, recarga do ataque, alcance, dano do ataque, recarga do Shift, área da Ultimate,
  dano da Ultimate, custo de Energia (×2).
- **Só Sacrifício:** custo de vida menor, dano do sangramento, duração do sangramento, cura do Shift em quem
  sangra, dano do Shift.
- **Só Invocador:** tamanho, velocidade e recarga do pet (como Mage/Ranger), duração dos Elementais temporários,
  +1 Elemental na Ultimate, dano dos temporários, cura do Shift.
- **Megas do Badlands** (`badlands_bloodmage_*`), propostas minhas:
  - **Sacrifício:**
    - primário: abaixo de 50% de vida, o ataque não custa vida;
    - Shift: sugar quem sangra **espalha** o sangramento para os vizinhos;
    - Ultimate: o anel cura o herói por monstro sangrando que acerta.
  - **Invocador:**
    - primário: cada projétil que mata cria 1 Elemental temporário;
    - Shift: o Shift cria 2 Elementais em vez de 1;
    - Ultimate: os Elementais temporários explodem em sangue quando somem.

## Auto Play e clone

- Auto Play: alcance real do projétil (regra geral de 2026-12-12). Ultimate pela regra geral.
  - **Sacrifício:** Shift quando a vida estiver abaixo de 🔢 60% **e** houver 🔢 3+ monstros sangrando na tela.
  - **Invocador:** Shift sempre que houver monstro no alcance (cria Elemental).
  - **Bloqueio** do Sacrifício vale no Auto Play também.
- Ultimate por clone (regra da memória `project_ultimate_por_clone`), menos o salto: o clone solta o anel parado
  onde está, e no Invocador os Elementais nascem em volta dele.
- `CompanionSummoner` no prefab (clone e pets das cartas).

## Sons e visual (provisórios)

- Sons com arquivos ainda não usados de `Assets/Sound`: disparo de sangue, sangria (pagar vida), sugar, orb chegando,
  invocar Elemental.
- Visual:
  - custo de vida = gotinhas de sangue saindo do herói;
  - bloqueio = botão do ataque escuro;
  - sangramento = clipe Bleeding que já existe;
  - Elemental temporário = mesmo prefab com 50% do tamanho e leve transparência no fim da duração.
  - Sem luz forte (memória `feedback_additive_lights_wash_out`).

## O que fica para o construtor

- Passar todo dano por `HeroDamage.Direct` e o sangramento pelo sistema de DoT que o Rogue/Ranger já usam.
- Separar "Elemental fixo" de "temporário" no `PetSummoner`/`PetController` (dano, tamanho, duração, limite).
- Valores marcados 🔢: ajustáveis no teste.
- Checklist de 7 partes; teste nos 5 mapas × 2 specs pelo Main_Menu.

## Decisões minhas (o usuário pode corrigir)

- Tags: Sacrifício `Dot | Projectile`; Invocador só `Pet`.
- Custo de 2% por disparo, bloqueio em 10%, sangramento 20%/s por 4 s.
- Shift do Sacrifício: 1× dano, até 20 orbs, recarga 4 s. Shift do Invocador: cura 200%.
- Elementais temporários: 20 s (Shift), 10 s e 5 de uma vez (Ultimate), limite 10.
- Loja "Sangue" = +1 projétil.
- Megas do Badlands listadas acima.
- Clone e Arma Desperta não entram no buff de pet.
