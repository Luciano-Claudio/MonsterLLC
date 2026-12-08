using System.Collections.Generic;

// 2026-12-08 — Animation Event dentro de blend tree: o Animator dispara o evento de TODO clipe com peso > 0. Vale só o
// do PRIMEIRO clipe de maior peso (sempre exatamente 1). O filtro antigo (peso >= 0,5) descartava todos com a mira em
// (0,0) — 4 clipes a 0,25 — e deixava passar 2 com 0,5/0,5. Ver MainClipRulesTests.
public static class MainClipRules
{
    public static bool IsMain(int index, IReadOnlyList<float> weights)
    {
        if (index < 0 || index >= weights.Count) return false;
        for (int i = 0; i < weights.Count; i++)
        {
            if (weights[i] > weights[index]) return false;
            if (i < index && weights[i] >= weights[index]) return false; // empate: o primeiro vence
        }
        return true;
    }
}
