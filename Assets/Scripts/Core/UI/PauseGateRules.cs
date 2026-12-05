// 2026-12-05 (pedido do usuário): dava pra abrir o menu de pausa (Esc) na tela de loading. A pausa só abre
// dentro do jogo — estado Gameplay, loading fora da tela, herói presente — e só depois da escolha da
// especialização (a tela de escolha é a primeira coisa da run). Fechar uma pausa já aberta é sempre liberado.
public static class PauseGateRules
{
    public static bool CanOpen(bool inGameplay, bool loadingVisible, bool heroPresent, bool specializationSettled) =>
        inGameplay && !loadingVisible && heroPresent && specializationSettled;
}
