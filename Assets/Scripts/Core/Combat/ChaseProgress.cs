// Pedido do usuário (2026-11-30): em algumas seeds o terreno forma um "bolsão" com 1-2 frestas pro lado do
// herói; os monstros que nascem lá ficam indo e voltando sem sair. Este medidor conta quanto tempo o monstro
// está LONGE do herói, SEM chegar mais perto e SEM andar de verdade (sacolejando no lugar). Com
// ForceRouteAfter s ele passa a seguir a rota completa do A*; com RepositionAfter s pede pra ser
// reposicionado (o WorldPopulationManager só faz isso fora da tela). Andar atrás de um herói que foge não
// conta como preso (o monstro está andando).
public class ChaseProgress
{
    public const float ForceRouteAfter = 4f;   // 🔢
    public const float RepositionAfter = 10f;  // 🔢
    public const float MinGain = 0.5f;         // 🔢 quanto precisa chegar mais perto pra contar como progresso
    public const float MinMoveRatio = 0.4f;    // 🔢 andou menos que 40% do que andaria livre = sacolejando

    private float bestDistance = float.MaxValue;
    private float noProgressSeconds;

    public bool ForceRoute => noProgressSeconds >= ForceRouteAfter;
    public bool WantsReposition => noProgressSeconds >= RepositionAfter;

    public void Reset()
    {
        bestDistance = float.MaxValue;
        noProgressSeconds = 0f;
    }

    // interval: segundos desde a última checagem; distance: até o herói; moved: deslocamento líquido no intervalo.
    public void Check(float interval, float distance, float moved, float moveSpeed, float engageDistance)
    {
        bool engaged = distance <= engageDistance;
        bool closer = distance < bestDistance - MinGain; // 1ª checagem (sem referência) não conta como progresso
        if (bestDistance == float.MaxValue) { bestDistance = distance; closer = false; }
        bool walking = moved >= moveSpeed * interval * MinMoveRatio;
        if (engaged || closer || walking)
        {
            bestDistance = distance;
            noProgressSeconds = 0f;
            return;
        }
        noProgressSeconds += interval;
    }
}
