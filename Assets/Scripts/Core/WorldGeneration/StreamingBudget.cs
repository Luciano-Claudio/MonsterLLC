// 2026-12-06 — orçamento de geração de chunks por frame. Em jogo, pouco (o jogador não pode sentir travada); com a
// tela de loading na frente, muito mais (feedback da alpha: "loading demorado" ao entrar na partida — o anel
// inicial de chunks andava a 2 ms por frame atrás da tela de loading).
public static class StreamingBudget
{
    public const float LoadingMs = 40f; // 🔢 ~25 fps na barra de loading

    public static float MsPerFrame(bool loadingVisible, float normalMs) =>
        loadingVisible && normalMs < LoadingMs ? LoadingMs : normalMs;
}
