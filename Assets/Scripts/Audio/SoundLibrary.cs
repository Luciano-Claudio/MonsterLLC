using System.Collections.Generic;
using UnityEngine;

// Sistema de som (docs/superpowers/specs/2026-12-02-sistema-de-som-design.md): TODAS as escolhas de áudio num asset só
// (Resources/SoundLibrary) — trocar um som ou volume não precisa de código.
[System.Serializable]
public class SoundEntry
{
    public SoundId id;
    public SoundCategory category;
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Variação aleatória de tom (0,05 = ±5%), pra repetição não soar robótica.")]
    public float pitchJitter = 0.05f;
    [Tooltip("Quantas cópias deste som podem tocar ao mesmo tempo.")]
    public int maxVoices = 3;
    [Tooltip("Tempo mínimo (s) entre dois inícios deste som.")]
    public float minInterval = 0.03f;
    [Tooltip("Som importante (boss, level up, morte do herói, interface): com todas as fontes ocupadas pela horda, toma a fonte de um som comum em vez de sumir.")]
    public bool important;
    [Tooltip("Começa o clipe a partir deste segundo (pula silêncio do início do arquivo; ex.: swish do arco).")]
    public float startOffset;
    [Tooltip("Corta o som depois deste tanto de segundos, com fade curto (0 = toca o arquivo inteiro). Ex.: tiros do Gunslinger.")]
    public float maxDuration;
}

[CreateAssetMenu(fileName = "SoundLibrary", menuName = "MonsterLLC/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    public List<SoundEntry> entries = new();

    [Header("Música")]
    public AudioClip menu;
    public AudioClip run1, run2, night, boss, divineGod, victory, defeat;

    [Header("Ambiente (loop, só na run)")]
    public AudioClip ambienceDay;
    public AudioClip ambienceNight;

    [Header("Volumes por categoria")]
    [Range(0f, 1f)] public float musicVolume = 0.7f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float uiVolume = 0.8f;
    [Range(0f, 1f)] public float ambienceVolume = 0.25f;

    private static SoundLibrary cached;
    private SoundEntry[] byId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache() => cached = null;

    public static SoundLibrary Load()
    {
        if (cached == null) cached = Resources.Load<SoundLibrary>("SoundLibrary");
        return cached;
    }

    public SoundEntry Get(SoundId id)
    {
        if (byId == null || byId.Length != SoundIds.Count) BuildIndex(); // lag: sem Enum.GetValues por chamada
        int i = (int)id;
        return i >= 0 && i < byId.Length ? byId[i] : null;
    }

    private void BuildIndex()
    {
        byId = new SoundEntry[SoundIds.Count];
        foreach (var e in entries)
            if (e != null && (int)e.id >= 0 && (int)e.id < byId.Length) byId[(int)e.id] = e;
    }

    private void OnValidate() => byId = null;
}
