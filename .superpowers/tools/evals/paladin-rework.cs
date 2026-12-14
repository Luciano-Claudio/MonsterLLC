// Rework do Paladin (2026-12-14): Task 5 — pelo Main_Menu, Heartlands: Aegis (cargas de escudo pelo Shift/Ultimate,
// sem bolha por tempo) e Judgment (Martelo do Céu solto pelo clone, puxão da tela, impacto que fere e atordoa).
// Molde: cleric-rework.cs.
if (!UnityEngine.Application.isPlaying) return "compiled";
var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var SF = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
string outPath = "Temp/paladin-rework.txt";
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
  PermanentGold.UseFileForTests("Temp/paladin-rework-profile.json");
  for (int i = 0; i < 3; i++) autoSaved[i] = DisplaySettings.Get(autoOpts[i]);
  UnityEngine.Sprite ultIcon = null; bool iconSeen = false;
  System.Action<int, UnityEngine.Sprite> onIcon = (s, sp) => { if (s == 2) { ultIcon = sp; iconSeen = true; } };
  GameEvents.OnActionIconOverrideChanged += onIcon;
  foreach (int s in new[] { 0, 1 }) {
    offered.Clear(); int err0 = errors.Count; iconSeen = false; ultIcon = null;
    foreach (var o in autoOpts) DisplaySettings.Set(o, 0f);
    yield return StartAs("Paladin", "Heartlands", s);
    var d = (Paladin)HeroController.Instance;
    string specId = d.AppliedSpecialization != null ? d.AppliedSpecialization.id : "?";
    sb.AppendLine("== slot " + s + " spec=" + specId + " aegis=" + d.IsAegis);
    bool holdHp = true;
    void Keep() { if (holdHp && d != null && d.stats.health < d.EffectiveMaxHealth * 0.6f) d.stats.health = d.EffectiveMaxHealth * 0.6f; Tank(); }
    yield return Wait(3f, Keep);
    sb.AppendLine("  monstros=" + Enemies().Length + " na tela=" + OnScreen().Count + " ícone da ult no HUD=" + (iconSeen ? (ultIcon != null ? ultIcon.name : "padrão") : "nenhum evento"));

    if (d.IsAegis) {
      // ---------- 1) Sem bolha por tempo ----------
      sb.AppendLine("  início: escudo=" + d.ShieldHealth.ToString("0") + " (esperado 0)");
      Calm(); yield return Wait(35f, () => { Keep(); Calm(); });
      sb.AppendLine("  depois de 35 s sem Shift/Ultimate: escudo=" + d.ShieldHealth.ToString("0") + " (esperado 0)");
      // ---------- 2) Shift = +1 carga ----------
      holdHp = false; d.stats.health = d.EffectiveMaxHealth; float hp = d.stats.health;
      resetShiftM.Invoke(d, null); d.TryUseSecondaryAbility(); bool sh = true;
      float jumpS = 0f, lastS = d.ShieldHealth, hpAtJump = 0f;
      yield return Wait(0.6f, () => { Tank(); Calm(); float now = d.ShieldHealth; if (now - lastS > jumpS) { jumpS = now - lastS; hpAtJump = d.stats.health; } lastS = now; });
      float one = d.ShieldHealth;
      sb.AppendLine("  Shift: carga somou " + jumpS.ToString("0") + " no quadro (vida " + hpAtJump.ToString("0") + " → 1/4 = " + (hpAtJump / 4f).ToString("0") + ")");
      sb.AppendLine("  Shift (usou=" + sh + "): escudo=" + one.ToString("0") + " vida=" + hp.ToString("0") + " razão=" + (one / hp).ToString("0.00") + " (esperado ≈0.25)");
      // ---------- 3) Ultimate = +2 cargas, espadas saem ----------
      yield return Wait(1.5f, () => { Tank(); Calm(); });
      d.stats.energy = d.UltimateEnergyNeeded + 1f; d.TryUseUltimate(); bool u = true;
      bool bladesOn = false; var bl = (PaladinOrbitingBlades)bladesF.GetValue(d);
      float jumpU = 0f, lastU = d.ShieldHealth, hpAtU = 0f;
      yield return Wait(2f, () => { Tank(); Calm(); if (bl != null && stateF.GetValue(bl).ToString() != "Inactive") bladesOn = true; float now = d.ShieldHealth; if (now - lastU > jumpU) { jumpU = now - lastU; hpAtU = d.stats.health; } lastU = now; });
      sb.AppendLine("  Ultimate: cargas somaram " + jumpU.ToString("0") + " no quadro (vida " + hpAtU.ToString("0") + " → 2 × 1/4 = " + (hpAtU / 2f).ToString("0") + ")");
      float three = d.ShieldHealth;
      sb.AppendLine("  Ultimate (usou=" + u + "): escudo=" + three.ToString("0") + " razão vs 1 carga=" + (one > 0 ? three / one : 0f).ToString("0.00") + " (esperado ≈3, teto vida máx " + d.EffectiveMaxHealth.ToString("0") + ") espadas=" + bladesOn + " martelos=" + PaladinSkyHammer.Active.Count + " (esperado 0)");
      // ---------- 4) Troca para Judgment ----------
      RunSpecialization.Choose(SpecAsset("paladin_judgment")); yield return Wait(0.3f, Keep);
      sb.AppendLine("  troca Aegis→Judgment: escudo=" + d.ShieldHealth.ToString("0") + " (esperado 0) ícone ult=" + (ultIcon != null ? ultIcon.name : "padrão"));
      RunSpecialization.Choose(SpecAsset("paladin_divine_aegis")); yield return Wait(0.3f, Keep);
      sb.AppendLine("  volta ao Aegis: ícone ult=" + (ultIcon != null ? ultIcon.name : "padrão") + " (esperado padrão)");
      holdHp = true;
    } else {
      // ---------- 1) Shift não dá escudo ----------
      resetShiftM.Invoke(d, null); d.TryUseSecondaryAbility();
      yield return Wait(1f, Keep);
      sb.AppendLine("  Shift no Judgment: escudo=" + d.ShieldHealth.ToString("0") + " (esperado 0)");
      yield return Wait(4f, Keep);
      // ---------- 2) Ultimate: clone ao lado, martelo cai, puxa, fere, atordoa ----------
      Calm();
      var scr = OnScreen(); var hpBefore = new System.Collections.Generic.Dictionary<EnemyController, float>(); foreach (var e in scr) hpBefore[e] = e.stats.health;
      d.stats.energy = d.UltimateEnergyNeeded + 1f; d.TryUseUltimate(); bool u = true;
      PetController clone = null; PaladinSkyHammer hammer = null; UnityEngine.Vector2 center = default; float cloneDist = -1f;
      float distStart = -1f, distEnd = -1f; int stunnedMax = 0; float clock = 0f, dropAt = -1f;
      float AvgDist(UnityEngine.Vector2 c) { float sum = 0f; int n = 0; foreach (var kv in hpBefore) if (kv.Key != null && !kv.Key.IsDead) { sum += UnityEngine.Vector2.Distance(kv.Key.transform.position, c); n++; } return n > 0 ? sum / n : -1f; }
      yield return Wait(4f, () => {
        Calm(); foreach (var e in Enemies()) if (!HealthSystem.IsDead(e.stats.health) && e.stats.health < 1000f) e.stats.health = 1000f;
        clock += UnityEngine.Time.deltaTime;
        if (clone == null) foreach (var p in Pets()) if (p != null && p.IsUltimateClone) { clone = p; cloneDist = UnityEngine.Vector2.Distance(p.transform.position, d.transform.position); }
        if (hammer == null && PaladinSkyHammer.Active.Count > 0) { hammer = PaladinSkyHammer.Active[0]; center = hammer.transform.position; dropAt = clock; distStart = AvgDist(center); }
        if (hammer != null && dropAt >= 0f && distEnd < 0f && clock > dropAt + 0.9f) distEnd = AvgDist(center);
        int st = 0; foreach (var kv in hpBefore) if (Stunned(kv.Key)) st++; stunnedMax = System.Math.Max(stunnedMax, st);
      });
      int hurt = 0; foreach (var kv in hpBefore) if (kv.Key != null && (kv.Key.IsDead || kv.Key.stats.health < kv.Value)) hurt++;
      sb.AppendLine("  Ultimate (usou=" + u + "): clone=" + (clone != null) + " distância do herói=" + cloneDist.ToString("0.0") + " (esperado < 3) martelo=" + (hammer != null ? "sim em " + center : "NÃO"));
      sb.AppendLine("  puxão: distância média ao centro " + distStart.ToString("0.0") + " → " + distEnd.ToString("0.0") + " (esperado cair) feridos=" + hurt + "/" + hpBefore.Count + " atordoados no máximo=" + stunnedMax + " martelos vivos agora=" + PaladinSkyHammer.Active.Count + " (esperado 0)");
      // ---------- 3) Troca de spec no meio da queda ----------
      yield return Wait(2f, Keep);
      d.stats.energy = d.UltimateEnergyNeeded + 1f; d.TryUseUltimate();
      float wt = 0f; while (wt < 2f && PaladinSkyHammer.Active.Count == 0) { wt += UnityEngine.Time.deltaTime; Keep(); yield return null; }
      int h0 = PaladinSkyHammer.Active.Count;
      RunSpecialization.Choose(SpecAsset("paladin_divine_aegis")); yield return Wait(0.5f, Keep);
      sb.AppendLine("  troca Judgment→Aegis com " + h0 + " martelo(s) caindo: martelos=" + PaladinSkyHammer.Active.Count + " (esperado 0) ícone ult=" + (ultIcon != null ? ultIcon.name : "padrão"));
      RunSpecialization.Choose(SpecAsset("paladin_judgment")); yield return Wait(0.5f, Keep);
    }

    var tags = d.AppliedSpecialization != null ? d.AppliedSpecialization.tags : (SpecTag)0;
    var wrong = new System.Collections.Generic.List<string>();
    foreach (var c in offered) if (!CardRules.TagsAllow(c.requiredTags, c.excludedTags, tags)) wrong.Add(c.id);
    sb.AppendLine("  cartas oferecidas=" + offered.Count + " fora da spec=[" + string.Join(",", wrong) + "] erros/avisos=" + (errors.Count - err0));
    yield return Back();
  }
  GameEvents.OnActionIconOverrideChanged -= onIcon;
  for (int i = 0; i < 3; i++) DisplaySettings.Set(autoOpts[i], autoSaved[i]);
  PermanentGold.UseFileForTests(null);
  PaladinSkyHammer.ClearAll();
  UnityEngine.Application.logMessageReceived -= onLog;
  foreach (var e in errors) sb.AppendLine("ERRO " + e);
  sb.AppendLine("DONE");
  System.IO.File.WriteAllText(outPath, sb.ToString());
}
var host = UnityEngine.Object.FindAnyObjectByType<GameStateManager>();
host.StartCoroutine(Run());
return "started";
