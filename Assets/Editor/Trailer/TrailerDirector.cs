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
        public bool bossNear;        // boss nasce a 8 do herói (debugFixedSpawn do Editor) em vez de longe/fora da tela
        public float warmup = 20f;   // segundos de jogo antes de gravar (a horda chega, as cartas aparecem); 3x acelerado
        public float duration = 8f;  // segundos gravados
        public bool still;           // herói parado (sem andar)
        public bool menu;            // grava a tela inicial (logo) em vez de uma run: sem botões/toggles/ouro + PNG
        public bool maxUpgrades;     // todas as cartas de upgrade do herói (que a especialização aceita) no nível máximo
        public float cardScreenAt = -1f; // segundos de gravação: sobe de nível e mostra a tela de cartas (-1 = não)
        public float cardHold = 2.5f;    // segundos com a tela de cartas parada antes de escolher
        public float ultAt = -1f;    // segundos de gravação: enche a Ultimate (o Auto Play solta) (-1 = não)
        public float ultEvery;       // repete a cada N s (0 = uma vez)
        public float cloneAt = -1f;  // segundos de gravação: o clone da carta Clone nasce na hora (-1 = espera normal)
        public bool shopMax;         // loja permanente cheia (só no perfil de teste; Maldição fica 0)
    }
    [Serializable] class ShotList { public string lang = "en"; public Shot[] shots; }
    [Serializable] class Saved { public bool tutorial; public float[] auto; public float[] volume; }

    // O que a gravação muda e precisa voltar. Guardado em arquivo: se a gravação for cortada no meio (Play parado),
    // TrailerRestore devolve ao sair do Play.
    public const string RestoreFile = "Temp/trailer-restore.json";
    static readonly DisplayOption[] AutoOpts = { DisplayOption.AutoAttack, DisplayOption.AutoUltimate, DisplayOption.AutoShift };

    public static void RestoreIfPending()
    {
        PermanentGold.UseFileForTests(null);
        if (!File.Exists(RestoreFile)) return;
        var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(RestoreFile));
        TutorialPrefs.Enabled = saved.tutorial;
        for (int i = 0; i < AutoOpts.Length && i < saved.auto.Length; i++) DisplaySettings.Set(AutoOpts[i], saved.auto[i]);
        if (saved.volume != null)
            for (int i = 0; i < saved.volume.Length; i++) AudioVolumeSettings.Set((VolumeChannel)i, saved.volume[i]);
        File.Delete(RestoreFile);
        Debug.Log("[Trailer] opções devolvidas (tutorial=" + saved.tutorial + ").");
    }

    public const string Root = "Trailer";
    static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static string Run(string list)
    {
        if (!Application.isPlaying) return "precisa estar em Play (Main_Menu)";
        string path = Path.Combine(Root, "shots", list + ".json");
        if (!File.Exists(path)) return "lista não existe: " + path;
        var listData = JsonUtility.FromJson<ShotList>(File.ReadAllText(path));
        var shots = listData.shots;
        var host = new GameObject("[TrailerHost]");
        UnityEngine.Object.DontDestroyOnLoad(host);
        host.AddComponent<UnityEngine.UI.LayoutElement>().StartCoroutine(RunAll(list, shots, listData.lang));
        return "started";
    }

    static IEnumerator RunAll(string list, Shot[] shots, string lang)
    {
        string outDir = Path.Combine(Root, "Recordings");
        Directory.CreateDirectory(outDir);
        string status = Path.Combine(outDir, list + "-status.txt");
        var log = new StringBuilder();
        var errors = new List<string>();
        Application.LogCallback onLog = (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) errors.Add(m.Split('\n')[0]); };
        Application.logMessageReceived += onLog;

        if (!File.Exists(RestoreFile)) // arquivo antigo = gravação anterior cortada: os valores dele são os verdadeiros
        {
            var saved = new Saved { tutorial = TutorialPrefs.Enabled, auto = new float[AutoOpts.Length] };
            for (int i = 0; i < AutoOpts.Length; i++) saved.auto[i] = DisplaySettings.Get(AutoOpts[i]);
            saved.volume = new float[3];
            for (int i = 0; i < 3; i++) saved.volume[i] = AudioVolumeSettings.Get((VolumeChannel)i);
            File.WriteAllText(RestoreFile, JsonUtility.ToJson(saved));
        }
        PermanentGold.UseFileForTests("Temp/trailer-profile.json");
        TutorialPrefs.Enabled = false;
        for (int i = 0; i < AutoOpts.Length; i++) DisplaySettings.Set(AutoOpts[i], 1f);
        // Só efeitos: sem a música do jogo (a do trailer entra na montagem), ataques e master em 100%.
        AudioVolumeSettings.Set(VolumeChannel.Master, 1f);
        AudioVolumeSettings.Set(VolumeChannel.Music, 0f);
        AudioVolumeSettings.Set(VolumeChannel.Sfx, 1f);
        // Idioma só nesta sessão de Play (não grava a preferência do jogador).
        var localeWas = UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;
        var locale = string.IsNullOrEmpty(lang) ? null : UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.GetLocale(lang);
        if (locale != null) UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = locale;
        yield return new WaitForSecondsRealtime(1f);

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

        if (localeWas != null) UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = localeWas;
        RestoreIfPending();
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
        SetShop(s.shopMax); // perfil de teste: cheia ou zerada (cada tomada igual, não importa a anterior)
        if (s.menu)
        {
            // Só o logo + cenário: some com botões, toggles e o contador de ouro (só nesta cena carregada; nada é salvo).
            foreach (var sel in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Selectable>(FindObjectsSortMode.None))
                if (sel != null) sel.gameObject.SetActive(false);
            foreach (var t in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (t != null && t.name.IndexOf("Gold", StringComparison.OrdinalIgnoreCase) >= 0) t.gameObject.SetActive(false);
            TrailerCapture.Start(file);
            int total = Mathf.RoundToInt(s.duration * 60f);
            for (int f = 0; f < total; f++)
            {
                if (f == total / 2) ScreenCapture.CaptureScreenshot(file + ".png");
                yield return null;
            }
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
        if (at > 0f && timer != null)
        {
            typeof(DayTimer).GetProperty("RunElapsed").SetValue(timer, at);
            // Bosses que já deviam ter nascido contam como enfrentados (senão nascem todos juntos ao adiantar o
            // relógio). O próximo do cronograma nasce sozinho na hora dele (ex.: Divine God aos 25:00).
            var slots = typeof(WorldBossSpawnManager).GetField("spawnedSlots", F);
            if (slots != null && WorldBossSpawnManager.Instance != null && timer.Schedule != null)
                slots.SetValue(WorldBossSpawnManager.Instance, timer.Schedule.SlotsDueBy(at));
        }
        if (s.level > 0 && MainMenuUI.CurrentRun != null) MainMenuUI.CurrentRun.level = s.level;
        var catalog = CardCatalog.Load();
        if (s.cards != null)
            foreach (var entry in s.cards)
            {
                var parts = entry.Split(':');
                var card = FindCard(catalog, parts[0]);
                if (card == null) { steps.Append(" carta?" + parts[0]); continue; }
                int lv = parts.Length < 2 ? 1 : parts[1] == "max" ? card.maxLevel : int.Parse(parts[1]);
                for (int i = 0; i < lv; i++) HeroCards.Instance.Grant(card);
            }
        if (s.maxUpgrades)
        {
            int n = 0; string heroId = hero.GetType().Name;
            for (int pass = 0; pass < 2; pass++) // 2 passadas: carta que pede outra carta entra na 2ª
                foreach (var c in catalog.cards)
                {
                    if (c == null || c.kind != CardKind.Upgrade || c.heroId != heroId) continue;
                    if (!CardRules.TagsAllow(c.requiredTags, c.excludedTags, RunSpecialization.Tags)) continue;
                    if (!string.IsNullOrEmpty(c.requiresCardId))
                    {
                        var req = FindCard(catalog, c.requiresCardId);
                        if (req == null || HeroCards.Instance.LevelOf(req) < c.requiresCardLevel) continue;
                    }
                    while (HeroCards.Instance.LevelOf(c) < c.maxLevel) { HeroCards.Instance.Grant(c); if (pass == 0) n++; }
                }
            steps.Append(" upgrades=" + n);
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
        int cardFrame = s.cardScreenAt >= 0f ? Mathf.RoundToInt(s.cardScreenAt * 60f) : -1;
        int releaseFrame = cardFrame + Mathf.RoundToInt(s.cardHold * 60f);
        for (int f = 0; f < frames; f++)
        {
            if (f == cardFrame && HeroLevel.Instance != null)
            {
                holdCards = true;
                GameEvents.XpCollected((int)Math.Min(int.MaxValue, HeroLevel.Instance.XpToNext));
                steps.Append(" cartas");
            }
            if (f == releaseFrame) holdCards = false;
            if (s.ultAt >= 0f && f >= s.ultAt * 60f)
            {
                int since = f - Mathf.RoundToInt(s.ultAt * 60f);
                int every = Mathf.RoundToInt(s.ultEvery * 60f);
                if (since == 0 || (every > 0 && since % every == 0)) hero.AddUltimateEnergyPercent(100f);
            }
            if (s.cloneAt >= 0f && f == Mathf.RoundToInt(s.cloneAt * 60f))
            {
                // Clone: força a espera da carta a vencer (cloneTimer = 999) — nasce no próximo Update do CompanionSummoner.
                var summoner = hero.GetComponent<CompanionSummoner>();
                var cloneTimerField = typeof(CompanionSummoner).GetField("cloneTimer", F);
                if (summoner != null && cloneTimerField != null) { cloneTimerField.SetValue(summoner, 999f); steps.Append(" clone"); }
                else steps.Append(" clone=falhou");
            }
            if (!bossDone && f >= s.bossAt * 60f)
            {
                bossDone = true;
                var def = UnityEditor.AssetDatabase.LoadAssetAtPath<BossDefinitionSO>("Assets/Settings/BossDefinitions/BossDefinition_" + s.boss + ".asset");
                var mgr = WorldBossSpawnManager.Instance;
                var near = mgr != null ? typeof(WorldBossSpawnManager).GetField("debugFixedSpawn", F) : null;
                bool nearWas = near != null && (bool)near.GetValue(mgr);
                if (near != null && s.bossNear) near.SetValue(mgr, true);
                var b = def != null && mgr != null ? mgr.SpawnExtraBoss(def) : null;
                if (near != null) near.SetValue(mgr, nearWas);
                steps.Append(" boss=" + (b != null ? b.name : "falhou"));
            }
            Tick(hero, mover, s);
            yield return null;
        }
        TrailerCapture.Stop();
        holdCards = false;
        steps.Append(" ok " + file + ".mp4");
    }

    static CardDefinition FindCard(CardCatalog catalog, string id)
    {
        foreach (var c in catalog.cards) if (c != null && c.id == id) return c;
        return null;
    }

    static void SetShop(bool full)
    {
        foreach (var d in PermanentUpgradeCatalog.Load().Shop)
        {
            if (d == null) continue;
            var lv = PermanentGold.GetOrAddLevel(d.id);
            lv.disabled = false;
            lv.level = full && d.stat != PermanentStat.Curse ? d.maxLevel : 0;
        }
    }

    // Telas de escolha que aparecerem: especialização pelo id, cartas = a 1ª.
    static bool holdCards;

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
        if (cs != null && cs.IsVisible && !holdCards)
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
