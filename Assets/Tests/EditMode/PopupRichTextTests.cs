using NUnit.Framework;

// Cores dos popups de heróis e mapas (2026-12-07) + tradução (Fase 1: tradutor opcional).
public class PopupRichTextTests
{
    // Tradutor de teste: troca algumas frases, o resto fica em inglês.
    private static string Pt(LocString s) => s.Key switch
    {
        "ui.hero.base_hp" => "HP Base:",
        "ui.keyword.passive" => "Passiva",
        "ui.map.debuffs" => "Penalidades:",
        "ui.map.debuff_speed" => "Monstros e bosses são {0} mais rápidos",
        "ui.map.bonuses" => "Bônus:",
        _ => s.English,
    };

    [Test]
    public void Hero_stats_color_each_label()
    {
        var s = PopupRichText.HeroStats(42, 2f);
        StringAssert.Contains("<color=#B02A30>Base HP:</color> <b>42</b>", s);
        StringAssert.Contains("<color=#C0661C>Base Attack:</color> <b>2</b>", s);
        StringAssert.Contains("<color=#B02A30>HP Base:</color> <b>42</b>", PopupRichText.HeroStats(42, 2f, Pt));
    }

    [Test]
    public void Passive_and_ultimate_are_highlighted_in_the_story_language()
    {
        var s = PopupRichText.HighlightKeywords("Passive: hits hard. Ultimate: boom.");
        StringAssert.StartsWith("<color=#6A3FA0><b>Passive:</b></color> hits hard.", s);
        StringAssert.Contains("<color=#6A3FA0><b>Ultimate:</b></color> boom.", s);
        StringAssert.StartsWith("<color=#6A3FA0><b>Passiva:</b></color> bate", PopupRichText.HighlightKeywords("Passiva: bate", Pt));
        // O chinês usa dois-pontos largos.
        StringAssert.StartsWith("<color=#6A3FA0><b>Passiva：</b></color>bate", PopupRichText.HighlightKeywords("Passiva：bate", Pt));
    }

    [Test]
    public void Debuff_header_and_values_are_red()
    {
        var s = PopupRichText.MapDebuffs("Badlands");
        StringAssert.Contains("<color=#B02A30><b>Debuffs:</b></color>\n- Monsters have <color=#B02A30><b>+100%</b></color> HP and <color=#B02A30><b>+50%</b></color> damage", s);
        StringAssert.Contains("<color=#B02A30><b>25%</b></color> faster", PopupRichText.MapDebuffs("Dreadwood"));
    }

    [Test]
    public void Bonus_is_green_and_comes_first()
    {
        StringAssert.StartsWith("<color=#2E7D32><b>Bonus:</b></color>\n- Start the run choosing 1 of 3 exclusive mega cards\n\n",
            PopupRichText.MapDebuffs("Badlands"));
        StringAssert.StartsWith("<color=#2E7D32><b>Bonus:</b></color>\n- Start the run choosing a stat card", PopupRichText.MapDebuffs("Dreadwood"));
    }

    [Test]
    public void Debuffs_are_translated_whole_sentences()
    {
        var s = PopupRichText.MapDebuffs("Dreadwood", Pt);
        StringAssert.StartsWith("<color=#2E7D32><b>Bônus:</b></color>", s);
        StringAssert.Contains("<color=#B02A30><b>Penalidades:</b></color>", s);
        StringAssert.Contains("Monstros e bosses são <color=#B02A30><b>25%</b></color> mais rápidos", s);
        StringAssert.Contains("Healing from cards and Meat is reduced by <color=#B02A30><b>50%</b></color>", s); // sem tradução: inglês
    }

    [Test]
    public void No_debuff_map_is_green()
    {
        Assert.AreEqual("<color=#2E7D32>No debuffs. A normal run.</color>", PopupRichText.MapDebuffs("Heartlands"));
    }
}
