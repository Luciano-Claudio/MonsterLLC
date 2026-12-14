using System.Collections.Generic;
using UnityEngine;

// Ultimate por clone (2026-12-11, usuário — docs/superpowers/specs/2026-12-11-ultimate-por-clone-design.md):
// usar a Ultimate solta um clone parado que faz a animação e o efeito; o herói não para. Aqui só a conta de onde
// o clone nasce: ao lado do herói, na direção da mira; com Auto (Auto Play ou Ultimate Automática), a Ultimate em
// área nasce no meio do maior grupo de monstros até MaxDistance do herói.
public static class UltimateCloneRules
{
    public const float MaxDistance = 6f;  // 🔢 até onde o clone de área pode nascer longe do herói
    public const float SideOffset = 0.8f; // 🔢 clone ao lado do herói
    public const float Timeout = 5f;      // 🔢 trava de segurança: some mesmo sem o evento de fim

    // Rework do Rogue (2026-12-14): clone esperando lâminas que voltam (bumerangue/shurikens) não cai na trava de tempo;
    // a vida máxima das lâminas garante o fim da espera.
    public static bool ActionTimedOut(float elapsed, float timeout, bool waitingForReturn) => !waitingForReturn && elapsed > timeout;

    public static Vector2 SpawnPoint(Vector2 hero, Vector2 aim, bool auto, bool area, IReadOnlyList<Vector2> enemies, float radius)
    {
        if (auto && area && enemies != null)
        {
            int i = AutoPlayRules.BestClusterIndex(enemies, hero, MaxDistance, radius);
            if (i >= 0) return enemies[i];
        }
        Vector2 dir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;
        return hero + dir * SideOffset;
    }

    public static int NearestIndex(IReadOnlyList<Vector2> enemies, Vector2 from)
    {
        int best = -1;
        float bestSqr = float.MaxValue;
        if (enemies == null) return best;
        for (int i = 0; i < enemies.Count; i++)
        {
            float d = (enemies[i] - from).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = i; }
        }
        return best;
    }
}
