// Collector's Instinct (pedido do usuário 2026-11-30): aparece normal na oferta. Com Magnetic Pull abaixo
// do nível 10 ele DOBRA o raio do ímã; com Magnetic Pull 10, todo o loot do mapa vem até o herói.
public static class CollectorsInstinctRules
{
    public const int FullMagnetLevel = 10; // 🔢
    public const float RadiusFactor = 2f; // 🔢
    public const float AllLootRadius = 100000f;

    public static float Radius(float normalRadius, bool hasCollector, int magnetLevel)
    {
        if (!hasCollector) return normalRadius;
        return magnetLevel >= FullMagnetLevel ? AllLootRadius : normalRadius * RadiusFactor;
    }
}
