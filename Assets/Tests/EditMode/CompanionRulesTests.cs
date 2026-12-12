using NUnit.Framework;

// Companheiros (1ª leva de cartas impactantes): Arma Desperta e Clone reaproveitam o PetController.
public class CompanionRulesTests
{
    [Test] public void Hit_damage_uses_share() => Assert.AreEqual(4f, PetHitRules.HitDamage(10f, 0.4f, 1f, 1f), 1e-4f);

    // 2026-12-12 (ativação do Blood Mage): pet fixo passou de metade para o dano cheio do herói.
    [Test] public void Pet_hit_damage_is_full() => Assert.AreEqual(10f, PetHitRules.HitDamage(10f, 1f, 1f), 1e-4f);

    [Test]
    public void Weapon_count_caps_at_4()
    {
        Assert.AreEqual(0, CompanionRules.WeaponCount(0));
        Assert.AreEqual(4, CompanionRules.WeaponCount(7));
    }

    [Test]
    public void Clone_cooldown_by_level()
    {
        Assert.AreEqual(40f, CompanionRules.CloneCooldown(1));
        Assert.AreEqual(36f, CompanionRules.CloneCooldown(5));
        Assert.AreEqual(36f, CompanionRules.CloneCooldown(9));
        Assert.AreEqual(0f, CompanionRules.CloneCooldown(0));
    }

    [Test]
    public void Clone_attack_interval_follows_hero()
    {
        Assert.AreEqual(0.8f, CompanionRules.CloneAttackInterval(0.8f), 1e-5f);
        Assert.AreEqual(0.1f, CompanionRules.CloneAttackInterval(0f), 1e-5f);
    }

    [Test]
    public void Clone_ult_needs_full_energy_and_target()
    {
        Assert.IsFalse(CompanionRules.CloneReadyToUlt(99f, 100f, true));
        Assert.IsTrue(CompanionRules.CloneReadyToUlt(100f, 100f, true));
        Assert.IsFalse(CompanionRules.CloneReadyToUlt(100f, 100f, false));
        Assert.IsFalse(CompanionRules.CloneReadyToUlt(0f, 0f, true));
    }

    [Test]
    public void Clone_shift_only_offensive()
    {
        Assert.IsTrue(CompanionRules.UsesShift(barbarian: true, feral: false));
        Assert.IsTrue(CompanionRules.UsesShift(barbarian: false, feral: true));
        Assert.IsFalse(CompanionRules.UsesShift(barbarian: false, feral: false));
    }

    [Test]
    public void Clone_shift_waits_cooldown()
    {
        Assert.IsFalse(CompanionRules.CloneShiftReady(4f, 5f));
        Assert.IsTrue(CompanionRules.CloneShiftReady(5f, 5f));
        Assert.IsFalse(CompanionRules.CloneShiftReady(9f, 0f));
    }

    [Test]
    public void Clone_scale_ignores_hero_avatar()
    {
        Assert.AreEqual(1f, CompanionRules.CloneScale(4f, 4f, 1f), 1e-5f);
        Assert.AreEqual(8f, CompanionRules.CloneScale(2f, 1f, 4f), 1e-5f);
    }

    [Test]
    public void Clone_duration_by_level()
    {
        Assert.AreEqual(8f, CompanionRules.CloneDuration(1));
        Assert.AreEqual(10f, CompanionRules.CloneDuration(2));
        Assert.AreEqual(16f, CompanionRules.CloneDuration(5));
        Assert.AreEqual(16f, CompanionRules.CloneDuration(9));
        Assert.AreEqual(0f, CompanionRules.CloneDuration(0));
    }

    [Test]
    public void Clone_range_by_hero()
    {
        Assert.AreEqual(5f, CompanionRules.CloneRange("Ranger"));
        Assert.AreEqual(2.5f, CompanionRules.CloneRange("Mage"));
        Assert.AreEqual(6f, CompanionRules.CloneRange("DruidForest"));
        Assert.AreEqual(0f, CompanionRules.CloneRange("Barbarian"));
    }

    [Test]
    public void Lifetime_ends_companion()
    {
        Assert.IsFalse(CompanionRules.Expired(lifetime: 0f, elapsed: 999f), "0 = para sempre");
        Assert.IsFalse(CompanionRules.Expired(8f, 7.9f));
        Assert.IsTrue(CompanionRules.Expired(8f, 8f));
    }
}
