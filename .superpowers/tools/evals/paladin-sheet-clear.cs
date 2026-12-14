// Paladin rework: esvazia a coluna pt-BR das 9 chaves trocadas (conferidas iguais ao texto antigo) e reexporta.
string[] keyList = { "spec.cleric_penance.name","spec.paladin_divine_aegis.desc","skill.paladin_divine_aegis.1.desc","skill.paladin_divine_aegis.2.desc","spec.paladin_judgment.desc","skill.paladin_judgment.2.name","skill.paladin_judgment.2.desc","card.badlands_paladin_judgment_ultimate.desc","card.paladin_bubble_size.desc" };
var keys = new System.Collections.Generic.HashSet<string>(keyList);
string sheetPath = L10nSpreadsheet.FilePath;
var rows = L10nSheet.Parse(L10nSheet.Decode(System.IO.File.ReadAllBytes(sheetPath)));
int cleared = 0; string marks = "";
for (int i = 1; i < rows.Count; i++) { var row = rows[i]; if (row.Length > 3 && keys.Contains(row[1])) { if (row.Length > 4 && !string.IsNullOrWhiteSpace(row[4])) marks += row[1] + "=" + row[4] + " "; row[3] = ""; cleared++; } }
System.IO.File.WriteAllText(sheetPath, L10nSheet.Write(rows), new System.Text.UTF8Encoding(true));
return "limpas=" + cleared + " revisadas=[" + marks + "] | " + L10nSpreadsheet.Export();
