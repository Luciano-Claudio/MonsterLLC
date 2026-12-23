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

    // Regras de cada mapa (2026-12-08, docs/superpowers/specs/2026-12-08-mapas-desafios-design.md): cada mapa tem a
    // SUA regra, nada acumula. Heartlands = normal; Badlands = começa com 1 de 3 cartas mega; Dreadwood = cura pela
    // metade (e começa com 1 carta de atributo); Ashlands = cartas do céu; The Void = sempre noite + eventos.
    // Vida/dano/velocidade dos monstros: ver Harder.
    public static MapModifiers ModifiersOf(string map)
    {
        var m = MapModifiers.None;
        switch (Maps[TierGroupOf(map)])
        {
            case "Badlands": Harder(ref m, 2f, 1.5f); break;
            case "Dreadwood": Harder(ref m, 2.5f, 2f); m.healMultiplier = 0.5f; break;
            case "Ashlands": Harder(ref m, 3f, 2.5f); m.skyCards = true; break;
            case "TheVoid": Harder(ref m, 3.5f, 3f); m.alwaysNight = true; m.randomEvents = true; break;
        }
        return m;
    }

    // 2026-12-23 (feedback): dificuldade sobe mapa a mapa — Heartlands igual; depois +100/150/200/250% vida,
    // +50/100/150/200% dano e sempre +25% velocidade. Cada mapa mantém a sua regra própria.
    public const float HarderMapSpeed = 1.25f;
    private static void Harder(ref MapModifiers m, float health, float damage)
    {
        m.monsterHealth = health; m.monsterDamage = damage; m.monsterSpeed = HarderMapSpeed;
    }

    // Escolha de carta que abre logo no começo da run (depois da especialização).
    public static MapStartOffer StartOfferOf(string map) => Maps[TierGroupOf(map)] switch
    {
        "Badlands" => MapStartOffer.MegaUpgrades,
        "Dreadwood" => MapStartOffer.Stats,
        _ => MapStartOffer.None,
    };

    // Card Random do Map_Painel: sorteia 1 dos 5 mapas (Heartlands incluído) e o gold da run vale +50%.
    public const string RandomMap = "Random";
    public const float RandomGoldFactor = 1.5f;

    public static bool IsRandom(string key) => key == RandomMap;

    // random01 em [0,1) — quem chama passa Random.value.
    public static string PickRandom(float random01) =>
        Maps[UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt(random01 * Maps.Length), 0, Maps.Length - 1)];

    // Mapa de verdade da run: o card Random vira um dos 5 sorteado (random = true); vazio = Heartlands.
    public static string ResolveRunMap(string chosen, float random01, out bool random)
    {
        random = IsRandom(chosen);
        if (random) return PickRandom(random01);
        return string.IsNullOrEmpty(chosen) ? DefaultMap : chosen;
    }

    // Gold coletado: na run Random vale 1,5×, arredondado pra cima (1 vira 2).
    public static long GoldFor(long gold, bool randomRun) =>
        randomRun && gold > 0 ? (long)System.Math.Ceiling(gold * (double)RandomGoldFactor - 0.0001) : gold;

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
        if (m.monsterHealth != 1f && m.monsterDamage == 1f)
            lines.Add(new DebuffLine(UiStrings.MapDebuffHp, "+" + Pct(m.monsterHealth - 1f)));
        else if (m.monsterHealth != 1f || m.monsterDamage != 1f)
            lines.Add(m.monsterHealth == m.monsterDamage
                ? new DebuffLine(UiStrings.MapDebuffHpAndDamage, "+" + Pct(m.monsterHealth - 1f))
                : new DebuffLine(UiStrings.MapDebuffHpDamage, "+" + Pct(m.monsterHealth - 1f), "+" + Pct(m.monsterDamage - 1f)));
        if (m.monsterSpeed != 1f) lines.Add(new DebuffLine(UiStrings.MapDebuffSpeed, Pct(m.monsterSpeed - 1f)));
        if (m.healMultiplier != 1f) lines.Add(new DebuffLine(UiStrings.MapDebuffHeal, Pct(1f - m.healMultiplier)));
        if (m.lootLifetime > 0f) lines.Add(new DebuffLine(UiStrings.MapDebuffLoot, $"{m.lootLifetime:0}s"));
        if (m.alwaysNight) lines.Add(new DebuffLine(UiStrings.MapDebuffNight));
        if (m.skyCards) lines.Add(new DebuffLine(UiStrings.MapDebuffSkyCardMonster));
        if (m.randomEvents) lines.Add(new DebuffLine(UiStrings.MapDebuffVoidEvents));
        return lines;
    }

    // Vantagem do mapa (2026-12-08): a escolha de carta do começo da run.
    public static System.Collections.Generic.List<DebuffLine> BonusLines(string map)
    {
        var lines = new System.Collections.Generic.List<DebuffLine>();
        switch (StartOfferOf(map))
        {
            case MapStartOffer.MegaUpgrades: lines.Add(new DebuffLine(UiStrings.MapBonusMegaCard)); break;
            case MapStartOffer.Stats: lines.Add(new DebuffLine(UiStrings.MapBonusStatCard)); break;
        }
        if (ModifiersOf(map).skyCards) lines.Add(new DebuffLine(UiStrings.MapBonusSkyCards));
        if (ModifiersOf(map).randomEvents) lines.Add(new DebuffLine(UiStrings.MapBonusVoidEvents));
        return lines;
    }

    public static string RandomText(System.Func<LocString, string> tr = null) =>
        string.Format(UiStrings.MapRandom.In(tr), "+" + Pct(RandomGoldFactor - 1f));

    public static string DebuffText(string map, System.Func<LocString, string> tr = null)
    {
        var lines = DebuffLines(map);
        if (lines.Count == 0) return UiStrings.MapNoDebuffs.In(tr);
        var parts = lines.ConvertAll(l => string.Format(l.text.In(tr), l.values));
        return UiStrings.MapDebuffs.In(tr) + "\n- " + string.Join("\n- ", parts);
    }

    private static string Pct(float fraction) =>
        NumberText.Format(fraction * 100f, "0.#") + "%";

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
    public bool randomEvents;    // The Void (entrega 3): evento aleatório a cada 60 s (VoidEventDirector)
    public bool skyCards;        // Ashlands (entrega 2): cartas caem do céu perto do herói (SkyCardDropper)

    public static MapModifiers None => new MapModifiers { monsterHealth = 1f, monsterDamage = 1f, monsterSpeed = 1f, healMultiplier = 1f };
}

public enum MapStartOffer { None, MegaUpgrades, Stats }

public enum WeatherKind { None, CloudShadows, Arid, Rain, Volcanic, VoidFog }
