using NUnit.Framework;

public class LargeNumberFormatterTests
{
    [Test]
    public void Format_BelowThousand_ReturnsPlainNumber()
    {
        Assert.AreEqual("850", LargeNumberFormatter.Format(850));
    }

    [Test]
    public void Format_Million_ReturnsMSuffix()
    {
        Assert.AreEqual("2.3m", LargeNumberFormatter.Format(2_300_000));
    }

    [Test]
    public void Format_Trillion_ReturnsTSuffix()
    {
        Assert.AreEqual("1t", LargeNumberFormatter.Format(1_000_000_000_000));
    }

    // Bug real (2026-11-26): herói vivo com 0,4 de vida aparecia "0" (e ainda usava Shift e curava).
    // Vida atual arredonda pra CIMA: "0" só quando morreu de verdade.
    [Test]
    public void FormatHealth_AliveNeverShowsZero()
    {
        Assert.AreEqual("1", LargeNumberFormatter.FormatHealth(0.4));
        Assert.AreEqual("1", LargeNumberFormatter.FormatHealth(0.01));
        Assert.AreEqual("43", LargeNumberFormatter.FormatHealth(42.2));
        Assert.AreEqual("0", LargeNumberFormatter.FormatHealth(0));
        Assert.AreEqual("0", LargeNumberFormatter.FormatHealth(-3));
        Assert.AreEqual("2.3m", LargeNumberFormatter.FormatHealth(2_300_000));
    }

    // Cura pela metade (Dreadwood em diante, 2026-12-05): o texto flutuante mostra "+0.5", "+2.5".
    [Test]
    public void Heal_shows_half_points()
    {
        Assert.AreEqual("0.5", LargeNumberFormatter.FormatHeal(0.5));
        Assert.AreEqual("2.5", LargeNumberFormatter.FormatHeal(2.5));
        Assert.AreEqual("4", LargeNumberFormatter.FormatHeal(4));
        Assert.AreEqual("1.2k", LargeNumberFormatter.FormatHeal(1200));
    }

    // Feedback alpha 0.3 (2026-12-10): dano que o herói leva aparece com "-" (e em vermelho), separado do dano que ele causa.
    [Test] public void Hero_damage_label_has_minus() => Assert.AreEqual("-7", LargeNumberFormatter.FormatHeroDamage(7f));
    [Test] public void Hero_damage_label_keeps_suffixes() => Assert.AreEqual("-" + LargeNumberFormatter.Format(15000f), LargeNumberFormatter.FormatHeroDamage(15000f));

    // Feedback alpha 0.3 (2026-12-10): "fonte ou cor diferente quando o dano critar" — crítico ganha "!".
    [Test] public void Crit_label_has_exclamation() => Assert.AreEqual(LargeNumberFormatter.Format(1200f) + "!", LargeNumberFormatter.FormatCrit(1200f));
}
