// Rework do Cleric: Julgamento nunca vê carta de orbe/Santuário/cura; Benediction nunca vê fogo/marca/duração; sem "tamanho da Oração".
var cat = CardCatalog.Load();
SpecTag jud = (SpecTag)UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/cleric_penance.asset").tags;
SpecTag ben = (SpecTag)UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/cleric_benediction.asset").tags;
var col = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection(Loc.ContentTable);
var ptT = (UnityEngine.Localization.Tables.StringTable)col.GetTable("pt-BR");
string P(string k) { var e = ptT.GetEntry(k); return e == null ? "" : e.Value; }
bool Stale(string s) { s = (s ?? "").ToLowerInvariant(); return s.Contains("prayer size") || s.Contains("tamanho da oração") || s.Contains("prayer\nsize") || s.Contains("prayer duration") || s.Contains("duração da oração"); }
var benOnly = new System.Collections.Generic.HashSet<string> { "cleric_orb_damage", "cleric_sanctuary_heal", "cleric_prayer_area", "cleric_regen", "cleric_ult_cost_benediction", "badlands_cleric_benediction_primary", "badlands_cleric_benediction_shift", "badlands_cleric_benediction_ultimate" };
var judOnly = new System.Collections.Generic.HashSet<string> { "cleric_fire_duration", "cleric_fire_jumps", "cleric_mark_heal", "cleric_prayer_duration", "cleric_ult_cost_penance", "badlands_cleric_penance_primary", "badlands_cleric_penance_shift", "badlands_cleric_penance_ultimate" };
string bad = ""; int jN = 0, bN = 0; var seen = new System.Collections.Generic.HashSet<string>();
foreach (var c in cat.cards) {
  if (c == null) continue;
  bool j = CardRules.TagsAllow(c.requiredTags, c.excludedTags, jud), b = CardRules.TagsAllow(c.requiredTags, c.excludedTags, ben);
  if (j && (c.requiredTags & SpecTag.Dot) != 0 && (c.requiredTags & SpecTag.Projectile) == 0) bad += "jud-dot:" + c.id + " ";
  if (j && (c.requiredTags & SpecTag.Heal) != 0 && (string.IsNullOrEmpty(c.heroId) || c.heroId == "Cleric")) bad += "jud-heal:" + c.id + " ";
  bool cleric = c.heroId == "Cleric" || c.id.StartsWith("badlands_cleric");
  if (!cleric) continue;
  seen.Add(c.id); if (j) jN++; if (b) bN++;
  if (benOnly.Contains(c.id) && (j || !b)) bad += "ben:" + c.id + " ";
  if (judOnly.Contains(c.id) && (b || !j)) bad += "jud:" + c.id + " ";
  if (!benOnly.Contains(c.id) && !judOnly.Contains(c.id) && (!j || !b)) bad += "ambas:" + c.id + " ";
  if (Stale(c.title) || Stale(c.description) || Stale(P("card." + c.id + ".title")) || Stale(P("card." + c.id + ".desc"))) bad += "texto:" + c.id + " ";
}
foreach (var n in new[] { "cleric_fire_jumps", "cleric_mark_heal", "cleric_orb_damage", "cleric_sanctuary_heal" }) if (!seen.Contains(n)) bad += "falta:" + n + " ";
foreach (var id in new[] { "cleric_penance", "cleric_benediction" }) {
  var sd = UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/" + id + ".asset");
  var so = new UnityEditor.SerializedObject(sd);
  string all = so.FindProperty("description").stringValue + P("spec." + id + ".desc");
  for (int i = 0; i < 3; i++) all += so.FindProperty("skillDescriptions").GetArrayElementAtIndex(i).stringValue + P("skill." + id + "." + i + ".desc");
  if (all.ToLowerInvariant().Contains("homing")) bad += "texto-spec:" + id + " ";
}
var jd = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/cleric_penance.asset"));
if (jd.FindProperty("displayName").stringValue != "Penance" || P("spec.cleric_penance.name") != "Penitência") bad += "nome-penitencia ";
if ((int)jud != 2) bad += "tags-jud=" + (int)jud + " ";
if ((int)ben != 66) bad += "tags-ben=" + (int)ben + " ";
var rs = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Resources/RunSettings.asset");
var always = new UnityEditor.SerializedObject(rs).FindProperty("testAlwaysOfferCards");
if (always != null && always.arraySize > 0) bad += "testAlways=" + always.arraySize + " ";
return (bad == "" ? "PASS" : "FAIL") + " julgamento=" + jN + " benediction=" + bN + " erradas=[" + bad + "]";
