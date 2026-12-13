using NUnit.Framework;

// Bolsões fechados (2026-12-13): chão pequeno cercado de água/lava vira água/lava na geração. '#' = bloqueia, '.' = chão.
// Linha 0 da grade = y 0.
public class PocketFillTests
{
    private static bool[] Grid(string[] rows, out int w, out int h)
    {
        h = rows.Length; w = rows[0].Length;
        var g = new bool[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) g[y * w + x] = rows[y][x] == '#';
        return g;
    }

    private static int[] Run(string[] rows, int maxExtent, out bool[] hazard, out int w)
    {
        hazard = Grid(rows, out w, out int h);
        var src = new int[w * h];
        PocketFill.Compute(hazard, w, h, 0, 0, w, maxExtent, src);
        return src;
    }

    [Test]
    public void Small_island_inside_water_becomes_water()
    {
        var src = Run(new[] {
            "..........",
            "..........",
            "..#####...",
            "..#...#...",
            "..#...#...",
            "..#...#...",
            "..#####...",
            "..........",
            "..........",
            "..........",
        }, 12, out var hz, out int w);
        for (int y = 3; y <= 5; y++)
            for (int x = 3; x <= 5; x++)
            {
                int s = src[y * w + x];
                Assert.GreaterOrEqual(s, 0, $"({x},{y}) era bolsão e não foi preenchido");
                Assert.IsTrue(hz[s], "copia sempre uma célula que bloqueia");
            }
        Assert.AreEqual(-1, src[0], "chão aberto (encosta na borda) fica");
        Assert.AreEqual(-1, src[8 * w + 8]);
    }

    [Test]
    public void Pocket_behind_a_one_cell_gap_is_removed_and_the_gap_stays()
    {
        var src = Run(new[] {
            "..............",
            "..............",
            "..#######.....",
            "..#.....#.....",
            "..#.....#.....",
            "..#...........",
            "..#.....#.....",
            "..#.....#.....",
            "..#######.....",
            "..............",
            "..............",
            "..............",
            "..............",
            "..............",
        }, 12, out _, out int w);
        for (int y = 3; y <= 7; y++)
            for (int x = 3; x <= 7; x++)
                Assert.GreaterOrEqual(src[y * w + x], 0, $"({x},{y}) dentro do bolsão (o A* não passa na fresta)");
        Assert.AreEqual(-1, src[5 * w + 8], "a fresta em si fica");
        Assert.AreEqual(-1, src[5 * w + 9]);
        Assert.AreEqual(-1, src[12 * w + 12], "chão aberto fica");
    }

    [Test]
    public void Wide_opening_is_not_a_pocket()
    {
        var src = Run(new[] {
            "..............",
            "..............",
            "..#######.....",
            "..#.....#.....",
            "..#...........",
            "..#...........",
            "..#...........",
            "..#.....#.....",
            "..#######.....",
            "..............",
            "..............",
            "..............",
            "..............",
            "..............",
        }, 12, out _, out int w);
        for (int i = 0; i < src.Length; i++) Assert.AreEqual(-1, src[i], $"célula {i}: saída de 3 células — o A* passa");
    }

    [Test]
    public void Enclosed_area_bigger_than_the_limit_stays()
    {
        var rows = new string[24];
        for (int y = 0; y < 24; y++)
        {
            var r = new char[24];
            for (int x = 0; x < 24; x++)
                r[x] = (x >= 2 && x <= 19 && y >= 2 && y <= 19 && (x == 2 || x == 19 || y == 2 || y == 19)) ? '#' : '.';
            rows[y] = new string(r);
        }
        var src = Run(rows, 12, out _, out _);
        for (int i = 0; i < src.Length; i++) Assert.AreEqual(-1, src[i], "16×16 por dentro (14×14 andável): maior que 12, fica (o teleporte bloqueia)");
    }

    [Test]
    public void No_blocking_terrain_changes_nothing()
    {
        var src = Run(new[] { "......", "......", "......", "......", "......", "......" }, 12, out _, out _);
        foreach (int s in src) Assert.AreEqual(-1, s);
    }

    // Duas janelas diferentes (chunks vizinhos) decidem igual nas células que as duas cobrem — sem isso o bolsão
    // apareceria pela metade na divisa entre chunks.
    [Test]
    public void Overlapping_windows_agree_cell_by_cell()
    {
        bool World(int x, int y) { uint hsh = (uint)(x * 73856093 ^ y * 19349663); hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15; return hsh % 100 < 42; }
        const int core = 10, m = PocketFill.Margin, win = core + 2 * m;
        long[] Decide(int coreX, int coreY)
        {
            var hz = new bool[win * win];
            for (int y = 0; y < win; y++) for (int x = 0; x < win; x++) hz[y * win + x] = World(coreX - m + x, coreY - m + y);
            var src = new int[core * core];
            PocketFill.Compute(hz, win, win, m, m, core, PocketFill.MaxExtent, src);
            var outWorld = new long[core * core];
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i] < 0) { outWorld[i] = long.MinValue; continue; }
                int sx = coreX - m + src[i] % win, sy = coreY - m + src[i] / win;
                outWorld[i] = ((long)sx << 32) ^ (uint)sy;
            }
            return outWorld;
        }
        var a = Decide(100, 100);
        var b = Decide(105, 103);
        int filled = 0;
        for (int y = 103; y < 110; y++)
            for (int x = 105; x < 110; x++)
            {
                long va = a[(y - 100) * core + (x - 100)], vb = b[(y - 103) * core + (x - 105)];
                Assert.AreEqual(va, vb, $"célula ({x},{y})");
                if (va != long.MinValue) filled++;
            }
        Assert.Greater(filled + CountFilled(a) + CountFilled(b), 0, "o ruído precisa gerar pelo menos um bolsão pra o teste valer");
    }

    private static int CountFilled(long[] v) { int n = 0; foreach (var x in v) if (x != long.MinValue) n++; return n; }
}
