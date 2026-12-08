// Badlands com espaço (2026-12-08, pedido do usuário): no mapa 2 vários monstros ficavam presos entre obstáculos
// e a água. A folga entre props com collider e a distância deles até terreno proibido (água) passam a ser por
// grupo de tier (= mapa), em vez de um valor global. Sem alocação.
public static class PropClearanceRules
{
    // Folga do grupo; array ausente/curto = padrão (o valor global de antes).
    public static float Gap(float[] byGroup, int group, float fallback) =>
        byGroup != null && group >= 0 && group < byGroup.Length ? byGroup[group] : fallback;

    public static int Ring(int[] byGroup, int group) =>
        byGroup != null && group >= 0 && group < byGroup.Length ? byGroup[group] : 0;

    // Verdadeiro se nenhuma célula a até `radius` (distância de Chebyshev, quadrado) é proibida.
    public static bool RingClear(int cx, int cy, int radius, System.Func<int, int, bool> isForbidden)
    {
        if (radius < 0) radius = 0;
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
                if (isForbidden(cx + dx, cy + dy)) return false;
        return true;
    }
}
