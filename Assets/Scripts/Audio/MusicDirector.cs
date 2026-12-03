using UnityEngine;

// Sistema de som (docs/superpowers/specs/2026-12-02-sistema-de-som-design.md) — música e ambiente.
// A cada quadro monta o MusicContext (menu/run/noite/boss/Divine God/resultado) e, quando a faixa desejada muda, faz
// crossfade entre 2 fontes: a que sai abaixa o volume E fica abafada (passa-baixa 22000 -> 700 Hz), a que entra faz o
// inverso. Run1/Run2 alternam (RunPlaylist), com o crossfade começando 3 s antes do fim. Pausa: tudo abafado (1200 Hz)
// e um pouco mais baixo. Ambiente: floresta de dia, vento à noite, só na run. Tudo em tempo real (unscaledDeltaTime):
// a pausa do jogo é só uma flag e a música continua tocando.
public class MusicDirector : MonoBehaviour
{
    private const float OpenCutoff = 22000f;   // 🔢
    private const float ClosedCutoff = 700f;   // 🔢 faixa saindo/entrando
    private const float PausedCutoff = 1200f;  // 🔢
    private const float PausedVolume = 0.6f;   // 🔢
    private const float PauseBlendSeconds = 0.4f; // 🔢
    private const float AmbienceFadeSeconds = 4f; // 🔢

    // Uma fonte com fade próprio (0 = muda/abafada, 1 = cheia/aberta).
    private class Voice
    {
        public AudioSource source;
        public AudioLowPassFilter filter;
        public float fade, target, speed;
        public MusicTrack track;
        public int runIndex = -1;
    }

    private SoundLibrary library;
    private Voice[] music, ambience;
    private int activeMusic, activeAmbience;
    private MusicTrack currentTrack = MusicTrack.None;
    private readonly RunPlaylist playlist = new();
    private bool runStarted; // a 1ª faixa da run é a Run1; depois disso, voltar à run sempre troca
    private bool? runResult;
    private float pauseBlend; // 0 = normal, 1 = pausado
    private float duckBlend;  // 0 = normal, 1 = abaixada pro relógio do boss
    private MusicTrack pendingTrack = MusicTrack.None;
    private float pendingSeconds;

    public MusicTrack CurrentTrack => currentTrack;

    // Evals: força o contexto em vez de ler o jogo.
    public MusicContext? ContextOverride;
    public bool? PausedOverride;

    public void Init(SoundLibrary lib)
    {
        library = lib;
        // 3 fontes: numa troca rápida (Run -> Night -> Boss em 2 s) a faixa nova entra na fonte MAIS SILENCIOSA, sem
        // cortar seca uma que ainda está saindo (revisão final).
        music = new[] { MakeVoice("Music A"), MakeVoice("Music B"), MakeVoice("Music C") };
        ambience = new[] { MakeVoice("Ambience A"), MakeVoice("Ambience B") };
    }

    private Voice MakeVoice(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        var filter = go.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = ClosedCutoff;
        return new Voice { source = src, filter = filter };
    }

    private void OnEnable()
    {
        GameEvents.OnRunEnded += HandleRunEnded;
    }

    private void OnDisable()
    {
        GameEvents.OnRunEnded -= HandleRunEnded;
    }

    private void HandleRunEnded(bool victory) => runResult = victory;

    private void Update() => Tick(Time.unscaledDeltaTime);

    public void Tick(float dt)
    {
        if (library == null || music == null) return;
        var ctx = ContextOverride ?? ReadContext();
        bool paused = PausedOverride ?? MusicRules.ShouldMuffle(ctx.inRun, GameplayGate.IsActive, ctx.runResult);

        var want = MusicRules.Pick(ctx);
        if (want != pendingTrack) { pendingTrack = want; pendingSeconds = 0f; }
        else pendingSeconds += dt;
        if (want != currentTrack && (pendingSeconds >= MusicRules.SwitchDebounce || currentTrack == MusicTrack.None)) SwitchTo(want);
        else if (want == currentTrack && want == MusicTrack.Run) CheckRunTrackEnd();

        pauseBlend = Mathf.MoveTowards(pauseBlend, paused ? 1f : 0f, dt / PauseBlendSeconds);
        duckBlend = Mathf.MoveTowards(duckBlend, BossCountdown.Any ? 1f : 0f, dt / BossCountdownRules.DuckSeconds);
        AdvanceVoices(music, dt, library.musicVolume * AudioVolumeSettings.Get(VolumeChannel.Music) // slider Music
            * BossCountdownRules.MusicVolume(duckBlend)); // relógio do boss tocando: música abaixa

        UpdateAmbience(ctx);
        AdvanceVoices(ambience, dt, library.ambienceVolume * AudioVolumeSettings.Get(VolumeChannel.Sfx)); // ambiente segue o SFX
    }

    private MusicContext ReadContext()
    {
        var gsm = GameStateManager.Instance;
        var state = gsm != null ? gsm.CurrentState : GameState.MainMenu;
        bool inRun = state == GameState.Gameplay || state == GameState.Paused || state == GameState.Results;
        if (!inRun) runResult = null; // voltou ao menu: a próxima run começa sem resultado
        var bosses = WorldBossSpawnManager.Instance;
        return new MusicContext
        {
            inMenu = !inRun,
            loading = (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsShowing) || GameplayBootstrap.IsRevealing,
            inRun = inRun,
            isNight = DayTimer.Instance != null && DayTimer.Instance.IsNight,
            bossAlive = bosses != null && bosses.AnyBossAlive(false),
            divineGodAlive = bosses != null && bosses.AnyBossAlive(true),
            runResult = inRun ? runResult : null,
            heroDying = inRun && HeroController.IsDying,
        };
    }

