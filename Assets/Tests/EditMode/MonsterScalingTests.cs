using NUnit.Framework;

// D9.6a — escala dos monstros por tier (docs/superpowers/specs/2026-11-22-d9-6ab-monstros-xp-nivel-design.md, 3.1):
// melee típico pela tabela; ranged vida ×0,7 / dano ×1,4; mini boss vida ×4 / dano ×1,5 / XP ×3;
// boss XP ×10; cada monstro mantém a proporção dele na média do tier.
public class MonsterScalingTests
{
    [SetUp] public void ResetTables() => MonsterScaling.ResetTables();

    [Test]
    public void TargetHealth_ByKind()
    {
        Assert.AreEqual(3800f, MonsterScaling.TargetHealth(5, MonsterKind.Melee, 1f), 1e-3f);
        Assert.AreEqual(3800f * 0.7f, MonsterScaling.TargetHealth(5, MonsterKind.Ranged, 1f), 1e-2f);
        Assert.AreEqual(3800f * 8f, MonsterScaling.TargetHealth(5, MonsterKind.MiniBoss, 1f), 1e-2f); // 2026-12-05: ×4 → ×8
        Assert.AreEqual(5700f, MonsterScaling.TargetHealth(5, MonsterKind.Melee, 1.5f), 1e-2f);
    }

    // Pacote alpha 0.2: mini boss "bem nerfado" — dano igual ao melee do tier (era 1,5×).
    [Test]
    public void TargetDamage_MiniBossIgualAoMelee() =>
        Assert.AreEqual(67f, MonsterScaling.TargetDamage(3, MonsterKind.MiniBoss, 1f), 1e-3f);

    [Test]
    public void TargetDamage_T9Ranged() =>
        Assert.AreEqual(420f * 1.4f, MonsterScaling.TargetDamage(9, MonsterKind.Ranged, 1f), 1e-2f);

    // Rebalanceamento 2026-12-25 (decisão do usuário): dano dos monstros mais baixo do T4 em diante, para o herói com
    // 3 pips em cada upgrade aguentar ~8 golpes de um comum no Heartlands. Substitui o dano do BalanceModel.
    [Test]
    public void Damage_table_2026_12_25()
    {
        float[] expected = { 0, 17, 34, 67, 140, 190, 250, 300, 360, 420, 450 };
        for (int t = 1; t <= 10; t++) Assert.AreEqual(expected[t], MonsterScaling.TierDamage[t], 1e-3f, "dano T" + t);
    }

    // Os prefabs guardam o dano da tabela antiga (última aplicação do MonsterScalingApplier); o monstro que nasce é
    // corrigido por (tabela atual ÷ tabela gravada) do tier dele.
    [Test]
    public void Spawn_damage_factor_is_current_over_baked()
    {
        Assert.AreEqual(250f / 560f, MonsterScaling.SpawnDamageFactor(6), 1e-4f);
        Assert.AreEqual(1f, MonsterScaling.SpawnDamageFactor(1), 1e-4f);
        Assert.AreEqual(450f / 1200f, MonsterScaling.SpawnDamageFactor(10), 1e-4f);
    }

    [Test]
    public void Spawn_damage_factor_unknown_tier_is_one() => Assert.AreEqual(1f, MonsterScaling.SpawnDamageFactor(0), 1e-4f);

    [Test]
    public void Spawn_damage_factor_is_one_after_prefabs_are_rebaked()
    {
        MonsterScaling.SetBakedDamage(new float[] { 0, 17, 34, 67, 140, 190, 250, 300, 360, 420, 450 });
        for (int t = 1; t <= 10; t++) Assert.AreEqual(1f, MonsterScaling.SpawnDamageFactor(t), 1e-4f);
    }

    [Test]
    public void Final_boss_hits_for_5000() => Assert.AreEqual(5000f, MonsterScaling.FinalBossDamage, 1e-3f);

    [Test]
    public void XpForKill()
    {
        Assert.AreEqual(50, MonsterScaling.XpForKill(4, false, false));
        Assert.AreEqual(150, MonsterScaling.XpForKill(4, false, true));
        Assert.AreEqual(500, MonsterScaling.XpForKill(4, true, false));
    }

    [Test]
    public void XpForKill_UnknownTier_IsT1() => Assert.AreEqual(1, MonsterScaling.XpForKill(0, false, false));

    [Test]
    public void TierSpeed_Range()
    {
        Assert.AreEqual(2.5f, MonsterScaling.TierSpeed(1), 1e-3f);
        Assert.AreEqual(3f, MonsterScaling.TierSpeed(10), 1e-3f); // balanceamento ×10: +20% no tier 10
        for (int t = 2; t <= 10; t++) Assert.Greater(MonsterScaling.TierSpeed(t), MonsterScaling.TierSpeed(t - 1));
    }

    // Balanceamento ×10 (spec 6): tabelas = BalanceModel arredondado (dentro de 10%).
    [Test]
    public void Tables_follow_the_balance_model()
    {
        var (hp, _) = BalanceModel.DeriveTierTables();
        var boss = BalanceModel.DeriveBossHealth();
        for (int t = 1; t <= 10; t++)
        {
            Assert.AreEqual(hp[t], MonsterScaling.TierHealth[t], hp[t] * 0.1f, "vida T" + t);
            // dano: ver Damage_table_2026_12_25 (o BalanceModel não manda mais no dano)
            if (t < 10) Assert.AreEqual(boss[t], MonsterScaling.TargetBossHealth(t, false, 1f), boss[t] * 0.1f, "boss T" + t);
        }
        Assert.AreEqual(BalanceModel.DivineGodHealth(), MonsterScaling.TargetBossHealth(10, true, 1f), BalanceModel.DivineGodHealth() * 0.1f);
    }

    [Test]
    public void Boss_damage_is_twice_tier_melee() => Assert.AreEqual(134f, MonsterScaling.TargetBossDamage(3, 1f), 0.01f);

    [Test]
    public void First_boss_is_ten_times_the_tier_melee() =>
        Assert.AreEqual(10f, MonsterScaling.TargetBossHealth(1, false, 1f) / MonsterScaling.TierHealth[1], 0.5f);
}
