// 2026-12-04: gold permanente coletado NESTA run (o PermanentGold só guarda o total da conta) — o
// "Total: XG" do GameOver_Painel/Victory_Painel. Zera no começo da run (DayTimer.StartRun).
public static class RunGold
{
    public static long Amount { get; private set; }

    public static void Add(long gold)
    {
        if (gold > 0) Amount += gold;
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => Amount = 0; // domain reload OFF
}
