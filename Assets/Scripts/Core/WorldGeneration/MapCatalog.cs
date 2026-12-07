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

    // Weather_Effects de cada mapa (2026-12-05): Heartlands = sombras de nuvem, Badlands = árido
    // (luz quente + poeira esparsa; a tempestade em camada cheia foi rejeitada); Dreadwood = chuva + trovão;
    // Ashlands = vulcânico (luz avermelhada + cinzas pretas + faíscas raras); The Void = névoa (shader) + partículas roxas.
    // os outros 3 ganham o seu depois. Mapa desconhecido = Heartlands, igual ao TierGroupOf.
    public static WeatherKind WeatherOf(string map) => TierGroupOf(map) switch
    {
        0 => WeatherKind.CloudShadows,
        1 => WeatherKind.Arid,
        2 => WeatherKind.Rain,
        3 => WeatherKind.Volcanic,
        4 => WeatherKind.VoidFog,
        _ => WeatherKind.None,
    };

    // Nome pro título do popup: "TheVoid" -> "The Void".
    public static string DisplayName(string map) =>
        string.IsNullOrEmpty(map) ? DefaultMap : System.Text.RegularExpressions.Regex.Replace(map, "(?<=[a-z])(?=[A-Z])", " ");

    // Texto dos debuffs pro popup do card (inglês, igual ao resto da UI), gerado das regras acima — nunca fica
    // diferente do que o jogo faz.
    // Tradução (Fase 1): cada linha é uma frase inteira com marcador + os valores ("+50%", "10s"), pra traduzir
    // sem quebrar a ordem das palavras. O popup colore os valores (PopupRichText.MapDebuffs).
    public readonly struct DebuffLine
    {
        public readonly LocString text;
        public readonly string[] values;
        public DebuffLine(LocString text, params string[] values) { this.text = text; this.values = values; }
    }

    public static System.Collections.Generic.List<DebuffLine> DebuffLines(string map)
    {
        var m = ModifiersOf(map);
        var lines = new System.Collections.Generic.List<DebuffLine>();
        if (m.monsterHealth != 1f || m.monsterDamage != 1f)
            lines.Add(m.monsterHealth == m.monsterDamage
                ? new DebuffLine(UiStrings.MapDebuffHpAndDamage, "+" + Pct(m.monsterHealth - 1f))
                : new DebuffLine(UiStrings.MapDebuffHpDamage, "+" + Pct(m.monsterHealth - 1f), "+" + Pct(m.monsterDamage - 1f)));
        if (m.monsterSpeed != 1f) lines.Add(new DebuffLine(UiStrings.MapDebuffSpeed, Pct(m.monsterSpeed - 1f)));
        if (m.healMultiplier != 1f) lines.Add(new DebuffLine(UiStrings.MapDebuffHeal, Pct(1f - m.healMultiplier)));
        if (m.lootLifetime > 0f) lines.Add(new DebuffLine(UiStrings.MapDebuffLoot, $"{m.lootLifetime:0}s"));
        if (m.alwaysNight) lines.Add(new DebuffLine(UiStrings.MapDebuffNight));
        return lines;
    }

    public static string DebuffText(string map, System.Func<LocString, string> tr = null)
    {
        var lines = DebuffLines(map);
        if (lines.Count == 0) return UiStrings.MapNoDebuffs.In(tr);
        var parts = lines.ConvertAll(l => string.Format(l.text.In(tr), l.values));
        return UiStrings.MapDebuffs.In(tr) + "\n- " + string.Join("\n- ", parts);
    }

    private static string Pct(float fraction) =>
        (fraction * 100f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";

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

public enum WeatherKind { None, CloudShadows, Arid, Rain, Volcanic, VoidFog }
