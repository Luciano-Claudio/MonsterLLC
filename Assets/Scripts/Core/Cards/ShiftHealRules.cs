// Shift do Barbarian cura 3% da vida máxima por inimigo atingido pelo golpe DIRETO, até 3 inimigos por golpe
// (nerf pedido pelo usuário 2026-12-11; antes 5% até 5 = 25% por golpe, deixava o herói imortal na Fúria). Fenda (Ground Crack) e sangramento nunca curam; nenhuma carta mexe nisto.
public static class ShiftHealRules
{
    public const float PercentPerEnemy = 0.03f;
    public const int MaxEnemies = 3;

    // Lâminas Despertas (2026-12-20): cura do acerto nº `hit` (1, 2, 3...) de uma espada arremessada na Fúria.
    public static float PerThrownHit(float maxHealth, int hit) => hit >= 1 && hit <= MaxEnemies ? maxHealth * PercentPerEnemy : 0f;

    public static float Amount(float maxHealth, int enemiesHit)
    {
        int n = enemiesHit < 0 ? 0 : (enemiesHit > MaxEnemies ? MaxEnemies : enemiesHit);
        return maxHealth * PercentPerEnemy * n;
    }
}
