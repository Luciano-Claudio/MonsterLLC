using NUnit.Framework;

// Idioma do computador → idioma do jogo, na primeira vez que a pessoa abre.
public class LocaleMatchTests
{
    private static readonly string[] Game = { "en", "pt-BR", "es", "fr", "de", "it", "ru", "zh-Hans", "ja", "ko" };

    [TestCase("pt-BR", "pt-BR")]
    [TestCase("pt-PT", "pt-BR")]
    [TestCase("pt", "pt-BR")] // navegador: o Unity só diz "português"
    [TestCase("es-MX", "es")]
    [TestCase("es-419", "es")]
    [TestCase("es", "es")]
    [TestCase("fr-CA", "fr")]
    [TestCase("de-AT", "de")]
    [TestCase("it-CH", "it")]
    [TestCase("ru-RU", "ru")]
    [TestCase("zh-CN", "zh-Hans")]
    [TestCase("zh-Hans-CN", "zh-Hans")]
    [TestCase("ja-JP", "ja")]
    [TestCase("ko-KR", "ko")]
    [TestCase("en-GB", "en")]
    [TestCase("PT-br", "pt-BR")]
    public void PicksTheSameLanguage(string system, string expected) => Assert.AreEqual(expected, LocaleMatch.Pick(system, Game));

    [TestCase("pl-PL")]
    [TestCase("et")] // estoniano não é espanhol
    [TestCase("")]
    [TestCase(null)]
    public void UnknownLanguageReturnsNull(string system) => Assert.IsNull(LocaleMatch.Pick(system, Game));

    [Test]
    public void ExactMatchWinsOverSameLanguage() => Assert.AreEqual("pt-PT", LocaleMatch.Pick("pt-PT", new[] { "pt-BR", "pt-PT" }));

    // Só a escolha feita na lista de idiomas conta. O PlayerPrefLocaleSelector do Unity gravava também o idioma
    // achado sozinho (o do PC ou o inglês), que depois passava por escolha da pessoa.
    [Test]
    public void StartupOrderIsChoiceThenComputerThenEnglish()
    {
        string asset = System.IO.File.ReadAllText("Assets/Localization Settings.asset");
        StringAssert.DoesNotContain("class: PlayerPrefLocaleSelector", asset);
        string list = System.Text.RegularExpressions.Regex.Match(asset, @"m_StartupSelectors:\s*((?:- rid: \d+\s*)+)").Groups[1].Value;
        var order = new System.Collections.Generic.List<string>();
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(list, @"\d+"))
            order.Add(System.Text.RegularExpressions.Regex.Match(asset, "- rid: " + m.Value + @"\s+type: \{class: (\w+)").Groups[1].Value);
        CollectionAssert.AreEqual(new[] { "ChosenLocaleSelector", "ComputerLocaleSelector", "SpecificLocaleSelector" }, order);
    }
}
