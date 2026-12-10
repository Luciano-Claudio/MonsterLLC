# Resumo final da run — design

Data: 2026-12-10 · Branch: `feedback` · Origem: feedback da alpha 0.3 ("resumo final extremamente completo").

## Intenção
No fim da run (morte ou vitória) o jogador vê **o que carregou a build**: qual skill e qual carta bateram mais, quanto ele tankou, quanto cada coisa reduziu de dano, curou, deu de vida. Pedido do usuário: "extremamente completo, tudo que for interessante o jogador saber".

## Metas
- Manter o que já existe (resultado, tempo sobrevivido, gold gerado).
- Contar por **fonte** (skill, carta, pet, DoT, loja, perk) o dano causado, o dano evitado, a cura e a vida máxima.
- Abates: monstros, mini bosses, bosses.
- Visual no estilo dos créditos, fundo `Shop_Painel_1` (mais largo), igual no Game Over e no Victory (só o título muda).
- EN + pt-BR (rótulos em `UiStrings`; nomes de carta/skill já traduzidos).

## Não-metas
- Histórico entre runs / estatísticas globais.
- Gráficos de linha no tempo.
- Heróis inativos.

## Anti-metas
- Número errado ou que não soma (ex.: % de dano somando 130%). As fontes de cada aba somam o total da aba.
- Fonte esquecida virando dano sumido: o que não tiver etiqueta aparece como "Outros", nunca some.
- Valor fixo: tudo pelo `LargeNumberFormatter` (sobrevive ao ×10).

## Abordagens (escolhida: A)
- **A — Etiqueta de fonte (escolhida).** Static "fonte atual" (mesmo padrão do `DamageTextFlags.Crit`) ligada em volta de cada ponto de dano/cura; o contador lê no ponto central (`EnemyController.TakeDamage`, tick de DoT, `HeroController.Heal`). Sem etiqueta → "Outros". Incremental e sem quebrar nada.
- B — Fonte como parâmetro obrigatório em `TakeDamage`/`Heal`: o compilador pega tudo, mas mexe em ~64 chamadas e nas assinaturas usadas por monstros/armadilhas. Recusada: diff e risco grandes.
- C — Só botões + DoT + pets: não responde "qual carta carregou". Recusada.

## Como fica

### Dados — `RunStats` (novo, Core, regras puras + acumulador)
- Fonte = id estável + nome traduzível: skill (`skill.<specId>.<slot>` → nome do tooltip), carta (`card.<id>` → título), pet, DoT (`Veneno`, `Sangramento`, `Fogo`…), loja permanente, perks, "Base", "Outros".
- Etiqueta: `DamageSource.Current` (static) + `using (DamageSource.Push(src))`; `HeroDamage.Direct` já sabe o botão (CardAbility) — a etiqueta da skill sai dali; DoT leva a fonte que aplicou o status (guardada no `StatusEffectController` quando aplicado).
- Zera no início da run (junto com `CardRunStateReset`), lido pela tela no fim.
- Eventos existentes reaproveitados: `OnEnemyKilledDetailed` (abates/boss), `OnMiniBossKilled`, `OnFinalBossKilled`, `OnDamageBlocked` (escudo), `OnHealReceived`, `OnCardGranted` (+ minuto da run).

### Dano evitado e vida — divisão por fonte
- **Redução:** em `HeroController.TakeDamage`, o dano antes e depois de cada etapa (redução de mundo/cartas/`ExtraReduction` com teto, condicional da skill, Avatar). Dentro de uma etapa somada (várias cartas de resistência), cada fonte leva a parte proporcional ao seu valor. Escudo absorvido = fonte do escudo. Imunidade (Fúria Final, rolagem, Coruja, transformação) conta o golpe inteiro como evitado por aquela fonte.
- **Vida máxima:** decomposição dos fatores de `EffectiveMaxHealth` (perks, Central, cartas, loja, Titan) — vida base + quanto cada fator somou; fatores multiplicados divididos pela regra do log (cada um leva `ln(fator)/ln(total)` do ganho), para as partes somarem o ganho real.

### Conteúdo — 6 abas
1. **Resumo:** Vitória/Derrota, herói + especialização, mapa, tempo, nível final, gold gerado, monstros / mini bosses / bosses mortos, dano total, DPS médio, maior golpe (valor + fonte), críticos (quantidade e %), dano recebido, cura total, vezes que escapou da morte (Cheat Death/Ember/Revival), baús abertos, vendedores visitados, rerolls usados, cartas pegas.
2. **Dano:** por fonte, ordenado: valor, % do total, barra, acertos, críticos, maior golpe. DoT por tipo separado. Inclui pets e clone.
3. **Defesa:** dano tankado, golpes recebidos, maior golpe recebido, monstro que mais machucou; dano evitado por fonte (redução, skill, escudo, imunidade) com valor e %.
4. **Cura:** por fonte, valor e %; cura desperdiçada (com vida cheia) em linha à parte.
5. **Vida:** vida base, vida final, quanto cada fonte somou.
6. **Build:** cartas pegas com nível final e minuto em que entrou (Itens / Upgrades / Stats separados), especialização, compras da loja permanente ativas.

### Tela
- Os dois painéis da cena (`GameOver_Painel`, `Victory_Painel`) trocam o fundo para `Shop_Painel_1`, escala inteira de pixel art, centralizado; título dourado 72, seção 46, corpo 38, nota 28 (padrão dos créditos/menu). Ajuste **por painel**, nunca rodar o restyle inteiro do menu.
- Linha de abas no topo do painel; conteúdo da aba numa lista com rolagem (ScrollRect + Mask); linha = nome | valor | % | barra fina.
- `RunSummaryScreen` preenche as abas a partir de `RunStats`; os campos atuais (tempo, gold, botão) continuam.
- Conferência visual por screenshot em preview scene (técnica dos créditos), sem Play.

## Decidido pelo construtor (minhas chamadas)
- Abas em vez de 4 colunas (o usuário pediu "tudo que for interessante" — colunas não cabem).
- Lista exata de estatísticas acima (usuário delegou: "tudo q vc pensar").
- Regra do log para dividir vida máxima multiplicada; proporcional para reduções somadas.
- "Monstro que mais machucou" depende de etiquetar o atacante no dano ao herói; se algum dano vier sem atacante, entra em "Outros".
- Testes: EditMode nas regras puras (divisão proporcional, regra do log, % somando 100, ordenação) + eval em Play que joga uma run curta com Auto Play e confere: "Outros" ≤ 5% do dano, % de cada aba somam 100, abates batem com o contador do jogo, tela abre nos 2 resultados sem erro.
