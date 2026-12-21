using NUnit.Framework;

public class CjkLineBreakTests
{
    [TestCase("ja", "20%上がる（最大+100%）", "20%上がる<nobr>（最</nobr>大+100%）")] // "（" não fica sozinho no fim da linha
    [TestCase("zh-Hans", "伤害（最多+50%）", "伤害<nobr>（最</nobr>多+50%）")]
    [TestCase("ja", "テレポートのクールダウン -{0}", "<nobr>テレポート</nobr>の<nobr>クールダウン</nobr> -{0}")] // palavra em katakana inteira
    [TestCase("ja", "（ウルト）", "<nobr>（ウルト</nobr>）")]
    [TestCase("ja", "（{0}）ボス", "（{0}）ボス")] // nada para juntar: marcador e palavra curta
    [TestCase("en", "Damage (up to +50%)", "Damage (up to +50%)")]
    [TestCase("ja", null, null)]
    [TestCase(null, "クールダウン", "クールダウン")]
    public void Glue(string locale, string text, string expected) => Assert.AreEqual(expected, CjkLineBreak.Glue(text, locale));
}
