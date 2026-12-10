using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Tooltips das 3 skills do HUD (feedback alpha 0.3, spec docs/superpowers/specs/2026-12-10-tooltips-skills-design.md).
// Uma linha de número da caixa: rótulo traduzível + valor já formatado (lido AO VIVO, na hora do hover).
public readonly struct SkillStatLine
{
    public readonly LocString Label;
    public readonly string Value;
    public SkillStatLine(LocString label, string value) { Label = label; Value = value; }
}

public static class SkillTooltipRules
{
    // Segundos com 1 casa: "1,2 s" (pt-BR) / "1.2 s" (EN).
    public static string Seconds(float seconds, bool comma)
    {
        string s = (Mathf.Floor(seconds * 10f + 0.5f) / 10f).ToString("0.0", CultureInfo.InvariantCulture);
        return (comma ? s.Replace('.', ',') : s) + " s";
    }

    // Área em % do valor base (1,3 -> "130%") — unidade de mundo não diz nada ao jogador.
    public static string Percent(float factor) => Mathf.RoundToInt(factor * 100f) + "%";

    // Descrição, linha em branco, "Rótulo: valor" por linha.
    public static string Compose(string description, IReadOnlyList<(string label, string value)> lines)
    {
        var sb = new StringBuilder(description ?? "");
        for (int i = 0; i < lines.Count; i++)
        {
            if (sb.Length > 0) sb.Append(i == 0 ? "\n\n" : "\n");
            sb.Append(lines[i].label).Append(": ").Append(lines[i].value);
        }
        return sb.ToString();
    }
}
