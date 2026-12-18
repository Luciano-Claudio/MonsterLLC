using System.Collections.Generic;
using System.Text;

// UI fase 2 (2026-12-18): texto do painel de detalhes da escolha de herói — as especializações, cada uma com o
// nome em dourado e a descrição embaixo, separadas por uma linha em branco.
public static class MenuDetailText
{
    public const string SpecNameColor = "#FFD966";

    public static string Specs(IReadOnlyList<(string name, string desc)> specs)
    {
        if (specs == null || specs.Count == 0) return "";
        var sb = new StringBuilder();
        for (int i = 0; i < specs.Count; i++)
        {
            if (i > 0) sb.Append("\n\n");
            sb.Append("<color=").Append(SpecNameColor).Append('>').Append(specs[i].name).Append("</color>\n").Append(specs[i].desc);
        }
        return sb.ToString();
    }
}
