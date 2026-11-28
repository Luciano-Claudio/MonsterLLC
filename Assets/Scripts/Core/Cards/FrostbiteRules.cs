// Frostbite Charm (pedido do usuário, 2026-11-28): chance de congelar por nível, em tabela — números redondos
// (5/8/12/16/20%), que uma soma fixa por nível não dá. A tabela fica no RunSettings (frostChanceByLevel).
public static class FrostbiteRules
{
    public static readonly float[] DefaultChances = { 0.05f, 0.08f, 0.12f, 0.16f, 0.20f }; // 🔢 níveis 1..5

    public static float Chance(int level, float[] byLevel)
    {
        if (level <= 0 || byLevel == null || byLevel.Length == 0) return 0f;
        return byLevel[level <= byLevel.Length ? level - 1 : byLevel.Length - 1];
    }
}
