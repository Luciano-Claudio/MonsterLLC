# Etapa 1 — Sombras em elipse

Data: 2026-12-05. Faz parte do roteiro `2026-12-05-polimento-visual-design.md`.

## Intenção

Dar profundidade à cena: cada herói, pet e monstro ganha uma elipse escura simples nos pés. Os voadores ganham
a sombra afastada do corpo, para parecer que estão no ar.

## Abordagens

| Opção | Resumo | Decisão |
|---|---|---|
| A — criada pelo código ao nascer | Os controladores criam a sombra em runtime | Não escolhida |
| **B — objeto "Shadow" em cada prefab** | Filho visível e editável na cena | **Escolhida pelo usuário** |
| C — cópia achatada do sprite | Sombra com a silhueta do boneco | Não escolhida: não é elipse e custa o dobro |

## Como funciona

### O objeto "Shadow"

Cada prefab de criatura ganha um filho `Shadow`, com `SpriteRenderer` e o componente `BlobShadow`. "Criatura"
é todo prefab com `EnemyController`, `HeroController` ou `PetController` na raiz: monstros, mini-bosses, bosses,
heróis e pets. Projéteis e áreas de perigo ficam de fora.

### O componente `BlobShadow`

- Roda também no Editor, para a sombra aparecer na cena sem dar Play.
- Campos editáveis: largura e altura **em pixels do jogo**, e opacidade.
- Desenha a elipse por código, em pixel art e sem borda borrada. Elipses do mesmo tamanho reaproveitam o mesmo
  sprite.
- A posição do filho define onde a sombra fica.

### Tamanho inicial

Vem da largura da caixa de acerto da criatura (o collider trigger), convertida para pixels. A altura é cerca de
40% da largura, com valores pares para a elipse ficar centrada. Valores exatos e limites mínimo e máximo ficam
na regra pura `BlobShadowRules`, com testes.

### Voadores

O filho fica mais baixo que o pivô (pivô no meio do corpo) e a sombra fica um pouco menor e mais clara. Lista:
Bat, Flying_Skull, Burning_Skull, Ghost, Wraith, Spectre, Gargoyle, Imp, Observer, Winged, Air_Elemental,
Divine_Angel, Dragon_Hatchling, Fire_Draco, Dragon, Undead_Dragon.

### Desenho

- Mesma camada de desenho da criatura, com ordem bem abaixo. Fica sempre embaixo de qualquer personagem e
  nunca por cima de outro.
- Preta e semitransparente.

### Aparecer e sumir

A sombra segue o sprite principal da criatura. Some quando ele some (`enabled` desligado, Worm enterrado,
teleporte) e esmaece junto com a transparência dele, como na animação de morte.

## Aplicação nos prefabs

- Um script de Editor aplica o filho `Shadow` em todos os prefabs de uma vez.
- Pode rodar de novo sem duplicar: pula quem já tem `Shadow`.
- Segurança:
  - árvore git limpa antes de rodar;
  - backup dos prefabs;
  - `git diff` conferido depois, prefab por prefab, procurando qualquer mudança além do filho novo.

Depois disso, o usuário ajusta à mão quem ficar estranho.

## Fora do escopo

- Sombras projetadas (ShadowCaster2D).
- Sombra de props do mapa (árvores, rochas).
- Sombra de projéteis.

## Testes

- Regras puras (`BlobShadowRules`):
  - tamanho a partir da largura, com os limites;
  - máscara da elipse (quais pixels entram);
  - opacidade final a partir do estado do sprite dono.
- Eval no Editor: um prefab de exemplo ganha a sombra com o tamanho e a posição esperados, e uma segunda
  execução não duplica.
