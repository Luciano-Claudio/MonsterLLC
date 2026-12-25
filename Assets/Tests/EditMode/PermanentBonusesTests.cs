using System.Collections.Generic;
using NUnit.Framework;

// Loja permanente — fórmulas dos bônus da run (docs/superpowers/specs/2026-11-26-loja-permanente-design.md).
public class PermanentBonusesTests
{
    private static readonly Dictionary<PermanentStat, float> Values = new()
    {
        { PermanentStat.Damage, 0.10f }, { PermanentStat.MaxHealth, 0.10f }, { PermanentStat.Armor, 0.02f },
        { PermanentStat.Regen, 0.001f }, { PermanentStat.MoveSpeed, 0.05f }, { PermanentStat.Cooldown, 0.05f },
        { PermanentStat.UltimateCharge, 0.10f }, { PermanentStat.UltimateCost, 0.05f }, { PermanentStat.Magnet, 0.20f },
        { PermanentStat.Xp, 0.05f }, { PermanentStat.Gold, 0.10f }, { PermanentStat.Luck, 0.10f },
        { PermanentStat.Curse, 0.20f }, { PermanentStat.Revival, 1f }, { PermanentStat.Reroll, 1f },
        { PermanentStat.Size, 0.05f }, { PermanentStat.Multishot, 1f }, { PermanentStat.FlameArea, 0.10f },
    };

    [TearDown] public void TearDown() => PermanentBonuses.Reset();

    private static void Build(params (PermanentStat stat, int level)[] levels)
    {
        var d = new Dictionary<PermanentStat, int>();
        foreach (var l in levels) d[l.stat] = l.level;
        PermanentBonuses.BuildFrom(d, Values);
    }

    [Test]
    public void No_upgrades_is_neutral()
    {
        Build();
        Assert.AreEqual(1f, PermanentBonuses.DamageFactor, 1e-5f);
        Assert.AreEqual(1f, PermanentBonuses.MaxHealthFactor, 1e-5f);
        Assert.AreEqual(1f, PermanentBonuses.MoveSpeedFactor, 1e-5f);
        Assert.AreEqual(1f, PermanentBonuses.CooldownFactor, 1e-5f);
        Assert.AreEqual(0f, PermanentBonuses.ArmorAdd, 1e-5f);
        Assert.AreEqual(0, PermanentBonuses.ExtraArrows);
        Assert.AreEqual(1, PermanentBonuses.StartRerolls);
        Assert.IsFalse(PermanentBonuses.HasRevival);
    }

    [Test]
    // Buff 2026-12-25: dano e vida valem o DOBRO do valor do asset (loja mostra 20%/nível, efeito real 40%/nível).
    public void Damage_5_is_double_the_asset_value()
    {
        Build((PermanentStat.Damage, 5));
        Assert.AreEqual(1f + 0.5f * 2f, PermanentBonuses.DamageFactor, 1e-5f);
    }

    [Test]
    // Regra confirmada pelo usuário: velocidade no máximo = +115% (+15% do Move Speed + 100% da Maldição) — SOMA.
    public void Curse_adds_to_hero_health_speed_xp_and_gold()
    {
        Build((PermanentStat.MaxHealth, 3), (PermanentStat.MoveSpeed, 3), (PermanentStat.Xp, 5), (PermanentStat.Gold, 5), (PermanentStat.Curse, 5));
        Assert.AreEqual(1f + 0.30f * 2f + 1f, PermanentBonuses.MaxHealthFactor, 1e-4f); // vida: dobro do asset (buff 2026-12-25)
        Assert.AreEqual(1f + 0.15f + 1f, PermanentBonuses.MoveSpeedFactor, 1e-4f);
        Assert.AreEqual(1f + 0.25f + 1f, PermanentBonuses.XpFactor, 1e-4f);
        Assert.AreEqual(1f + 0.50f + 1f, PermanentBonuses.GoldFactor, 1e-4f);
        Assert.AreEqual(5, PermanentBonuses.CurseLevel);
    }

    [Test]
    public void Reductions_and_counts()
    {
        Build((PermanentStat.Cooldown, 3), (PermanentStat.UltimateCost, 3), (PermanentStat.Armor, 5), (PermanentStat.Reroll, 5),
            (PermanentStat.Multishot, 2), (PermanentStat.Revival, 1), (PermanentStat.Regen, 3), (PermanentStat.Luck, 4));
        Assert.AreEqual(0.85f, PermanentBonuses.CooldownFactor, 1e-5f);
        Assert.AreEqual(0.85f, PermanentBonuses.UltimateCostFactor, 1e-5f);
        Assert.AreEqual(0.10f, PermanentBonuses.ArmorAdd, 1e-5f);
        Assert.AreEqual(6, PermanentBonuses.StartRerolls);
        Assert.AreEqual(2, PermanentBonuses.ExtraArrows);
        Assert.IsTrue(PermanentBonuses.HasRevival);
        Assert.AreEqual(3, PermanentBonuses.RegenLevel);
        Assert.AreEqual(4, PermanentBonuses.LuckLevel);
    }

    [Test]
    public void Reset_goes_back_to_neutral()
    {
        Build((PermanentStat.Damage, 5), (PermanentStat.Curse, 5));
        PermanentBonuses.Reset();
        Assert.AreEqual(1f, PermanentBonuses.DamageFactor, 1e-5f);
        Assert.AreEqual(0, PermanentBonuses.CurseLevel);
    }

    [Test]
    public void Gold_bonus_keeps_the_fraction_between_pickups()
    {
        Build((PermanentStat.Gold, 1)); // ×1,1
        long total = 0;
        for (int i = 0; i < 10; i++) total += PermanentBonuses.ScaleGold(1);
        Assert.AreEqual(11, total);
    }

    [Test]
    public void Cleric_faith_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.ClericFaith, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.ClericFaith, 1f } });
        Assert.AreEqual(3, PermanentBonuses.ClericFaithLevel);
    }

    [Test]
    public void Paladin_hammer_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.PaladinHammers, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.PaladinHammers, 1f } });
        Assert.AreEqual(3, PermanentBonuses.PaladinHammerLevel);
    }

    [Test]
    public void Gunslinger_bullet_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.GunslingerBullets, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.GunslingerBullets, 1f } });
        Assert.AreEqual(3, PermanentBonuses.GunslingerBulletLevel);
    }

    [Test]
    public void Assassin_blade_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.AssassinBlades, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.AssassinBlades, 1f } });
        Assert.AreEqual(3, PermanentBonuses.AssassinBladeLevel);
    }

    [Test]
    public void Blood_mage_projectile_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.BloodMageProjectiles, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.BloodMageProjectiles, 1f } });
        Assert.AreEqual(3, PermanentBonuses.BloodMageProjectileLevel);
    }

    [Test]
    public void Druid_nature_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.DruidNature, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.DruidNature, 1f } });
        Assert.AreEqual(3, PermanentBonuses.DruidNatureLevel);
    }

    [Test]
    public void Rogue_explosives_level()
    {
        PermanentBonuses.BuildFrom(new Dictionary<PermanentStat, int> { { PermanentStat.RogueExplosives, 3 } },
            new Dictionary<PermanentStat, float> { { PermanentStat.RogueExplosives, 1f } });
        Assert.AreEqual(3, PermanentBonuses.RogueExplosivesLevel);
    }
}
