using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// Pacote alpha 0.2 (Task 10): onde o jogo guarda perfil e preferências.
// - WebGL (build): localStorage, chaves "HeroShatter.<key>" (perfil = "HeroShatter.profile", preferências =
//   "HeroShatter.prefs.<chave do PlayerPrefs>"). Sobrevive a builds novas no itch.
// - PC/Editor: nada muda — preferências no PlayerPrefs com a chave de sempre (o perfil continua no arquivo,
//   ver PermanentGold).
public static class KeyValueStore
{
    public const string Prefix = "HeroShatter.";
    public const string PrefsPrefix = "prefs.";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern string HS_Get(string key);
    [DllImport("__Internal")] private static extern void HS_Set(string key, string value);
    [DllImport("__Internal")] private static extern void HS_Delete(string key);

    public static bool UsesBrowserStorage => true;
    public static string GetString(string key, string fallback) => HS_Get(Prefix + key) ?? fallback;
    public static void SetString(string key, string value) => HS_Set(Prefix + key, value ?? "");
    public static void Delete(string key) => HS_Delete(Prefix + key);

    public static string GetPrefString(string key, string fallback) => GetString(PrefsPrefix + key, fallback);
    public static void SetPrefString(string key, string value) => SetString(PrefsPrefix + key, value);
    public static void DeletePref(string key) => Delete(PrefsPrefix + key);
    public static float GetPrefFloat(string key, float fallback) =>
        float.TryParse(GetPrefString(key, null), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;
    public static void SetPrefFloat(string key, float value) => SetPrefString(key, value.ToString("R", CultureInfo.InvariantCulture));
    public static void SavePrefs() { }
#else
    public static bool UsesBrowserStorage => false;
    public static string GetString(string key, string fallback) => PlayerPrefs.GetString(Prefix + key, fallback);
    public static void SetString(string key, string value) { PlayerPrefs.SetString(Prefix + key, value ?? ""); PlayerPrefs.Save(); }
    public static void Delete(string key) { PlayerPrefs.DeleteKey(Prefix + key); PlayerPrefs.Save(); }

    public static string GetPrefString(string key, string fallback) => PlayerPrefs.GetString(key, fallback);
    public static void SetPrefString(string key, string value) => PlayerPrefs.SetString(key, value);
    public static void DeletePref(string key) => PlayerPrefs.DeleteKey(key);
    public static float GetPrefFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
    public static void SetPrefFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
    public static void SavePrefs() => PlayerPrefs.Save();
#endif
}
