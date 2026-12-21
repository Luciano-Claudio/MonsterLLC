using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

// Decimal com vírgula em português, francês, alemão, italiano e russo; ponto nos outros idiomas.
public class NumberTextTests
{
    private System.Func<bool> before;
    [SetUp] public void SetUp() { before = NumberText.UsesComma; NumberText.UsesComma = () => true; }
    [TearDown] public void TearDown() => NumberText.UsesComma = before;

    [TestCase("pt-BR", true)]
    [TestCase("fr", true)]
    [TestCase("de", true)]
    [TestCase("it", true)]
    [TestCase("ru", true)]
    [TestCase("en", false)]
    [TestCase("es", false)] // América Latina: México e outros usam ponto
    [TestCase("zh-Hans", false)]
    [TestCase("ja", false)]
    [TestCase("ko", false)]
    [TestCase(null, false)]
    public void LanguagesWithComma(string code, bool comma) => Assert.AreEqual(comma, NumberText.LocaleUsesComma(code));

    [Test]
    public void GameNumbersFollowTheLanguage()
    {
        Assert.AreEqual("1,5k", LargeNumberFormatter.Format(1500));
        Assert.AreEqual("+0,5", "+" + LargeNumberFormatter.FormatHeal(0.5));
        Assert.AreEqual("1,2k/1,5k", LargeNumberFormatter.FormatHealthBar(1200, 1500));
        Assert.AreEqual("36/36", LargeNumberFormatter.FormatHealthBar(35.8, 36));
        Assert.AreEqual("27,8%", HeroStatSheet.Pct(0.278f));
        Assert.AreEqual("11,25", DisplayRules.Label(11.25f));
        NumberText.UsesComma = () => false;
        Assert.AreEqual("1.5k", LargeNumberFormatter.Format(1500));
        Assert.AreEqual("27.8%", HeroStatSheet.Pct(0.278f));
    }

    // Texto traduzido também: "0.5 s" escrito direto na planilha.
    [TestCase("ptbr")]
    [TestCase("fr")]
    [TestCase("de")]
    [TestCase("it")]
    [TestCase("ru")]
    public void SheetsWithCommaHaveNoDecimalPoint(string file)
    {
        foreach (var r in L10nSheet.Parse(L10nSheet.Decode(File.ReadAllBytes($"Traducao/textos-{file}.csv"))))
            StringAssert.DoesNotMatch(@"\d\.\d", r[3], r[1]);
    }
}
