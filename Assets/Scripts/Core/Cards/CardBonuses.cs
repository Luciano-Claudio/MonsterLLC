using System.Collections.Generic;
using UnityEngine;

// Etapas 1+2 (spec 6.4) — bônus agregados das cartas que o jogador tem, por (habilidade, atributo).
// Get() devolve sempre um multiplicador pronto pra aplicar em cima do valor base.
// Balanceamento ×10 (docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md, seção 5), por NÍVEL:
// - Dano: multiplica (valuePerLevel^nível).
// - Vida: cada "+X%" vale sobre a vida total — (1 + X)^nível, inclusive a vida dos itens (healthPerLevel).
// - Recarga e redução de dano: cada "−X%" vale sobre o que sobra — (1 − X)^nível, sem piso nem teto.
// - O resto (área, tamanho, velocidade...): 1 + soma, como sempre.
public class CardBonuses
{
    private static readonly int AbilityCount = System.Enum.GetValues(typeof(CardAbility)).Length;
    private static readonly int StatCount = System.Enum.GetValues(typeof(CardStat)).Length;

    private readonly float[] damageMultiplier = new float[AbilityCount];
    private float healthMultiplier = 1f; // etapa 4 — upgrade geral de vida (multiplica a soma dos itens/Stats)
    private readonly float[] additive = new float[AbilityCount * StatCount];
    private readonly int[] levels = new int[AbilityCount * StatCount]; // níveis somados — curas por nível (HealRules)
    private readonly float[] remainder = new float[AbilityCount * StatCount]; // Π (1 − X)^nível — recarga, redução
    private float healthGrowth = 1f; // Π (1 + X)^nível das cartas de vida aditivas e da vida dos itens
    // Resumo final da run: a parte de cada carta em cada aditivo (as partes somam o Sum).
    private readonly Dictionary<int, List<(string cardId, float value)>> contributions = new();
    private static readonly List<(string cardId, float value)> NoContributions = new();
    private readonly List<(string cardId, float factor)> healthFactors = new();
    public IReadOnlyList<(string cardId, float factor)> HealthFactors => healthFactors; // upgrades de vida (multiplicam)
    // UI fase 4 (2026-12-18): o fator de dano de cada carta (popup do chip de Dano no HUD).
    private readonly List<(string cardId, CardAbility ability, float factor)> damageFactors = new();
    public IReadOnlyList<(string cardId, CardAbility ability, float factor)> DamageFactors => damageFactors;

    public CardBonuses() => Reset();

    public void Reset()
    {
        for (int i = 0; i < damageMultiplier.Length; i++) damageMultiplier[i] = 1f;
        healthMultiplier = 1f;
        System.Array.Clear(additive, 0, additive.Length);
        System.Array.Clear(levels, 0, levels.Length);
        for (int i = 0; i < remainder.Length; i++) remainder[i] = 1f;
        healthGrowth = 1f;
        contributions.Clear();
        healthFactors.Clear();
        damageFactors.Clear();
    }

    public void Recompute(IReadOnlyList<CardDefinition> pool, IReadOnlyDictionary<string, int> owned)
    {
        Reset();
        if (pool == null) return;
        for (int i = 0; i < pool.Count; i++)
        {
            var card = pool[i];
            int level = CardRules.LevelOf(owned, card);
            if (level <= 0) continue;
            if (card.HasBonuses)
            {
                AddBonuses(card, level);
                AddItemHealth(card, level);
                FlushHealthFactor(card.id);
                continue;
            }
            int a = (int)card.ability;
            levels[a * StatCount + (int)card.stat] += level;
            if (card.Multiplicative && card.stat == CardStat.MaxHealth)
            {
                float factor = Mathf.Pow(card.valuePerLevel, level);
                healthMultiplier *= factor;
                healthFactors.Add((card.id, factor));
            }
            else if (card.Multiplicative)
            {
                float factor = Mathf.Pow(card.valuePerLevel, level);
                damageMultiplier[a] *= factor;
                if (card.stat == CardStat.Damage) damageFactors.Add((card.id, card.ability, factor));
            }
            else
            {
                AddAdditive(card.id, a * StatCount + (int)card.stat, card.baseValue + card.valuePerLevel * level);
                Stack(a * StatCount + (int)card.stat, card.baseValue, 1);
                Stack(a * StatCount + (int)card.stat, card.valuePerLevel, level);
            }
            AddItemHealth(card, level);
            FlushHealthFactor(card.id);
        }
    }

    private static readonly int MaxHealthIndex = (int)CardAbility.None * StatCount + (int)CardStat.MaxHealth;
    private float pendingHealthFactor = 1f;

    private static bool IsRemainderStat(CardStat s) => s == CardStat.Cooldown || s == CardStat.DamageTaken || s == CardStat.PetCooldown;

    // Acumula 1 valor por nível no produto certo do atributo (vida cresce, recarga/redução encolhem).
    private void Stack(int index, float value, int level)
    {
        if (value == 0f || level <= 0) return;
        int stat = index % StatCount;
        if (index == MaxHealthIndex) pendingHealthFactor *= Mathf.Pow(1f + value, level);
        else if (IsRemainderStat((CardStat)stat)) remainder[index] *= Mathf.Pow(Mathf.Max(0f, 1f - value), level);
    }

