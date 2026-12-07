using NUnit.Framework;

// Tradução, Fase 0 (docs/superpowers/plans/2026-12-07-traducao.md): regras puras do texto traduzido.
public class LocTextTests
{
    [Test]
    public void Missing_translation_falls_back_to_english_never_the_raw_key()
    {
        Assert.AreEqual("New Game", LocText.OrFallback(null, "New Game"));
        Assert.AreEqual("New Game", LocText.OrFallback("", "New Game"));
        Assert.AreEqual("New Game", LocText.OrFallback("   ", "New Game"));
        Assert.AreEqual("Novo Jogo", LocText.OrFallback("Novo Jogo", "New Game"));
    }

    [Test]
    public void Placeholders_are_collected_once_and_sorted()
    {
        CollectionAssert.AreEqual(new[] { 0, 1 }, LocText.Placeholders("Deal {1} damage, {0} times, {0}"));
        CollectionAssert.AreEqual(new[] { 0 }, LocText.Placeholders("+{0:0.#}% speed"));
        CollectionAssert.IsEmpty(LocText.Placeholders("No numbers here"));
    }

    [Test]
    public void Key_comes_from_english_text()
    {
        Assert.AreEqual("txt.choose_a_card", LocText.KeyFor("txt", "Choose a card!"));
        Assert.AreEqual("txt.reset_default", LocText.KeyFor("txt", "<b>Reset</b> Default"));
        Assert.AreEqual("txt.empty", LocText.KeyFor("txt", "!!!"));
        Assert.LessOrEqual(LocText.KeyFor("txt", new string('a', 90)).Length, 44);
    }

    [Test]
    public void Content_keys_come_from_asset_ids()
    {
        Assert.AreEqual("card.stat_swift_boots.title", LocKeys.CardTitle("stat_swift_boots"));
        Assert.AreEqual("card.stat_swift_boots.desc", LocKeys.CardDescription("stat_swift_boots"));
        Assert.AreEqual("spec.ranger_beastmaster.name", LocKeys.SpecName("ranger_beastmaster"));
        Assert.AreEqual("hero.Barbarian.story", LocKeys.HeroStory("Barbarian"));
        Assert.AreEqual("loot.monster_essence.name", LocKeys.LootName("Monster Essence"));
    }

    [Test]
    public void Numbers_and_symbols_alone_are_not_translated()
    {
        Assert.IsFalse(LocText.HasLetters("00:00"));
        Assert.IsFalse(LocText.HasLetters("90/90"));
        Assert.IsFalse(LocText.HasLetters("<b>12</b>%"));
        Assert.IsFalse(LocText.HasLetters("4.1k"));
        Assert.IsFalse(LocText.HasLetters("Q"));
        Assert.IsTrue(LocText.HasLetters("HP"));
    }

    [Test]
    public void Translation_must_keep_the_same_placeholders_as_english()
    {
        Assert.IsTrue(LocText.SamePlaceholders("Deal {0} damage ({1})", "Causa {0} de dano ({1})"));
        Assert.IsTrue(LocText.SamePlaceholders("{0} and {1}", "{1} e {0}")); // ordem pode mudar
        Assert.IsFalse(LocText.SamePlaceholders("Deal {0} damage", "Causa dano"));
        Assert.IsFalse(LocText.SamePlaceholders("Deal {0} damage", "Causa {0} de dano {2}"));
    }
}
