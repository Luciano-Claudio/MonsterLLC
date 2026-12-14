# Paladin — rework das especializações (Divine Aegis "cargas de escudo" × Judgment "Martelo do Céu")

Data: 2026-12-14. Branch: `rebalanceamento`. Aprovado pelo usuário na conversa de 2026-12-14 ("aprovado pode montar!").
Precedentes: reworks do Cleric (`2026-12-14-cleric-rework-especializacoes-design.md`), Rogue, Druid, Mage, Ranger e Barbarian.

## Por quê

Hoje as duas specs do Paladin jogam igual: mesmo martelo, mesmo Golpe de Escudo e mesmas Espadas Orbitando. A diferença
é uma bolha a cada 30 s (Divine Aegis) ou atordoar em todo acerto (Judgment). O usuário quer manter o jeito de cada
uma e mudar só duas coisas: no Aegis, o escudo deixa de vir pelo tempo e vem do que o jogador faz; no Judgment, a
Ultimate vira um martelo gigante que cai do céu e junta a tela inteira antes do golpe.

## Objetivos

- **Divine Aegis** (`paladin_divine_aegis`, tags 48): igual a hoje (martelo, Golpe de Escudo, Espadas Orbitando), mas
  **sem a bolha a cada 30 s**. O **Shift dá +1 carga** e a **Ultimate dá +2 cargas** de escudo. As cargas **somam na
  mesma bolha**: cada carga = 1/4 da vida atual (com a carta Greater Aegis aumentando, como hoje); teto = vida máxima.
- **Judgment** (`paladin_judgment`, tags 16): igual a hoje (atordoa com o martelo, o Golpe de Escudo e tudo), mas a
  Ultimate é o **Martelo do Céu**, a 2ª maior magia do jogo (sprites 256×256 do usuário).
- Cada spec só recebe as cartas que funcionam nela.
- O Cleric deixa de ter o mesmo nome: a spec `cleric_penance` volta a se chamar **Penance / Penitência**.

## Fora do escopo

- Arte nova além da que o usuário já fez (`Fall_Hammer.png`, `Impact_Hammer.png`, ícone `Heros_Skills/Paladin/Ult_Hammer.png`).
- Mudar martelo, Golpe de Escudo ou Espadas Orbitando (as duas specs).
- Sons novos (usar provisórios existentes).

## Não pode acontecer

- Chefe ou mini-chefe ser puxado (decisão do usuário; `AbyssRules.ShouldPull` já exclui).
- O clone entrar no meio dos monstros: ele aparece **ao lado do herói** (decisão do usuário).
- A bolha nascer sozinha pelo tempo no Aegis.

## Abordagens

1. **Ultimate por clone + puxão já existente (escolhida).** O Judgment passa a usar o caminho da Ultimate por clone
   (`UltimateByClone`, como Cleric/Rogue) com `UltimateCloneIsArea = false` (clone ao lado do herói). No evento da
   Ultimate do clone (`CloneUltimate`), nasce o Martelo do Céu no alvo. O puxão usa `HeroStateCardEffects.PullAround`
   (Cabeçada do Druid / Abismo), que já exclui chefes e respeita parede.
2. Herói solta o martelo sem clone — descartada: o usuário pediu clone.
3. Puxão novo próprio — descartada: duplica `PullAround`.

## Como funciona

### Divine Aegis — cargas de escudo
- Começa a run (e cada troca de spec) **sem escudo**; não existe mais o timer de 30 s (`PaladinRules.BubbleInterval` sai).
- `PaladinRules.ChargeHealth(current, max, cardLevel)` = hoje `BubbleHealth` (1/4 da vida atual, mínimo 5% da máxima,
  × (1 + 25% × nível da Greater Aegis)).
- `PaladinRules.AddCharges(shield, charges, current, max, cardLevel)` = `min(shield + charges × ChargeHealth, max)`.
- Shift (no começo do golpe): +1 carga. Ultimate (no clique, junto das espadas): +2 cargas.
- Escudo sai do zero → `DomeStart` (como hoje). Já tinha escudo → só soma (sem replay da animação). Quebra → `DomeEnd`,
  Shield Battery continua valendo.
- Absorção igual a hoje (o hit que estoura é absorvido inteiro; golpe do Divine God ignora).

### Judgment — Martelo do Céu
- Ultimate pelo clone; clone ao lado do herói (`UltimateCloneIsArea => false` no Judgment). O Aegis continua sem clone
  (espadas filhas do herói).
- **Alvo** (no evento da Ultimate do clone): o chefe vivo na tela mais perto do herói; sem chefe, o ponto com mais
  monstros na tela (`UltimateCloneRules.SpawnPoint(..., auto: true, area: true, ...)`); sem monstros, na frente do clone.
- **Queda** (1 s): `Fall_Hammer` (6 quadros em loop) desce de cima até o alvo. No começo da queda, **todos os monstros
  vivos na tela** (menos chefes) são puxados para o centro em 1 s (`PullAround(center, alvos, 1f)`).
- **Impacto**: `Impact_Hammer` (15 quadros, some no fim). No 1º quadro: **400%** do dano do herói
  (× `UltimateDamageMultiplier` × central × cartas de dano da Ultimate) em todos num raio de **6** (× cartas de área da
  Ultimate), com **2 s de atordoamento** (Stun). Fonte do acerto = o clone (`CloneSource`). Luz forte + tremor no impacto.
- Ícone do HUD da Ultimate no Judgment: `Ult_Hammer` (override como o Rogue/Mage/Cleric fazem).

### Cartas
- **Só do Aegis** (`requiredTags = Shield (32)`): Blade Choir, Whirling Steel, Lasting Blades, Sharpened Blades.
- **Novas, só do Judgment** (`requiredTags = Tank (16)`, `excludedTags = Shield (32)`):
  - `paladin_sky_hammer_damage` "Heavier Hammer": Ultimate/Damage, mesmo formato e valores da Sharpened Blades.
  - `paladin_sky_hammer_area` "Wider Impact": Ultimate/Area +15% por nível, até 5.
- Greater Aegis: texto passa a falar de "carga de escudo". Textos das specs, Shift, Ultimate e Badlands Tribunal
  revistos para o Martelo do Céu.
- Nenhuma carta de Badlands nova; as 3 do Judgment continuam (a da Ultimate passa a valer no Martelo do Céu).

## Números (valores redondos, propostos e aceitos)

| O quê | Valor |
|---|---|
| Carga de escudo | 1/4 da vida atual (mín. 5% da máxima) × Greater Aegis |
| Shift / Ultimate | +1 / +2 cargas |
| Teto do escudo | 100% da vida máxima |
| Queda do martelo / puxão | 1 s |
| Dano do impacto | 400% |
| Raio do impacto | 6 |
| Atordoamento | 2 s |

## O que fica para quem constrói

- Altura de onde o martelo começa a cair, fps dos clipes (casar com a duração de 1 s da queda), ordem de desenho.
- Prefab `SkyHammer` montado por builder de Editor (como `ClericArtBuilder`), sem Animator se for mais simples (troca de
  sprite por código).
- Risco conhecido: o anel desenhado no `Impact_Hammer` é maior que o raio 6; se ficar estranho, o usuário ajusta.
