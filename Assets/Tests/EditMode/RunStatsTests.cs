using NUnit.Framework;

public class RunStatsTests
{
    [SetUp] public void SetUp() { RunStats.Reset(); StatSource.ResetCurrent(); }
    [TearDown] public void TearDown() { RunStats.Reset(); StatSource.ResetCurrent(); }

    [Test]
    public void Push_Nested_RestoresPrevious()
    {
        using (StatSource.Push("card:a"))
        {
            using (StatSource.Push("pet")) Assert.AreEqual("pet", StatSource.Current);
            Assert.AreEqual("card:a", StatSource.Current);
        }
        Assert.IsNull(StatSource.Current);
    }

    [Test]
    public void Push_Exception_RestoresPrevious()
    {
        try { using (StatSource.Push("card:a")) throw new System.Exception("x"); } catch { }
        Assert.IsNull(StatSource.Current);
    }

    [Test]
    public void AddDealt_AccumulatesHitsCritsBiggest()
    {
        RunStats.AddDealt("skill:0", 10f, crit: false);
        RunStats.AddDealt("skill:0", 30f, crit: true);
        var t = RunStats.Dealt["skill:0"];
        Assert.AreEqual(40.0, t.Amount, 0.001);
        Assert.AreEqual(2, t.Hits);
        Assert.AreEqual(1, t.Crits);
        Assert.AreEqual(30f, t.Biggest);
        Assert.AreEqual(30f, RunStats.BiggestHit);
        Assert.AreEqual("skill:0", RunStats.BiggestHitSource);
    }

    [Test]
    public void NullSource_CountsAsOther()
    {
        RunStats.AddDealt(null, 5f, false);
        RunStats.AddHeal(null, 3f, 1f);
        Assert.AreEqual(5.0, RunStats.Dealt[StatSource.Other].Amount, 0.001);
        Assert.AreEqual(3.0, RunStats.Healed[StatSource.Other].Amount, 0.001);
        Assert.AreEqual(1.0, RunStats.HealWasted, 0.001);
    }

    [Test]
    public void EnvironmentDamage_IsNotCounted()
    {
        RunStats.AddDealt(StatSource.Environment, 50f, false);
        Assert.IsFalse(RunStats.Dealt.ContainsKey(StatSource.Environment));
        Assert.AreEqual(0.0, RunStats.BiggestHit, 0.001);
    }

    [Test]
    public void Taken_TracksHitsBiggestAndTopAttacker()
    {
        RunStats.AddTaken("enemy:Orc", 4f);
        RunStats.AddTaken("enemy:Orc", 4f);
        RunStats.AddTaken("enemy:Bat", 6f);
        Assert.AreEqual(14.0, RunStats.TakenTotal, 0.001);
        Assert.AreEqual(3, RunStats.HitsTaken);
        Assert.AreEqual(6f, RunStats.BiggestTaken);
        Assert.AreEqual("enemy:Orc", RunStats.TopAttacker);
    }

    [Test]
    public void Reset_ClearsEverything()
    {
        RunStats.AddDealt("pet", 5f, false);
        RunStats.AddAvoided("perk", 2f);
        RunStats.AddKill(miniBoss: false, boss: true);
        RunStats.Reset();
        Assert.AreEqual(0, RunStats.Dealt.Count);
        Assert.AreEqual(0, RunStats.Avoided.Count);
        Assert.AreEqual(0, RunStats.Kills);
        Assert.AreEqual(0, RunStats.Bosses);
        Assert.AreEqual(0f, RunStats.BiggestHit);
    }

    [Test]
    public void Counters_TrackLevelChestsVendorsRerollsEscapes()
    {
        RunStats.SetLevel(3); RunStats.SetLevel(2);
        RunStats.AddChest(); RunStats.AddChest();
        RunStats.AddVendor();
        RunStats.AddReroll();
        RunStats.AddEscape();
        Assert.AreEqual(3, RunStats.Level, "nível = o maior visto");
        Assert.AreEqual(2, RunStats.Chests);
        Assert.AreEqual(1, RunStats.Vendors);
        Assert.AreEqual(1, RunStats.Rerolls);
        Assert.AreEqual(1, RunStats.Escapes);
        RunStats.Reset();
        Assert.AreEqual(0, RunStats.Level + RunStats.Chests + RunStats.Vendors + RunStats.Rerolls + RunStats.Escapes);
    }

    [Test]
    public void CardPicks_KeepFirstMinuteAndFinalLevel()
    {
        RunStats.AddCardPick("iron", 1, 30f);
        RunStats.AddCardPick("fang", 1, 150f);
        RunStats.AddCardPick("iron", 2, 400f);
        Assert.AreEqual(2, RunStats.CardPicks.Count);
        Assert.AreEqual("iron", RunStats.CardPicks[0].Id);
        Assert.AreEqual(2, RunStats.CardPicks[0].Level);
        Assert.AreEqual(0, RunStats.CardPicks[0].Minute);
        Assert.AreEqual(2, RunStats.CardPicks[1].Minute);
        RunStats.Reset();
        Assert.AreEqual(0, RunStats.CardPicks.Count);
    }

    private static string Name(string id) =>
        StatSourceNames.Label(id, ls => ls.English, slot => "Skill" + slot, cardId => cardId == "iron" ? "Iron Plate" : null);

    [Test]
    public void Label_KnownAndUnknownIds()
    {
        Assert.AreEqual("Other", Name(StatSource.Other));
        Assert.AreEqual("Other", Name(null));
        Assert.AreEqual("Other", Name("weird:thing"));
        Assert.AreEqual(UiStrings.SummaryRegen.English, Name(StatSource.Regen));
        Assert.AreEqual("Skill1 (Survival)", Name(StatSource.Skill(1)));
        Assert.AreEqual("Iron Plate", Name(StatSource.Card("iron")));
        Assert.AreEqual("Other", Name(StatSource.Card("gone")), "carta sem título = Outros");
        Assert.AreEqual(UiStrings.SummaryDotPoison.English, Name(StatSource.Dot(StatusEffectType.Poison)));
        Assert.AreEqual("Goblin Sapper", Name(StatSource.Enemy("Goblin_Sapper")));
    }

    // 2026-12-11 (usuário): o resumo diz de qual botão é a habilidade — "Salto (Ultimate)", "Golpe Rachador (Primary)".
    [Test]
    public void Label_skill_names_its_slot()
    {
        Assert.AreEqual("Skill0 (Primary)", Name(StatSource.Skill(0)));
        Assert.AreEqual("Skill2 (Ultimate)", Name(StatSource.Skill(2)));
        Assert.AreEqual("Ultimate", StatSourceNames.Label(StatSource.Skill(2), ls => ls.English, slot => "Ultimate", null),
            "nome genérico igual ao do botão não repete");
    }
}
