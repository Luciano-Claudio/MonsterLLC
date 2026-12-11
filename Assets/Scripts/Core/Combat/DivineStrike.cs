// Balanceamento ×10 (spec 7, provisório até o jogo estar balanceado): qualquer golpe do Divine God mata o herói na
// hora — ignora piscada, golpe único, escudo, redução, imunidades, Última Brasa e Ressurreição. Quem bate (golpe,
// raio, contato) abre este escopo em volta do TakeDamage. Contador, não bool: escopos aninhados não se apagam.
public static class DivineStrike
{
    private static int depth;

    public static bool Active => depth > 0;

    public static Scope Push() { depth++; return new Scope(true); }

    public static void Reset() => depth = 0;

    public readonly struct Scope : System.IDisposable
    {
        private readonly bool open;
        public Scope(bool open) { this.open = open; }
        public void Dispose() { if (open && depth > 0) depth--; }
    }
}
