# Ativação do Cleric (design)

Data: 2026-12-11 · Branch: nova `cleric`, a partir da main · Precedentes: `2026-12-10-rogue-ativacao-design.md`,
`docs/superpowers/plans/2026-12-10-rogue-ativacao.md`.

## Por que

Roteiro pós-alpha: trazer os heróis inativos de volta, um por vez. Depois do Druid e do Rogue, vem o Cleric. A ideia do
usuário: o Cleric é o herói de cura e "magias" — as 2 especializações usam as mesmas habilidades, uma puxando para dano
contínuo (Fogo) e outra para sobreviver (regeneração).

## Como o Cleric é hoje (código)

- Primário: **projétil teleguiado** (`ClericProjectile`), `projectileCount` 1, raio de mira 8. Sem monstro no raio, não
  atira e não gasta recarga (`ShouldConsumeCooldownOnAttack`).
- Ultimate **Oração**: área em volta (raio `prayerRadius`), aplica WordOfPain/paralisia por `prayerDuration` 4 s, dano por
  tick 0,5× (`prayerTickDamageMultiplier`).
- Shift **Reza**: cura em 4 ondas por Animation Event (`healPercentOfMaxHealth` 0,25 = total das 4 ondas).
- Passiva `ClericDamageMultiplier` 2× no projétil.
- Prefab: dano 30, vida 320. Ult e Shift usam os sprites "cleric prey". Botão do Cleric inativo no menu.

## Decisões do usuário (2026-12-11)

1. **Lançar andando:** Ultimate e Reza usam a mesma animação de prece. O usuário criou `Cleric_Prey_Walk`
   (`Assets/Sprites/Heros/Cleric/Cleric_Prey_Walk.png`). As duas podem ser lançadas andando, do mesmo jeito do ataque
   andando: estado parado + gêmeo "_Walk" que troca no mesmo `normalizedTime` (`walkableAttackStates`).
2. **Atributos:** dano **30 → 40**, vida continua 320. `HeroDisplayTable` acompanha (Cleric 40), e o teste de
   `HeroBaseStatsTests` passa a esperar 40.
3. **Passiva 2× sai** ("mt roubada").
4. **Reza cura 10% da vida máxima no total** = 2,5% por onda (4 ondas).
5. **Especializações** (nomes da etapa 4):
   - **Penance** (tags `Dot`, `Cura`, `Projetil`): todas as magias de dano aplicam **Fogo** — o projétil e a Oração.
     A Reza não (só cura).
   - **Benediction** (tags `Cura`, `Projetil`): **regeneração passiva** ao longo do tempo, como a Regeneração da loja.
6. **Item da loja "Fé"**: **+1 projétil por nível nas duas especializações**. Botão já criado pelo usuário:
   `Faith_Button` no Main_Menu (edição dele ainda não commitada — não sobrescrever).

## Abordagem (escolhida)

- **Escolhida:** o mesmo checklist de 7 partes usado no Druid e no Rogue, com a diferença de especialização dentro do
  `Cleric` (`ApplySpecialization` liga Fogo ou regeneração), reaproveitando o Fogo dos status e o `HealContinuous`.
- **Descartada:** sistema novo de "magias" ou de regeneração genérica por spec — só o Cleric pede isso agora; criaria
  diferença entre heróis sem ganho.

## O que construir (checklist de ativação, 7 partes)

1. **Dano pelo caminho certo:** projétil e ticks da Oração por `HeroDamage.Direct(alvo, dano, CardAbility)` (projétil =
   `Primary`, Oração = `Ultimate`) + `BeginPrimaryAttack`. Remove `ClericDamageMultiplier`.
2. **Especializações:** `cleric_penance` (slot 0, `Dot | Cura | Projetil`) e `cleric_benediction` (slot 1,
   `Cura | Projetil`), catálogo, textos EN/PT-BR `spec.<id>.name/desc`, `ApplySpecialization`. Botão do Cleric ativo no
   Main_Menu.
