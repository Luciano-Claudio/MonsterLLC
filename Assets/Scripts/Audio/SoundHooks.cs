using UnityEngine;
using UnityEngine.SceneManagement;

// Sistema de som (docs/superpowers/specs/2026-12-02-sistema-de-som-design.md) — liga os eventos que o jogo JÁ dispara
// aos efeitos sonoros. Os pontos sem evento (golpes de cada herói, cartas, baú, vendedor, explosões, efeitos das
// cartas, escudo, loja) chamam Sfx.Play direto no próprio lugar. Vive no objeto do AudioManager (entre cenas).
public class SoundHooks : MonoBehaviour
{
    private const float LowHealthFraction = 0.25f;   // 🔢
    private const float LowHealthInterval = 1.2f;    // 🔢 batimento
    private const float HordeTierCheckInterval = 1f; // 🔢

    private readonly PitchChain gemPitch = new(1f, 12f, 0.3f);
    private float lowHealthNext;
    private bool lowHealth, ultimateFull, heroAlive = true, wasDying;
    private int lastHordeTier = -1;
    private float hordeTierNext;
    private GameState lastState = GameState.MainMenu;

    private void OnEnable()
    {
        HeroDamage.OnDirectHit += HandleDirectHit;
        GameEvents.OnEnemyKilledDetailed += HandleKill;
        GameEvents.OnMiniBossKilled += HandleMiniBossKilled;
        GameEvents.OnXpCollected += HandleXp;
        GameEvents.OnRerollDiceCollected += HandleDice;
        GameEvents.OnStatItemCollected += HandleStatItem;
        GameEvents.OnHeroLeveledUp += HandleLevelUp;
        GameEvents.OnDamageTaken += HandleDamageTaken;
        GameEvents.OnHealReceived += HandleHeal;
        GameEvents.OnBossGroupSpawned += HandleBossSpawned;
        GameEvents.OnHealthChanged += HandleHealth;
        GameEvents.OnEnergyChanged += HandleEnergy;
        GameEvents.OnGameStateChanged += HandleGameState;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        UiButtonSounds.AttachAll();
    }

    private void OnDisable()
    {
        HeroDamage.OnDirectHit -= HandleDirectHit;
        GameEvents.OnEnemyKilledDetailed -= HandleKill;
        GameEvents.OnMiniBossKilled -= HandleMiniBossKilled;
        GameEvents.OnXpCollected -= HandleXp;
        GameEvents.OnRerollDiceCollected -= HandleDice;
        GameEvents.OnStatItemCollected -= HandleStatItem;
        GameEvents.OnHeroLeveledUp -= HandleLevelUp;
        GameEvents.OnDamageTaken -= HandleDamageTaken;
        GameEvents.OnHealReceived -= HandleHeal;
        GameEvents.OnBossGroupSpawned -= HandleBossSpawned;
        GameEvents.OnHealthChanged -= HandleHealth;
        GameEvents.OnEnergyChanged -= HandleEnergy;
        GameEvents.OnGameStateChanged -= HandleGameState;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => UiButtonSounds.AttachAll();

    // Acerto: crítico tem som próprio; flecha/faca do Ranger "crava"; o resto é o acerto curto da horda.
    private static void HandleDirectHit(HeroHit hit)
    {
        if (hit.flameTick) return; // a chama do Mage já tem o som do fogo; tick a tick viraria ruído
        if (hit.crit) { Sfx.Play(SoundId.CriticalHit); return; }
        Sfx.Play(HeroController.Instance is Ranger ? SoundId.ProjectileHit : SoundId.EnemyHit);
    }

    private static void HandleKill(string name, bool isBoss, int directHits, int dotTicks, float maxHealth, int energy, Vector3 position)
    {
        if (isBoss) { Sfx.Play(SoundId.BossDeath); Sfx.Play(SoundId.BossDeathBoom); return; }
        Sfx.Play(SoundId.EnemyDeath);
    }

    private static void HandleMiniBossKilled() => Sfx.Play(SoundId.MiniBossDeath);
    private void HandleXp(int xp) => Sfx.Play(SoundId.XpGem, gemPitch.Next(Time.unscaledTime));
    private static void HandleDice() => Sfx.Play(SoundId.RerollDice);
    private static void HandleStatItem() => Sfx.Play(SoundId.StatItem);
    private static void HandleLevelUp(int level) => Sfx.Play(SoundId.LevelUp);
    private static void HandleBossSpawned(System.Collections.Generic.IReadOnlyList<Transform> bosses) => Sfx.Play(SoundId.BossSpawn);

    private static void HandleDamageTaken(Vector3 position, float amount, bool isPlayer, bool isDirect)
    {
        if (isPlayer && isDirect && amount > 0f) Sfx.Play(SoundId.HeroHurt); // DoT: sem som de dor a cada tick
    }

    private static void HandleHeal(Vector3 position, float amount)
    {
        if (amount > 0f) Sfx.Play(SoundId.Heal);
    }

    private void HandleHealth(float current, float max)
    {
        lowHealth = current > 0f && max > 0f && current / max < LowHealthFraction;
        if (current <= 0f && heroAlive) Sfx.Play(SoundId.HeroDeath);
        heroAlive = current > 0f;
    }

    private void HandleEnergy(float current, float max)
    {
        bool full = max > 0f && current >= max;
        if (full && !ultimateFull) Sfx.Play(SoundId.UltimateReady);
        ultimateFull = full;
    }

    private void HandleGameState(GameState state)
    {
        bool cameFromMenu = lastState != GameState.Gameplay && lastState != GameState.Paused;
        if (state == GameState.Gameplay && cameFromMenu)
        {
            Sfx.Play(SoundId.RunStart);
            lastHordeTier = -1;
            heroAlive = true;
        }
        lastState = state;
        UiButtonSounds.AttachAll(); // botões criados depois do carregamento da cena (popups, loja)
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        // Morte (2026-12-04): no instante em que o herói morre, corta todos os efeitos do jogo (relógio incluso).
        bool dying = HeroController.IsDying;
        if (dying && !wasDying && AudioManager.Instance != null) AudioManager.Instance.SilenceForDeath();
        wasDying = dying;

        // Relógio do boss: toca em loop nos 5 s antes de nascer; pausa junto com o jogo; nunca depois da morte.
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetLoop(SoundId.BossCountdown, BossCountdown.Any && !dying, !GameplayGate.IsActive);

        if (lowHealth && GameplayGate.IsActive && now >= lowHealthNext)
        {
            lowHealthNext = now + LowHealthInterval;
            Sfx.Play(SoundId.LowHealth);
        }

        if (now >= hordeTierNext)
        {
            hordeTierNext = now + HordeTierCheckInterval;
            var timer = DayTimer.Instance;
            if (timer != null && timer.Schedule != null && GameplayGate.IsActive)
            {
                int tier = timer.Schedule.CurrentTier(timer.RunElapsed);
                if (lastHordeTier >= 0 && tier > lastHordeTier) Sfx.Play(SoundId.HordeTier);
                lastHordeTier = tier;
            }
        }
    }
}
