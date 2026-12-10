# Clone = reflexo do herói (design)

Data: 2026-12-10. Substitui a parte "Clone" de `2026-12-10-cartas-impactantes-leva1-design.md`.

## Por quê

O clone da 1ª leva é um pet que só imita as animações e o primário. O usuário quer que ele seja **o reflexo do herói
naquele momento do jogo**: os mesmos poderes, cartas, especialização e números. A única diferença é que começa com
energia 0 e não coleta nada.

## Decisões do usuário

- Continua sendo **pet com a cara do herói** (não um segundo herói jogável), translúcido, invulnerável, sem trazer os
  pets/armas do herói, nascendo e sumindo com a fumaça do Assassin.
- **Duração:** 8 s no nível 1, +2 s por nível → 16 s no nível 5.
- **Recarga:** 40 s no nível 1, −1 s por nível → 36 s no nível 5 (substitui o −5 s por nível).
- **Ultimate:** energia própria começando em 0; quando enche, solta a ult do herói.
- **Shift:** só quando dá ou aumenta dano. Usam: Fúria (Barbarian) e Rugido (Druid Feral). Não usam: camuflagem
  (Ranger), teleporte (Mage), Coruja (Druid Floresta).
- **Cartas:** copia todas, **menos as de utilidade** (coleta, ímã, raio de coleta, ouro, XP).

## Como fica

### Números do herói (lidos a cada golpe, então seguem o herói ao vivo)

- **Dano:** o golpe do clone passa pela **mesma conta do primário/ult do herói**, incluindo crítico e efeitos "ao acertar"
  das cartas e da especialização (sangramento, rachadura, fogo da Imolação...).
  - Barbarian/Feral: hoje o golpe corpo a corpo do clone pula `HeroDamage.Direct`; passa a usar.
  - Ranger/Mage/Druid Floresta: já usam o cálculo do herói (flecha, chama, vinhas).
- **Projéteis/tamanho:** mesmas contas do herói (quantidade de flechas e vinhas, tamanho do ataque, tamanho do corpo).
- **Velocidade:** de movimento e de ataque (recarga do primário e velocidade da animação) iguais às do herói.

- **Vida:** cartas que dão dano a partir da vida (máxima ou atual) usam a **vida do herói** (decisão do usuário).

### Efeitos de carta em volta do herói → em volta do clone

Cinder Halo (chamas orbitando), Chamado de Meteoros, Abismo, Rastro de Chamas e Avatar acontecem também em volta do
clone, cada um com **relógio próprio do clone** (começam do zero quando ele nasce). Avatar no clone = clone 4× e dourado.

### Cartas que dependem de tomar dano → soltam sozinhas no clone (decisão do usuário)

O clone é invulnerável. As cartas que só disparam quando o herói toma dano **disparam sozinhas no clone, sem precisar
de dano**, sempre que a recarga da carta (no relógio do clone) termina:
- **Armadura de Espinhos (Thornwake):** espinhos em volta do clone a cada `thornCooldown` (0,5 s hoje). A quantidade e
  o dano são os do herói (dano = % da vida máxima do herói).
- **Adrenalina:** onda de choque (empurra e atordoa) em volta do clone a cada `adrenalineCooldown` (20 s hoje). A parte
  de "vida baixa" não se aplica.
- Scars of Battle: só defesa, nada no clone.

Cartas que disparam **ao usar o Shift** (ex.: Spirit Link: raios + energia) disparam quando o **clone** usa o Shift;
os raios saem em volta do clone e a energia vai para o clone.

### Energia e ultimate

- Energia do clone começa em 0. Máximo = o do herói (com os mesmos multiplicadores de carga necessária).
- Ganha energia: (a) por **monstro que o próprio clone mata**, com a mesma conta do herói (cartas de energia por abate,
  loja, perks); (b) pelas cartas de energia **ao acertar** (ex.: Affliction Harvest, Spirit Link) quando o acerto é do
  clone. Essa energia vai **só para o clone**, nunca para o herói.
- Cheio → toca a animação de ult (clipe do herói) e solta a ult do herói a partir do clone, com o dano de ult do herói:
  - Barbarian: salto com impacto.
  - Ranger: leque de facas.
  - Mage: bola de fogo + fogo no chão.
  - Druid Floresta: feitiço de folhas.
  - Druid Feral: Cabeçada + rachadura.
- Depois da ult, o clone volta a carregar do 0 (mesma janela de bloqueio pós-ult do herói).

### Shift

- O clone usa sozinho pela **regra do Auto Shift** do herói, com a recarga do Shift do herói.
- Barbarian: Fúria (o bônus da Fúria vale para os golpes do clone enquanto ela dura).
- Druid Feral: Rugido (puxa, atordoa, bônus de dano do Shift).

### O que o clone NÃO tem

- Coleta, ímã, ouro, XP.
- Defesa e cura: não fazem nada porque ele é invulnerável.
- Invocações: pets, Matilha, Arma Desperta, outro Clone.
- Os golpes do clone **não** contam para contadores do herói ("a cada N ataques", combos) e não enchem a energia
  do herói.

## Restrições

- Sem arte nova: as animações de ult/Shift do clone saem dos clipes do herói (`CloneAnimatorBuilder`).
- Números redondos; tudo que o clone faz para na pausa.
- Nada pode vazar entre runs (estáticos zerados; domain reload desligado).

## Abordagens consideradas

1. **Segundo herói de verdade** (prefab do herói com Auto Play) — reflexo "de graça", mas ~25 arquivos assumem um só
   herói (alvo dos monstros, HUD, câmera, coleta, relógios das cartas). O usuário descartou: "pode ser pet com a cara".
2. **Pet com o herói como "fonte"** (escolhida) — o clone pede ao herói "faça seu golpe/ult/Shift a partir de mim";
   as contas são as do herói, os relógios e a energia são do clone.

## Deixado para o construtor

- Como o herói calcula os golpes "a partir do clone" (origem e direção como parâmetros) sem duplicar código.
- Como separar "quem acertou" (herói ou clone) para a energia e os contadores.
- Quais cartas exatas são "utilidade" (lista a partir do enum `CardStat`, conferida no plano).
