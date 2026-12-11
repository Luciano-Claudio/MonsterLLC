// Resumo final da run (feedback alpha 0.3): etiqueta de "quem causou" o dano/cura que está acontecendo
// agora — mesmo padrão do DamageTextFlags.Crit. Quem causa dano/cura liga a etiqueta em volta da chamada
// (using StatSource.Push(...)); o RunStats lê StatSource.Current nos pontos centrais. Sem etiqueta = Outros.
public static class StatSource
{
    public const string Other = "other";
    public const string Pet = "pet";
    public const string Clone = "clone";
    public const string Perk = "perk";
    public const string Base = "base";
    public const string Regen = "regen";
    public const string Pickup = "pickup";
    public const string Blink = "blink";        // balanceamento ×10: golpe bloqueado pela piscada (evitado)
    public const string OneShotGuard = "oneshot"; // balanceamento ×10: corte da proteção contra golpe único (evitado)
    public const string Environment = "env"; // dano do mapa (chuva de meteoros): não é do herói, fora do resumo

    public static string Skill(int slot) => "skill:" + slot;
    // Botão → slot do HUD (0 primário, 1 Shift, 2 Ultimate). No Bombardier a bomba já é CardAbility.Primary
    // e o pulso CardAbility.Ultimate, então a ordem do HUD sai certa sem caso especial.
    public static string SkillFor(CardAbility ability) => ability switch
    {
        CardAbility.Primary => Skill(0),
        CardAbility.Shift => Skill(1),
        CardAbility.Ultimate => Skill(2),
        _ => Other,
    };
    private static readonly System.Collections.Generic.Dictionary<string, string> cardIds = new();
    public static string Card(string cardId)
    {
        if (cardId == null) return Other;
        if (!cardIds.TryGetValue(cardId, out var id)) cardIds[cardId] = id = "card:" + cardId;
        return id;
    }
    public static string Dot(StatusEffectType type) => "dot:" + type;
    public static string Shop(string stat) => "shop:" + stat;
    public static string Enemy(string name) => "enemy:" + name;

    public static string Current { get; private set; }

    public static Scope Push(string id) => new Scope(id);

    public static void ResetCurrent() => Current = null;

    public readonly struct Scope : System.IDisposable
    {
        private readonly string previous;
        public Scope(string id) { previous = Current; Current = id; }
        public void Dispose() => Current = previous;
    }
}
