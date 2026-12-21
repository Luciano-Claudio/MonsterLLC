using System.Collections.Generic;
using NUnit.Framework;

public class CjkFontOrderTests
{
    private static List<string> Fonts() => new() { "Exo2-Medium SDF", "NotoSansSC-Medium SDF", "NotoSansJP-Medium SDF", "LiberationSans SDF" };

    [Test]
    public void JapanesePutsTheJapaneseFontFirst()
    {
        var fonts = Fonts();
        Assert.IsTrue(CjkFontOrder.Arrange(fonts, f => f, "ja"));
        CollectionAssert.AreEqual(new[] { "Exo2-Medium SDF", "NotoSansJP-Medium SDF", "NotoSansSC-Medium SDF", "LiberationSans SDF" }, fonts);
    }

    [TestCase("zh-Hans")]
    [TestCase("en")]
    [TestCase(null)]
    public void OtherLanguagesGoBackToTheChineseFontFirst(string code)
    {
        var fonts = Fonts();
        Assert.IsFalse(CjkFontOrder.Arrange(fonts, f => f, code)); // já está certa: não mexe
        CjkFontOrder.Arrange(fonts, f => f, "ja");
        Assert.IsTrue(CjkFontOrder.Arrange(fonts, f => f, code));
        CollectionAssert.AreEqual(Fonts(), fonts);
    }

    [Test]
    public void ListWithoutBothFontsStaysTheSame()
    {
        var fonts = new List<string> { "Exo2-Medium SDF", null, "NotoSansJP-Medium SDF" };
        Assert.IsFalse(CjkFontOrder.Arrange(fonts, f => f, "zh-Hans"));
        Assert.IsFalse(CjkFontOrder.Arrange<string>(null, f => f, "ja"));
    }
}
