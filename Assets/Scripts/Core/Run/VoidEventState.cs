// The Void (entrega 3): efeitos com duração dos eventos (Fúria, Shift livre, Ouro em dobro, Sem cura, Velozes,
// Regeneração...). Um relógio por evento; quem anda é o VoidEventDirector (só com o jogo ativo). Os sistemas leem
// daqui com ganchos pequenos (HeroDamage, HeroController.Heal/Shift, XpGemPool, EnemyController). Zera no começo de
// cada run e no Play (domain reload OFF).
public static class VoidEventState
{
    private static readonly float[] remaining = new float[System.Enum.GetValues(typeof(VoidEvent)).Length];

    public const float SwiftSpeed = 1.5f;
    public const int DoubleGoldFactor = 2;

    public static void Start(VoidEvent e, float seconds)
    {
        int i = (int)e;
        if (seconds > remaining[i]) remaining[i] = seconds;
    }

    public static void Tick(float dt)
    {
        for (int i = 0; i < remaining.Length; i++)
            if (remaining[i] > 0f) remaining[i] = System.Math.Max(0f, remaining[i] - dt);
    }

    public static bool Active(VoidEvent e) => remaining[(int)e] > 0f;
    public static float Remaining(VoidEvent e) => remaining[(int)e];

    public static float MonsterSpeed => Active(VoidEvent.Swift) ? SwiftSpeed : 1f;
    public static int GoldFactor => Active(VoidEvent.DoubleGold) ? DoubleGoldFactor : 1;

    public static void Reset() => System.Array.Clear(remaining, 0, remaining.Length);

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        Reset();
        GameEvents.OnDayStart -= Reset;
        GameEvents.OnDayStart += Reset;
    }
}
