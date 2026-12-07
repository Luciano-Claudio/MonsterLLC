using System.Collections.Generic;
using NUnit.Framework;

public class L10nSheetTests
{
    [Test]
    public void Text_with_separator_quotes_and_line_breaks_survives_the_round_trip()
    {
        var rows = new List<string[]>
        {
            new[] { "Chave", "Português" },
            new[] { "card.a", "Causa {0}; ganha \"fúria\"\nsegunda linha" },
        };
        var back = L10nSheet.Parse(L10nSheet.Write(rows));
        Assert.AreEqual(2, back.Count);
        Assert.AreEqual("Causa {0}; ganha \"fúria\"\nsegunda linha", back[1][1]);
    }

    [Test]
    public void File_saved_with_commas_by_google_sheets_is_read_too()
    {
        var back = L10nSheet.Parse("Chave,Português\r\ncard.a,\"Olá, mundo\"\r\n");
        Assert.AreEqual(2, back.Count);
        Assert.AreEqual("Olá, mundo", back[1][1]);
    }

    [Test]
    public void Excel_semicolon_file_with_crlf_and_blank_last_line()
    {
        var back = L10nSheet.Parse("Chave;Português\r\ncard.a;Oi\r\n\r\n");
        Assert.AreEqual(2, back.Count);
        Assert.AreEqual("Oi", back[1][1]);
    }

    [Test]
    public void Bytes_saved_as_ansi_by_excel_keep_the_accents()
    {
        byte[] ansi = { (byte)'f', 0xFA, (byte)'r', (byte)'i', (byte)'a' }; // "fúria" em Windows-1252
        Assert.AreEqual("fúria", L10nSheet.Decode(ansi));
        Assert.AreEqual("fúria", L10nSheet.Decode(System.Text.Encoding.UTF8.GetPreamble().Concat("fúria")));
    }

    [Test]
    public void Symbol_turned_into_question_mark_by_ansi_save_is_detected()
    {
        Assert.IsTrue(L10nSheet.LostChars("Dano → Fogo", "Dano ? Fogo"));
        Assert.IsFalse(L10nSheet.LostChars("Dano → Fogo", "Dano → Fogo"));
        Assert.IsFalse(L10nSheet.LostChars("Deal damage", "Deal more damage")); // mudança de verdade, não perda
    }

    // Google Sheets lê "+{0} de dano" como fórmula e devolve "#ERROR!".
    [Test]
    public void Spreadsheet_formula_errors_are_detected()
    {
        Assert.IsTrue(L10nSheet.IsSheetError("#ERROR!"));
        Assert.IsTrue(L10nSheet.IsSheetError("#NAME?"));
        Assert.IsTrue(L10nSheet.IsSheetError(" #REF! "));
        Assert.IsFalse(L10nSheet.IsSheetError("+{0} de dano"));
        Assert.IsFalse(L10nSheet.IsSheetError("#1 do ranking"));
    }

    [Test]
    public void Rich_text_tags_must_match_english()
    {
        Assert.IsTrue(L10nSheet.SameTags("<b>Passive:</b> {0}", "<b>Passiva:</b> {0}"));
        Assert.IsFalse(L10nSheet.SameTags("<b>Passive:</b>", "<b>Passiva:"));
        Assert.IsTrue(L10nSheet.SameTags("Hit", "Golpe"));
    }
}

internal static class BytesTestExt
{
    public static byte[] Concat(this byte[] prefix, string utf8)
    {
        var body = System.Text.Encoding.UTF8.GetBytes(utf8);
        var all = new byte[prefix.Length + body.Length];
        prefix.CopyTo(all, 0);
        body.CopyTo(all, prefix.Length);
        return all;
    }
}
