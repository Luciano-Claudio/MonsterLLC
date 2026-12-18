using UnityEngine;

// Sistema de som (docs/superpowers/specs/2026-12-02-sistema-de-som-design.md): criado sozinho no início do jogo e vivo
// entre as cenas (menu -> run -> menu). Fila FIXA de fontes de SFX (nenhum objeto novo durante o jogo) e um
// VoiceLimiter por som (horda: o mesmo som nunca toca dezenas de vezes juntas). Música/ambiente: MusicDirector.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const int SfxVoices = 24; // 🔢
    private AudioSource[] voices;
    private SoundId[] voiceIds;
    private float[] busyUntil;    // relógio em que a fonte fica livre (duração do clipe / tom)
    private float[] startedAt;
    private bool[] voiceImportant;
    private bool[] voiceCut;      // som com maxDuration: some com fade no busyUntil
    private float[] voiceVolume;

    // Evals: relógio controlável (sem Play, Time.unscaledTime não anda). null = tempo real.
    public System.Func<float> Clock;
    private float Now => Clock != null ? Clock() : Time.unscaledTime;
    private VoiceLimiter[] limiters;
    private SoundLibrary library;
    private AudioSource loopVoice; // som em loop (relógio do boss): fonte própria, fora da fila de SFX
    private SoundId loopId;
    private AudioSource uiLoopVoice; // loop da interface (digitação do tutor): separado do relógio do boss
    private SoundId uiLoopId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Instance != null || SoundLibrary.Load() == null) return;
        var go = new GameObject("//AUDIO");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        AudioVolumeSettings.Apply(); // volumes salvos da aba Sound (Master no AudioListener)
        Init(SoundLibrary.Load());
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Separado do Awake pra evals no Editor (sem Play) montarem tudo à mão.
    public void Init(SoundLibrary lib)
    {
        library = lib;
        voices = new AudioSource[SfxVoices];
        voiceIds = new SoundId[SfxVoices];
        busyUntil = new float[SfxVoices];
        startedAt = new float[SfxVoices];
        voiceImportant = new bool[SfxVoices];
        voiceCut = new bool[SfxVoices];
        voiceVolume = new float[SfxVoices];
        for (int i = 0; i < SfxVoices; i++) busyUntil[i] = float.NegativeInfinity;
        for (int i = 0; i < SfxVoices; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D: câmera fixa no herói
            voices[i] = src;
        }
        loopVoice = gameObject.AddComponent<AudioSource>();
        loopVoice.playOnAwake = false;
        loopVoice.loop = true;
        loopVoice.spatialBlend = 0f;
        uiLoopVoice = gameObject.AddComponent<AudioSource>();
        uiLoopVoice.playOnAwake = false;
        uiLoopVoice.loop = true;
        uiLoopVoice.spatialBlend = 0f;
        int count = System.Enum.GetValues(typeof(SoundId)).Length;
        limiters = new VoiceLimiter[count];
        for (int i = 0; i < count; i++)
        {
            var e = lib != null ? lib.Get((SoundId)i) : null;
            limiters[i] = new VoiceLimiter(e != null ? Mathf.Max(1, e.maxVoices) : 3, e != null ? e.minInterval : 0.03f);
        }
        if (GetComponent<MusicDirector>() == null) gameObject.AddComponent<MusicDirector>().Init(lib);
        if (GetComponent<SoundHooks>() == null) gameObject.AddComponent<SoundHooks>();
    }

    // maxDuration: fade curto até o corte e para a fonte (o resto do arquivo nunca toca).
    private void Update()
    {
        if (voices == null) return;
        float now = Now;
        for (int i = 0; i < voices.Length; i++)
        {
            if (!voiceCut[i]) continue;
            float remaining = busyUntil[i] - now;
            if (remaining <= 0f) { voices[i].Stop(); voiceCut[i] = false; continue; }
            voices[i].volume = voiceVolume[i] * SfxCutRules.FadeMultiplier(remaining);
        }
    }

    public int PlayingCount(SoundId id)
    {
        int n = 0; float now = Now;
        for (int i = 0; i < voices.Length; i++) if (voiceIds[i] == id && busyUntil[i] > now) n++;
        return n;
    }

    public int BusyCount()
    {
        int n = 0; float now = Now;
        for (int i = 0; i < voices.Length; i++) if (busyUntil[i] > now) n++;
        return n;
    }

    public int VoiceCount => voices != null ? voices.Length : 0;

    // Evals: sobrepõe HeroController.IsDying (sem Play não dá pra matar o herói).
    public bool? HeroDyingOverride;
    private bool HeroDying => HeroDyingOverride ?? HeroController.IsDying;

    // Morte do herói (2026-12-04): corta na hora todo efeito do jogo que ainda está soando (e o loop do relógio),
    // menos o próprio som da morte e a interface.
    public void SilenceForDeath()
    {
        if (voices == null) return;
        float now = Now;
        for (int i = 0; i < voices.Length; i++)
        {
            if (busyUntil[i] <= now) continue;
            var e = library != null ? library.Get(voiceIds[i]) : null;
            if (DeathAudioRules.Allows(voiceIds[i], e != null ? e.category : SoundCategory.Sfx, true)) continue;
            voices[i].Stop();
            busyUntil[i] = float.NegativeInfinity;
        }
        if (loopVoice != null) { loopVoice.Stop(); LoopPaused = false; }
    }

    public bool LoopPlaying => loopVoice != null && loopVoice.isPlaying;
    public bool LoopPaused { get; private set; }

    // Som em loop (pedido do usuário, 2026-12-03: relógio nos 5 s antes do boss). want=false para; paused=true
    // segura onde está (pausa do jogo) e continua do mesmo ponto depois.
    public void SetLoop(SoundId id, bool want, bool paused)
    {
        if (loopVoice == null || library == null) return;
        var e = library.Get(id);
        if (!want || e == null || e.clips == null || e.clips.Length == 0 || e.clips[0] == null)
        {
            if (loopId == id && (loopVoice.isPlaying || LoopPaused)) { loopVoice.Stop(); LoopPaused = false; }
            return;
        }
        float category = e.category == SoundCategory.Ui ? library.uiVolume : library.sfxVolume;
        loopVoice.volume = e.volume * category * AudioVolumeSettings.Get(VolumeChannel.Sfx);
        if (loopId != id || loopVoice.clip != e.clips[0]) { loopVoice.Stop(); LoopPaused = false; loopId = id; loopVoice.clip = e.clips[0]; }
        if (paused)
        {
            if (loopVoice.isPlaying) { loopVoice.Pause(); LoopPaused = true; }
            return;
        }
        if (LoopPaused) { loopVoice.UnPause(); LoopPaused = false; }
        else if (!loopVoice.isPlaying) loopVoice.Play();
    }

    public bool UiLoopPlaying => uiLoopVoice != null && uiLoopVoice.isPlaying;

    // Loop da interface (2026-12-09: digitação do tutor) — toca com o jogo pausado; want=false corta na hora.
    public void SetUiLoop(SoundId id, bool want)
    {
        if (uiLoopVoice == null || library == null) return;
        var e = library.Get(id);
        if (!want || e == null || e.clips == null || e.clips.Length == 0 || e.clips[0] == null)
        {
            if (uiLoopId == id && uiLoopVoice.isPlaying) uiLoopVoice.Stop();
            return;
        }
        float category = e.category == SoundCategory.Ui ? library.uiVolume : library.sfxVolume;
        uiLoopVoice.volume = e.volume * category * AudioVolumeSettings.Get(VolumeChannel.Sfx);
        if (uiLoopId != id || uiLoopVoice.clip != e.clips[0]) { uiLoopVoice.Stop(); uiLoopId = id; uiLoopVoice.clip = e.clips[0]; }
        if (!uiLoopVoice.isPlaying) uiLoopVoice.Play();
    }

    public void PlaySfx(SoundId id, float pitch)
    {
        if (library == null || voices == null) return;
        var e = library.Get(id);
        if (e == null || e.clips == null || e.clips.Length == 0) return;
        if (!DeathAudioRules.Allows(id, e.category, HeroDying)) return; // morreu: só o som da morte e a interface
        float now = Now;
        if (!limiters[(int)id].TryStart(now, PlayingCount(id))) return;

        // Fonte livre; sem nenhuma, um som importante toma a fonte do som comum mais antigo (revisão final:
        // na horda as 24 fontes enchem e boss/level up sumiam). Nunca cria fonte nova.
        int slot = -1;
        for (int i = 0; i < voices.Length; i++) if (busyUntil[i] <= now) { slot = i; break; }
        if (slot < 0 && e.important)
            for (int i = 0; i < voices.Length; i++)
                if (!voiceImportant[i] && (slot < 0 || startedAt[i] < startedAt[slot])) slot = i;
        if (slot < 0) return;

        var clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;
        var src = voices[slot];
        voiceIds[slot] = id;
        voiceImportant[slot] = e.important;
        startedAt[slot] = now;
        float category = e.category == SoundCategory.Ui ? library.uiVolume : library.sfxVolume;
        src.clip = clip;
        src.volume = e.volume * category * AudioVolumeSettings.Get(VolumeChannel.Sfx); // slider SFX da aba Sound
        src.pitch = pitch * (1f + Random.Range(-e.pitchJitter, e.pitchJitter));
        float offset = Mathf.Clamp(e.startOffset, 0f, Mathf.Max(0f, clip.length - 0.05f)); // pula silêncio inicial
        busyUntil[slot] = now + SfxCutRules.Duration(clip.length, offset, e.maxDuration, src.pitch);
        voiceCut[slot] = e.maxDuration > 0f;
        voiceVolume[slot] = src.volume;
        src.Stop();
        src.time = offset;
        src.Play();
    }
}
