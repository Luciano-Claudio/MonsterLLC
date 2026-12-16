// Paladin Judgment (2026-12-15): Ultimate manual no mouse, empurrão + Stun no máximo 2x por monstro, Ultimate automática (chefe ou > 10 na tela).
if (!UnityEngine.Application.isPlaying) return "compiled";
var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var SF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
string outPath = "Temp/paladin-judgment2.txt";
var sb = new System.Text.StringBuilder();
var errors = new System.Collections.Generic.List<string>();
UnityEngine.Application.LogCallback onLog = (msg, st, type) => {
  if (type == UnityEngine.LogType.Error || type == UnityEngine.LogType.Exception || (type == UnityEngine.LogType.Warning && msg.Contains("[Paladin]"))) errors.Add(type + ": " + msg.Split('\n')[0] + " @ " + st.Split('\n')[0]);
};
int slot = 0;
var offered = new System.Collections.Generic.HashSet<CardDefinition>();
void Resolve()
{
  var tutor = TutorDirector.Instance;
  if (tutor != null && tutor.IsOpen) typeof(TutorDirector).GetMethod("CloseNow", F).Invoke(tutor, new object[] { true });
  if (TutorGate.HoldsCards) TutorGate.Release();
  var spec = UnityEngine.Object.FindAnyObjectByType<SpecializationScreenUI>();
  if (spec != null && spec.IsVisible) spec.PressSlot(slot);
  var cs = CardScreenUI.Find();
  if (cs != null && cs.IsVisible) {
    var hc = HeroCards.Instance; if (hc != null) foreach (var c in hc.CurrentOffer) if (c != null) offered.Add(c);
    if (cs.IsConfirming) typeof(CardScreenUI).GetMethod("ConfirmChoice", F).Invoke(cs, null); else cs.PressSlot(0);
  }
}
System.Collections.IEnumerator StartAs(string hero, string map, int s) {
  slot = s;
  var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
  float w0 = 0f; while (menu == null && w0 < 30f) { w0 += UnityEngine.Time.unscaledDeltaTime; yield return null; menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>(); }
  menu.StartRun(hero, map);
  float wait = 0f;
  while ((HeroController.Instance == null || !GameplayGate.IsActive || !HeroCards.RunOpeningDone) && wait < 120f) { wait += UnityEngine.Time.unscaledDeltaTime; Resolve(); yield return null; }
}
System.Collections.IEnumerator Back() { UnityEngine.SceneManagement.SceneManager.LoadScene("Main_Menu"); for (float t = 0; t < 2f; t += UnityEngine.Time.unscaledDeltaTime) yield return null; }
System.Collections.IEnumerator Wait(float sec, System.Action each = null) { for (float t = 0; t < sec; t += UnityEngine.Time.deltaTime) { Resolve(); each?.Invoke(); yield return null; } }
EnemyController[] Enemies() => UnityEngine.Object.FindObjectsByType<EnemyController>(UnityEngine.FindObjectsSortMode.None);
void Tank() { foreach (var e in Enemies()) if (!HealthSystem.IsDead(e.stats.health) && e.stats.health < 50000f) e.stats.health = 100000f; }
void Calm() { foreach (var e in Enemies()) if (e != null) e.stats.attackDamage = 0f; }
System.Collections.Generic.List<EnemyController> OnScreen() { var l = new System.Collections.Generic.List<EnemyController>(); foreach (var e in Enemies()) if (e != null && !e.IsDead && e.IsOnScreen) l.Add(e); return l; }
SpecializationDefinition SpecAsset(string id) => UnityEditor.AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Settings/Specializations/" + id + ".asset");
bool Stunned(EnemyController e) { var s = e != null ? e.GetComponent<StatusEffectController>() : null; return s != null && s.IsEffectActive(StatusEffectType.Stun); }
var resetShiftM = typeof(HeroController).GetMethod("ResetSecondaryCooldownRemaining", F);
var bladesF = typeof(Paladin).GetField("orbitingBlades", F);
var stateF = typeof(PaladinOrbitingBlades).GetField("state", F);
var petsF = typeof(PetController).GetField("Active", SF);
System.Collections.Generic.List<PetController> Pets() => (System.Collections.Generic.List<PetController>)petsF.GetValue(null);
var autoOpts = new[] { DisplayOption.AutoAttack, DisplayOption.AutoUltimate, DisplayOption.AutoShift };
var autoSaved = new float[3];

