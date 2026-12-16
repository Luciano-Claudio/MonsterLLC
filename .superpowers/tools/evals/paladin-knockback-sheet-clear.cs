// Paladin empurrão (2026-12-15): esvazia o pt-BR das 5 chaves trocadas e reexporta.
string[] keyList = { "card.paladin_judgment_stun.desc","card.badlands_paladin_judgment_primary.desc","spec.paladin_judgment.desc","skill.paladin_judgment.0.desc","skill.paladin_judgment.2.desc" };
var keys = new System.Collections.Generic.HashSet<string>(keyList);
string sheetPath = L10nSpreadsheet.FilePath;
var rows = L10nSheet.Parse(L10nSheet.Decode(System.IO.File.ReadAllBytes(sheetPath)));
int cleared = 0; string marks = "";
for (int i = 1; i < rows.Count; i++) { var row = rows[i]; if (row.Length > 3 && keys.Contains(row[1])) { if (row.Length > 4 && !string.IsNullOrWhiteSpace(row[4])) marks += row[1] + "=" + row[4] + " "; row[3] = ""; cleared++; } }
System.IO.File.WriteAllText(sheetPath, L10nSheet.Write(rows), new System.Text.UTF8Encoding(true));
return "limpas=" + cleared + " revisadas=[" + marks + "] | " + L10nSpreadsheet.Export();
