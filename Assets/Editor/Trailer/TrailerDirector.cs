#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

// Trailer (só Editor, nunca entra em build): monta cada tomada com gameplay real e grava com TrailerCapture.
// Lista de tomadas em JSON (Trailer/shots/<lista>.json) — editar o JSON não precisa recompilar.
// Cada tomada = uma run nova pelo menu (herói, mapa, especialização), depois: relógio da run adiantado (horda de meio
// de jogo / noite), nível e cartas dadas, Auto Play ligado, herói anda em volta da horda e não morre; espera o
// aquecimento, grava a duração pedida e volta ao menu.
// Nada fica salvo: perfil de teste (PermanentGold.UseFileForTests), Auto Play e tutorial voltam ao que eram.
// Uso (em Play, a partir do Main_Menu): TrailerDirector.Run("poc") — escreve Trailer/Recordings/<lista>-status.txt com DONE.
public static class TrailerDirector
{
    [Serializable] public class Shot
    {
        public string name;          // nome do arquivo (sem extensão)
        public string hero;          // "Barbarian", "Mage"...
        public string map;           // "Heartlands", "Ashlands", "Dreadwood"...
        public string spec;          // id da especialização (Assets/Settings/Specializations)
        public float runAt;          // segundos de run (adianta o relógio: horda mais forte); 0 = começo
        public bool night;           // pula pra logo depois do começo da 1ª noite depois de runAt
        public int level;            // nível mostrado no HUD (0 = não mexe)
        public string[] cards;       // "id" ou "id:nível"
        public string boss;          // nome do BossDefinition_<boss> (vazio = sem)
        public float bossAt = 1f;    // segundos de gravação até o boss aparecer
        public float warmup = 20f;   // segundos de jogo antes de gravar (a horda chega, as cartas aparecem); 3x acelerado
        public float duration = 8f;  // segundos gravados
        public bool still;           // herói parado (sem andar)
        public bool menu;            // grava a tela inicial (logo) em vez de uma run
    }
    [Serializable] class ShotList { public Shot[] shots; }

    public const string Root = "Trailer";
    static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static string Run(string list)
    {
        if (!Application.isPlaying) return "precisa estar em Play (Main_Menu)";
        string path = Path.Combine(Root, "shots", list + ".json");
        if (!File.Exists(path)) return "lista não existe: " + path;
        var shots = JsonUtility.FromJson<ShotList>(File.ReadAllText(path)).shots;
        var host = new GameObject("[TrailerHost]");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<UnityEngine.UI.LayoutElement>().StartCoroutine(RunAll(list, shots));
        return "started";
    }

    static IEnumerator RunAll(string list, Shot[] shots)
    {
        string outDir = Path.Combine(Root, "Recordings");
        Directory.CreateDirectory(outDir);
        string status = Path.Combine(outDir, list + "-status.txt");
        var log = new StringBuilder();
        var errors = new List<string>();
        Application.LogCallback onLog = (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) errors.Add(m.Split('\n')[0]); };
        Application.logMessageReceived += onLog;

        PermanentGold.UseFileForTests("Temp/trailer-profile.json");
        bool tutorialWas = TutorialPrefs.Enabled;
        TutorialPrefs.Enabled = false;
        var autoOpts = new[] { DisplayOption.AutoAttack, DisplayOption.AutoUltimate, DisplayOption.AutoShift };
        var autoWas = new float[3];
        for (int i = 0; i < 3; i++) { autoWas[i] = DisplaySettings.Get(autoOpts[i]); DisplaySettings.Set(autoOpts[i], 1f); }

        foreach (var shot in shots)
        {
            string file = Path.GetFullPath(Path.Combine(outDir, shot.name));
            var steps = new StringBuilder();
            IEnumerator e = OneShot(shot, file, steps);
            while (true)
            {
                bool next;
                try { next = e.MoveNext(); }
                catch (Exception ex) { steps.Append(" EXCEÇÃO: " + ex.Message); TrailerCapture.Stop(); break; }
                if (!next) break;
                yield return e.Current;
            }
            log.AppendLine(shot.name + ":" + steps);
            File.WriteAllText(status, log.ToString());
            Time.timeScale = 1f;
            RunExit.ToMainMenu();
            yield return new WaitForSecondsRealtime(4f);
        }

