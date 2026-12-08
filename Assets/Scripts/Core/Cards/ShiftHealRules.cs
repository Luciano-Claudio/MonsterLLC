// Pacote alpha 0.2 (Task 5): Shift do Barbarian cura 5% da vida máxima por inimigo atingido pelo golpe
// DIRETO, até 5 inimigos por golpe. Fenda (Ground Crack) e sangramento nunca curam; nenhuma carta mexe nisto.
public static class ShiftHealRules
{
    public const float PercentPerEnemy = 0.05f;
    public const int MaxEnemies = 5;

    public static float Amount(float maxHealth, int enemiesHit)
    {
        int n = enemiesHit < 0 ? 0 : (enemiesHit > MaxEnemies ? MaxEnemies : enemiesHit);
        return maxHealth * PercentPerEnemy * n;
    }
}
