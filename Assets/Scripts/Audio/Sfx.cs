// Atalho pra tocar um efeito sonoro de qualquer lugar: Sfx.Play(SoundId.Coin). Sem AudioManager (cena de teste,
// Editor), não faz nada.
public static class Sfx
{
    // Evals/testes: avisa todo pedido de som, mesmo sem AudioManager.
    public static System.Action<SoundId, float> OnPlayedForTests;

    public static void Play(SoundId id) => Play(id, 1f);

    // Loop da interface (digitação do tutor): want=false corta na hora.
    public static void UiLoop(SoundId id, bool want)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetUiLoop(id, want);
    }

    public static void Play(SoundId id, float pitch)
    {
        OnPlayedForTests?.Invoke(id, pitch);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(id, pitch);
    }
}