3. **Cartas** (pasta `Assets/Settings/Cards/Upgrades/Cleric/`):
   - Projétil (primário): +1 Projétil, -Recarga, +Alcance de mira, +Velocidade do projétil.
   - Oração (Ultimate): +Área, +Duração, +Dano, -Custo de Energia da Ultimate (texto padrão
     "-{0} Ultimate Energy Cost" / "-{0} de Custo de Energia da Ultimate"; 2 cartas iguais, uma por ícone de spec).
   - Reza (Shift): -Recarga, +Velocidade da Reza (animação mais rápida, as 4 ondas saem antes).
   - Só Penance (`requiredTags Dot`): +Duração do Fogo, +1 s por nível.
   - Só Benediction (sem `Dot`; gate por spec): +Regeneração, +0,5% da vida máxima por segundo por nível.
   - Megas do Badlands: 6, 3 por spec — `badlands_cleric_penance_{primary,shift,ultimate}` e
     `badlands_cleric_benediction_{primary,shift,ultimate}`: +50% dano no projétil, +50% dano na Oração, -40% recarga
     na Reza; texto próprio por spec.
4. **Loja permanente:** 15 comuns + **Fé** (`PermanentStat.ClericFaith` no FIM do enum, 5 níveis, preços
   {50,100,300,500,1000}, entrada no `PermanentUpgradeCatalog`), ligado ao `Faith_Button` em `Content/Cleric`.
   +1 projétil por nível, nas duas specs.
5. **Sons provisórios:** projétil (lançar/acertar), Oração, Reza (por onda), com arquivos ainda não usados de
   `Assets/Sound`.
6. **Polimento visual** (`2026-12-05-pendencias-polimento-outros-herois.md`): luz clara no projétil, clarão suave nas
   curas, rastro branco-dourado no `ClericProjectile`.
7. **Teste em jogo** pelo Main_Menu nos 5 mapas × 2 specs. **Liberado pelo usuário** (task grande): pode rodar Play e
   jogar à vontade para conferir.

Mais:
- **História do Cleric** (`hero.Cleric.story`, EN/PT-BR): reescrever sem a passiva de dano em dobro (o usuário revisa o
  pt-BR pela planilha).
- **Auto Play:** primário mira no monstro mais perto (como já faz); Oração quando houver monstros no raio; Reza quando a
  vida cair (seguir o Druid/Barbarian).
- **Clone (reflexo do herói):** faz o primário e a Oração, como os outros heróis.
- Atualizar a nota do Cleric em `2026-12-05-pendencias-polimento-outros-herois.md`.

## Chamadas minhas (ajustar no teste)

- **Primário sem alvo:** continua como hoje (não atira, não gasta recarga).
- **Fogo da Penance:** 50% do dano do acerto por segundo, 3 s (mesmo número do veneno do Druid/Bloodletter), no acerto
  do projétil e em cada tick da Oração.
- **Regeneração da Benediction:** 1% da vida máxima por segundo via `HealContinuous` (respeita o teto de 8%/s), número
  de cura mostrado a cada 2 s, fonte `StatSource.Skill(...)`.
- **Boss com vários projéteis:** se o "+1 projétil" (cartas + Fé) derreter boss, aplicar a mesma regra de rajada do
  Ranger (`VolleyRules`: só o 1º acerto da leva cheio, o resto 25%). Decidir no teste em jogo.
- "+1 Projétil" vai até o nível 10 (igual a cartas de quantidade parecidas).
- Ícones das cartas novas copiados de cartas parecidas (o usuário troca à mão), como sempre.

## Restrições

- Regras puras em `Assets/Scripts/Core/...` com testes EditMode (TDD): cura por onda (2,5%), regeneração, Fogo,
  quantidade de projéteis (cartas + Fé), troca prece/prece andando.
- Assets pela API do Unity; prefab só com backup (memória "Save de prefab apaga edição do usuário"). O `Cleric.prefab`
  e o `Main_Menu.unity` têm edições do usuário não commitadas — conferir `git diff` antes de salvar.
- Valores redondos. Estáticos zerados entre Plays. `testAlwaysOfferCards` vazio antes de merge/push/build.
- Não mexer no comportamento dos heróis prontos. Não commitar `Icons.png`(.meta) nem `ChakraPetch*.asset`.

## Fica com quem constrói

- Nomes exatos dos estados de prece no Animator e como ligar o gêmeo "_Walk" (seguir `walkableAttackStates`).
- Ganchos exatos do Auto Play e do clone (seguir Druid/Rogue).
- Ordem das tarefas e o arquivo de cada regra.
