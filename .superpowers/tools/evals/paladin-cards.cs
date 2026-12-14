// Paladin rework (2026-12-14): espadas só no Aegis; 2 cartas do Martelo do Céu no Judgment; textos EN + pt-BR; Cleric volta a "Penance/Penitência".
UnityEngine.Sprite hammerIcon = null;
foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/UI/UI_On_Game/Heros_Skills/Paladin/Ult_Hammer.png")) if (o is UnityEngine.Sprite sp) { hammerIcon = sp; break; }
if (hammerIcon == null) return "FAIL: sem sprite Ult_Hammer";
string dir = "Assets/Settings/Cards/Upgrades/Paladin/";
CardDefinition L(string p) => UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinition>(p);
foreach (var id in new[] { "paladin_blades", "paladin_blade_speed", "paladin_blade_duration", "paladin_blade_damage" }) {
  var c = L(dir + id + ".asset"); c.requiredTags = SpecTag.Shield; c.excludedTags = SpecTag.None; UnityEditor.EditorUtility.SetDirty(c); }
var tmpl = L(dir + "paladin_blade_damage.asset");
var pt = new System.Collections.Generic.Dictionary<string, string>();
var made = new System.Collections.Generic.List<CardDefinition>();
CardDefinition Make(string id, string title, string desc, string ptTitle, string ptDesc, CardStat st, float v, int max) {
  string path = dir + id + ".asset"; var c = L(path);
  if (c == null) { c = UnityEngine.ScriptableObject.CreateInstance<CardDefinition>(); UnityEditor.EditorUtility.CopySerialized(tmpl, c); UnityEditor.AssetDatabase.CreateAsset(c, path); }
  c.name = id; c.id = id; c.title = title; c.description = desc; c.icon = hammerIcon; c.ability = CardAbility.Ultimate; c.stat = st; c.valuePerLevel = v; c.maxLevel = max;
  c.baseValue = 0f; c.healthPerLevel = 0f; c.heroId = "Paladin"; c.requiredTags = SpecTag.Tank; c.excludedTags = SpecTag.Shield; c.heal = false; c.offerWeight = 1f;
  c.requiresCardId = ""; c.requiresCardLevel = 0; c.bonuses = new CardBonus[0]; c.exclusiveMap = "";
  UnityEditor.EditorUtility.SetDirty(c); pt["card." + id + ".title"] = ptTitle; pt["card." + id + ".desc"] = ptDesc; made.Add(c); return c; }
Make("paladin_sky_hammer_damage", "Heavier Hammer", "+{0} Sky Hammer Damage", "Martelo Mais Pesado", "+{0} de Dano do Martelo do Céu", CardStat.Damage, tmpl.valuePerLevel, tmpl.maxLevel);
Make("paladin_sky_hammer_area", "Wider Impact", "+{0} Sky Hammer Size", "Impacto Amplo", "+{0} de Tamanho do Martelo do Céu", CardStat.Area, 0.15f, 5);
// Tribunal das Badlands: bônus de velocidade das espadas vira tamanho do martelo.
var trib = L("Assets/Settings/Cards/Upgrades/Badlands/badlands_paladin_judgment_ultimate.asset");
var bs = trib.bonuses; for (int i = 0; i < bs.Length; i++) if (bs[i].stat == CardStat.OrbitSpeed) { bs[i].stat = CardStat.Area; bs[i].value = 0.3f; }
trib.bonuses = bs; trib.icon = hammerIcon;
trib.description = "+50% Sky Hammer damage\n-40% Ultimate energy cost\n+30% Sky Hammer size";
UnityEditor.EditorUtility.SetDirty(trib);
pt["card.badlands_paladin_judgment_ultimate.desc"] = "+50% de dano do Martelo do Céu\n-40% de custo de energia da Ultimate\n+30% de tamanho do Martelo do Céu";
var uc = L(dir + "paladin_ult_cost_judgment.asset"); uc.icon = hammerIcon; UnityEditor.EditorUtility.SetDirty(uc);
var bub = L(dir + "paladin_bubble_size.asset"); bub.description = "+{0} Shield per Charge"; UnityEditor.EditorUtility.SetDirty(bub);
pt["card.paladin_bubble_size.desc"] = "+{0} de Escudo por Carga";
// Specs.
void Spec(string path, string desc, int skill, string sName, string sDesc, int skill2 = -1, string s2Desc = null) {
  var d = UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>(path); var so = new UnityEditor.SerializedObject(d);
  so.FindProperty("description").stringValue = desc;
  if (sName != null) so.FindProperty("skillNames").GetArrayElementAtIndex(skill).stringValue = sName;
  so.FindProperty("skillDescriptions").GetArrayElementAtIndex(skill).stringValue = sDesc;
  if (skill2 >= 0) so.FindProperty("skillDescriptions").GetArrayElementAtIndex(skill2).stringValue = s2Desc;
  so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(d); UnityEditor.AssetDatabase.SaveAssetIfDirty(d); }