System.Collections.IEnumerator Run()
{
  UnityEngine.Application.logMessageReceived += onLog;
  PermanentGold.UseFileForTests("Temp/paladin-judgment2-profile.json");
  for (int i = 0; i < 3; i++) { autoSaved[i] = DisplaySettings.Get(autoOpts[i]); DisplaySettings.Set(autoOpts[i], 0f); }
  var aimM = typeof(HeroController).GetMethod("PlayerAimVector", F);
  var padF = typeof(HeroController).GetField("aimWithGamepad", F);
  yield return StartAs("Paladin", "Heartlands", 1);
  var d = (Paladin)HeroController.Instance;
  void Keep() { if (d.stats.health < d.EffectiveMaxHealth * 0.6f) d.stats.health = d.EffectiveMaxHealth * 0.6f; Tank(); Calm(); }
  yield return Wait(6f, Keep);
  sb.AppendLine("spec=" + d.AppliedSpecialization.id + " monstros na tela=" + OnScreen().Count);

  // 1) Ultimate manual: cai no ponto do clique, mesmo com o herói andando depois.
  foreach (bool hud in new[] { false, true }) {
    PaladinSkyHammer.ClearAll(); padF.SetValue(d, false);
    UnityEngine.Vector2 want = (UnityEngine.Vector2)d.transform.position + (UnityEngine.Vector2)aimM.Invoke(d, null);
    d.stats.energy = d.UltimateEnergyNeeded + 1f;
    if (hud) d.TryUseUltimateFromHud(); else d.TryUseUltimate();
    UnityEngine.Vector2? at = null;
    for (float t = 0; t < 4f && at == null; t += UnityEngine.Time.deltaTime) { Resolve(); Keep(); if (PaladinSkyHammer.Active.Count > 0) at = PaladinSkyHammer.Active[0].transform.position; yield return null; }
    float best = 999f; if (at != null) foreach (var e in OnScreen()) best = System.Math.Min(best, UnityEngine.Vector2.Distance(e.transform.position, at.Value));
    sb.AppendLine((hud ? "botão do HUD" : "manual (mouse)") + ": clique em " + want + " martelo em " + at + " erro=" + (at != null ? UnityEngine.Vector2.Distance(at.Value, want).ToString("0.00") : "?") + " monstro mais perto do martelo=" + best.ToString("0.00"));
    yield return Wait(4f, Keep);
  }

  // 2) Martelos seguidos: empurra sempre, atordoa no máximo 2x.
  var stunStarts = new System.Collections.Generic.Dictionary<EnemyController, int>(); var was = new System.Collections.Generic.HashSet<EnemyController>();
  int maxTaken = 0; float longest = 0f; var since = new System.Collections.Generic.Dictionary<EnemyController, float>();
  var kbF = typeof(EnemyController).GetField("knockbackVelocity", F); int pushed = 0; bool pushedAway = true; float kbMax = 0f; int immunePushed = 0;
  DisplaySettings.Set(DisplayOption.AutoAttack, 1f);
  yield return Wait(15f, () => { Keep();
    foreach (var e in Enemies()) { if (e == null || e.IsDead) continue;
      bool s = Stunned(e);
      if (s && was.Add(e)) { stunStarts[e] = (stunStarts.TryGetValue(e, out int k) ? k : 0) + 1; since[e] = UnityEngine.Time.time; }
      if (!s && was.Remove(e)) longest = System.Math.Max(longest, UnityEngine.Time.time - since[e]);
      maxTaken = System.Math.Max(maxTaken, e.PaladinStunsTaken);
      var v = (UnityEngine.Vector2)kbF.GetValue(e); if (v.magnitude > 5f) { pushed++; kbMax = System.Math.Max(kbMax, v.magnitude); if (e.PaladinStunsTaken >= 2 && !s) immunePushed++; }
    } });
  int maxStarts = 0; foreach (var kv in stunStarts) maxStarts = System.Math.Max(maxStarts, kv.Value);
  sb.AppendLine("ataque 15 s: monstros atordoados=" + stunStarts.Count + " vezes por monstro no máximo=" + maxStarts + " (esperado 2) contador=" + maxTaken + " atordoamento mais longo=" + longest.ToString("0.00") + " s (esperado ~0,5) quadros empurrando=" + pushed + " força máx=" + kbMax.ToString("0.0") + " empurrados já imunes=" + immunePushed);

  // 3) Ultimate automática: sem chefe, sai só acima de 10 na tela.
  DisplaySettings.Set(DisplayOption.AutoAttack, 0f); PaladinSkyHammer.ClearAll(); d.stats.energy = 0f; yield return Wait(1f, Keep);
  DisplaySettings.Set(DisplayOption.AutoUltimate, 1f);
  int at0 = -1, maxSeen = 0; bool boss0 = false; float wait = 0f; UnityEngine.Vector2 hp = default; int near = 0;
  while (wait < 60f && at0 < 0) { wait += UnityEngine.Time.deltaTime; Resolve(); Keep();
    d.stats.energy = d.UltimateEnergyNeeded + 1f;
    var l = OnScreen(); bool b = false; foreach (var e in l) if (e.IsBoss || e.IsMiniBoss) b = true;
    yield return null;
    if (d.stats.energy <= 0.01f) { at0 = l.Count; boss0 = b; foreach (var e in l) if (UnityEngine.Vector2.Distance(e.transform.position, d.transform.position) <= 4f) near++; }
    else if (!b) maxSeen = System.Math.Max(maxSeen, l.Count);
  }
  sb.AppendLine("auto: saiu com " + at0 + " na tela (chefe=" + boss0 + ", colados no herói=" + near + ") maior contagem sem soltar=" + maxSeen + " (esperado <= 10~11) esperou " + wait.ToString("0.0") + " s");
  yield return Wait(2f, Keep);
  for (int i = 0; i < 3; i++) DisplaySettings.Set(autoOpts[i], autoSaved[i]);
  PermanentGold.UseFileForTests(null); PaladinSkyHammer.ClearAll();
  UnityEngine.Application.logMessageReceived -= onLog;
  foreach (var e in errors) sb.AppendLine("ERRO " + e);
  sb.AppendLine("erros=" + errors.Count + "\nDONE");
  System.IO.File.WriteAllText(outPath, sb.ToString());
}
var host = UnityEngine.Object.FindAnyObjectByType<GameStateManager>();
host.StartCoroutine(Run());
return "started";
