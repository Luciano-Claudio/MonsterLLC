using UnityEngine;

// Relógio da run no HUD (pedido do usuário 2026-12-02): a barra de tempo começa VAZIA e enche até o fim da run,
// e o contador mostra o tempo DECORRIDO (mm:ss, 00:00 no início). O DayTimer continua contando o tempo restante.
public static class RunClockRules
{
    public static float Elapsed(float remaining, float duration) => Mathf.Clamp(duration - remaining, 0f, Mathf.Max(0f, duration));

    public static float Fill(float remaining, float duration) => duration > 0f ? Mathf.Clamp01(Elapsed(remaining, duration) / duration) : 0f;

    public static string ElapsedLabel(float remaining, float duration)
    {
        int seconds = Mathf.FloorToInt(Elapsed(remaining, duration) + 0.0001f);
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
