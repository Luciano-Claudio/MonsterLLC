using System.Collections.Generic;
using NUnit.Framework;

// Tutor: falas curtas (pedido do usuário), uma por assunto; a do mapa depende do mapa sorteado.
public class TutorLinesTests
{
    private static readonly string[] Maps = { "Heartlands", "Badlands", "Dreadwood", "Ashlands", "TheVoid" };

    private static TutorTopic[] All => (TutorTopic[])System.Enum.GetValues(typeof(TutorTopic));

    [Test]
    public void Every_topic_has_a_line()
    {
        foreach (var t in All)
        {
            if (t == TutorTopic.Map) continue;
            var line = TutorLines.For(t, "Heartlands");
            StringAssert.StartsWith("ui.tutor.", line.Key, t.ToString());
            Assert.IsFalse(string.IsNullOrWhiteSpace(line.English), t.ToString());
        }
    }

    [Test]
    public void Each_map_has_its_own_line()
    {
        var keys = new HashSet<string>();
        foreach (var m in Maps)
        {
            var line = TutorLines.For(TutorTopic.Map, m);
            StringAssert.StartsWith("ui.tutor.map_", line.Key);
            keys.Add(line.Key);
        }
        Assert.AreEqual(5, keys.Count);
        Assert.AreEqual(TutorLines.For(TutorTopic.Map, "Heartlands").Key, TutorLines.For(TutorTopic.Map, null).Key);
        Assert.AreEqual(TutorLines.For(TutorTopic.Map, "Heartlands").Key, TutorLines.For(TutorTopic.Map, "???").Key);
    }

    [Test]
    public void Lines_are_short()
    {
        foreach (var t in All)
        foreach (var m in Maps)
            Assert.LessOrEqual(TutorLines.For(t, m).English.Length, 200, $"{t}/{m}");
    }

    [Test]
    public void Void_skips_the_night_line()
    {
        Assert.IsTrue(TutorLines.SkipNight("TheVoid"));
        Assert.IsFalse(TutorLines.SkipNight("Heartlands"));
        Assert.IsFalse(TutorLines.SkipNight(null));
    }
}
