using NUnit.Framework;

// Balanceamento ×10 (docs/superpowers/specs/2026-12-10-balanceamento-x10-design.md, seção 6): o modelo numérico que
// deriva as tabelas de monstros a partir das metas em segundos.
public class BalanceModelTests
{
    [Test]
    public void Today_anchor_barbarian_t8()
    {
        var (dps, hp) = BalanceModel.TodayDamageBuild(3f, 1f, 60f, 8);
        Assert.AreEqual(896f, dps, 896f * 0.1f);
        Assert.AreEqual(1932f, hp, 1932f * 0.1f);
    }

    [Test]
    public void Base_dps_of_active_heroes_within_20_percent()
    {
        float mean = 0f;
        foreach (var h in BalanceModel.Heroes) mean += h.BaseDps;
        mean /= BalanceModel.Heroes.Length;
        foreach (var h in BalanceModel.Heroes)
            Assert.That(h.BaseDps, Is.InRange(mean * 0.8f, mean * 1.2f), h.key);
    }

    [Test]
    public void Derived_tables_hit_kill_targets()
    {
        var (health, _) = BalanceModel.DeriveTierTables();
        for (int t = 1; t <= 9; t++)
        {
            float seconds = health[t] / BalanceModel.AverageDps(BalanceModel.BuildKind.Damage, BalanceModel.ShopProfile.Partial, t);
            Assert.AreEqual(BalanceModel.TargetCommonKillSeconds[t], seconds, BalanceModel.TargetCommonKillSeconds[t] * 0.05f, "T" + t);
        }
    }

    [Test]
    public void Derived_tables_hit_loss_targets()
    {
        var (_, damage) = BalanceModel.DeriveTierTables();
        for (int t = 1; t <= 10; t++)
        {
            float loss = BalanceModel.LossPerSecond(damage[t], BalanceModel.BuildKind.Damage, BalanceModel.ShopProfile.Partial, t);
            Assert.AreEqual(BalanceModel.TargetLossPerSecond[t], loss, BalanceModel.TargetLossPerSecond[t] * 0.05f, "T" + t);
        }
    }

    [Test]
    public void Life_build_kills_slower_and_loses_less()
    {
        var p = BalanceModel.ShopProfile.Partial;
        float dpsRatio = BalanceModel.AverageDps(BalanceModel.BuildKind.Damage, p, 8) / BalanceModel.AverageDps(BalanceModel.BuildKind.Life, p, 8);
        var (_, damage) = BalanceModel.DeriveTierTables();
        float lossRatio = BalanceModel.LossPerSecond(damage[8], BalanceModel.BuildKind.Life, p, 8) / BalanceModel.LossPerSecond(damage[8], BalanceModel.BuildKind.Damage, p, 8);
        Assert.That(dpsRatio, Is.InRange(1.6f, 2.6f));
        Assert.That(lossRatio, Is.InRange(0.25f, 0.45f));
    }

    [Test]
    public void Shop_profiles_order()
    {
        var (_, damage) = BalanceModel.DeriveTierTables();
        float S(BalanceModel.ShopProfile p) => BalanceModel.SurroundedSeconds(damage[8], BalanceModel.BuildKind.Damage, p, 8);
        float K(BalanceModel.ShopProfile p) => BalanceModel.AverageDps(BalanceModel.BuildKind.Damage, p, 8);
        Assert.Greater(S(BalanceModel.ShopProfile.Full), S(BalanceModel.ShopProfile.Partial));
        Assert.Greater(S(BalanceModel.ShopProfile.Partial), S(BalanceModel.ShopProfile.None));
        Assert.Greater(K(BalanceModel.ShopProfile.Full), K(BalanceModel.ShopProfile.Partial));
        Assert.Greater(K(BalanceModel.ShopProfile.Partial), K(BalanceModel.ShopProfile.None));
    }

    [Test]
    public void First_boss_is_much_weaker_than_today()
    {
        float today = 6.9f * 40f * 10f; // tier 1 × fator de boss antigo × 10
        Assert.Less(BalanceModel.DeriveBossHealth()[1], today * 0.25f);
    }

    [Test]
    public void Tier_speed_plus_20_percent_at_10()
    {
        Assert.AreEqual(2.5f, BalanceModel.TierSpeed(1), 1e-4f);
        Assert.AreEqual(3.0f, BalanceModel.TierSpeed(10), 1e-4f);
    }

    [Test]
    public void Divine_god_is_20_ranger_shots() =>
        Assert.AreEqual(20f * BalanceModel.RangerShot(BalanceModel.ShopProfile.Full), BalanceModel.DivineGodHealth(), 1f);
}
