# Ultimate por clone — design (2026-12-11)

## Por quê
Jogadores dizem que a Ultimate é "irrelevante": ela trava o herói na animação e faz ele perder vários ataques
primários, que dão mais dano (no resumo de um jogador, o Salto do Barbarian fez 4% do dano e o Golpe Rachador, 35%).
Com a mudança, a Ultimate passa a ser um bônus por cima do primário, sem custo de tempo.

## Como fica (decisões do usuário)
1. Ao usar a Ultimate, o herói **não entra na animação da Ultimate** e **não para o que está fazendo**: o primário
   continua saindo normalmente, inclusive se já estava no meio de um.
2. Sai um **clone da Ultimate** ao lado do herói, com a fumaça de aparecer do clone da carta.
3. O clone **fica parado onde nasceu**, faz a animação da Ultimate e, no evento de impacto dela, solta o efeito da
   Ultimate saindo dele. Depois **some com a fumaça**, igual ao clone da carta.
4. **Mira:**
   - Ultimate de projétil (bola de fogo do Mage, bomba do Sangramento, lâminas do Barbarian): mira no mouse.
   - Com Auto Play da Ultimate ligado: projétil vai no monstro mais perto.
   - Ultimate em área (Oração do Cleric, Folhas e Cabeçada do Druid, facas do Ranger): com Auto Play, onde tem mais
     monstros juntos (ver "Decisões minhas" abaixo).
5. **Exceções** (ficam como hoje, o herói faz a Ultimate ele mesmo): Rogue **Bombardeiro** (o pulso acompanha o
   herói). No futuro, Paladin e Assassin também.

## Decisões minhas (corrigir se estiver errado)
- **Ultimate em área com Auto Play:** o clone nasce no meio do maior grupo de monstros que estiver dentro do alcance
  da Ultimate a partir do herói (mesmo cálculo de "maior grupo" que o Auto Play já usa). Sem Auto Play, nasce ao
  lado do herói.
- **Conta como a Ultimate do herói, não como clone da carta:** o dano aparece no resumo como "(Ultimate)", os abates e
  a energia seguem as regras do herói (inclusive a trava de energia depois da Ultimate), e roubo de vida e outros
  efeitos do herói valem.
- **Cartas da Ultimate valem no clone:** dano, área, Leque, Estilhaçada, Segunda Rajada, velocidade de animação.
  A carta "Ultimate Automática" também solta o clone.
- O clone da Ultimate não leva dano, não tem colisão e não conta para o limite de pets. É separado do clone da carta,
  que continua igual.
- Aparência: a mesma do clone da carta (cópia translúcida), usando os prefabs `Clone_<Herói>` que já existem.

## Heróis
| Herói | Ultimate | Como fica |
|---|---|---|
| Barbarian | Salto (lâminas) | clone |
| Ranger | Facas em volta (+ Segunda Rajada) | clone |
| Mage | Bola de fogo | clone |
| Druid | Folhas (Floresta) / Cabeçada (Feral) | clone, na forma atual do herói |
| Rogue Sangramento | Bomba | clone |
| Rogue Bombardeiro | Pulso que acompanha | **como hoje** |
| Cleric | Oração | clone |

## Fora do escopo
Balanceamento de dano da Ultimate (fica para depois, a pedido do usuário).

## Teste
Testes unitários das regras (mira, local de nascer, exceção) e teste em Play nos heróis da tabela, pelo Main_Menu.
