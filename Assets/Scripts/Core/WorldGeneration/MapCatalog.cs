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

    // "The_Void_Card (1)" -> "TheVoid".
    public static string KeyFromCardName(string cardName)
    {
        if (string.IsNullOrEmpty(cardName)) return DefaultMap;
        string name = System.Text.RegularExpressions.Regex.Replace(cardName, @"\s*\(\d+\)$", "");
        return name.Replace("_Card", "").Replace("_", "");
    }
}
