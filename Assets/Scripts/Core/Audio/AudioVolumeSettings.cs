using UnityEngine;

// Aba Sound das configurações (pedido do usuário 2026-12-03): Master, Music e SFX de 0 a 1, salvos em PlayerPrefs
// (mesmo padrão do LanguageSelector) e válidos no Main_Menu e na _TestScene. Master = AudioListener.volume (o jogo
// inteiro); Music multiplica a música; SFX multiplica efeitos, interface e ambiente.
public enum VolumeChannel { Master, Music, Sfx }

public static class AudioVolumeRules
{
    public const float Default = 0.5f; // feedback da alpha (2026-12-10): todo mundo baixava o som ao abrir — começa em 50

    public static float Clamp(float v) => float.IsNaN(v) ? Default : Mathf.Clamp01(v);

    public static string Label(float v) => Mathf.RoundToInt(Clamp(v) * 100f).ToString();
}

public static class AudioVolumeSettings
{
    private static readonly string[] Keys = { "audio.master", "audio.music", "audio.sfx" };
    private static readonly float[] cache = new float[3];
    private static bool loaded;

    public static event System.Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { loaded = false; Changed = null; }

    public static float Get(VolumeChannel c)
    {
        if (!loaded) Load();
        return cache[(int)c];
    }

    public static void Set(VolumeChannel c, float value)
    {
        if (!loaded) Load();
        cache[(int)c] = AudioVolumeRules.Clamp(value);
        KeyValueStore.SetPrefFloat(Keys[(int)c], cache[(int)c]);
        KeyValueStore.SavePrefs();
        Apply();
    }

    public static void ResetDefaults()
    {
        for (int i = 0; i < 3; i++) Set((VolumeChannel)i, AudioVolumeRules.Default);
    }

    // Master vai direto no AudioListener (vale pra tudo); os outros 2 são lidos pelo AudioManager/MusicDirector.
    public static void Apply()
    {
        AudioListener.volume = Get(VolumeChannel.Master);
        Changed?.Invoke();
    }

    private static void Load()
    {
        for (int i = 0; i < 3; i++) cache[i] = AudioVolumeRules.Clamp(KeyValueStore.GetPrefFloat(Keys[i], AudioVolumeRules.Default));
        loaded = true;
    }
}
