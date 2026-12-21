using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

// A Noto Sans SC do jogo tem um atlas FIXO, só com os caracteres que os textos usam. Caractere novo fora dele
// apareceria como quadrado: este teste avisa antes (conserto: rodar .superpowers/tools/l10n/zh-fonte.cs).
// Lê a planilha, que é igual às tabelas depois de importar.
public class ChineseFontTests
{
    [TestCase("NotoSansSC-Medium SDF.asset")]
    [TestCase("NotoSansSC-Bold SDF.asset")]
    public void Font_has_every_character_of_the_chinese_texts(string file)
    {
        string asset = File.ReadAllText("Assets/TextMesh Pro/Fonts/Fonts/NotoSansSC/" + file);
        var inFont = new HashSet<int>(Regex.Matches(asset, @"m_Unicode: (\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)));
        string used = File.ReadAllText("Traducao/textos-zh.csv") + "中文简体";
        // Letras latinas e números vêm da ChakraPetch.
        var missing = used.Distinct().Where(c => c >= '\u2E80' && c != '\uFEFF' && !inFont.Contains(c)).ToArray();
        Assert.IsEmpty(missing, "fora da fonte: " + new string(missing));
    }

    // Mesma regra na Noto Sans JP (conserto: .superpowers/tools/l10n/ja-fonte.cs).
    [TestCase("NotoSansJP-Medium SDF.asset")]
    [TestCase("NotoSansJP-Bold SDF.asset")]
    public void Font_has_every_character_of_the_japanese_texts(string file)
    {
        string asset = File.ReadAllText("Assets/TextMesh Pro/Fonts/Fonts/NotoSansJP/" + file);
        var inFont = new HashSet<int>(Regex.Matches(asset, @"m_Unicode: (\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)));
        string used = File.ReadAllText("Traducao/textos-ja.csv") + "日本語";
        var missing = used.Distinct().Where(c => c >= '\u2E80' && c != '\uFEFF' && !inFont.Contains(c)).ToArray();
        Assert.IsEmpty(missing, "fora da fonte: " + new string(missing));
    }

    // Mesma regra na Noto Sans KR (conserto: .superpowers/tools/l10n/ko-fonte.cs).
    [TestCase("NotoSansKR-Medium SDF.asset")]
    [TestCase("NotoSansKR-Bold SDF.asset")]
    public void Font_has_every_character_of_the_korean_texts(string file)
    {
        string asset = File.ReadAllText("Assets/TextMesh Pro/Fonts/Fonts/NotoSansKR/" + file);
        var inFont = new HashSet<int>(Regex.Matches(asset, @"m_Unicode: (\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)));
        string used = File.ReadAllText("Traducao/textos-ko.csv") + "한국어";
        var missing = used.Distinct().Where(c => c >= '\u2E80' && c != '\uFEFF' && !inFont.Contains(c)).ToArray();
        Assert.IsEmpty(missing, "fora da fonte: " + new string(missing));
    }
}
