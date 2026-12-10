using System.Collections.Generic;
using UnityEngine;

// Resumo final da run (feedback alpha 0.3): contas puras para dividir um total entre fontes e
// mostrar porcentagens que sempre somam 100.
public static class RunStatsRules
{
    // Divide `total` na proporção dos pesos (pesos <= 0 contam 0). Sem peso nenhum, tudo 0.
    public static float[] SplitProportional(float total, IReadOnlyList<float> weights)
    {
        var result = new float[weights.Count];
        float sum = 0f;
        for (int i = 0; i < weights.Count; i++) sum += Mathf.Max(0f, weights[i]);
        if (sum <= 0f) return result;
        for (int i = 0; i < weights.Count; i++) result[i] = total * Mathf.Max(0f, weights[i]) / sum;
        return result;
    }

    // Fatores multiplicados (vida = base × f1 × f2...): a mudança total base·(Πf − 1) é dividida pela
    // regra do log (cada fator leva ln f_i / Σ ln f). As partes somam a mudança real.
    public static float[] SplitMultiplicative(float baseValue, IReadOnlyList<float> factors)
    {
        var result = new float[factors.Count];
        double product = 1, logSum = 0;
        var logs = new double[factors.Count];
        for (int i = 0; i < factors.Count; i++)
        {
            double f = Mathf.Max(0.0001f, factors[i]);
            product *= f;
            logs[i] = System.Math.Log(f);
            logSum += logs[i];
        }
        if (System.Math.Abs(logSum) < 1e-9) return result;
        double change = baseValue * (product - 1);
        for (int i = 0; i < factors.Count; i++) result[i] = (float)(change * logs[i] / logSum);
        return result;
    }

    // Porcentagens inteiras pelo maior resto: somam exatamente 100 (ou tudo 0 se o total for 0).
    public static int[] Percents(IReadOnlyList<double> values)
    {
        var result = new int[values.Count];
        double total = 0;
        foreach (var v in values) total += System.Math.Max(0, v);
        if (total <= 0) return result;
        var remainders = new List<(int index, double rest)>();
        int used = 0;
        for (int i = 0; i < values.Count; i++)
        {
            double exact = System.Math.Max(0, values[i]) * 100.0 / total;
            result[i] = (int)System.Math.Floor(exact);
            used += result[i];
            remainders.Add((i, exact - result[i]));
        }
        remainders.Sort((a, b) => b.rest != a.rest ? b.rest.CompareTo(a.rest) : a.index.CompareTo(b.index));
        for (int k = 0; k < 100 - used && k < remainders.Count; k++) result[remainders[k].index]++;
        return result;
    }

    // Do maior para o menor; empate pelo id (ordem estável entre runs).
    public static List<KeyValuePair<string, double>> Ranked(IReadOnlyDictionary<string, double> values)
    {
        var list = new List<KeyValuePair<string, double>>(values);
        list.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
        return list;
    }
}
