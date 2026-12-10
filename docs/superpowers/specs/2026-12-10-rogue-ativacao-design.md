# Ativação do Rogue (design)

Data: 2026-12-10 · Branch: `druid` (ou uma nova `rogue`, a partir da main) · Precedente: `docs/superpowers/plans/2026-12-09-druid-ativacao.md`.

## Por que

Roteiro pós-alpha: trazer os outros heróis de volta, um por vez. O Rogue é o próximo. A ideia do usuário: as 2 especializações
do Rogue jogam com as MESMAS habilidades em papéis trocados, para cada uma ter outra cara sem arte nova.

## Como o Rogue é hoje (código)

- Primário: **pulso** em área em volta do Rogue (`RoguePulseArea`, dano por tick, `pulseDuration` 3 s, tick 1 s).
- Shift: **cambalhota** (imune enquanto rola, empurra sem dano).
- Ultimate: **bomba** lançada na mira (`RogueBomb`, 4× o dano, raio 2,5).
- Ganha 4× energia por abate (`UltimateEnergyMultiplier`).
- Dano passa por `enemy.TakeDamage` (sem `HeroDamage.Direct`); botão do Rogue inativo no menu.

## Decisões do usuário (2026-12-10)

### Bloodletter (tags `Dot`, `UltProjectile`) = o Rogue de hoje
- Primário pulso, Shift cambalhota, Ultimate bomba.
- Todo ataque aplica **Poison**.
- `UltProjectile`: os itens Ultimate em Leque/Estilhaçada valem na bomba da Ultimate.

### Bombardier (tag `Projectile`)
- **Troca** primário e Ultimate: primário = bomba, Ultimate = pulso. Shift igual.
- **Não** ganha mais energia que o normal (perde o 4×).
- Bomba do primário: quantidade sobe com cartas, aberta em leque a partir do mouse, mesma conta dos martelos do
  Paladin (`GetHammerAngles`), **sem limite** de quantidade.
- Cartas de projétil valem nas bombas (teleguiado, divisão, ricochete, tamanho, velocidade, Magnetita...).
- Ultimate = pulso **mais forte, mais longo e com o dobro da área**. As cartas de upgrade dele só aumentam
  **duração e dano**, nunca área.
- Barra de skills: os ícones do primário e da Ultimate trocam de lugar.

## Abordagem (escolhida)

- **Escolhida:** a troca mora dentro do `Rogue`, decidida em `ApplySpecialization` (igual ao `isFeral` do Druid).
  Ícones pela troca que já existe (`GameEvents.ActionIconOverrideChanged`, usada pelo urso do Druid e pela forma
  sombria do Assassin).
- **Descartada:** sistema geral de "trocar botões" no `HeroController` — mexe em energia, cartas, Auto Play e HUD
  dos 4 heróis prontos só pelo Rogue. Se outro herói pedir, extrai depois.

## O que construir (checklist de ativação, 7 partes)

1. **Dano pelo caminho certo:** pulso, bomba e cópias por `HeroDamage.Direct(alvo, dano, CardAbility)` com a
   habilidade do BOTÃO (Bombardier: bomba = `Primary`, pulso = `Ultimate`; Bloodletter: o contrário). Isso liga hit
   stop, crítico e as cartas de dano da habilidade certa.
2. **Especializações:** `rogue_bloodletter` (slot 0, `Dot | UltProjectile`) e `rogue_bombardier` (slot 1,
   `Projectile`), catálogo, textos EN/PT-BR, `ApplySpecialization`. Botão do Rogue ativo no Main_Menu.
3. **Cartas separadas por especialização** (lição do Druid: mesma tecla, coisa diferente). `requiredTags` `Dot` =
   só Bloodletter, `Projectile` = só Bombardier; Shift sem tag (é igual nas duas).
   - Megas do Badlands: 3 por especialização (primário, Shift, Ultimate), texto próprio.
   - Bloodletter: pulso (recarga, área, duração), bomba da Ultimate (recarga, área, velocidade de animação).
   - Bombardier: bomba (+1 bomba por nível, área da explosão, recarga), pulso da Ultimate (duração, dano, recarga — **sem área**).
   - Shift: recarga, velocidade de animação.
4. **Loja permanente:** 15 comuns + 1 específico no botão que o usuário nomeou em `Content/Rogue` (ver abaixo).
5. **Sons provisórios:** pulso, bomba (lançar/explodir), cambalhota, com arquivos ainda não usados de `Assets/Sound`.
6. **Polimento visual:** itens do Rogue em `2026-12-05-pendencias-polimento-outros-herois.md` (sombra da bomba, luz do
   pavio, fagulha, nuvem na cambalhota, `PixelTrail` na bomba).
7. **Teste** pelo Main_Menu nos 5 mapas × 2 especializações.

Mais:
- **Auto Play:** Bombardier mira a bomba no monstro mais perto; o pulso (nas duas) dispara quando houver monstro no raio.
- **Clone (reflexo do herói):** o clone do Rogue faz o primário e a Ultimate da especialização, como os outros heróis
  (spec `2026-12-10-clone-reflexo-design.md`).
- Atualizar a nota do Rogue em `2026-12-05-pendencias-polimento-outros-herois.md` (seção Tags).

## Chamadas minhas (ajustar no teste)

- **Bloodletter mantém o 4× de energia** ("vai ser o Rogue atual"); Bombardier fica 1×.
- **Poison do Bloodletter:** 50% do dano do acerto por segundo, 3 s (mesmo número do veneno da vinha do Druid),
  no tick do pulso e na explosão da bomba. A cambalhota não dá dano, então não envenena.
- **Bomba do primário (Bombardier):** dano 1× (primário normal), raio da explosão 1,5 (a da Ultimate é 2,5),
  1 bomba de base; leque com o mesmo espaçamento dos martelos do Paladin. "Sem limite" = a conta do leque não tem
  teto; a carta "+1 bomba" vai até o nível 10 (igual à Thunder Storm do Barbarian). O item Ultimate em Leque não
  aparece para o Bombardier (sem `UltProjectile`).
- **Pulso da Ultimate (Bombardier):** dano por tick 3×, duração 6 s (o primário dura 3), área 2×.
- **Boss com várias bombas:** a mesma regra da rajada do Ranger — numa leva de bombas, só a 1ª explosão acerta o boss
  ou mini boss cheia; as outras, 25% (`VolleyRules`). Senão o leque derrete boss como o Ranger derretia.
- **Item específico da loja:** "Explosivos" — Bombardier +1 bomba no primário por nível; Bloodletter +10% de área do
  pulso por nível (mesmo formato do "Natureza" do Druid, 1 item com efeito por especialização). 5 níveis, preços do Druid.
- Ícones das cartas novas copiados de cartas parecidas (o usuário troca à mão), como sempre.

## Restrições

- Regras puras em `Assets/Scripts/Core/...` com testes EditMode (TDD): espaçamento do leque sem limite, números do
  pulso por especialização, energia por especialização, Poison.
- Assets pela API do Unity; prefab só com backup (ver memória "Save de prefab apaga edição do usuário").
- Valores redondos. Estáticos zerados entre Plays. Teste em Play a partir do Main_Menu (`Temp/play-from-menu.sh`).
- Não mexer no comportamento dos 4 heróis prontos.

## Fica com quem constrói

- Ganchos exatos do Auto Play e do clone (seguir o Druid/Ranger).
- Como a `RogueBomb` recebe os efeitos de `ProjectileCards` (seguir a `RangerKnife`: `Launch` + `Steer` + filhas).
- Ordem das tarefas e o arquivo de cada regra.
