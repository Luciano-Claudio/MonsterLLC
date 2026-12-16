// Paladin Judgment (2026-12-15, usuário): carta de duração do Stun vira empurrão; Veredito das Badlands idem; textos EN + pt-BR.
string up = "Assets/Settings/Cards/Upgrades/";
var c = UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinition>(up + "Paladin/paladin_judgment_stun.asset");
c.stat = CardStat.Knockback; c.valuePerLevel = 0.25f; c.maxLevel = 4; c.description = "+{0} Hammer Throw Knockback";
var b = UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinition>(up + "Badlands/badlands_paladin_judgment_primary.asset");
var bs = b.bonuses; int n = 0;
for (int i = 0; i < bs.Length; i++) if (bs[i].stat == CardStat.StunDuration) { bs[i].stat = CardStat.Knockback; bs[i].value = 0.5f; n++; }
b.bonuses = bs; b.description = "+50% Hammer Throw damage\n-40% Hammer Throw cooldown\n+50% Hammer Throw knockback";
var d = UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/paladin_judgment.asset");
var so = new UnityEditor.SerializedObject(d);
so.FindProperty("description").stringValue = "Your hammers knock enemies back and stun them. Your Ultimate drops a hammer from the sky.";
so.FindProperty("skillDescriptions").GetArrayElementAtIndex(0).stringValue = "Throws a hammer that explodes on impact. Every hit knocks enemies back and briefly stuns them, up to 2 times per enemy.";
so.FindProperty("skillDescriptions").GetArrayElementAtIndex(2).stringValue = "A clone drops a giant hammer from the sky where you aim. On auto, it falls on the boss or the biggest horde. It pulls every enemy on screen to the center, then crushes and stuns them.";
so.ApplyModifiedPropertiesWithoutUndo();
foreach (var o in new UnityEngine.Object[] { c, b, d }) { UnityEditor.EditorUtility.SetDirty(o); UnityEditor.AssetDatabase.SaveAssetIfDirty(o); }
var pt = new System.Collections.Generic.Dictionary<string, string> {
  ["card.paladin_judgment_stun.desc"] = "+{0} de Empurrão do Arremesso de Martelo",
  ["card.badlands_paladin_judgment_primary.desc"] = "+50% de dano do Arremesso de Martelo\n-40% de cooldown do Arremesso de Martelo\n+50% de empurrão do Arremesso de Martelo",
  ["spec.paladin_judgment.desc"] = "Seus martelos empurram e atordoam os inimigos. Sua Ultimate derruba um martelo do céu.",
  ["skill.paladin_judgment.0.desc"] = "Arremessa um martelo que explode no impacto. Todo acerto empurra os inimigos e os atordoa por pouco tempo, até 2 vezes por inimigo.",
  ["skill.paladin_judgment.2.desc"] = "Um clone solta um martelo gigante do céu onde você mirar. No automático, ele cai no chefe ou na maior horda. Ele puxa todos os inimigos da tela para o centro e depois esmaga e atordoa." };
string r = "bonus=" + n + " | " + L10nContentSync.Run().Split('\n')[0];
var col = UnityEditor.Localization.LocalizationEditorSettings.GetStringTableCollection(Loc.ContentTable);
var t = (UnityEngine.Localization.Tables.StringTable)col.GetTable("pt-BR");
foreach (var kv in pt) t.GetEntry(kv.Key).Value = kv.Value;
UnityEditor.EditorUtility.SetDirty(t); UnityEditor.AssetDatabase.SaveAssetIfDirty(t);
return r + " | " + L10nSpreadsheet.Export();
