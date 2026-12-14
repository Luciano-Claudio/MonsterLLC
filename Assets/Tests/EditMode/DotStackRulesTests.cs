using System.Collections.Generic;
using NUnit.Framework;

// Catálogo de cartas — pilhas de DOT (Blight Crucible): cada aplicação é uma pilha com duração própria;
// cheio, a nova substitui a mais antiga do mesmo tipo. Sem pilhas extras = comportamento antigo (renova).
public class DotStackRulesTests
{
    private readonly List<StatusStack> stacks = new();
    private long order;

    [SetUp] public void Clear() { stacks.Clear(); order = 0; }

    private void Apply(StatusEffectType type, float duration, float dps, int max)
        => DotStackRules.Apply(stacks, type, duration, duration, dps, max, ref order, 1f);

    private int Count(StatusEffectType type) { int n = 0; foreach (var s in stacks) if (s.type == type) n++; return n; }

    [Test]
    public void Max_stacks_by_blight_level()
    {
        Assert.AreEqual(1, DotStackRules.MaxStacks(0));
        Assert.AreEqual(2, DotStackRules.MaxStacks(1));
        Assert.AreEqual(3, DotStackRules.MaxStacks(2));
        Assert.AreEqual(4, DotStackRules.MaxStacks(3));
        Assert.AreEqual(6, DotStackRules.MaxStacks(5)); // nerf 2026-11-30: +1 pilha por nível
    }

    // Passada de DoT (2026-12-14): spec de DoT começa com 3 pilhas; cada nível da Blight Crucible soma +1.
    [Test]
    public void Spec_base_stacks_add_to_blight()
    {
        Assert.AreEqual(1, DotStackRules.MaxStacks(0, 1));
        Assert.AreEqual(3, DotStackRules.MaxStacks(0, DotStackRules.DotSpecBaseStacks));
        Assert.AreEqual(4, DotStackRules.MaxStacks(1, DotStackRules.DotSpecBaseStacks));
        Assert.AreEqual(6, DotStackRules.MaxStacks(5, 1));
        Assert.AreEqual(1, DotStackRules.MaxStacks(0, 0));
    }

    [Test]
    public void One_stack_refreshes_like_before()
    {
        Apply(StatusEffectType.Fire, 3f, 1f, 1);
        DotStackRules.Advance(stacks, 2f);
        Apply(StatusEffectType.Fire, 3f, 5f, 1);
        Assert.AreEqual(1, Count(StatusEffectType.Fire));
        Assert.AreEqual(3f, stacks[0].remaining, 1e-4f);
        Assert.AreEqual(5f, stacks[0].damagePerSecond, 1e-4f);
    }

    [Test]
    public void Fourth_application_replaces_oldest_at_cap_3()
    {
        Apply(StatusEffectType.Bleeding, 3f, 1f, 3);
        Apply(StatusEffectType.Bleeding, 3f, 2f, 3);
        Apply(StatusEffectType.Bleeding, 3f, 3f, 3);
        Apply(StatusEffectType.Bleeding, 3f, 4f, 3);
        Assert.AreEqual(3, Count(StatusEffectType.Bleeding));
        var dps = new List<float>(); foreach (var s in stacks) dps.Add(s.damagePerSecond);
        CollectionAssert.DoesNotContain(dps, 1f); // a mais antiga (dps 1) saiu
        CollectionAssert.Contains(dps, 4f);
    }

    [Test]
    public void Each_stack_expires_on_its_own()
    {
        Apply(StatusEffectType.Poison, 2f, 1f, 3);
        DotStackRules.Advance(stacks, 1f);
        Apply(StatusEffectType.Poison, 2f, 1f, 3);
        DotStackRules.Advance(stacks, 1.5f); // a 1ª acabou (2,5 > 2), a 2ª ainda tem 0,5
        Assert.AreEqual(1, Count(StatusEffectType.Poison));
    }

    [Test]
    public void Different_types_do_not_share_the_cap()
    {
        Apply(StatusEffectType.Fire, 3f, 1f, 1);
        Apply(StatusEffectType.Bleeding, 3f, 1f, 1);
        Assert.AreEqual(1, Count(StatusEffectType.Fire));
        Assert.AreEqual(1, Count(StatusEffectType.Bleeding));
    }

    [Test]
    public void Blight_stacks_deal_half_damage_each()
    {
        // nerf 2026-11-30 (pedido do usuário): com a carta, cada pilha dá 50% — 2 pilhas = 100%, 6 = 300%.
        Assert.AreEqual(1f, DotStackRules.DotDamageMultiplier(0), 1e-4f);
        Assert.AreEqual(0.5f, DotStackRules.DotDamageMultiplier(1), 1e-4f);
        Assert.AreEqual(0.5f, DotStackRules.DotDamageMultiplier(5), 1e-4f);
    }

    // Rework do Ranger (2026-12-14): Sangria estoura o que ainda faltava do sangramento.
    [Test]
    public void Remaining_damage_sums_only_the_type()
    {
        Apply(StatusEffectType.Bleeding, 2f, 10f, 5);
        Apply(StatusEffectType.Bleeding, 1f, 5f, 5);
        Apply(StatusEffectType.Fire, 3f, 100f, 1);
        Assert.AreEqual(25f, DotStackRules.RemainingDamage(stacks, StatusEffectType.Bleeding), 1e-4f);
        DotStackRules.RemoveType(stacks, StatusEffectType.Bleeding);
        Assert.AreEqual(0, Count(StatusEffectType.Bleeding));
        Assert.AreEqual(1, Count(StatusEffectType.Fire));
    }

    [Test]
    public void Own_max_five_keeps_five_stacks()
    {
        for (int i = 0; i < 6; i++) Apply(StatusEffectType.Bleeding, 4f, 10f, 5);
        Assert.AreEqual(5, Count(StatusEffectType.Bleeding));
    }
}
