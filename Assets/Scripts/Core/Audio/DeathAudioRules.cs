// Pedido do usuário (2026-12-04): morreu = param todos os efeitos (relógio do boss, horda, ambiente) e só ficam o som
// da morte e a música da derrota. A interface (botões do game over) continua com som.
public static class DeathAudioRules
{
    public static bool Allows(SoundId id, SoundCategory category, bool heroDying)
        => !heroDying || category == SoundCategory.Ui || id == SoundId.HeroDeath;
}
