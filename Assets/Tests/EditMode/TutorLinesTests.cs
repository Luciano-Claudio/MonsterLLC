using System.Collections.Generic;
using NUnit.Framework;

// Tutorial: avisos curtos (falas revisadas pelo usuário), passos do começo e a fala do mapa sorteado.
public class TutorLinesTests
{
    private static readonly string[] Maps = { "Heartlands", "Badlands", "Dreadwood", "Ashlands", "TheVoid" };

    private static TutorialTip[] All => (TutorialTip[])System.Enum.GetValues(typeof(TutorialTip));

    [Test]
    public void Every_tip_has_a_short_line()
    {
        foreach (var t in All)
        {
            var line = TutorLines.For(t);
            StringAssert.StartsWith("ui.tutor.", line.Key, t.ToString());
            Assert.IsFalse(string.IsNullOrWhiteSpace(line.English), t.ToString());
            Assert.LessOrEqual(line.English.Length, 120, t.ToString());
        }
    }

    [Test]
    public void Each_map_has_its_own_line()
    {
        var keys = new HashSet<string>();
        foreach (var m in Maps)
        {
            var line = TutorLines.Map(m);
            StringAssert.StartsWith("ui.tutor.map_", line.Key);
            keys.Add(line.Key);
        }
        Assert.AreEqual(5, keys.Count);
        Assert.AreEqual(TutorLines.Map("Heartlands").Key, TutorLines.Map(null).Key);
        Assert.AreEqual(TutorLines.Map("Heartlands").Key, TutorLines.Map("???").Key);
    }

    [Test]
    public void Opening_starts_with_auto_play_and_ends_with_the_map()
    {
        var steps = TutorialSteps.Opening;
        Assert.AreEqual(5, steps.Count);
        Assert.AreEqual(TutorialTarget.AutoToggles, steps[0].target);
        Assert.AreEqual(TutorialTarget.SkillButtons, steps[1].target);
        Assert.AreEqual(TutorialTarget.StatChips, steps[2].target);
        Assert.AreEqual(TutorialTarget.BuildStrip, steps[3].target);
        Assert.AreEqual(TutorialTarget.None, steps[4].target);
        for (int i = 0; i < 4; i++) StringAssert.StartsWith("ui.tutorial.", steps[i].text.Key);
        Assert.IsNull(steps[4].text.Key, "o último passo usa a fala do mapa (TutorLines.Map)");
    }

    [Test]
    public void Void_has_endless_night()
    {
        Assert.IsTrue(TutorLines.EndlessNight("TheVoid"));
        Assert.IsFalse(TutorLines.EndlessNight("Heartlands"));
        Assert.IsFalse(TutorLines.EndlessNight(null));
    }
}
