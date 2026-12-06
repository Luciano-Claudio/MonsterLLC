// Clique de mouse/toque que começou em cima da UI (toggle do Auto Play, botões da HUD...) é da UI, não do
// jogo — o herói não ataca. Teclado e controle nunca são barrados pela posição do cursor.
public static class UiClickGuard
{
    public const float VisibleAlpha = 0.01f;

    public static bool BlocksGameplay(bool pressedWithPointer, bool pointerOverUi) => pressedWithPointer && pointerOverUi;

    // Só conta como UI o que o jogador VÊ ou pode usar: painel transparente do tamanho da tela (ex.: a Image
    // alpha 0 do UI_On_Game) recebe raycast mas não pode engolir o clique do jogo.
    public static bool CountsAsUi(bool isInteractive, float alpha) => isInteractive || alpha > VisibleAlpha;
}
