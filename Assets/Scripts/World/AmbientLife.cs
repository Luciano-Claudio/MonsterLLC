using System.Collections.Generic;
using UnityEngine;

// 2026-12-05 — etapa 6 do polimento visual (docs/superpowers/specs/2026-12-05-etapa6-ambiente-vivo-design.md):
// vida do ambiente por mapa, criada pelo WeatherEffects.Begin e destruída junto com os outros efeitos.
// - Bandos pousados (corvos no Heartlands/Badlands, morcegos no Dreadwood) que levantam voo com o herói perto.
// - Pegadas do herói na areia (Badlands) e na lama (Dreadwood).
// - Poças com ondinhas (Dreadwood) e pedrinhas flutuando (TheVoid).
// Tudo em pontos fixos do mundo (sorteio por célula, sempre igual no mesmo lugar), só perto da câmera, com pool e
// teto fixo, sem collider e sem luz. Pausa congela. Arte por código (exceto o morcego, BatFlyIdle do bestiário).
public class AmbientLife : MonoBehaviour
{
    public const int MaxFlocks = 3, BirdsPerFlock = 4, MaxPrints = 40, MaxPuddles = 10, MaxPebbles = 16;
    public const float FlockCell = 24f, FlockChance = 0.25f;
    public const float PuddleCell = 6f, PuddleChance = 0.12f;
    public const float PebbleCell = 5f, PebbleChance = 0.3f;
    public const float StepDistance = 0.35f, PrintLife = 3f;
    public const float FleeSpeed = 7f, FleeLife = 3f;
    public const int PebbleOrder = -40, PrintOrder = -92, RippleOrder = -93, PuddleOrder = -94, PerchedOrder = 0, FlyingOrder = 1000;
    private const float Ppu = AmbientRules.PixelsPerUnit;
    private const string Layer = "Foreground";

