# Balanceamento ×10 — tabelas derivadas do modelo

Gerado por `.superpowers/tools/evals/balance-tables.cs` a partir de `Assets/Scripts/Core/Balance/BalanceModel.cs` (spec: `2026-12-10-balanceamento-x10-design.md`, seção 6). Valores já ×10.

## Monstros por tier (melee típico)

| Tier | Vida | Dano por golpe | Boss: vida (fator) | Velocidade | Hoje ×10: vida / dano / boss |
|---|---|---|---|---|---|
| 1 | 39 | 17 | 388 (×10) | 2,50 | 69 / 23 / 2.760 |
| 2 | 121 | 34 | 1.208 (×10) | 2,56 | 104 / 35 / 4.140 |
| 3 | 376 | 67 | 3.757 (×10) | 2,61 | 155 / 52 / 6.212 |
| 4 | 1.637 | 168 | 18.706 (×11,4) | 2,67 | 233 / 78 / 9.316 |
| 5 | 3.835 | 283 | 43.823 (×11,4) | 2,72 | 349 / 116 / 13.972 |
| 6 | 6.901 | 560 | 94.885 (×13,8) | 2,78 | 524 / 175 / 20.960 |
| 7 | 8.659 | 644 | 119.068 (×13,8) | 2,83 | 786 / 262 / 31.440 |
| 8 | 12.834 | 953 | 179.671 (×14) | 2,89 | 1.179 / 393 / 47.156 |
| 9 | 19.250 | 1.191 | 218.171 (×11,3) | 2,94 | 1.768 / 590 / 70.736 |
| 10 | 25.667 | 1.191 | Divine God: 210.815 | 3,00 | 2.653 / 884 / 106.104 |

## Jogador (build de dano, média dos 5 heróis)

| Tier | DPS sem loja | DPS loja parcial | DPS loja cheia | Vida parcial | Build de vida: DPS / vida (parcial) |
|---|---|---|---|---|---|
| 1 | 76 | 78 | 79 | 504 | 73 / 546 |
| 2 | 223 | 242 | 252 | 1.008 | 205 / 1.286 |
| 3 | 659 | 751 | 807 | 2.017 | 572 / 3.026 |
| 4 | 1.946 | 2.338 | 2.585 | 4.038 | 1.596 / 7.123 |
| 5 | 4.383 | 5.478 | 6.186 | 6.794 | 3.446 / 13.536 |
| 6 | 6.758 | 8.626 | 9.854 | 8.967 | 5.195 / 19.063 |
| 7 | 8.392 | 10.824 | 12.436 | 10.302 | 6.378 / 22.622 |
| 8 | 9.872 | 12.834 | 14.808 | 11.432 | 7.440 / 25.722 |
| 9 | 9.872 | 12.834 | 14.808 | 11.432 | 7.440 / 25.722 |
| 10 | 9.872 | 12.834 | 14.808 | 11.432 | 7.440 / 25.722 |

## Perfis de loja no tier 8 (build de dano, cercado)

| Loja | Tempo pra matar um comum | % da vida perdida/s | Aguenta cercado (com regen da loja) |
|---|---|---|---|
| None | 1,30 s | 25% | 4,0 s |
| Partial | 1,00 s | 20% | 5,1 s |
| Full | 0,87 s | 17,3% | 6,2 s |
