using UnityEngine;

// Volta de pausa forçada (alpha, 2026-12-06 — "quando pausava, principalmente com bosses, o boneco
// tomava dano sem conseguir desviar"). Quando a ÚLTIMA pausa termina e alguma delas foi forçada pelo
// jogo (tela de cartas, especialização, câmera do chefe — TimeManager.PauseBy(..., forced: true)):
// - os monstros ficam parados mais 1 s (EnemyController trata como pausa), o herói já anda;
// - o herói fica 2 s sem tomar dano (HeroController.TakeDamage), piscando.
// O menu do Esc NÃO conta: pausa voluntária viraria exploit de invulnerabilidade.
// Estático (1 herói controlado); zerado ao sair da run (TimeManager.ResumeAll) — domain reload OFF.
public static class ResumeGrace
{
    public const float HeroImmuneSeconds = 2f;   // 🔢
    public const float MonsterFreezeSeconds = 1f; // 🔢

    public static float HeroImmuneRemaining { get; private set; }
    public static float MonsterFreezeRemaining { get; private set; }

    public static bool HeroImmune => HeroImmuneRemaining > 0f;
    public static bool MonstersFrozen => MonsterFreezeRemaining > 0f;

    public static void Begin()
    {
        HeroImmuneRemaining = HeroImmuneSeconds;
        MonsterFreezeRemaining = MonsterFreezeSeconds;
    }

    public static void Tick(float dt)
    {
        if (dt <= 0f) return;
        HeroImmuneRemaining = Mathf.Max(0f, HeroImmuneRemaining - dt);
        MonsterFreezeRemaining = Mathf.Max(0f, MonsterFreezeRemaining - dt);
    }

    public static void Reset()
    {
        HeroImmuneRemaining = 0f;
        MonsterFreezeRemaining = 0f;
    }
}
