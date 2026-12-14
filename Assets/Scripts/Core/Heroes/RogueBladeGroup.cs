// Rework do Rogue (2026-12-14): conta as lâminas de UM lançamento (bumerangues do primário ou shurikens da Ultimate).
// Quando a última volta ou some, avisa UMA vez — o herói/clone toca o *_end só aí.
public sealed class RogueBladeGroup
{
    private readonly System.Action onAllDone;
    private bool started, finished;

    public RogueBladeGroup(System.Action onAllDone) { this.onAllDone = onAllDone; }

    public int Alive { get; private set; }

    public void Add() { started = true; Alive++; }

    public void Done()
    {
        if (!started || finished) return;
        Alive = Alive > 0 ? Alive - 1 : 0;
        if (Alive > 0) return;
        finished = true;
        onAllDone?.Invoke();
    }
}
