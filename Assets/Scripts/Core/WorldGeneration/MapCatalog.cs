// 2026-12-05 — mapas do Map_Painel (Main_Menu). Cada mapa é um bioma inteiro (por enquanto só terreno; os debuffs
// de cada mapa vêm depois). A chave é o nome do card sem "_Card" e sem "_" (ex.: "The_Void_Card" -> "TheVoid"),
// igual à chave do popup de hover (WorldDisplayTableSO). Grupo = índice de ChunkTerrainGenerator.tierBiomes.
public static class MapCatalog
{
    public const string DefaultMap = "Heartlands";

    public static readonly string[] Maps = { "Heartlands", "Badlands", "Dreadwood", "Ashlands", "TheVoid" };

    // Heartlands = Tier1 Nature, Badlands = Tier2-3 Desert, Dreadwood = Tier4-5 Corruption Forest,
    // Ashlands = Tier6-8 Fire, TheVoid = Tier9 Nightmare. Mapa desconhecido (ex.: save antigo "Tower") = Heartlands.
    public static int TierGroupOf(string map)
    {
        for (int i = 0; i < Maps.Length; i++)
            if (Maps[i] == map) return i;
        return 0;
    }

    // Debuffs de cada mapa (2026-12-05, pedido do usuário). Acumulam do 2º mapa em diante:
    // Heartlands = normal; Badlands = monstros +50% vida/dano e +25% velocidade; Dreadwood = + cura das cartas e da
    // Meat pela metade; Ashlands = + loot do chão some após 10 s sem coleta; The Void = + sempre noite.
    public static MapModifiers ModifiersOf(string map)
    {
        int tier = TierGroupOf(map);
        var m = MapModifiers.None;
        if (tier >= 1) { m.monsterHealth = 1.5f; m.monsterDamage = 1.5f; m.monsterSpeed = 1.25f; }
        if (tier >= 2) m.healMultiplier = 0.5f;
        if (tier >= 3) m.lootLifetime = 10f;
        if (tier >= 4) m.alwaysNight = true;
        return m;
    }

    // "The_Void_Card (1)" -> "TheVoid".
    public static string KeyFromCardName(string cardName)
    {
        if (string.IsNullOrEmpty(cardName)) return DefaultMap;
        string name = System.Text.RegularExpressions.Regex.Replace(cardName, @"\s*\(\d+\)$", "");
        return name.Replace("_Card", "").Replace("_", "");
    }
}

public struct MapModifiers
{
    public float monsterHealth;  // multiplica vida dos monstros (bosses inclusos)
    public float monsterDamage;  // multiplica dano dos monstros
    public float monsterSpeed;   // multiplica velocidade dos monstros
    public float healMultiplier; // cura das cartas e da Meat
    public float lootLifetime;   // segundos até o loot do chão sumir (0 = nunca some)
    public bool alwaysNight;

    public static MapModifiers None => new MapModifiers { monsterHealth = 1f, monsterDamage = 1f, monsterSpeed = 1f, healMultiplier = 1f };
}
