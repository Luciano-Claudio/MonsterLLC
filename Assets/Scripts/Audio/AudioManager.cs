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
    private VoiceLimiter[] limiters;
    private SoundLibrary library;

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
        for (int i = 0; i < SfxVoices; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D: câmera fixa no herói
            voices[i] = src;
        }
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

    public int PlayingCount(SoundId id)
    {
        int n = 0;
        for (int i = 0; i < voices.Length; i++) if (voiceIds[i] == id && voices[i].isPlaying) n++;
        return n;
    }

    public int VoiceCount => voices != null ? voices.Length : 0;

    public void PlaySfx(SoundId id, float pitch)
    {
        if (library == null || voices == null) return;
        var e = library.Get(id);
        if (e == null || e.clips == null || e.clips.Length == 0) return;
        if (!limiters[(int)id].TryStart(Time.unscaledTime, PlayingCount(id))) return;

        AudioSource src = null;
        for (int i = 0; i < voices.Length; i++)
            if (!voices[i].isPlaying) { src = voices[i]; voiceIds[i] = id; break; }
        if (src == null) return; // todas ocupadas: some esse (nunca cria fonte nova)

        var clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;
        float category = e.category == SoundCategory.Ui ? library.uiVolume : library.sfxVolume;
        src.clip = clip;
        src.volume = e.volume * category;
        src.pitch = pitch * (1f + Random.Range(-e.pitchJitter, e.pitchJitter));
        src.Play();
    }
}