    private static readonly Color CrowBody = new(0.07f, 0.07f, 0.09f);
    private static readonly Color CrowBeak = new(0.3f, 0.26f, 0.16f);
    private static readonly Color BatTint = new(0.35f, 0.3f, 0.4f);
    private static readonly Color SandPrint = new(0.55f, 0.42f, 0.3f, 0.6f);
    private static readonly Color MudPrint = new(0.12f, 0.1f, 0.08f, 0.7f);
    private static readonly Color PuddleFill = new(0.16f, 0.18f, 0.24f, 0.6f);
    private static readonly Color PuddleRim = new(0.42f, 0.47f, 0.56f, 0.55f);
    private static readonly Color RippleColor = new(0.62f, 0.67f, 0.78f, 0.6f);
    private static readonly Color PebbleColor = new(0.32f, 0.22f, 0.42f);
    private static readonly Color PebbleLight = new(0.5f, 0.38f, 0.62f);
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.35f);

    private int seed;
    private bool flocksOn, batsOn, printsOn, puddlesOn, pebblesOn;
    private Color printColor;
    private readonly List<Object> owned = new();

    // ---------- bandos ----------
    private enum FlockState { Perched, Fleeing, Gone }
    private class Flock
    {
        public Vector2Int cell;
        public bool used;
        public FlockState state;
        public Vector2 center;
        public int count;
        public float age;
        public readonly SpriteRenderer[] birds = new SpriteRenderer[BirdsPerFlock];
        public readonly Vector2[] pos = new Vector2[BirdsPerFlock];
        public readonly Vector2[] vel = new Vector2[BirdsPerFlock];
        public readonly float[] delay = new float[BirdsPerFlock];
        public readonly float[] phase = new float[BirdsPerFlock];
    }
    private readonly Flock[] flocks = new Flock[MaxFlocks];
    private Sprite[] crowPerched, crowFlying, batFrames;

    // ---------- pegadas ----------
    private SpriteRenderer[] prints;
    private float[] printAge;
    private Vector2 lastHero;
    private bool hasLastHero;
    private float stepAccum;
    private int stepSide = 1;

    // ---------- poças e pedrinhas (pontos fixos por célula) ----------
    private class Spot
    {
        public Vector2Int cell;
        public bool used;
        public Vector2 basePos;
        public float phase;
        public int variant;
        public SpriteRenderer main, extra;
    }
    private readonly Spot[] puddles = new Spot[MaxPuddles];
    private readonly Spot[] pebbles = new Spot[MaxPebbles];
    private Sprite[] puddleSprites;          // 2 tamanhos
    private Sprite[][] rippleSprites;        // [tamanho][quadro 0..2]
    private Sprite[] pebbleSprites;          // 3 formatos
    private Sprite pebbleShadow, printSprite;

    private float time;
    private readonly HashSet<Vector2Int> cellScratch = new();

    public int ActiveFlocks { get { int n = 0; foreach (var f in flocks) if (f.used) n++; return n; } }
    public int FleeingFlocks { get { int n = 0; foreach (var f in flocks) if (f.used && f.state == FlockState.Fleeing) n++; return n; } }
    public int VisibleBirds { get { int n = 0; foreach (var f in flocks) foreach (var b in f.birds) if (b.enabled) n++; return n; } }
    public int ActivePrints { get { int n = 0; if (prints != null) foreach (var p in prints) if (p.enabled) n++; return n; } }
    public int ActivePuddles { get { int n = 0; foreach (var s in puddles) if (s != null && s.used) n++; return n; } }
    public int ActivePebbles { get { int n = 0; foreach (var s in pebbles) if (s != null && s.used) n++; return n; } }

    // Nulo nos mapas sem vida de ambiente (Ashlands: o calor fica no LavaGlow).
    public static AmbientLife Create(Transform parent, WeatherKind kind, int seed)
    {
        bool crows = kind == WeatherKind.CloudShadows || kind == WeatherKind.Arid;
        bool bats = kind == WeatherKind.Rain;
        bool printsMap = kind == WeatherKind.Arid || kind == WeatherKind.Rain;
        bool puddlesMap = kind == WeatherKind.Rain;
        bool pebblesMap = kind == WeatherKind.VoidFog;
        if (!crows && !bats && !printsMap && !pebblesMap) return null;
        var go = new GameObject("Ambient_Life");
        if (parent != null) go.transform.SetParent(parent, false);
        var a = go.AddComponent<AmbientLife>();
        a.Build(seed, crows || bats, bats, printsMap, puddlesMap, pebblesMap, kind == WeatherKind.Arid ? SandPrint : MudPrint);
        return a;
    }

    public void Build(int worldSeed, bool flocksEnabled, bool useBats, bool printsEnabled, bool puddlesEnabled, bool pebblesEnabled, Color footprintColor)
    {
        seed = worldSeed;
        flocksOn = flocksEnabled; batsOn = useBats; printsOn = printsEnabled; puddlesOn = puddlesEnabled; pebblesOn = pebblesEnabled;
        printColor = footprintColor;

        if (flocksOn)
        {
            if (batsOn)
            {
                var art = AmbientArt.Load();
                batFrames = art != null ? art.batFrames : null;
                if (batFrames == null || batFrames.Length == 0) flocksOn = false; // sem arte, sem morcego
            }
            else BuildCrowSprites();
            for (int i = 0; i < MaxFlocks; i++)
            {
                var f = new Flock();
                for (int b = 0; b < BirdsPerFlock; b++) f.birds[b] = NewRenderer("Bird_" + i + "_" + b, PerchedOrder);
                flocks[i] = f;
            }
        }
        else for (int i = 0; i < MaxFlocks; i++) flocks[i] = new Flock();

        if (printsOn)
        {
            printSprite = MakeSprite(Fill(2, 1, (x, y) => Color.white), 2, 1, new Vector2(0.5f, 0.5f));
            prints = new SpriteRenderer[MaxPrints];
            printAge = new float[MaxPrints];
            for (int i = 0; i < MaxPrints; i++)
            {
                prints[i] = NewRenderer("Print_" + i, PrintOrder);
                prints[i].sprite = printSprite;
                printAge[i] = PrintLife;
            }
        }

        if (puddlesOn)
        {
            puddleSprites = new Sprite[2];
            rippleSprites = new Sprite[2][];
            var sizes = new[] { new Vector2Int(12, 6), new Vector2Int(16, 8) };
            for (int s = 0; s < 2; s++)
            {
                int w = sizes[s].x, h = sizes[s].y;
                puddleSprites[s] = MakeSprite(Fill(w, h, (x, y) =>
                    !InEllipse(x, y, w, h, 1f) ? Color.clear : (!InEllipse(x, y + 1, w, h, 1f) ? PuddleRim : PuddleFill)), w, h, new Vector2(0.5f, 0.5f));
                rippleSprites[s] = new Sprite[3];
                for (int f = 0; f < 3; f++)
                {
                    float r = 0.35f + 0.3f * f;
                    rippleSprites[s][f] = MakeSprite(Fill(w, h, (x, y) =>
                        InEllipse(x, y, w, h, r) && !InEllipseInner(x, y, w, h, r) ? RippleColor : Color.clear), w, h, new Vector2(0.5f, 0.5f));
                }
            }
            for (int i = 0; i < MaxPuddles; i++)
                puddles[i] = new Spot { main = NewRenderer("Puddle_" + i, PuddleOrder), extra = NewRenderer("Ripple_" + i, RippleOrder) };
        }

        if (pebblesOn)
        {
            var shapes = new[] { new Vector2Int(2, 2), new Vector2Int(3, 2), new Vector2Int(4, 3) };
            pebbleSprites = new Sprite[3];
            for (int s = 0; s < 3; s++)
            {
                int w = shapes[s].x, h = shapes[s].y;
                pebbleSprites[s] = MakeSprite(Fill(w, h, (x, y) =>
                {
                    bool corner = w > 2 && h > 2 && (x == 0 || x == w - 1) && y == h - 1; // só os cantos de cima arredondados
                    if (corner) return Color.clear;
                    return y == h - 1 && x < w - 1 ? PebbleLight : PebbleColor;
                }), w, h, new Vector2(0.5f, 0f));
            }
            pebbleShadow = MakeSprite(Fill(3, 1, (x, y) => ShadowColor), 3, 1, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < MaxPebbles; i++)
                pebbles[i] = new Spot { main = NewRenderer("Pebble_" + i, PebbleOrder), extra = NewRenderer("PebbleShadow_" + i, PuddleOrder) };
        }
    }

    private void LateUpdate()
    {
        if (!GameplayGate.IsActive) return; // pausa congela
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;
        var hero = HeroController.Instance;
        Vector2? heroPos = hero != null ? (Vector2)hero.transform.position : null;
        Step(cam.transform.position, new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize), heroPos, Time.deltaTime);
    }

    // Público pro eval.
    public void Step(Vector2 camCenter, Vector2 halfSize, Vector2? hero, float dt)
    {
        time += dt;
        if (flocksOn) TickFlocks(camCenter, halfSize, hero, dt);
        if (printsOn) TickPrints(hero, dt);
        if (puddlesOn) TickSpots(puddles, PuddleCell, PuddleChance, 1, camCenter, halfSize, PlacePuddle, AnimatePuddle);
        if (pebblesOn) TickSpots(pebbles, PebbleCell, PebbleChance, 2, camCenter, halfSize, PlacePebble, AnimatePebble);
    }

    // ---------- bandos ----------
    private void TickFlocks(Vector2 c, Vector2 half, Vector2? hero, float dt)
    {
        var rect = CellRect(c, half, FlockCell);
        foreach (var f in flocks)
        {
            if (!f.used || rect.Contains(f.cell)) continue;
            f.used = false; // área saiu da tela: o bando volta a existir quando ela entrar de novo
            foreach (var b in f.birds) b.enabled = false;
        }
        for (int y = rect.yMin; y < rect.yMax; y++)
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                var cell = new Vector2Int(x, y);
                if (AmbientRules.CellRoll(cell, seed, 0) >= FlockChance || HasFlock(cell)) continue;
                var free = FreeFlock();
                if (free == null) break;
                SpawnFlock(free, cell);
            }
        foreach (var f in flocks) if (f.used) TickFlock(f, hero, dt);
    }

    private bool HasFlock(Vector2Int cell) { foreach (var f in flocks) if (f.used && f.cell == cell) return true; return false; }
    private Flock FreeFlock() { foreach (var f in flocks) if (!f.used) return f; return null; }

    private void SpawnFlock(Flock f, Vector2Int cell)
    {
        f.used = true;
        f.cell = cell;
        f.state = FlockState.Perched;
        f.age = 0f;
        f.center = AmbientRules.CellPoint(cell, FlockCell, seed, 0);
        f.count = 2 + Mathf.FloorToInt(AmbientRules.CellRoll(cell, seed, 3) * 3f); // 2–4
        for (int b = 0; b < BirdsPerFlock; b++)
        {
            float h1 = WorldHash.Hash2DFloat(cell.x * 4 + b, cell.y, channel: 1101, seed: seed);
            float h2 = WorldHash.Hash2DFloat(cell.x, cell.y * 4 + b, channel: 1102, seed: seed);
            f.pos[b] = f.center + new Vector2((h1 - 0.5f) * 3f, (h2 - 0.5f) * 1.5f);
            f.phase[b] = h1 * 10f;
            f.delay[b] = h2 * 0.25f;
            f.vel[b] = Vector2.zero;
            var r = f.birds[b];
            r.enabled = b < f.count;
            r.sortingOrder = PerchedOrder;
            r.flipX = h1 > 0.5f;
            r.color = batsOn ? BatTint : Color.white;
            Place(r, f.pos[b]);
        }
    }

    private void TickFlock(Flock f, Vector2? hero, float dt)
    {
        if (f.state == FlockState.Gone) return;
        if (f.state == FlockState.Perched)
        {
            if (hero.HasValue && AmbientRules.ShouldFlee(Vector2.Distance(hero.Value, f.center))) StartFlee(f, hero.Value);
            else
            {
                for (int b = 0; b < f.count; b++)
                {
                    var r = f.birds[b];
                    if (batsOn)
                    {
                        r.sprite = BatFrame(b, f.phase[b]);
                        Place(r, f.pos[b] + new Vector2(0f, AmbientRules.BobPx(time, f.phase[b]) / Ppu));
                    }
                    else r.sprite = Mathf.Repeat(time + f.phase[b], 2.5f) < 0.3f ? crowPerched[1] : crowPerched[0]; // bica o chão de vez em quando
                }
                return;
            }
        }
        f.age += dt;
        bool anyVisible = false;
        for (int b = 0; b < f.count; b++)
        {
            var r = f.birds[b];
            if (!r.enabled) continue;
            if (f.age < f.delay[b]) { anyVisible = true; continue; }
            f.pos[b] += f.vel[b] * dt;
            r.sprite = batsOn ? BatFrame(b, f.phase[b]) : crowFlying[Mathf.FloorToInt((time + f.phase[b]) / 0.1f) % 2];
            Place(r, f.pos[b]);
            if (f.age >= FleeLife) r.enabled = false; else anyVisible = true;
        }
        if (!anyVisible) f.state = FlockState.Gone; // fica "usado" até a área sair da tela (não volta na cara do herói)
    }

    private void StartFlee(Flock f, Vector2 hero)
    {
        f.state = FlockState.Fleeing;
        f.age = 0f;
        for (int b = 0; b < f.count; b++)
        {
            Vector2 away = f.pos[b] - hero;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.right;
            Vector2 dir = (away.normalized + new Vector2(0f, 0.8f)).normalized;
            float spread = (f.phase[b] % 1f - 0.5f) * 40f * Mathf.Deg2Rad;
            float cs = Mathf.Cos(spread), sn = Mathf.Sin(spread);
            dir = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
            f.vel[b] = dir * FleeSpeed * (0.85f + 0.3f * (f.phase[b] % 1f));
            var r = f.birds[b];
            r.sortingOrder = FlyingOrder;
            r.flipX = batsOn ? false : dir.x < 0f;
        }
    }

    private Sprite BatFrame(int b, float phase) => batFrames[Mathf.FloorToInt((time + phase) / 0.1f) % batFrames.Length];

    // ---------- pegadas ----------
    private void TickPrints(Vector2? hero, float dt)
    {
        for (int i = 0; i < MaxPrints; i++)
        {
            if (printAge[i] >= PrintLife) continue;
            printAge[i] += dt;
            if (printAge[i] >= PrintLife) { prints[i].enabled = false; continue; }
            var col = printColor;
            col.a *= PixelFxRules.AlphaStep(printAge[i] / PrintLife);
            prints[i].color = col;
        }
        if (!hero.HasValue) { hasLastHero = false; return; }
        Vector2 h = hero.Value;
        if (!hasLastHero) { lastHero = h; hasLastHero = true; return; }
        Vector2 delta = h - lastHero;
        lastHero = h;
        float d = delta.magnitude;
        if (d > 2f) { stepAccum = 0f; return; } // teleporte/renascer: não risca o chão
        stepAccum += d;
        if (stepAccum < StepDistance || d <= 0f) return;
        stepAccum -= StepDistance;
        Vector2 side = new Vector2(-delta.y, delta.x).normalized * (stepSide / Ppu);
        stepSide = -stepSide;
        int slot = PixelFxRules.PickSlot(printAge, FilledLife());
        printAge[slot] = 0f;
        prints[slot].color = printColor;
        prints[slot].enabled = true;
        Place(prints[slot], h + side);
    }

    private float[] lifeScratch;
    private float[] FilledLife()
    {
        if (lifeScratch == null) { lifeScratch = new float[MaxPrints]; for (int i = 0; i < MaxPrints; i++) lifeScratch[i] = PrintLife; }
        return lifeScratch;
    }

    // ---------- poças e pedrinhas ----------
    private void TickSpots(Spot[] spots, float cellSize, float chance, int channel, Vector2 c, Vector2 half,
        System.Action<Spot> place, System.Action<Spot> animate)
    {
        var rect = CellRect(c, half, cellSize);
        foreach (var s in spots)
        {
            if (!s.used || rect.Contains(s.cell)) continue;
            s.used = false;
            s.main.enabled = false;
            s.extra.enabled = false;
        }
        cellScratch.Clear();
        foreach (var s in spots) if (s.used) cellScratch.Add(s.cell);
        for (int y = rect.yMin; y < rect.yMax; y++)
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                var cell = new Vector2Int(x, y);
                if (cellScratch.Contains(cell) || AmbientRules.CellRoll(cell, seed, channel) >= chance) continue;
                Spot free = null;
                foreach (var s in spots) if (!s.used) { free = s; break; }
                if (free == null) break;
                free.used = true;
                free.cell = cell;
                free.basePos = AmbientRules.CellPoint(cell, cellSize, seed, channel);
                free.phase = AmbientRules.CellRoll(cell, seed, channel + 10) * 3f;
                free.variant = Mathf.FloorToInt(AmbientRules.CellRoll(cell, seed, channel + 20) * 3f);
                cellScratch.Add(cell);
                place(free);
            }
        foreach (var s in spots) if (s.used) animate(s);
    }

    private void PlacePuddle(Spot s)
    {
        int size = s.variant % 2;
        s.main.sprite = puddleSprites[size];
        s.main.color = Color.white;
        s.main.enabled = true;
        Place(s.main, s.basePos);
        Place(s.extra, s.basePos);
    }

    private void AnimatePuddle(Spot s)
    {
        int f = AmbientRules.RippleFrame(time, s.phase);
        if (f < 0) { s.extra.enabled = false; return; }
        s.extra.sprite = rippleSprites[s.variant % 2][f];
        s.extra.enabled = true;
    }

    private void PlacePebble(Spot s)
    {
        s.main.sprite = pebbleSprites[Mathf.Clamp(s.variant, 0, 2)];
        s.main.color = Color.white;
        s.main.enabled = true;
        s.extra.sprite = pebbleShadow;
        s.extra.color = Color.white;
        s.extra.enabled = true;
        Place(s.extra, s.basePos);
        AnimatePebble(s);
    }

    private void AnimatePebble(Spot s) =>
        Place(s.main, s.basePos + new Vector2(0f, (4 + AmbientRules.BobPx(time, s.phase)) / Ppu));

    // ---------- utilidades ----------
    private static RectInt CellRect(Vector2 c, Vector2 half, float cellSize)
    {
        Vector2 min = c - half - Vector2.one * cellSize * 0.5f, max = c + half + Vector2.one * cellSize * 0.5f;
        int x0 = Mathf.FloorToInt(min.x / cellSize), y0 = Mathf.FloorToInt(min.y / cellSize);
        int x1 = Mathf.FloorToInt(max.x / cellSize), y1 = Mathf.FloorToInt(max.y / cellSize);
        return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    private static void Place(SpriteRenderer r, Vector2 p)
    {
        Vector2 s = CloudShadowRules.SnapToPixel(p, Ppu);
        r.transform.position = new Vector3(s.x, s.y, 0f);
    }

    private SpriteRenderer NewRenderer(string name, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sortingLayerName = Layer;
        r.sortingOrder = order;
        r.enabled = false;
        return r;
    }

    private static bool InEllipse(int x, int y, int w, int h, float r)
    {
        float rx = w * 0.5f * r, ry = h * 0.5f * r;
        if (rx <= 0f || ry <= 0f) return false;
        float dx = (x + 0.5f - w * 0.5f) / rx, dy = (y + 0.5f - h * 0.5f) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    // Miolo do anel: elipse 1 px menor nos dois raios.
    private static bool InEllipseInner(int x, int y, int w, int h, float r)
    {
        float rx = w * 0.5f * r - 1f, ry = h * 0.5f * r - 1f;
        if (rx <= 0f || ry <= 0f) return false;
        float dx = (x + 0.5f - w * 0.5f) / rx, dy = (y + 0.5f - h * 0.5f) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    private static Color[] Fill(int w, int h, System.Func<int, int, Color> f)
    {
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x, y);
        return px;
    }

    private Sprite MakeSprite(Color[] px, int w, int h, Vector2 pivot)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels(px);
        t.Apply();
        var s = Sprite.Create(t, new Rect(0, 0, w, h), pivot, Ppu);
        owned.Add(t);
        owned.Add(s);
        return s;
    }

    // Corvo 8x6 (linha 0 = topo), virado pra direita. # corpo, b bico.
    private static readonly string[][] CrowArt =
    {
        new[] { ".....##.", "....###b", "...###..", "..####..", ".#####..", "#..#.#.." }, // pousado (em pé, na diagonal)
        new[] { "........", "........", ".####...", "#######.", "..##..#b", "..#.#..." }, // bicando o chão
        new[] { ".#....#.", "..#..#..", "..####b.", ".##.....", "........", "........" }, // asa em cima
        new[] { "........", "........", "..####b.", ".#.##.#.", "#......#", "........" }, // asa embaixo
    };

    private void BuildCrowSprites()
    {
        var sprites = new Sprite[CrowArt.Length];
        for (int i = 0; i < CrowArt.Length; i++)
        {
            var rows = CrowArt[i];
            var px = Fill(8, 6, (x, y) =>
            {
                char ch = rows[5 - y][x]; // textura começa embaixo
                return ch == '#' ? CrowBody : ch == 'b' ? CrowBeak : Color.clear;
            });
            sprites[i] = MakeSprite(px, 8, 6, new Vector2(0.5f, 0f));
        }
        crowPerched = new[] { sprites[0], sprites[1] };
        crowFlying = new[] { sprites[2], sprites[3] };
    }

    // Textura/sprite criados em código não são assets — se não destruir, vazam.
    private void OnDestroy()
    {
        foreach (var o in owned)
        {
            if (o == null) continue;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
        owned.Clear();
    }
}
