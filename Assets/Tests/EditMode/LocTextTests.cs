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
    public void Translation_must_keep_the_same_placeholders_as_english()
    {
        Assert.IsTrue(LocText.SamePlaceholders("Deal {0} damage ({1})", "Causa {0} de dano ({1})"));
        Assert.IsTrue(LocText.SamePlaceholders("{0} and {1}", "{1} e {0}")); // ordem pode mudar
        Assert.IsFalse(LocText.SamePlaceholders("Deal {0} damage", "Causa dano"));
        Assert.IsFalse(LocText.SamePlaceholders("Deal {0} damage", "Causa {0} de dano {2}"));
    }
}
