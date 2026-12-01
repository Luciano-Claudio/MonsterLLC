// Imunidade a controle do boss (pedido do usuário, 2026-11-28): o maxCount-ésimo controle (congelar, Stun,
// Oração...) dentro de `window` segundos ainda pega, e depois o boss fica imune a controle por `immunity`
// segundos. Acabada a imunidade, a contagem recomeça do zero. Sem alocação (3 tempos num array fixo).
public class CrowdControlTracker
{
    private readonly float[] times = new float[8];
    private int count;
    private float immuneUntil = float.NegativeInfinity;

    public bool IsImmune(float now) => now < immuneUntil;

    // Verdadeiro = o controle pega (e conta); falso = boss imune agora.
    public bool TryApply(float now, int maxCount, float window, float immunity)
    {
        if (IsImmune(now)) return false;
        int kept = 0;
        for (int i = 0; i < count; i++)
            if (now - times[i] < window) times[kept++] = times[i];
        count = kept;
        if (count < times.Length) times[count++] = now;
        if (count >= maxCount)
        {
            immuneUntil = now + immunity;
            count = 0;
        }
        return true;
    }

    public void Reset()
    {
        count = 0;
        immuneUntil = float.NegativeInfinity;
    }
}
