using System;
using UnityEngine;

// Tutor: segura as cartas do começo (Badlands/Dreadwood) até a introdução + fala do mapa fecharem, e avisa
// a tela de cartas que o tutor está na frente (Blocking) para teclas/cliques não escolherem carta por baixo.
public static class TutorGate
{
    public static bool HoldsCards { get; private set; }
    public static bool Blocking { get; set; }
    public static event Action Released;

    // Domain reload OFF: estáticos vazam entre Plays.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init() { Reset(); Released = null; }

    public static void Hold() => HoldsCards = true;

    public static void Release()
    {
        if (!HoldsCards) return;
        HoldsCards = false;
        Released?.Invoke();
    }

    public static void Reset()
    {
        HoldsCards = false;
        Blocking = false;
    }
}