    private void SwitchTo(MusicTrack want)
    {
        if (currentTrack == MusicTrack.Run) playlist.Interrupted();
        if (want == MusicTrack.Menu || want == MusicTrack.None) runStarted = false;
        currentTrack = want;
        float seconds = MusicRules.FadeSeconds(want);

        var outgoing = music[activeMusic];
        FadeOut(outgoing, seconds);

        var clip = ClipFor(want, out int runIndex);
        if (clip == null) return; // None: só sai
        activeMusic = QuietestOther(music, activeMusic);
        StartVoice(music[activeMusic], clip, loop: want != MusicTrack.Run && want != MusicTrack.Victory && want != MusicTrack.Defeat, seconds);
        music[activeMusic].track = want;
        music[activeMusic].runIndex = runIndex;
    }

    private AudioClip ClipFor(MusicTrack track, out int runIndex)
    {
        runIndex = -1;
        switch (track)
        {
            case MusicTrack.Menu: return library.menu;
            case MusicTrack.Night: return library.night;
            case MusicTrack.Boss: return library.boss;
            case MusicTrack.DivineGod: return library.divineGod;
            case MusicTrack.Victory: return library.victory;
            case MusicTrack.Defeat: return library.defeat;
            case MusicTrack.Run:
                runIndex = runStarted ? playlist.Next() : playlist.Current; // voltando de noite/boss: a outra
                runStarted = true;
                return runIndex == 0 ? library.run1 : library.run2;
            default: return null;
        }
    }

    // Run1/Run2 não ficam em loop: perto do fim, a outra entra com crossfade.
    private void CheckRunTrackEnd()
    {
        var v = music[activeMusic];
        if (v.source.clip == null || v.target <= 0f) return;
        bool nearEnd = v.source.isPlaying && v.source.time >= v.source.clip.length - MusicRules.RunCrossfadeBeforeEnd;
        bool ended = !v.source.isPlaying && v.fade >= 1f; // acabou sem o aviso (ex.: faixa curta)
        if (!nearEnd && !ended) return;
        float seconds = MusicRules.FadeSeconds(MusicTrack.Run);
        FadeOut(v, seconds);
        int next = playlist.Next();
        activeMusic = QuietestOther(music, activeMusic);
        StartVoice(music[activeMusic], next == 0 ? library.run1 : library.run2, loop: false, seconds);
        music[activeMusic].track = MusicTrack.Run;
        music[activeMusic].runIndex = next;
    }

    private void UpdateAmbience(MusicContext ctx)
    {
        var want = ctx.inRun && !ctx.runResult.HasValue && !ctx.loading && !ctx.heroDying ? (ctx.isNight ? library.ambienceNight : library.ambienceDay) : null;
        var current = ambience[activeAmbience];
        if (current.target > 0f && current.source.clip == want) return;
        if (want == null) { FadeOut(current, AmbienceFadeSeconds); return; }
        FadeOut(current, AmbienceFadeSeconds);
        activeAmbience = 1 - activeAmbience;
        StartVoice(ambience[activeAmbience], want, loop: true, AmbienceFadeSeconds);
    }

    private static int QuietestOther(Voice[] voices, int active)
    {
        int best = -1;
        for (int i = 0; i < voices.Length; i++)
            if (i != active && (best < 0 || voices[i].fade < voices[best].fade)) best = i;
        return best;
    }

    private static void FadeOut(Voice v, float seconds)
    {
        v.target = 0f;
        v.speed = 1f / Mathf.Max(0.01f, seconds);
    }

    private static void StartVoice(Voice v, AudioClip clip, bool loop, float seconds)
    {
        v.source.clip = clip;
        v.source.loop = loop;
        v.source.time = 0f;
        v.source.Play();
        v.fade = 0f;
        v.target = 1f;
        v.speed = 1f / Mathf.Max(0.01f, seconds);
    }

    private void AdvanceVoices(Voice[] voices, float dt, float categoryVolume)
    {
        float pauseVol = Mathf.Lerp(1f, PausedVolume, pauseBlend);
        foreach (var v in voices)
        {
            v.fade = Mathf.MoveTowards(v.fade, v.target, v.speed * dt);
            float cutoff = Mathf.Lerp(ClosedCutoff, OpenCutoff, v.fade * v.fade); // abre devagar no começo, como "chegando"
            v.filter.cutoffFrequency = Mathf.Min(cutoff, Mathf.Lerp(OpenCutoff, PausedCutoff, pauseBlend));
            v.source.volume = v.fade * categoryVolume * pauseVol;
            if (v.fade <= 0f && v.target <= 0f && v.source.isPlaying) v.source.Stop();
        }
    }

    // Evals: estado de cada fonte de música.
    public float MusicFade(int i) => music[i].fade;
    public float MusicCutoff(int i) => music[i].filter.cutoffFrequency;
    public AudioClip MusicClip(int i) => music[i].source.clip;
    public int ActiveMusicIndex => activeMusic;
}