    private void AddItemHealth(CardDefinition card, int level)
    {
        if (card.healthPerLevel == 0f) return;
        AddAdditive(card.id, MaxHealthIndex, card.healthPerLevel * level);
        Stack(MaxHealthIndex, card.healthPerLevel, level);
    }

    // Resumo final da run: o fator de vida de cada carta (o produto de todos = a vida das cartas).
    private void FlushHealthFactor(string cardId)
    {
        if (Mathf.Approximately(pendingHealthFactor, 1f)) { pendingHealthFactor = 1f; return; }
        healthGrowth *= pendingHealthFactor;
        healthFactors.Add((cardId, pendingHealthFactor));
        pendingHealthFactor = 1f;
    }

    // Carta mega (vários bônus): dano multiplica (value^nível); o resto soma value*nível.
    private void AddBonuses(CardDefinition card, int level)
    {
        foreach (var b in card.bonuses)
        {
            int a = (int)b.ability, i = a * StatCount + (int)b.stat;
            levels[i] += level;
            if (b.stat == CardStat.Damage)
            {
                float factor = Mathf.Pow(b.value, level);
                damageMultiplier[a] *= factor;
                damageFactors.Add((card.id, b.ability, factor));
            }
            else { AddAdditive(card.id, i, b.value * level); Stack(i, b.value, level); }
        }
    }

    private void AddAdditive(string cardId, int index, float value)
    {
        additive[index] += value;
        if (!contributions.TryGetValue(index, out var list)) contributions[index] = list = new List<(string, float)>();
        for (int k = 0; k < list.Count; k++)
            if (list[k].cardId == cardId) { list[k] = (cardId, list[k].value + value); return; }
        list.Add((cardId, value));
    }

    // Resumo final da run: quanto cada carta pôs neste aditivo (redução de dano, vida, regeneração...).
    public IReadOnlyList<(string cardId, float value)> Contributions(CardAbility ability, CardStat stat) =>
        contributions.TryGetValue((int)ability * StatCount + (int)stat, out var list) ? list : NoContributions;

    // Etapa 3: o bônus geral (habilidade None — itens e Stats "de tudo") MULTIPLICA o da habilidade.
    // Loja permanente: os bônus comprados (PermanentBonuses) entram aqui, no mesmo ponto das cartas.
    public float Get(CardAbility ability, CardStat stat)
    {
        int a = (int)ability, n = (int)CardAbility.None;
        bool withGeneral = ability != CardAbility.None;
        if (stat == CardStat.Damage) return damageMultiplier[a] * (withGeneral ? damageMultiplier[n] : 1f) * PermanentBonuses.DamageFactor;
        float sum = Sum(ability, stat);
        float general = withGeneral ? Sum(CardAbility.None, stat) : 0f;
        if (stat == CardStat.Cooldown)
        {
            // Shift: Cooldown; Ultimate (energia necessária): Ultimate Cost. Primário: a carta entra aqui e o
            // HeroController.SetPrimaryCooldownMultiplier aplica (a loja permanente do primário entra lá).
            float permanent = ability == CardAbility.Ultimate ? PermanentBonuses.UltimateCostFactor
                : ability == CardAbility.Shift ? PermanentBonuses.CooldownFactor : 1f;
            return remainder[a * StatCount + (int)stat] * (withGeneral ? remainder[n * StatCount + (int)stat] : 1f) * permanent;
        }
        if (stat == CardStat.MaxHealth && ability == CardAbility.None) return healthGrowth * healthMultiplier * PermanentBonuses.MaxHealthFactor;
        float value = (1f + sum) * (1f + general);
        if (ability == CardAbility.None)
        {
            if (stat == CardStat.Magnet) value *= PermanentBonuses.MagnetFactor;
            else if (stat == CardStat.MoveSpeed) value *= PermanentBonuses.MoveSpeedFactor;
            else if (stat == CardStat.XpGain) value *= PermanentBonuses.XpFactor;
        }
        else if (ability == CardAbility.Primary && stat == CardStat.Area) value *= PermanentBonuses.FlameAreaFactor; // só ≠1 no Mage
        return value;
    }

    // Só a parte da própria habilidade, sem o geral — para multiplicadores que se aplicam POR CIMA de
    // outro Get (ex.: dano do Shift somado ao golpe primário), senão o geral entraria duas vezes.
    public float GetOwn(CardAbility ability, CardStat stat)
    {
        if (stat == CardStat.Damage) return damageMultiplier[(int)ability];
        float sum = Sum(ability, stat);
        return stat == CardStat.Cooldown ? remainder[(int)ability * StatCount + (int)stat] : 1f + sum;
    }

    // Soma crua dos aditivos (sem o 1+): redução de dano, regeneração, espinhos, chance de explosão.
    // Π (1 − X)^nível das cartas deste (habilidade, atributo): recarga, redução de dano, recarga dos pets.
    public float Remainder(CardAbility ability, CardStat stat) => remainder[(int)ability * StatCount + (int)stat];

    public float Sum(CardAbility ability, CardStat stat) => additive[(int)ability * StatCount + (int)stat];

    // Nível somado das cartas deste (habilidade, atributo) — curas fixas: o valor real é o nível, a % do
    // texto da carta é só "fake" (Everliving Heart, Reaper's Feast, Crimson Pact — ver HealRules).
    public int Level(CardAbility ability, CardStat stat) => levels[(int)ability * StatCount + (int)stat];
}
