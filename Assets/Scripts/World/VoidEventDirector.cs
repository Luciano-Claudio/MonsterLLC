using TMPro;
using UnityEngine;

// The Void (entrega 3 dos mapas-desafio): um evento aleatório a cada VoidEventRules.Interval s de jogo ativo. Nos 5 s
// finais, o texto "The_Void_Timer_Event" (criado pelo usuário na UI da _TestScene, achado pelo nome — a cena não é
// tocada) conta 5, 4, 3, 2, 1 com o tique do relógio do boss (BossCountdown: mesma fonte de loop e música abaixando)
// e depois mostra o nome do evento por VoidEventRules.NameSeconds s. Criado por código no começo da run, só quando
// o mapa tem `randomEvents`.
public class VoidEventDirector : MonoBehaviour
{
    public const string TimerTextName = "The_Void_Timer_Event";

    private const int FeastMeats = 5;
    private const float FeastRadius = 2f;
    private const int PromotionCount = 3;
    private const float TeleportMin = 15f, TeleportMax = 30f;
    private const float RegenPerSecond = 0.02f;

    private float elapsed, nameRemaining, regenTimer;
    private VoidEvent? last;
    private TMP_Text text;
    private bool ticking;

    public static VoidEventDirector Instance { get; private set; }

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
        if (!MapRun.Modifiers.randomEvents) { if (existing != null) Destroy(existing.gameObject); return; }
        if (existing != null) { existing.ResetClock(); return; }
        new GameObject("VoidEventDirector").AddComponent<VoidEventDirector>();
    }

    private void Awake()
    {
        Instance = this;
        text = FindTimerText();
        ResetClock();
    }

    private void OnDestroy()
    {
        BossCountdown.Set(this, false);
        if (Instance == this) Instance = null;
    }

    private void ResetClock()
    {
        elapsed = 0f; nameRemaining = 0f; last = null;
        SetTicking(false);
        ShowText(null);
    }

    private static TMP_Text FindTimerText()
    {
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == TimerTextName) return t;
        return null;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) { SetTicking(false); return; } // pausado: o tique não pode ficar preso
        float dt = Time.deltaTime;
        VoidEventState.Tick(dt);
        TickRegen(dt);

        if (nameRemaining > 0f)
        {
            nameRemaining -= dt;
            if (nameRemaining <= 0f) ShowText(null);
        }

        elapsed += dt;
        float toEvent = VoidEventRules.Interval - elapsed;
        int number = VoidEventRules.CountdownNumber(toEvent);
        if (number > 0)
        {
            SetTicking(true);
            ShowText(number.ToString());
            return;
        }
        if (toEvent > 0f) return;

        elapsed -= VoidEventRules.Interval;
        SetTicking(false);
        var e = VoidEventRules.Pick(last, Random.value, Random.value);
        last = e;
        string name = Run(e);
        ShowText(name);
        nameRemaining = VoidEventRules.NameSeconds;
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

    // Executa o evento e devolve o nome a mostrar (já traduzido).
    public string Run(VoidEvent e)
    {
        string name = Loc.Ui(VoidEventRules.NameOf(e));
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
            case VoidEvent.Promotion:
                Promote(hero, wpm);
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
        if (!WorldSpawnUtility.TryGetSpawnPosition(hero.transform.position, TeleportMin, TeleportMax, 0f, 30, out Vector3 pos)) return;
        var rb = hero.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = pos;
        hero.transform.position = pos;
        Sfx.Play(SoundId.MageTeleport);
    }

#if UNITY_EDITOR
    // Só para verificação no Editor (eval).
    public void DebugSetElapsed(float seconds) => elapsed = seconds;
#endif
}