string sp = "Assets/Settings/Specializations/";
Spec(sp + "paladin_divine_aegis.asset", "Shield Bash and your Ultimate give shield charges. Each charge adds 1/4 of your current HP to a bubble that absorbs damage.",
  2, null, "Summons swords that orbit around you, hitting every enemy they touch. Gives 2 shield charges.",
  1, "Bashes all around with the shield: pushes enemies back and stuns them. Immune to damage during the bash. Gives 1 shield charge.");
Spec(sp + "paladin_judgment.asset", "Your attacks stun enemies. Your Ultimate drops a hammer from the sky.",
  2, "Sky Hammer", "A clone drops a giant hammer from the sky on the boss or the biggest horde. It pulls every enemy on screen to the center, then crushes and stuns them.");
var cp = UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>(sp + "cleric_penance.asset");
var cso = new UnityEditor.SerializedObject(cp); cso.FindProperty("displayName").stringValue = "Penance"; cso.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(cp); UnityEditor.AssetDatabase.SaveAssetIfDirty(cp);
pt["spec.paladin_divine_aegis.desc"] = "O Golpe de Escudo e a Ultimate dão cargas de escudo. Cada carga soma 1/4 da sua vida atual numa bolha que absorve dano.";
pt["skill.paladin_divine_aegis.1.desc"] = "Golpeia em volta com o escudo: empurra os inimigos e os atordoa. Fica imune a dano durante o golpe. Dá 1 carga de escudo.";
pt["skill.paladin_divine_aegis.2.desc"] = "Invoca espadas que giram em volta de você, acertando todo inimigo que tocam. Dá 2 cargas de escudo.";
pt["spec.paladin_judgment.desc"] = "Seus ataques atordoam os inimigos. Sua Ultimate derruba um martelo do céu.";
pt["skill.paladin_judgment.2.name"] = "Martelo do Céu";
pt["skill.paladin_judgment.2.desc"] = "Um clone solta um martelo gigante do céu no chefe ou na maior horda. Ele puxa todos os inimigos da tela para o centro e depois esmaga e atordoa.";
pt["spec.cleric_penance.name"] = "Penitência";
UnityEditor.AssetDatabase.SaveAssets();
var cat = CardCatalog.Load(); int added = 0;
foreach (var c in made) if (!cat.cards.Contains(c)) { cat.cards.Add(c); added++; }
UnityEditor.EditorUtility.SetDirty(cat); UnityEditor.AssetDatabase.SaveAssets();
string r = "novas no catálogo=" + added + " | " + L10nContentSync.Run().Split('\n')[0] + " | ";
var col = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection(Loc.ContentTable);
var ptT = (UnityEngine.Localization.Tables.StringTable)col.GetTable("pt-BR");
int miss = 0; foreach (var kv in pt) { var e = ptT.GetEntry(kv.Key); if (e == null) { miss++; ptT.AddEntry(kv.Key, kv.Value); } else e.Value = kv.Value; }
UnityEditor.EditorUtility.SetDirty(ptT); UnityEditor.AssetDatabase.SaveAssetIfDirty(ptT);
return r + "novas pt=" + miss + " | " + L10nSpreadsheet.Export();
