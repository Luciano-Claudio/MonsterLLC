# Cleric — rework das especializações (Julgamento "fogo que marca e marcas que explodem" × Benediction "orbes e Santuário")

Data: 2026-12-14. Branch: `rebalanceamento`. Aprovado pelo usuário na conversa de 2026-12-14.
Precedentes: reworks do Rogue (`2026-12-14-rogue-rework-especializacoes-design.md`), Druid, Mage, Ranger e Barbarian.

## Por quê

Hoje as duas specs do Cleric jogam igual: mesmo raio que persegue, mesma Reza e mesma Oração (Ultimate pelo clone).
A diferença é só um Fogo (Penance) ou uma cura lenta (Benediction). Além disso, o Fogo da Penance repete o Mage
Immolation, e a Penance tem a etiqueta de Cura (tags 67), o que dá a ela cartas mortas: Blessed Aura, cuja regeneração
é zero para ela, e o custo da Ultimate das duas specs.

## Objetivos

- **Julgamento** (`cleric_penance`): o ataque espalha um fogo que **pula de monstro em monstro e marca** cada um. O Shift
  reza e **explode as marcas**, e a Ultimate marca a tela inteira e explode tudo. Ritmo: espalhar o fogo e depois rezar.
- **Benediction** (`cleric_benediction`): **orbes girando** em volta do Cleric, dando dano em quem encosta, que saem
  perseguindo monstros no ataque e voltam. A Ultimate é o **Santuário**, a maior habilidade do jogo (tela inteira).
- Cada spec só recebe as cartas que funcionam nela.

## Fora do escopo

- Pet ou anjo guardião (o usuário vetou).
- Arte nova além da que o usuário já fez (`ClericAttack_Benediction`, `Divine_Orb`, `Sanctuary`).
- Rebalancear os números dos outros heróis.

## Não pode acontecer

- A marca do Julgamento e a animação do Word of Pain aparecerem juntas no mesmo monstro: **a marca some antes** de o
  Word of Pain começar a tocar (pedido do usuário, "pra não ficar estranho").
- A marca do Julgamento ligar o bônus da carta Trophy Hunter (dano extra em boss marcado): o visual é o mesmo, mas o
  estado é separado.
- Fogo ou orbe órfão: o Cleric morre, troca de spec ou a run acaba → somem, e o ataque não fica preso esperando orbe.
- Uma cura passar dos tetos combinados (estouro: 10% por uso).
- 200 Santuários: é **um Santuário só** por Ultimate.

## Abordagem escolhida

Igual ao Rogue. Os números e as escolhas puras ficam em `ClericRules` (Core, com testes EditMode). Dois componentes
novos de cena:

- **`ClericFireJump`:** o fogo que pula. Usa o sprite de fogo atual do Cleric e se deforma por código.
- **`ClericOrbs`:** a órbita e os orbes que saem perseguindo e voltam, com um contador do lançamento igual ao
  `RogueBladeGroup` do Rogue.

O Santuário é um objeto com o clipe novo, nascido no clone. Cartas, etiquetas e textos são feitos por eval na API do
Unity. Alternativas descartadas:

- **Reaproveitar o `ClericProjectile` para os orbes:** o orbe precisa voltar e girar, e mexer nele arriscaria o raio da
  Penance.
- **Usar a marca Trophy de verdade:** ligaria o bônus da carta Trophy Hunter em todo monstro marcado.

## Arte (do usuário)

- `Assets/Sprites/Heros/Cleric/Attack/ClericAttack_Benediction.png`: 192×128, 24 quadros de 32×32 (4 linhas de 6),
  PPU 8. Ataque da Benediction, sem fogo no cajado (o Cleric só manda os orbes). **Serve também para o ataque andando.**
  A suposição é que as 4 linhas sejam as 4 diagonais; as direções retas usam a diagonal mais próxima. Conferir a ordem
  das linhas no sheet antes de gerar os clipes.
- `Assets/Sprites/Heros/Cleric/Divine_Orb.png`: 512×32, 16 quadros de 32×32, PPU 8. O orbe girando, em loop.
- `Assets/Sprites/Heros/Cleric/Sanctuary.png`: 2560×1600, 29 quadros de 320×320, PPU 8. O Santuário, tocado 1 vez.
- **Reaproveitados:**
  - o fogo atual do Cleric (`DivineFireProjectile`/`DivineFireImpact`) para o fogo que pula;
  - o Word of Pain (status) para a explosão das marcas;
  - o sprite da marca da Trophy Hunter (`RunSettings.markTrophySprite`) para a marca;
  - os clipes `ult_*` (reza) para o clone das duas Ultimates.

## Julgamento (`cleric_penance`) — nome exibido EN "Judgment" / pt-BR "Julgamento"

Etiquetas: **Dot + Projectile (3)**. Sai a Cura (64), então ela para de receber as cartas da Benediction.

- **Ataque, raio que acende o fogo:**
  - o raio sai como hoje (mira os mais próximos no raio 13, 1 por monstro, cartas de projétil valem);
  - ao acertar, acende o **fogo** no monstro: Fogo de 50% do acerto por segundo por 3 s, como hoje, e o monstro fica
    **marcado**;
  - o fogo então **pula** para o monstro mais próximo **sem marca** dentro do raio 4, 1 pulo por segundo, até **3
    pulos** por acerto;
  - cada monstro em que ele pousa queima e fica marcado;
  - sem monstro sem marca no raio, o fogo se apaga;
  - o visual que viaja entre os monstros é o sprite do fogo atual, **deformando** por código (esticar e encolher, se
    alongando na direção do pulo).
