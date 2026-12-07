using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// Planilha de tradução (Tools/Localization/Exportar|Importar planilha): leitura e escrita do CSV.
// Escreve com ";" (o Excel em pt-BR abre direto em colunas) e BOM UTF-8. Lê ";", "," (Google Sheets) ou TAB —
// o separador é o que aparece mais na 1ª linha — e aceita o arquivo salvo como ANSI pelo Excel sem perder acento.
public static class L10nSheet
{
    public const char Separator = ';';

    public static string Write(List<string[]> rows)
    {
        var sb = new StringBuilder();
        foreach (var row in rows)
        {
            for (int i = 0; i < row.Length; i++)
            {
                if (i > 0) sb.Append(Separator);
                sb.Append(Quote(row[i] ?? ""));
            }
            sb.Append("\r\n");
        }
        return sb.ToString();
    }

    private static string Quote(string cell)
    {
        bool needs = cell.IndexOfAny(new[] { Separator, ',', '\t', '"', '\n', '\r' }) >= 0;
        return needs ? "\"" + cell.Replace("\"", "\"\"") + "\"" : cell;
    }

    public static List<string[]> Parse(string text)
    {
        var rows = new List<string[]>();
        if (string.IsNullOrEmpty(text)) return rows;
        if (text[0] == '﻿') text = text.Substring(1);
        char sep = DetectSeparator(text);

        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == sep) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n') { EndRow(rows, row, cell); row = new List<string>(); }
            else cell.Append(c);
        }
        EndRow(rows, row, cell);
        // Quebras de linha dentro da célula viram só "\n" (o Excel grava "\r\n").
        foreach (var r in rows) for (int i = 0; i < r.Length; i++) r[i] = r[i].Replace("\r\n", "\n").Replace("\r", "\n");
        return rows;
    }

    private static void EndRow(List<string[]> rows, List<string> row, StringBuilder cell)
    {
        row.Add(cell.ToString());
        cell.Clear();
        bool blank = row.TrueForAll(string.IsNullOrEmpty);
        if (!blank) rows.Add(row.ToArray());
    }

    private static char DetectSeparator(string text)
    {
        int end = text.IndexOf('\n');
        string header = end < 0 ? text : text.Substring(0, end);
        int semi = Count(header, ';'), comma = Count(header, ','), tab = Count(header, '\t');
        if (tab > semi && tab > comma) return '\t';
        return comma > semi ? ',' : ';';
    }

    private static int Count(string s, char c)
    {
        int n = 0;
        foreach (char x in s) if (x == c) n++;
        return n;
    }

    // UTF-8 (com ou sem BOM); se não for UTF-8 válido, é o ANSI do Excel (Windows-1252; Latin-1 se o 1252 não
    // existir no runtime — os dois têm todos os acentos do português).
    public static string Decode(byte[] bytes)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes).TrimStart('﻿'); }
        catch (DecoderFallbackException) { }
        try { return Encoding.GetEncoding(1252).GetString(bytes); }
        catch (System.Exception) { return Encoding.GetEncoding(28591).GetString(bytes); }
    }

    // A coluna do inglês (que ninguém edita) voltou com "?" no lugar de algum símbolo? É o Excel salvando como CSV
    // comum (ANSI): o mesmo aconteceu no português daquela linha, então ela não pode ser importada.
    public static bool LostChars(string original, string fromSheet)
    {
        if (original == null || fromSheet == null || original.Length != fromSheet.Length || original == fromSheet) return false;
        for (int i = 0; i < original.Length; i++)
            if (original[i] != fromSheet[i] && fromSheet[i] != '?') return false;
        return true;
    }

    // Erro de fórmula do Excel/Google Sheets na célula: texto que começa com "+", "-" ou "=" vira fórmula no
    // Sheets (importar com "converter texto em números, datas e fórmulas" ligado) e volta como "#ERROR!".
    private static readonly HashSet<string> SheetErrors = new HashSet<string>
        { "#ERROR!", "#NAME?", "#REF!", "#VALUE!", "#N/A", "#DIV/0!", "#NUM!", "#NULL!" };

    public static bool IsSheetError(string cell) => cell != null && SheetErrors.Contains(cell.Trim());

    private static readonly Regex Tag = new Regex("<[^>]+>");

    // Mesmas tags de rich text (<b>, <color=...>) que o inglês, na mesma quantidade — tag faltando quebra o visual.
    public static bool SameTags(string english, string translated)
    {
        var a = new List<string>();
        foreach (Match m in Tag.Matches(english ?? "")) a.Add(m.Value);
        var b = new List<string>();
        foreach (Match m in Tag.Matches(translated ?? "")) b.Add(m.Value);
        a.Sort(System.StringComparer.Ordinal);
        b.Sort(System.StringComparer.Ordinal);
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
        return true;
    }
}
