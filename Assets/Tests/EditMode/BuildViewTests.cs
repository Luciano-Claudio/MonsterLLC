using NUnit.Framework;

// Build na escolha de cartas (alpha, 2026-12-06): selo de nível das cartas oferecidas e número no canto dos ícones.
public class BuildViewTests
{
    [Test]
    public void Offer_badge_says_new_or_current_to_next()
    {
        Assert.AreEqual("NEW", BuildView.OfferLevelText(0, 5));
        Assert.AreEqual("Lv 2 → 3", BuildView.OfferLevelText(2, 5));
        Assert.AreEqual("Lv 4 → MAX", BuildView.OfferLevelText(4, 5));
    }

    [Test]
    public void Icon_badge_is_just_the_level_number()
    {
        Assert.AreEqual("", BuildView.IconLevelText(0));
        Assert.AreEqual("3", BuildView.IconLevelText(3));
    }
}
