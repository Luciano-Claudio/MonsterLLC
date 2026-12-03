using UnityEngine;

// Os pacotes têm volumes diferentes (16bit ~5 dB mais alto): o volume de cada som iguala o RMS medido a um alvo.
public static class LoudnessRules
{
    public static float VolumeFor(float rmsDb, float targetDb) => Mathf.Clamp(Mathf.Pow(10f, (targetDb - rmsDb) / 20f), 0.05f, 1f);
}
