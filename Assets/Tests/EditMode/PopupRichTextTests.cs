using NUnit.Framework;

// Cores dos popups de heróis e mapas (2026-12-07).
public class PopupRichTextTests
{
    [Test]
    public void Hero_stats_color_each_label()
    {
        var s = PopupRichText.HeroStats(42, 2f);
        StringAssert.Contains("<color=#B02A30>HP Base:</color> <b>42</b>", s);
        StringAssert.Contains("<color=#C0661C>Ataque Base:</color> <b>2</b>", s);
    }

    [Test]
    public void Passive_and_ultimate_are_highlighted()
    {
        var s = PopupRichText.HighlightKeywords("Passive: hits hard. Ultimate: boom.");
        StringAssert.StartsWith("<color=#6A3FA0><b>Passive:</b></color> hits hard.", s);
        StringAssert.Contains("<color=#6A3FA0><b>Ultimate:</b></color> boom.", s);
    }

    [Test]
    public void Debuff_header_and_numbers_are_red()
    {
        var s = PopupRichText.Debuffs(MapCatalog.DebuffText("Badlands"));
        StringAssert.StartsWith("<color=#B02A30><b>Debuffs:</b></color>", s);
        StringAssert.Contains("<color=#B02A30><b>+50%</b></color> HP", s);
        StringAssert.Contains("<color=#B02A30><b>25%</b></color> faster", s);
        StringAssert.Contains("<color=#B02A30><b>10s</b></color>", PopupRichText.Debuffs(MapCatalog.DebuffText("Ashlands")));
    }

    [Test]
    public void No_debuff_map_is_green()
    {
        Assert.AreEqual("<color=#2E7D32>No debuffs. A normal run.</color>", PopupRichText.Debuffs(MapCatalog.DebuffText("Heartlands")));
    }
}