        for (int i = 0; i < 3; i++) DisplaySettings.Set(autoOpts[i], autoWas[i]);
        TutorialPrefs.Enabled = tutorialWas;
        PermanentGold.UseFileForTests(null);
        Application.logMessageReceived -= onLog;
        log.AppendLine("erros=" + errors.Count + (errors.Count > 0 ? " | " + string.Join(" | ", errors.GetRange(0, Math.Min(8, errors.Count))) : ""));
        log.AppendLine("DONE");
        File.WriteAllText(status, log.ToString());
    }

    static IEnumerator OneShot(Shot s, string file, StringBuilder steps)
    {
        var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
        for (float w = 0; menu == null && w < 30f; w += Time.unscaledDeltaTime) { yield return null; menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>(); }
        if (menu == null) { steps.Append(" sem menu"); yield break; }
        yield return new WaitForSecondsRealtime(1f);
        if (s.menu)
        {
            TrailerCapture.Start(file);
            for (int f = 0; f < Mathf.RoundToInt(s.duration * 60f); f++) yield return null;
            TrailerCapture.Stop();
            steps.Append(" menu ok " + file + ".mp4");
            yield break;
        }
        menu.StartRun(s.hero, s.map);
        for (float w = 0; w < 120f; w += Time.unscaledDeltaTime)
        {
            Resolve(s.spec);
            if (HeroController.Instance != null && GameplayGate.IsActive && HeroCards.RunOpeningDone) break;
            yield return null;
        }
        var hero = HeroController.Instance;
        if (hero == null || !GameplayGate.IsActive) { steps.Append(" run não começou"); yield break; }
        steps.Append(" spec=" + (hero.AppliedSpecialization != null ? hero.AppliedSpecialization.id : "-"));

        // Relógio, nível e cartas.
        var timer = DayTimer.Instance;
        float at = s.runAt;
        if (s.night && timer != null && timer.Schedule != null)
        {
            float t = at; while (t < 1500f && !timer.Schedule.IsNight(t)) t += 1f;
            while (t < 1500f && timer.Schedule.IsNight(t - 1f)) t += 1f; // garante pegar a virada (dia → noite)
            at = Mathf.Max(0f, t - 2f);
        }
        if (at > 0f && timer != null) typeof(DayTimer).GetProperty("RunElapsed").SetValue(timer, at);
        if (s.level > 0 && MainMenuUI.CurrentRun != null) MainMenuUI.CurrentRun.level = s.level;
        var catalog = CardCatalog.Load();
        if (s.cards != null)
            foreach (var entry in s.cards)
            {
                var parts = entry.Split(':');
                int lv = parts.Length > 1 ? int.Parse(parts[1]) : 1;
                CardDefinition card = null;
                foreach (var c in catalog.cards) if (c != null && c.id == parts[0]) { card = c; break; }
                if (card == null) { steps.Append(" carta?" + parts[0]); continue; }
                for (int i = 0; i < lv; i++) HeroCards.Instance.Grant(card);
            }
        steps.Append($" relógio={at:0}s nível={(MainMenuUI.CurrentRun != null ? MainMenuUI.CurrentRun.level : 0)}");

        // Aquecimento (tempo de jogo), depois grava.
        // Aquecimento acelerado (3x) até faltarem 2 s; os 2 últimos em velocidade normal (efeitos assentam).
        var mover = new Mover();
        for (float t = 0; t < s.warmup; t += Time.deltaTime)
        {
            if (TimeManager.Instance == null || Time.timeScale > 0f) Time.timeScale = t < s.warmup - 2f ? 3f : 1f;
            Tick(hero, mover, s); yield return null;
        }
        Time.timeScale = 1f;
        TrailerCapture.Start(file);
        steps.Append(" gravando");
        bool bossDone = string.IsNullOrEmpty(s.boss);
        int frames = Mathf.RoundToInt(s.duration * 60f);
        for (int f = 0; f < frames; f++)
        {
            if (!bossDone && f >= s.bossAt * 60f)
            {
                bossDone = true;
                var def = UnityEditor.AssetDatabase.LoadAssetAtPath<BossDefinitionSO>("Assets/Settings/BossDefinitions/BossDefinition_" + s.boss + ".asset");
                var b = def != null && WorldBossSpawnManager.Instance != null ? WorldBossSpawnManager.Instance.SpawnExtraBoss(def) : null;
                steps.Append(" boss=" + (b != null ? b.name : "falhou"));
            }
            Tick(hero, mover, s);
            yield return null;
        }
        TrailerCapture.Stop();
        steps.Append(" ok " + file + ".mp4");
    }

    // Telas de escolha que aparecerem: especialização pelo id, cartas = a 1ª.
    static void Resolve(string specId)
    {
        var dir = TutorialDirector.Instance;
        if (dir != null && dir.IsOpen) dir.CloseNow();
        if (TutorGate.HoldsCards) TutorGate.Release();
        var spec = UnityEngine.Object.FindAnyObjectByType<SpecializationScreenUI>();
        if (spec != null && spec.IsVisible)
        {
            int slot = 0;
            if (typeof(SpecializationScreenUI).GetField("options", F)?.GetValue(spec) is List<SpecializationDefinition> opts)
                for (int i = 0; i < opts.Count; i++) if (opts[i] != null && opts[i].id == specId) slot = i;
            spec.PressSlot(slot);
        }
        var cs = CardScreenUI.Find();
        if (cs != null && cs.IsVisible)
        {
            if (cs.IsConfirming) typeof(CardScreenUI).GetMethod("ConfirmChoice", F).Invoke(cs, null);
            else cs.PressSlot(0);
        }
    }

    static void Tick(HeroController hero, Mover mover, Shot s)
    {
        Resolve(s.spec);
        if (hero == null) return;
        if (hero.stats.health < hero.EffectiveMaxHealth * 0.6f) hero.stats.health = hero.EffectiveMaxHealth; // gravação, não teste
        if (GameplayGate.IsActive) mover.Apply(hero, s.still);
    }

    // Anda em volta da horda (circula a ~3,5 do centro do grupo próximo, foge se encostar, contorna parede).
    class Mover
    {
        static readonly FieldInfo moveField = typeof(HeroController).GetField("moveInput", F);
        static readonly int solid = LayerMask.GetMask("Collision");
        float nextScan, nextFlip; float sign = 1f; Vector2 centroid; int count; float nearest; Vector2 last = Vector2.right;

        public void Apply(HeroController h, bool still)
        {
            if (moveField == null) return;
            if (still) { moveField.SetValue(h, Vector2.zero); return; }
            var hp = (Vector2)h.transform.position;
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.15f; centroid = Vector2.zero; count = 0; nearest = 999f;
                foreach (var e in UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                {
                    if (e == null || e.IsDead) continue;
                    var ep = (Vector2)e.transform.position; float d = (ep - hp).magnitude;
                    if (d < 8f) { centroid += ep; count++; if (d < nearest) nearest = d; }
                }
                if (count > 0) centroid /= count;
            }
            if (Time.time >= nextFlip) { nextFlip = Time.time + 5f; if (UnityEngine.Random.value < 0.3f) sign = -sign; }
            Vector2 dir;
            if (count == 0) dir = last;
            else
            {
                var away = hp - centroid; if (away.sqrMagnitude < 0.001f) away = Vector2.up; away.Normalize();
                var tangent = new Vector2(-away.y, away.x) * sign;
                float dist = (hp - centroid).magnitude;
                float radial = nearest < 1.6f ? 0.9f : dist < 3f ? 0.4f : dist > 4.5f ? -0.5f : 0f;
                dir = (tangent * 0.8f + away * radial).normalized;
            }
            for (int k = 0; k < 12; k++)
            {
                float ang = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 30f * Mathf.Deg2Rad;
                var r = new Vector2(dir.x * Mathf.Cos(ang) - dir.y * Mathf.Sin(ang), dir.x * Mathf.Sin(ang) + dir.y * Mathf.Cos(ang));
                if (Physics2D.OverlapCircle(hp + r, 0.35f, solid) == null) { dir = r; break; }
            }
            last = dir;
            moveField.SetValue(h, dir);
        }
    }
}
#endif
