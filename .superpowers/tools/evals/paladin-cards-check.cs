// Rework do Paladin: Aegis vê as 4 de espadas e nenhuma do martelo; Judgment vê as do martelo e nenhuma de espada.
var cat = CardCatalog.Load();
SpecTag aeg = (SpecTag)UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/paladin_divine_aegis.asset").tags;
SpecTag jud = (SpecTag)UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/paladin_judgment.asset").tags;
var col = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection(Loc.ContentTable);
var ptT = (UnityEngine.Localization.Tables.StringTable)col.GetTable("pt-BR");
string P(string k) { var e = ptT.GetEntry(k); return e == null ? "" : e.Value; }
var aegOnly = new System.Collections.Generic.HashSet<string> { "paladin_blades", "paladin_blade_speed", "paladin_blade_duration", "paladin_blade_damage", "paladin_bubble_size", "paladin_ult_cost_aegis", "badlands_paladin_aegis_primary", "badlands_paladin_aegis_shift", "badlands_paladin_aegis_ultimate" };
var judOnly = new System.Collections.Generic.HashSet<string> { "paladin_sky_hammer_damage", "paladin_sky_hammer_area", "paladin_judgment_stun", "paladin_ult_cost_judgment", "badlands_paladin_judgment_primary", "badlands_paladin_judgment_shift", "badlands_paladin_judgment_ultimate" };
string bad = ""; int aN = 0, jN = 0; var seen = new System.Collections.Generic.HashSet<string>();
foreach (var c in cat.cards) {
  if (c == null) continue;
  bool a = CardRules.TagsAllow(c.requiredTags, c.excludedTags, aeg), j = CardRules.TagsAllow(c.requiredTags, c.excludedTags, jud);
  bool pal = c.heroId == "Paladin" || c.id.StartsWith("badlands_paladin");
  if (!pal) continue;
  seen.Add(c.id); if (a) aN++; if (j) jN++;
  if (aegOnly.Contains(c.id) && (j || !a)) bad += "aeg:" + c.id + " ";
  if (judOnly.Contains(c.id) && (a || !j)) bad += "jud:" + c.id + " ";
  if (!aegOnly.Contains(c.id) && !judOnly.Contains(c.id) && (!a || !j)) bad += "ambas:" + c.id + " ";
  if (j && !a && ((c.description ?? "").Contains("Blade") || P("card." + c.id + ".desc").Contains("Espadas"))) bad += "texto-espada:" + c.id + " ";
  if (P("card." + c.id + ".title") == "" || P("card." + c.id + ".desc") == "") bad += "sem-pt:" + c.id + " ";
}
foreach (var n in judOnly) if (!seen.Contains(n)) bad += "falta:" + n + " ";
foreach (var n in aegOnly) if (!seen.Contains(n)) bad += "falta:" + n + " ";
var sd = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/paladin_judgment.asset"));
if (sd.FindProperty("skillNames").GetArrayElementAtIndex(2).stringValue != "Sky Hammer" || P("skill.paladin_judgment.2.name") != "Martelo do Céu") bad += "nome-martelo ";
var ad = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/paladin_divine_aegis.asset"));
if (ad.FindProperty("description").stringValue.Contains("30 seconds") || P("spec.paladin_divine_aegis.desc").Contains("30 segundos")) bad += "texto-30s ";
var cp = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/cleric_penance.asset"));
if (cp.FindProperty("displayName").stringValue != "Penance" || P("spec.cleric_penance.name") != "Penitência") bad += "nome-cleric ";
var rs = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Resources/RunSettings.asset");
var always = new UnityEditor.SerializedObject(rs).FindProperty("testAlwaysOfferCards");
if (always != null && always.arraySize > 0) bad += "testAlways=" + always.arraySize + " ";
return (bad == "" ? "PASS" : "FAIL") + " aegis=" + aN + " judgment=" + jN + " erradas=[" + bad + "]";