- **Marca da Penitência:**
  - estado novo no `EnemyMarkDisplay` (ex.: `EnemyMark.Penance`), desenhado com o mesmo `markTrophySprite`;
  - dura até explodir ou até o monstro morrer;
  - um monstro marcado de novo continua com 1 marca (não acumula);
  - a marca Gold continua tendo prioridade de desenho.
- **Shift, Reza que explode as marcas:**
  - mesma animação da Reza de hoje;
  - no lugar das 4 ondas de cura, **todas as marcas da tela explodem**: a marca some e, no mesmo frame, o Word of Pain
    entra por **1 s** (paralisa e dá o dano por tick de hoje);
  - cada estouro cura **0,5% da vida máxima**, até **10% por uso**;
  - cooldown de 8 s, como hoje;
  - sem marcas, a Reza acontece e não cura nada.
- **Ultimate pelo clone:**
  - o clone reza (`ult_*`) e **marca todos os monstros da tela**;
  - na mesma hora, todas as marcas explodem com o Word of Pain de **4 s**, com o dano de tick de hoje (as cartas da
    Oração valem);
  - também cura 0,5% por estouro, até 10%.
- **Passiva:** nenhuma além do fogo e das marcas. A regeneração continua zero nesta spec.

## Benediction (`cleric_benediction`) — nome continua

Etiquetas: **Heal + Projectile (66)**, como hoje.

- **Passiva:** cura sozinho 1% da vida máxima por segundo, como hoje (+ carta Blessed Aura).
- **Orbes:**
  - **3 orbes** giram sempre em volta do Cleric, num raio de 1,5;
  - sorting layer **Foreground, ordem 0**, para entrar na ordenação por altura com o Cleric: o orbe aparece atrás dele
    na metade de cima da órbita (pedido do usuário);
  - girando, cada orbe dá **100% do dano** em quem encosta, no máximo 1 vez a cada 0,5 s por monstro;
  - as cartas de projétil (Holy Volley) dão +1 orbe.
- **Ataque:**
  - toca o `ClericAttack_Benediction` (parado e andando) e, no evento do clipe, **cada orbe sai perseguindo um monstro
    diferente** (os mais próximos no raio 13, como o raio de hoje);
  - cada orbe acerta 1 vez (100%) e **volta** para a órbita;
  - sem monstro no raio, o clique não faz nada e não gasta o cooldown (como hoje);
  - o ataque fecha (cooldown começa) quando o **último orbe volta**, ou se ele sumir;
  - orbe fora da órbita não dá o dano de contato da órbita.
- **Shift:** a Reza de hoje, sem mudança (10% em 4 ondas).
- **Ultimate pelo clone:**
  - o clone reza (`ult_*`) e solta **um Santuário** no pivô dele (clipe `Sanctuary`, 1 vez);
  - no auge do clipe (Animation Event), **300% do dano** em **todos os monstros da tela** e **cura 10%** da vida
    máxima do Cleric;
  - sem paralisia (o usuário escolheu dano + cura).

## Cartas

| Carta (id atual) | Hoje | Depois |
|---|---|---|
| `cleric_cooldown`, `cleric_projectiles`, `cleric_projectile_speed`, `cleric_range` | ambas | ambas (no Julgamento valem no raio; na Benediction, nos orbes lançados) |
| `cleric_shift_cooldown`, `cleric_shift_anim_speed` | ambas | ambas |
| `cleric_prayer_damage` | ambas | ambas (Word of Pain da Ultimate / dano do Santuário) |
| `cleric_prayer_duration` | ambas | **só Julgamento** (o Santuário não tem duração) |
| `cleric_prayer_area` | ambas | **vira "Órbita Larga" da Benediction** (+15% de raio da órbita): as duas Ultimates pegam a tela inteira, então tamanho não serve |
| `cleric_fire_duration` | Penance | Julgamento (Fogo do raio e dos pulos) |
| `cleric_regen`, `cleric_ult_cost_benediction` | Heal | só Benediction |
| `cleric_ult_cost_penance` | Dot | só Julgamento |
| **nova** `cleric_fire_jumps` | — | Julgamento: +1 pulo do fogo × 3 |
| **nova** `cleric_mark_heal` | — | Julgamento: +5% no teto de cura do estouro × 2 (10 → 15 → 20%) |
| **nova** `cleric_orb_damage` | — | Benediction: +dano dos orbes (tabela redonda, como as outras de dano) |
| **nova** `cleric_sanctuary_heal` | — | Benediction: +5% de cura do Santuário × 2 (10 → 15 → 20%) |

Os valores das cartas são redondos e por nível. Badlands do Cleric: revisar os textos de fogo/Oração para os novos
nomes. Loja (item Fé, +1 projétil): continua valendo, raio no Julgamento e orbe na Benediction.

## Auto Play

- Julgamento: o Auto Shift reza quando houver monstros marcados na tela (≥ 3) ou a vida estiver baixa.
- Benediction: o ataque automático mira como hoje (mais próximos no raio). A órbita não depende de Auto Play.

## Textos (EN + pt-BR)

Descrições da spec, das habilidades e das cartas nas duas línguas, pt-BR na planilha `Traducao/textos-ptbr.csv`
(mesmo fluxo do Rogue). Nome: `spec.cleric_penance.name` = "Judgment" / "Julgamento".

## Para quem for construir decidir

- O jeito exato da deformação do fogo (curva de escala, velocidade do pulo), desde que pule 1 por segundo e se alongue
  na direção do pulo.
- Velocidade dos orbes na perseguição e na volta, e velocidade angular da órbita.
- O frame do Animation Event do Santuário (auge visual) e do lançamento dos orbes no `ClericAttack_Benediction`.
- Os sons: reaproveitar os de hoje (cast do raio, Oração, cura), provisórios.
