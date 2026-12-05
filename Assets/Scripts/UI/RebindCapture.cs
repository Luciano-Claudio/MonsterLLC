using UnityEngine;

// 2026-12-04 — aba Controls. Enquanto a caixa "aperte uma tecla" está aberta (e até soltar o que foi apertado),
// Esc/Start/B não podem voltar de tela nem abrir/fechar a pausa: só cancelam ou viram a tecla nova.
public static class RebindCapture
{
    public static bool Active { get; private set; }
    private static int releasedFrame = -10;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Active = false; releasedFrame = -10; }

    public static void Begin() => Active = true;

    public static void End()
    {
        Active = false;
        releasedFrame = Time.frameCount;
    }

    // Um frame de folga: o Esc que cancela e o Pause.performed chegam no mesmo frame, em ordem incerta.
    public static bool IsBlocking => Active || Time.frameCount <= releasedFrame + 1;
}
