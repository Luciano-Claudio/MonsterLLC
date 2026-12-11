// Balanceamento ×10 (spec 8.2) — id do "disparo" de um monstro: os projéteis criados na mesma chamada levam o
// mesmo id e ignoram a piscada que o próprio disparo iniciou (HitProtectionRules.Blocks). 0 = sem disparo.
// Mesmo padrão de escopo do StatSource.Push.
public static class HitVolley
{
    private static int next;

    public static int Current { get; private set; }

    public static int NewId()
    {
        next = next == int.MaxValue ? 1 : next + 1;
        return next;
    }

    public static Scope Push(int id) => new Scope(id);

    public readonly struct Scope : System.IDisposable
    {
        private readonly int previous;
        public Scope(int id) { previous = Current; Current = id; }
        public void Dispose() => Current = previous;
    }
}
