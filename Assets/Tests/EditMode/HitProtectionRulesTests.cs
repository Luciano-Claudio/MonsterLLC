using NUnit.Framework;

// Balanceamento ×10 (docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md, seção 8): piscada visível
// após o golpe + proteção contra golpe único com a vida cheia + projéteis do mesmo disparo.
public class HitProtectionRulesTests
{
    [Test] public void Direct_hit_during_blink_is_blocked() => Assert.IsTrue(HitProtectionRules.Blocks(true, 0.2f, 0, 0));

    [Test]
    public void Dot_passes_through_blink_and_does_not_start_it()
    {
        Assert.IsFalse(HitProtectionRules.Blocks(false, 0.2f, 0, 0));
        Assert.IsFalse(HitProtectionRules.StartsBlink(false, 50f));
    }

    [Test] public void No_blink_no_block() => Assert.IsFalse(HitProtectionRules.Blocks(true, 0f, 0, 0));
    [Test] public void Same_volley_ignores_its_own_blink() => Assert.IsFalse(HitProtectionRules.Blocks(true, 0.3f, 7, 7));
    [Test] public void Other_volley_is_blocked() => Assert.IsTrue(HitProtectionRules.Blocks(true, 0.3f, 8, 7));
    [Test] public void Direct_hit_that_lost_health_starts_blink() => Assert.IsTrue(HitProtectionRules.StartsBlink(true, 10f));
    [Test] public void Shield_only_hit_does_not_start_blink() => Assert.IsFalse(HitProtectionRules.StartsBlink(true, 0f));
    [Test] public void One_shot_at_full_health_is_cut_to_90_percent() => Assert.AreEqual(900f, HitProtectionRules.CapOneShot(5000f, 1000f, 1000f), 0.01f);
    [Test] public void One_shot_below_full_health_is_not_cut() => Assert.AreEqual(5000f, HitProtectionRules.CapOneShot(5000f, 990f, 1000f), 0.01f);
    [Test] public void Small_hit_at_full_health_is_unchanged() => Assert.AreEqual(100f, HitProtectionRules.CapOneShot(100f, 1000f, 1000f), 0.01f);
    [Test] public void Full_health_check_tolerates_float_noise() => Assert.AreEqual(900f, HitProtectionRules.CapOneShot(5000f, 999.9995f, 1000f), 0.01f);

    [Test]
    public void Divine_strike_scope()
    {
        Assert.IsFalse(DivineStrike.Active);
        using (DivineStrike.Push()) Assert.IsTrue(DivineStrike.Active);
        Assert.IsFalse(DivineStrike.Active);
    }

    [Test]
    public void Volley_ids_are_unique_and_scoped()
    {
        int a = HitVolley.NewId(), b = HitVolley.NewId();
        Assert.AreNotEqual(a, b);
        Assert.AreNotEqual(0, a);
        using (HitVolley.Push(a)) Assert.AreEqual(a, HitVolley.Current);
        Assert.AreEqual(0, HitVolley.Current);
    }
}
