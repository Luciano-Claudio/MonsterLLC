using System.Collections.Generic;

// Tutorial novo (docs/superpowers/specs/2026-12-18-tutorial-design.md). O que já apareceu nesta run:
// avisos curtos uma vez cada; o boss explica ANTES da noite (o 1º boss casa com a 1ª noite) e a noite vira a
// 2ª página do mesmo cartão; noite sem boss espera NightWaitSeconds (tempo de jogo) por um boss e vira aviso.
public enum TutorialTip // só acrescentar no fim
{
    Cards, Merchant, Chest, UltimateReady, RerollDie, MiniBoss, LowHealth, VoidEvent, Night, Boss, DivineGod,
}

public class TutorialRun
{
    public const float NightWaitSeconds = 3f;
    // Boss que nasce até esse tanto antes da noite conta como boss da noite (explica os dois juntos).
    public const float NightSoonSeconds = 15f;

    private readonly HashSet<TutorialTip> used = new HashSet<TutorialTip>();
    private readonly Queue<TutorialTip> toasts = new Queue<TutorialTip>();
    private bool enabled, endlessNight;
    private float nightWait = -1f;

    public bool Enabled => enabled;

    public void Reset(bool enabled, bool endlessNight)
    {
        this.enabled = enabled;
        this.endlessNight = endlessNight;
        used.Clear();
        toasts.Clear();
        nightWait = -1f;
    }

    // "Pular tutorial": nada mais aparece nesta run — nem aviso na fila, nem noite esperando, nem cartão de boss.
    public void Skip()
    {
        enabled = false;
        toasts.Clear();
        nightWait = -1f;
    }

    // false se desligado ou se esse aviso já apareceu nesta run.
    public bool RequestToast(TutorialTip tip)
    {
        if (!enabled || !used.Add(tip)) return false;
        toasts.Enqueue(tip);
        return true;
    }

    public void NightStarted()
    {
        if (!enabled || endlessNight || used.Contains(TutorialTip.Night)) return;
        if (used.Contains(TutorialTip.Boss)) RequestToast(TutorialTip.Night); // boss já explicado: noite sozinha
        else if (nightWait < 0f) nightWait = NightWaitSeconds;
    }

    // Páginas do cartão do boss (vazio = nada a explicar). À noite, a noite vem junto, depois do boss.
    public IReadOnlyList<TutorialTip> BossAppeared(bool divine, bool isNight)
    {
        var pages = new List<TutorialTip>();
        var tip = divine ? TutorialTip.DivineGod : TutorialTip.Boss;
        if (!enabled || !used.Add(tip)) return pages;
        pages.Add(tip);
        if (isNight && !endlessNight && used.Add(TutorialTip.Night)) { pages.Add(TutorialTip.Night); nightWait = -1f; }
        return pages;
    }

    public void Tick(float dt)
    {
        if (nightWait < 0f) return;
        nightWait -= dt;
        if (nightWait > 0f) return;
        nightWait = -1f;
        RequestToast(TutorialTip.Night);
    }

    public TutorialTip? NextToast() => toasts.Count > 0 ? toasts.Dequeue() : (TutorialTip?)null;
}

// Liga/desliga do toggle "Tutorial" da tela de mapas. Vem ligado na primeira vez.
public static class TutorialPrefs
{
    private const string Key = "tutorial_enabled";
    public static bool Enabled
    {
        get => KeyValueStore.GetPrefString(Key, "1") != "0";
        set => KeyValueStore.SetPrefString(Key, value ? "1" : "0");
    }
}

// Pedido de "segura a câmera no boss" enquanto o cartão do boss está aberto (BossEncounterCameraController).
public static class TutorialHold
{
    public static bool Camera { get; set; }
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init() => Camera = false;
}
