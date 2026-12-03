// Pedido do usuário (2026-12-03): faltando 5 s pro boss nascer, o relógio (SoundId.BossCountdown) fica tocando em
// loop até o boss nascer. Quem conta é cada BossSignUI; o som em si é a fonte de loop do AudioManager.
public static class BossCountdownRules
{
    public const float LeadSeconds = 5f; // 🔢 mesmo instante do alerta do Boss Sign

    public static bool Ticking(float secondsToSpawn) => secondsToSpawn > 0f && secondsToSpawn <= LeadSeconds;

    // 2026-12-04: o relógio sumia embaixo da música — enquanto ele toca, a música cai pra 40%.
    public const float MusicDuck = 0.4f;   // 🔢
    public const float DuckSeconds = 0.3f; // 🔢 tempo pra abaixar/voltar
    public static float MusicVolume(float duckBlend) => UnityEngine.Mathf.Lerp(1f, MusicDuck, duckBlend);
}

// Quantos Boss Signs estão nos últimos 5 s (dois bosses perto um do outro = um relógio só).
public static class BossCountdown
{
    private static readonly System.Collections.Generic.HashSet<object> tickers = new();

    public static bool Any => tickers.Count > 0;

    public static void Set(object owner, bool ticking)
    {
        if (ticking) tickers.Add(owner); else tickers.Remove(owner);
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear() => tickers.Clear(); // domain reload OFF
}
