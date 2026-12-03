// Horda de 300 monstros: o mesmo som não pode tocar dezenas de vezes juntas. Limita vozes simultâneas e o
// intervalo mínimo entre dois inícios do mesmo som.
public class VoiceLimiter
{
    private readonly int maxVoices;
    private readonly float minInterval;
    private float lastStart = float.NegativeInfinity;

    public VoiceLimiter(int maxVoices, float minInterval)
    {
        this.maxVoices = maxVoices;
        this.minInterval = minInterval;
    }

    public bool TryStart(float now, int playingNow)
    {
        if (playingNow >= maxVoices || now - lastStart < minInterval) return false;
        lastStart = now;
        return true;
    }
}
