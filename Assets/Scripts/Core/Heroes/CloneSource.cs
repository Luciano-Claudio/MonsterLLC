using System;
using UnityEngine;

// Clone = reflexo do herói (2026-12-10, docs/superpowers/specs/2026-12-10-clone-reflexo-design.md).
// Estado de UM clone vivo: energia própria (começa em 0), Shift, Avatar e relógios. Enquanto o clone age (golpe, ult,
// Shift, efeito de carta), ele fica "ativo" em CloneSource.Current (Enter/Dispose); os projéteis guardam a fonte do
// lançamento e reentram nela ao acertar. Assim o HeroDamage sabe que o acerto é do clone: energia e abates vão para o
// clone, e nada do estado próprio do herói (roubo de vida, Fever, recarga do Shift...) muda.
public sealed class CloneSource
{
    public object Body;              // PetController do clone (Core não conhece o tipo)
    public Func<bool> IsAlive;       // nulo = morto
    public Vector2? AimPoint;        // Ultimate manual com mouse: ponto do mundo clicado (nulo = automático/controle)
    public bool Feral;               // Druid: forma em que o clone nasceu
    public float Energy;
    public float EnergyMax;
    public float LockoutRemaining;   // janela pós-ult sem energia por abate (igual ao herói)
    public float ShiftRemaining;     // Fúria/Rugido do clone ainda valendo
    public float ShiftSinceLast;     // segundos desde o último Shift do clone
    public float AvatarScale = 1f;
    public int PrimaryHits;          // contador próprio do Echo Fang ("a cada N acertos")

    public bool Alive => IsAlive != null && IsAlive();

    // Abate do clone: mesma conta do herói (gainFactor = multiplicadores do herói já multiplicados).
    public void AddKillEnergy(int energyValue, float gainFactor)
    {
        if (!Alive || LockoutRemaining > 0f || energyValue <= 0) return;
        Energy = Mathf.Min(EnergyMax, Energy + Mathf.Round(energyValue * gainFactor));
    }

    public void AddEnergyPercent(float percent)
    {
        if (!Alive || percent <= 0f) return;
        Energy = Mathf.Min(EnergyMax, Energy + EnergyMax * percent / 100f);
    }

    // ---------- Fonte ativa ----------
    public static CloneSource Current { get; private set; }

    public static Scope Enter(CloneSource source)
    {
        var scope = new Scope(Current);
        Current = source;
        return scope;
    }

    public readonly struct Scope : IDisposable
    {
        private readonly CloneSource previous;
        public Scope(CloneSource previous) { this.previous = previous; }
        public void Dispose() => Current = previous;
    }

    // Domain reload desligado: nunca sobra uma fonte de uma run para a outra.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetCurrent() => Current = null;

    // Acerto do herói (fonte nula) mexe no estado próprio do herói; acerto do clone, não.
    public static bool HitAffectsHeroSelf(CloneSource source) => source == null;
}
