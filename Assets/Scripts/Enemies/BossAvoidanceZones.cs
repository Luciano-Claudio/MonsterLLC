using System.Collections.Generic;
using UnityEngine;

// Pacote alpha 0.2 (Task 4): registro dos bosses e mini bosses vivos, lido pelos monstros comuns em
// MoveInDirection pra contornar a área deles. Entra no spawn (SetIsBoss/SetSpawnInfo), sai na morte;
// destruído sem morrer vira null e é pulado/limpo. Clear no início de cada partida (estático vaza entre Plays).
public static class BossAvoidanceZones
{
    private static readonly List<Transform> zones = new List<Transform>(8);

    public static int Count => zones.Count;
    public static Transform Get(int i) => zones[i];

    public static void Register(Transform t)
    {
        if (t == null || zones.Contains(t)) return;
        zones.RemoveAll(z => z == null);
        zones.Add(t);
    }

    public static void Unregister(Transform t) => zones.Remove(t);

    public static void Clear() => zones.Clear();
}
