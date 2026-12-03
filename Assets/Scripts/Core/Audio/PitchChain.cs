using UnityEngine;

// Gema de XP: cada coleta seguida sobe o tom (stepSemitones) até maxSemitones; parado resetAfter s, volta ao normal.
public class PitchChain
{
    private readonly float step, max, resetAfter;
    private float semitones = -1f;
    private float last = float.NegativeInfinity;

    public PitchChain(float stepSemitones, float maxSemitones, float resetAfter)
    {
        step = stepSemitones; max = maxSemitones; this.resetAfter = resetAfter;
    }

    public float Next(float now)
    {
        semitones = now - last > resetAfter ? 0f : Mathf.Min(max, semitones + step);
        last = now;
        return Mathf.Pow(2f, semitones / 12f);
    }
}
