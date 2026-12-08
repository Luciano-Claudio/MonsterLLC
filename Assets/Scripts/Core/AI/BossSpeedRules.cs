// Pacote alpha 0.2 (Task 3): boss anda 25% mais rápido sempre e dobra quando está longe do herói,
// pra não ficar pra trás enquanto o jogador corre. Puro — testado em BossSpeedRulesTests.
public static class BossSpeedRules
{
    public const float BaseFactor = 1.25f;
    public const float FarDistance = 10f;
    public const float FarFactor = 2f;

    public static float Multiplier(float distanceToHero) =>
        BaseFactor * (distanceToHero > FarDistance ? FarFactor : 1f);
}
