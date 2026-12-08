# Horda troca antes do boss (alpha 0.2, adendo)

Data: 2026-12-08. Aprovado pelo usuário na conversa ("Aprovo!").

## Por quê

- Todo boss precisa nascer com **100% dos monstros do tier dele** em campo. O Dark Channeler depende de
  Acolyte/Hound/Zealot (T4) e ficava parado quando a horda já tinha virado T5.
- O tier 1 durava tempo demais (0:00–4:00 puro).
- Os monstros comuns do T10 (Divine Angel/Guardian/Minion/Warden) nunca apareciam: o cronograma só trocava até o T9
  (regra antiga das etapas 1+2).

## Decisões do usuário

1. **Cronograma dos bosses:** primeiro boss com 1:00, depois um a cada **2:40**. O Divine God continua aos 25:00
   (1:00 + 9 × 2:40).
2. **Troca de tier antes do boss:** o tier N começa a entrar **1 minuto antes** do boss N e chega a 100% quando ele
   nasce. Depois fica puro (1:40) até a próxima troca.
3. **T10 volta como horda:** troca T9 → T10 de 24:00 a 25:00; Divine God nasce com 100% T10.
4. **Dois bosses vivos:** a horda se divide igualmente entre os tiers dos bosses vivos. O tier do cronograma também
   entra na divisão. Mini bosses não mexem na horda.
5. **Dark Channeler fora do sorteio de mini boss.**

## Aproximações

- Divisão em partes iguais (escolhida) vs. o boss mais antigo segurar a horda (o ritmo dependeria do jogador).

## Decisões minhas (marcadas)

- A divisão vale para os monstros que **nascem**; quando um boss morre, a parte dele volta para o cronograma na hora.
  Os monstros que já estão em campo fazem a transição natural. Isso substitui os "uns 15 s" falados na conversa.
- Regra exata: S = tiers distintos dos bosses vivos. Se todo tier de S já está na mistura do cronograma naquele
  segundo, vale a mistura do cronograma (rampa normal). Senão, sorteio uniforme entre S ∪ tiers do cronograma com
  peso > 0.
- "Pode virar mini boss" é um campo do BossDefinition (`canBeMiniBoss`, padrão verdadeiro); falso no Dark Channeler.

## Valores (RunSettings)

`firstBossSeconds = 60`, `bossIntervalSeconds = 160`, `tierRampSeconds = 60` (rampa antes do boss), `runSeconds = 1500`.
