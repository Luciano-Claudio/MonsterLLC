# Etapa 7 — Contorno no herói/pet + aura em boss e mini boss

> **Atualização (2026-12-05, depois do teste):** o usuário não gostou do contorno no herói e no pet; foi removido.
> Ficou só a aura pulsando em boss e mini boss.

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md` (última etapa).

## Intenção

Achar o herói e o pet num relance no meio da horda, e saber de longe quem é o perigo grande (boss e mini boss)
sem ler barra nenhuma.

## O que já existe (levantado)

- **Sprites:**
  - herói, pet e monstros usam Sprite-Lit-Default;
  - flash de dano e gelo pintam o `SpriteRenderer.color`.
- **Folhas dos sprites:**
  - todas as do herói (198) estão em malha **Full Rect**, com sobra transparente em volta de cada quadro, então
    o contorno de 1 px cabe;
  - dos monstros, 446 são Full Rect e 14 são Tight. Nas Tight o contorno pode cortar na borda.
- **"Elite" não existe no código.** Os perigos grandes são `IsBoss` e `IsMiniBoss` no `EnemyController`.
- **Pet:** `PetController`, com `SpriteRenderer` próprio.
- **Precedente:** a etapa 6 já fez a cópia do Sprite-Lit-Default com mudança no shader
  (`MonsterLLC/Sprite-Lit-Sway`). Esta etapa repete o caminho, sem Shader Graph.

## Decisões (minhas, o usuário pode mudar)

### Shader

- `MonsterLLC/Sprite-Lit-Outline`: cópia do Sprite-Lit-Default.
- Pixel transparente com vizinho opaco (cima, baixo, esquerda, direita, 1 texel) vira contorno de 1 px.
- O contorno continua reagindo à luz: à noite ele escurece junto com o resto.
- O flash vermelho e o gelo **não** pintam o contorno: ele usa a cor própria e só herda a transparência do
  sprite.
- Cor e pulso por objeto (MaterialPropertyBlock).

### Cores

| Quem | Contorno |
|---|---|
| Herói | branco-quente (1, 0,95, 0,8), alfa 0,8, fixo |
| Pet | o mesmo branco-quente, alfa 0,5 (mais discreto que o herói) |
| Boss | **vermelho** (1, 0,25, 0,2), pulsando 1 vez por segundo entre alfa 0,4 e 1 |
| Mini boss | **dourado** (1, 0,75, 0,25), pulsando do mesmo jeito |

- O contorno claro foi escolhido porque os sprites (Minifantasy) já têm contorno escuro: um contorno escuro a
  mais quase não apareceria.
- O pulso para com a pausa.

### Encaixe no código

- Componente `SpriteOutline`, que troca o material só se o atual for o Sprite-Lit-Default (material especial fica
  como está).
- Quem adiciona:
  - herói: pelo `HeroActionFx`;
  - pet: pelo `PetController.Awake`;
  - boss e mini boss: no spawn, quando a flag é ligada.
- Material em `Resources/Visual/SpriteLitOutline.mat`, gerado por menu.

## Anti-metas

- Contorno em monstro comum: a horda viraria um mar de linhas.
- Contorno grosso ou borrado: sempre 1 px.
- Brigar com o flash de dano, o gelo ou a dissolução da morte.

## Fora do escopo

- Os outros 7 heróis.
- Aura com partículas ou luz: só o contorno pulsando.

## Testes

- **Regras puras:**
  - alfa do pulso entre 0,4 e 1 a 1 Hz;
  - cor por tipo (herói, pet, boss, mini boss).
- **Eval:**
  - herói, pet e boss recebem o material de contorno com a cor certa;
  - material especial não é trocado;
  - o shader compila.
- Calibração final com o usuário jogando.
