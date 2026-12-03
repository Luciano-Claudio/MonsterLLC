// Sistema de som (docs/superpowers/specs/2026-12-02-sistema-de-som-design.md) — qual música toca agora.
// Prioridade (aprovada pelo usuário): Victory/Defeat > Divine_God > Boss > Night > Run. Mini-boss não troca a música.
public enum MusicTrack { None, Menu, Run, Night, Boss, DivineGod, Victory, Defeat }

public struct MusicContext
{
    public bool inMenu, inRun, isNight, bossAlive, divineGodAlive;
    public bool loading; // tela de loading ou o clarear logo depois dela (pedido do usuário 2026-12-03: sem música)
    public bool? runResult; // true = vitória, false = derrota, null = run em andamento
    public bool heroDying;  // herói morreu (animação "die" antes do game over): já é derrota pro som
}

public static class MusicRules
{
    public static MusicTrack Pick(MusicContext c)
    {
        if (c.loading) return MusicTrack.None;
        if (c.runResult.HasValue) return c.runResult.Value ? MusicTrack.Victory : MusicTrack.Defeat;
        if (c.inRun)
        {
            if (c.heroDying) return MusicTrack.Defeat; // 2026-12-04: a derrota entra no instante da morte
            if (c.divineGodAlive) return MusicTrack.DivineGod;
            if (c.bossAlive) return MusicTrack.Boss;
            return c.isNight ? MusicTrack.Night : MusicTrack.Run;
        }
        return c.inMenu ? MusicTrack.Menu : MusicTrack.None;
    }

    // Duração do crossfade PARA a faixa: boss é urgente; vitória/derrota quase imediatas.
    public static float FadeSeconds(MusicTrack to) => to switch
    {
        MusicTrack.Boss or MusicTrack.DivineGod => 1.5f, // 🔢
        MusicTrack.Victory or MusicTrack.Defeat => 1f,   // 🔢
        MusicTrack.None => 1f,                           // 🔢 loading: a música sai rápido
        _ => 2.5f,                                       // 🔢
    };

    public const float RunCrossfadeBeforeEnd = 3f; // 🔢 Run1↔Run2 começa antes do fim, sem silêncio
    public const float SwitchDebounce = 0.15f;     // 🔢 a escolha precisa ficar estável isso antes de trocar (ex.: o quadro
                                                   //    entre o Divine God morrer e a vitória ser registrada)

    // Pausa/cartas/baú abafam a música; a tela de resultado (vitória/derrota) também fecha o GameplayGate, mas não é pausa.
    public static bool ShouldMuffle(bool inRun, bool gameplayActive, bool? runResult) => inRun && !gameplayActive && !runResult.HasValue;
}

// Run1 (0) / Run2 (1): alternam ao acabar; depois de uma interrupção (noite, boss), volta a outra.
public class RunPlaylist
{
    public int Current { get; private set; }
    private bool interrupted;

    public int Next()
    {
        Current = 1 - Current;
        interrupted = false;
        return Current;
    }

    // A faixa atual foi cortada: o próximo Next() já devolve a outra (o mesmo que alternar).
    public void Interrupted() => interrupted = true;
    public bool WasInterrupted => interrupted;
}
