using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The Void (entrega 3 dos mapas-desafio): eventos aleatórios entre os bosses (VoidEventRules.NextEventSecond, pelo
// relógio da run — DayTimer.RunElapsed —, nunca junto do relógio do boss). Nos 5 s
// finais, o texto "The_Void_Timer_Event" (criado pelo usuário na UI da _TestScene, achado pelo nome — a cena não é
// tocada) conta 5, 4, 3, 2, 1 com o tique do relógio do boss (BossCountdown: mesma fonte de loop e música abaixando)
// e depois mostra o nome do evento por VoidEventRules.NameSeconds s. Criado por código no começo da run, só quando
// o mapa tem `randomEvents`.
public class VoidEventDirector : MonoBehaviour
{
    public const string TimerTextName = "The_Void_Timer_Event";
    public const string DurationTextName = "The_Void_Timer_Event_Duration"; // duração do evento (usuário, 2026-12-09)

    private const int FeastMeats = 5;
    private const float FeastRadius = 2f;
    private const int PromotionCount = 3;
    private const int TeleportTriesPerRing = 6;
    private const float RegenPerSecond = 0.02f;
    private const float ShrinkScale = 0.5f, GiantScale = 1.5f, SizeRescanEvery = 0.5f;
    private const float ClearReturnMin = 14f, ClearReturnMax = 20f;

    // Encolher/Gigantes: escala original de cada monstro tocado (nunca acumula) e se a vida está pela metade.
    private class Sized { public Vector3 scale; public bool halved; }
    private readonly Dictionary<EnemyController, Sized> sized = new();
    private float sizeRescan;

    // Limpeza: desativados (continuam contando como vivos — nada nasce no lugar) e voltam um a um.
    private readonly List<EnemyController> cleared = new();
    private float clearTimer, clearStep;

    // Boss duplo: o 1º agora, o 2º VoidEventRules.DurationOf(DoubleBoss) s depois (tenta de novo sem posição).
    private BossDefinitionSO pendingBoss, secondBoss;
    private float secondBossIn;

    private float nextEvent, nameRemaining, regenTimer;
    private VoidEvent? last;
    private TMP_Text text, durationText;
    private float durationRemaining;
    private bool ticking;

    public static VoidEventDirector Instance { get; private set; }

    // Tutor: a contagem 5..1 de um evento começou.
    public static event System.Action CountdownStarted;

    // Domain reload OFF: tira antes de pôr (mesmo padrão do SkyCardDropper/MapRevealUI).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        Instance = null;
        GameEvents.OnDayStart -= HandleRunStart;
        GameEvents.OnDayStart += HandleRunStart;
    }

    private static void HandleRunStart()
    {
        var existing = FindAnyObjectByType<VoidEventDirector>();
        if (!MapRun.Modifiers.randomEvents)
        {
            if (existing != null) Destroy(existing.gameObject);
            // O texto do usuário fica ativo na cena (com "100" de exemplo): fora do The Void ele nunca aparece.
            var timerText = FindText(TimerTextName);
            if (timerText != null) timerText.gameObject.SetActive(false);
            var durationLabel = FindText(DurationTextName);
            if (durationLabel != null) durationLabel.gameObject.SetActive(false);
            return;
        }
        if (existing != null) { existing.ResetClock(); return; }
        new GameObject("VoidEventDirector").AddComponent<VoidEventDirector>();
    }

    private void Awake()
    {
        Instance = this;
        text = FindText(TimerTextName);
        durationText = FindText(DurationTextName);
        ResetClock();
    }

    private void OnDestroy()
    {
        BossCountdown.Set(this, false);
        if (Instance == this) Instance = null;
    }

    private void ResetClock()
    {
        nextEvent = NextFrom(0f); nameRemaining = 0f; last = null; durationRemaining = 0f;
        SetTicking(false);
        ShowText(null);
        ShowDuration(null);
    }

    private static TMP_Text FindText(string name)
    {
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == name) return t;
        return null;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) { SetTicking(false); return; } // pausado: o tique não pode ficar preso
        float dt = Time.deltaTime;
        VoidEventState.Tick(dt);
        TickRegen(dt);
        TickSize(dt);
        TickClear(dt);
        TickDoubleBoss(dt);

        if (durationRemaining > 0f)
        {
            durationRemaining -= dt;
            ShowDuration(VoidEventRules.DurationLabel(durationRemaining));
        }

        if (nameRemaining > 0f)
        {
            nameRemaining -= dt;
            if (nameRemaining <= 0f) ShowText(null);
        }

        var timer = DayTimer.Instance;
        if (timer == null) return;
        float now = timer.RunElapsed;
        float toEvent = nextEvent - now;
        int number = VoidEventRules.CountdownNumber(toEvent);
        if (number > 0)
        {
            if (!ticking) CountdownStarted?.Invoke();
            SetTicking(true);
            ShowText(number.ToString());
            return;
        }
        if (toEvent > 0f) return;

        nextEvent = NextFrom(now);
        SetTicking(false);
        var bosses = WorldBossSpawnManager.Instance;
        bool bossAlive = (bosses != null && bosses.AnyBossAlive(false)) || pendingBoss != null || secondBoss != null;
        var e = VoidEventRules.Pick(last, Random.value, Random.value, bossAlive);
        last = e;
        Sfx.Play(VoidEventRules.KindOf(e) switch // anúncio pelo tipo; o som próprio do evento (se houver) toca junto
        {
            VoidEventKind.Good => SoundId.VoidEventGood,
            VoidEventKind.Bad => SoundId.VoidEventBad,
            _ => SoundId.VoidEventWild,
        });
        string name = Run(e);
        ShowText(name);
        nameRemaining = VoidEventRules.NameSeconds;
    }

    private static float NextFrom(float now)
    {
        var s = RunSettings.Current;
        var schedule = DayTimer.Instance != null ? DayTimer.Instance.Schedule : null;
        if (s == null) return float.PositiveInfinity;
        float final = schedule != null ? schedule.FinalBossSecond : s.runSeconds;
        return VoidEventRules.NextEventSecond(now, s.firstBossSeconds, s.bossIntervalSeconds, final);
    }

    private void SetTicking(bool on)
    {
        if (ticking == on) return;
        ticking = on;
        BossCountdown.Set(this, on);
    }

    private void ShowText(string value)
    {
        if (text == null) return;
        bool show = !string.IsNullOrEmpty(value);
        if (show) text.text = value;
        if (text.gameObject.activeSelf != show) text.gameObject.SetActive(show);
    }

    private void ShowDuration(string value)
    {
        if (durationText == null) return;
        bool show = !string.IsNullOrEmpty(value);
        if (show && durationText.text != value) durationText.text = value;
        if (durationText.gameObject.activeSelf != show) durationText.gameObject.SetActive(show);
    }

    // Executa o evento e devolve o nome a mostrar (já traduzido).
    public string Run(VoidEvent e)
    {
        string name = Loc.Ui(VoidEventRules.NameOf(e));
        durationRemaining = VoidEventRules.DurationOf(e); // 0 = evento instantâneo: o texto de duração some
        ShowDuration(VoidEventRules.DurationLabel(durationRemaining));
        var hero = HeroController.Instance;
        var wpm = WorldPopulationManager.Instance;
        switch (e)
        {
            case VoidEvent.Freeze:
                Sfx.Play(SoundId.Frost);
                XpGemPool.FreezeAllEnemies(VoidEventRules.DurationOf(e));
                break;
            case VoidEvent.UltimateCharge:
                if (hero != null) hero.AddUltimateEnergyPercent(100f);
                Sfx.Play(SoundId.UltimateReady);
                break;
            case VoidEvent.Magnet:
                Sfx.Play(SoundId.StatItem);
                if (XpGemPool.Instance != null) XpGemPool.Instance.CollectAll();
                break;
            case VoidEvent.Feast:
                if (hero != null && XpGemPool.Instance != null)
                    for (int i = 0; i < FeastMeats; i++)
                    {
                        float a = i * Mathf.PI * 2f / FeastMeats;
                        XpGemPool.Instance.SpawnLoot((Vector2)hero.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * FeastRadius, LootKind.Meat, 1);
                    }
                break;
            case VoidEvent.Fury:
            case VoidEvent.FreeShift:
            case VoidEvent.DoubleGold:
            case VoidEvent.NoHeal:
            case VoidEvent.Swift:
            case VoidEvent.Regen:
                VoidEventState.Start(e, VoidEventRules.DurationOf(e));
                break;
            case VoidEvent.Shrink:
            case VoidEvent.Giants:
                VoidEventState.Start(e, VoidEventRules.DurationOf(e));
                sizeRescan = 0f;
                break;
            case VoidEvent.Clear:
                ClearScreen();
                break;
            case VoidEvent.SkyChest:
                DropChest(hero);
                break;
            case VoidEvent.DoubleBoss:
                StartDoubleBoss();
                break;
            case VoidEvent.Promotion:
                Promote(hero, wpm);
                break;
            case VoidEvent.Meteors:
                MeteorShower(hero);
                break;
            case VoidEvent.Teleport:
                Teleport(hero);
                break;
            case VoidEvent.Roulette:
                var card = HeroCards.Instance != null ? HeroCards.Instance.GrantRandomCard() : null;
                if (card != null)
                {
                    Sfx.Play(SoundId.CardPick);
                    name = string.Format(Loc.Ui(UiStrings.VoidRouletteCard), Loc.CardTitle(card));
                }
                break;
        }
        return name;
    }

    // Regeneração: monstros vivos recuperam 2% da vida máxima por segundo.
    private void TickRegen(float dt)
    {
        if (!VoidEventState.Active(VoidEvent.Regen)) { regenTimer = 0f; return; }
        regenTimer += dt;
        if (regenTimer < 1f) return;
        regenTimer -= 1f;
        foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (enemy == null || enemy.IsDead) continue;
            enemy.stats.health = Mathf.Min(enemy.stats.maxHealth, enemy.stats.health + enemy.stats.maxHealth * RegenPerSecond);
        }
    }

    // Encolher/Gigantes: comuns e mini bosses vivos (e os que nascerem durante) — bosses ficam de fora. A escala é
    // sempre original × fator dos efeitos ativos; sem efeito, tudo volta ao normal.
    private void TickSize(float dt)
    {
        bool shrink = VoidEventState.Active(VoidEvent.Shrink), giants = VoidEventState.Active(VoidEvent.Giants);
        if (!shrink && !giants)
        {
            if (sized.Count > 0) RestoreSizes();
            return;
        }
        sizeRescan -= dt;
        if (sizeRescan > 0f) return;
        sizeRescan = SizeRescanEvery;
        float factor = (shrink ? ShrinkScale : 1f) * (giants ? GiantScale : 1f);
        foreach (var enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
        {
            if (enemy == null || enemy.IsDead || enemy.IsBoss) continue;
            if (!sized.TryGetValue(enemy, out var s)) sized[enemy] = s = new Sized { scale = enemy.transform.localScale };
            enemy.transform.localScale = s.scale * factor;
            SetHalved(enemy, s, shrink);
        }
    }

    private void RestoreSizes()
    {
        foreach (var kv in sized)
        {
            if (kv.Key == null) continue;
            kv.Key.transform.localScale = kv.Value.scale;
            SetHalved(kv.Key, kv.Value, false);
        }
        sized.Clear();
    }

    private static void SetHalved(EnemyController enemy, Sized s, bool want)
    {
        if (s.halved == want || enemy.IsDead) return;
        float f = want ? ShrinkScale : 1f / ShrinkScale;
        enemy.stats.maxHealth *= f;
        enemy.stats.health = Mathf.Max(1f, enemy.stats.health * f);
        s.halved = want;
    }

    // Limpeza: os comuns visíveis somem (desativados, nunca deletados) e voltam um a um em 10 s, fora da tela.
    private void ClearScreen()
    {
        var wpm = WorldPopulationManager.Instance;
        if (wpm == null) return;
        var list = wpm.AliveCommons;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c == null || c.IsDead || c.IsBoss || c.IsMiniBoss || !c.gameObject.activeInHierarchy || !c.IsOnScreen) continue;
            c.gameObject.SetActive(false);
            cleared.Add(c);
        }
        clearTimer = 0f;
        clearStep = cleared.Count > 0 ? VoidEventRules.DurationOf(VoidEvent.Clear) / cleared.Count : 0f;
    }

    private void TickClear(float dt)
    {
        if (cleared.Count == 0) return;
        clearTimer += dt;
        var hero = HeroController.Instance;
        while (cleared.Count > 0 && clearTimer >= clearStep)
        {
            clearTimer -= clearStep;
            var c = cleared[0];
            cleared.RemoveAt(0);
            if (c == null) continue; // apagado no meio tempo (amanhecer/fim da run)
            if (hero != null && WorldSpawnUtility.TryGetSpawnPosition(hero.transform.position, ClearReturnMin, ClearReturnMax, 0f, 10,
                    out Vector3 pos, preferOutsideCameraView: true))
                c.transform.position = pos;
            c.gameObject.SetActive(true);
            c.ForceImmediateAggro();
        }
    }

    // Chuva de meteoros: 8 sombras em volta do herói; acertam monstros E o herói (MeteorRules).
    private static void MeteorShower(HeroController hero)
    {
        if (hero == null) return;
        Vector2 center = hero.transform.position;
        for (int i = 0; i < MeteorRules.ShowerCount; i++)
        {
            // Ângulos espalhados (um setor por meteoro) para não amontoar tudo de um lado.
            // O 1º cai em cima do herói: quem fica parado toma (o aviso de 1,5 s é a chance de sair).
            float angle01 = (i + Random.value) / MeteorRules.ShowerCount;
            Vector2 at = i == 0 ? center : MeteorRules.ShowerPoint(center, angle01, Random.value);
            MeteorStrike.Spawn(at, MeteorRules.ShowerWarnSeconds, hitsHero: true, itemDamage: 0f);
        }
    }

    private static void DropChest(HeroController hero)
    {
        var chests = WorldChestSpawnManager.Instance;
        if (hero == null || chests == null || chests.chestPrefab == null) return;
        if (WorldSpawnUtility.TryGetSpawnPosition(hero.transform.position, SkyCardRules.MinDropDistance, SkyCardRules.MaxDropDistance, 0f, 20, out Vector3 pos))
            SkyCard.SpawnChest(pos, chests.chestPrefab);
    }

    // Boss duplo: tier atual da mistura da run (o final, tier 10, nunca entra).
    private void StartDoubleBoss()
    {
        var settings = RunSettings.Current;
        var timer = DayTimer.Instance;
        if (settings == null || settings.bossOrder == null || timer == null || timer.Schedule == null) return;
        timer.Schedule.TierShares(timer.RunElapsed, out int tier, out _, out _);
        tier = Mathf.Clamp(tier, 1, 9);
        var tiers = new List<int>(settings.bossOrder.Count);
        foreach (var b in settings.bossOrder) tiers.Add(b != null && b.prefab != null ? b.tier : 0);
        VoidEventRules.PickDoubleBoss(tiers, tier, Random.value, Random.value, out int a, out int second);
        pendingBoss = a >= 0 ? settings.bossOrder[a] : null;
        secondBoss = second >= 0 ? settings.bossOrder[second] : null;
        secondBossIn = VoidEventRules.DurationOf(VoidEvent.DoubleBoss);
    }

    private void TickDoubleBoss(float dt)
    {
        var bosses = WorldBossSpawnManager.Instance;
        if (bosses == null) return;
        if (pendingBoss != null && bosses.SpawnExtraBoss(pendingBoss) != null) pendingBoss = null;
        if (secondBoss == null || pendingBoss != null) return;
        secondBossIn -= dt;
        if (secondBossIn <= 0f && bosses.SpawnExtraBoss(secondBoss) != null) secondBoss = null;
    }

    private static void Promote(HeroController hero, WorldPopulationManager wpm)
    {
        if (hero == null || wpm == null) return;
        Vector2 at = hero.transform.position;
        for (int n = 0; n < PromotionCount; n++)
        {
            EnemyController best = null;
            float bestSqr = float.MaxValue;
            var list = wpm.AliveCommons;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null || c.IsDead || c.IsBoss || c.IsMiniBoss || !c.gameObject.activeInHierarchy) continue;
                float d = ((Vector2)c.transform.position - at).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = c; }
            }
            if (best == null || !wpm.PromoteToMiniBoss(best)) return;
        }
    }

    private static void Teleport(HeroController hero)
    {
        if (hero == null) return;
        if (!TryTeleportTarget(hero.transform.position, out Vector2 pos)) return;
        var rb = hero.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = pos;
        hero.transform.position = pos;
        Sfx.Play(SoundId.MageTeleport);
    }

    // Destino na chunk do herói (já carregada e desenhada — o centro do streaming), do centro dela para fora
    // (VoidTeleportRules). Sem ponto válido, o teleporte não acontece (nunca leva para chunk nova).
    private static bool TryTeleportTarget(Vector2 from, out Vector2 pos)
    {
        pos = default;
        var streamer = ChunkStreamer.Instance;
        if (streamer == null || streamer.settings == null) return false;
        int size = streamer.settings.chunkSize;
        var chunk = ChunkCoord.FromWorldPosition(from, size);
        for (int step = 0; step < VoidTeleportRules.Steps; step++)
        {
            int tries = step == 0 ? 1 : TeleportTriesPerRing;
            for (int t = 0; t < tries; t++)
            {
                var candidate = VoidTeleportRules.Candidate(chunk, size, step, Random.value);
                if (!WorldSpawnUtility.TryGetWalkableNear(candidate, from, out Vector2 snapped)) continue;
                if (!VoidTeleportRules.Accept(snapped, from, chunk, size)) continue;
                pos = snapped;
                return true;
            }
        }
        return false;
    }

#if UNITY_EDITOR
    // Só para verificação no Editor (eval).
    public float DebugNextEvent => nextEvent;
#endif
}
