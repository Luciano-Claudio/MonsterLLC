using System.Collections.Generic;
using UnityEngine;

// Etapas 1+2 (docs/superpowers/specs/2026-11-24-etapas-1-2-run-25min-cartas-design.md, 6.1) — gemas
// de XP no chão. Todo monstro morto deixa gemas (1 XP cada; mini boss/boss deixam várias). O herói
// coleta passando por cima; dentro do raio do ímã (RunSettings × carta de ímã) a gema voa até ele.
// Sem física de propósito (D9.3: centenas de colliders derrubam o FPS): este pool atualiza todas as
// gemas num único Update, por distância. Limite de objetos (RunSettings.maxGems): passou dele, uma
// gema que já existe absorve o XP da nova — nada de XP se perde e nada de objeto novo nasce.
// Gold permanente (2026-11-26) e loja permanente (2026-11-27): o mesmo pool cuida de todo loot do chão
// (LootKind) — moeda, Gold Bag, Stat Item e Reroll_Dice: mesmo ímã, mesma coleta. Cada tipo é um prefab
// com animação em loop (RunSettings), instanciado 1x e reaproveitado. Só a gema de XP entra no limite.
public class XpGemPool : MonoBehaviour
{
    public static XpGemPool Instance { get; private set; }

    private const float CollectDistance = 0.3f;

    private readonly List<Gem> active = new();
    private readonly Dictionary<LootKind, Stack<Gem>> free = new();
    private RunSettings settings;
    private int sortingLayerId;
    private bool renderInfoLoaded;

    private class Gem
    {
        public GameObject go;
        public Transform transform;
        public SpriteRenderer renderer;
        public int xp;      // XP da gema, gold da moeda/bolsa (1 nos outros)
        public LootKind kind;
        public bool attracted;
        public float age; // segundos no chão (Ashlands em diante: some após MapModifiers.lootLifetime)
    }

    public int ActiveCount => active.Count;

    // Raio do ímã: base do RunSettings × perks de coleta × carta de ímã.
    // Collector's Instinct: raio ×2; com Magnetic Pull 10, todo loot vem.
    public float MagnetRadius => CollectorsInstinctRules.Radius(
        Settings.gemMagnetRadius * HeroController.PickupRadiusMultiplier * HeroController.Cards.Get(CardAbility.None, CardStat.Magnet),
        HeroController.Cards.Sum(CardAbility.None, CardStat.CollectorsInstinct) > 0f,
        HeroController.Cards.Level(CardAbility.None, CardStat.Magnet));

    public long ActiveXpSum
    {
        get
        {
            long sum = 0;
            for (int i = 0; i < active.Count; i++) if (active[i].kind == LootKind.Xp) sum += active[i].xp;
            return sum;
        }
    }

    private void Awake() => Instance = this;
    // O pool mora no Systems (sobrevive à troca de cena): limpa no início e no fim da run.
    private void OnEnable() { GameEvents.OnDayStart += ClearAll; GameEvents.OnRunEnded += ClearOnRunEnd; }
    private void OnDisable() { GameEvents.OnDayStart -= ClearAll; GameEvents.OnRunEnded -= ClearOnRunEnd; }
    private void ClearOnRunEnd(bool victory) => ClearAll();

    private RunSettings Settings => settings != null ? settings : settings = RunSettings.Current;

    public void Spawn(Vector2 position, int xp)
    {
        var hero = HeroController.Instance;
        Spawn(position, xp, hero != null ? (Vector2)hero.transform.position : position);
    }

    // No limite: a gema MAIS LONGE do herói (a que ficou pra trás) é trazida pro lugar do kill
    // levando o XP dela junto — o XP nunca se perde nem fica preso longe (revisão final, achado 1).
    public void Spawn(Vector2 position, int xp, Vector2 heroPosition)
    {
        if (xp <= 0) return;
        if (active.Count >= Mathf.Max(1, Settings.maxGems))
        {
            Gem target = null;
            float farthestSqr = -1f;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].kind != LootKind.Xp) continue; // outro loot nunca absorve XP
                float sqr = ((Vector2)active[i].transform.position - heroPosition).sqrMagnitude;
                if (sqr > farthestSqr) { farthestSqr = sqr; target = active[i]; }
            }
            if (target == null) { SpawnItem(position, xp, LootKind.Xp); return; }
            target.xp += xp;
            target.attracted = false;
            target.age = 0f;
            target.transform.position = position;
            target.transform.localScale = Vector3.one * Settings.gemScale * 1.5f;
            return;
        }

        SpawnItem(position, xp, LootKind.Xp);
    }

    // Moeda de gold permanente no chão (fora do limite de gemas: é rara).
    public void SpawnGold(Vector2 position, int gold) => SpawnLoot(position, LootKind.Gold, gold);

    // Qualquer loot do chão. XP passa pelo limite (Spawn); os outros são raros e sempre nascem.
    public void SpawnLoot(Vector2 position, LootKind kind, int value)
    {
        if (value <= 0) return;
        if (kind == LootKind.Xp) { Spawn(position, value); return; }
        SpawnItem(position, value, kind);
    }

    private void SpawnItem(Vector2 position, int value, LootKind kind)
    {
        var gem = free.TryGetValue(kind, out var stack) && stack.Count > 0 ? stack.Pop() : Create(kind);
        gem.xp = value;
        gem.attracted = false;
        gem.age = 0f;
        if (gem.renderer != null) gem.renderer.enabled = true;
        gem.transform.position = position;
        // Meat no tamanho próprio (pedido do usuário 2026-12-07: com gemScale 0,5 ficava pequeno demais).
        // Ímã e Congelar (alpha 0.2) também no tamanho do Meat: raros, precisam aparecer no chão.
        bool big = kind == LootKind.Meat || kind == LootKind.Magnet || kind == LootKind.Freeze;
        gem.transform.localScale = Vector3.one * (big ? Settings.meatScale : Settings.gemScale);
        gem.go.SetActive(true);
        active.Add(gem);
    }

    public int CountOf(LootKind kind)
    {
        int n = 0;
        for (int i = 0; i < active.Count; i++) if (active[i].kind == kind) n++;
        return n;
    }

    public int GoldCoinCount => CountOf(LootKind.Gold);

    // XP das gemas ativas a até `radius` de `position` (verificação/telemetria).
    public int XpNear(Vector2 position, float radius)
    {
        int sum = 0;
        float r2 = radius * radius;
        for (int i = 0; i < active.Count; i++)
            if (active[i].kind == LootKind.Xp && ((Vector2)active[i].transform.position - position).sqrMagnitude <= r2) sum += active[i].xp;
        return sum;
    }

    public void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--) Release(i);
    }

    private GameObject PrefabFor(LootKind kind) => kind switch
    {
        LootKind.Gold => Settings.goldCoinPrefab,
        LootKind.GoldBag => Settings.goldBagPrefab,
        LootKind.StatItem => Settings.statItemPrefab,
        LootKind.RerollDice => Settings.rerollDicePrefab,
        LootKind.Meat => Settings.meatPrefab,
        LootKind.Magnet => Settings.magnetPrefab,
        LootKind.Freeze => Settings.freezePrefab,
        _ => Settings.gemPrefab,
    };

    private Gem Create(LootKind kind)
    {
        var prefab = PrefabFor(kind);
        if (prefab != null)
        {
            var instance = Instantiate(prefab, transform, false);
            instance.name = kind == LootKind.Xp ? "XpGem" : kind == LootKind.Gold ? "GoldCoin" : kind.ToString();
            var sr = instance.GetComponentInChildren<SpriteRenderer>();
            // Raros (alpha 0.2): contorno dourado piscando, o mesmo do mini boss, pra se destacarem no chão.
            if (sr != null && (kind == LootKind.Magnet || kind == LootKind.Freeze)) SpriteOutline.Apply(sr, OutlineKind.MiniBoss);
            return new Gem { go = instance, transform = instance.transform, renderer = sr, kind = kind };
        }

        if (!renderInfoLoaded)
        {
            renderInfoLoaded = true;
            var loot = Resources.Load<GameObject>("Loot/LootDrop"); // mesma camada de desenho do loot antigo
            var lootRenderer = loot != null ? loot.GetComponentInChildren<SpriteRenderer>() : null;
            sortingLayerId = lootRenderer != null ? lootRenderer.sortingLayerID : 0;
        }

        var go = new GameObject(kind.ToString());
        go.transform.SetParent(transform, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Settings.gemSprite; // reserva: sem prefab configurado
        renderer.sortingLayerID = sortingLayerId;
        return new Gem { go = go, transform = go.transform, renderer = renderer, kind = kind };
    }

    private void Release(int index)
    {
        var gem = active[index];
        int last = active.Count - 1;
        active[index] = active[last];
        active.RemoveAt(last);
        gem.go.SetActive(false);
        if (!free.TryGetValue(gem.kind, out var stack)) free[gem.kind] = stack = new Stack<Gem>();
        stack.Push(gem);
    }

    // Ouro dado direto, sem loot no chão (subir de nível com a build completa): mesmos bônus e som do saco.
    public static void GrantGoldNow(int gold) => Collect(LootKind.GoldBag, gold);

    private static void Collect(LootKind kind, int value)
    {
        switch (kind)
        {
            case LootKind.Xp: GameEvents.XpCollected(value); break;
            case LootKind.Gold:
            case LootKind.GoldBag:
                Sfx.Play(kind == LootKind.GoldBag ? SoundId.GoldBag : SoundId.Coin); // sistema de som
                long gold = MapCatalog.GoldFor(PermanentBonuses.ScaleGold(value), MapRun.IsRandom) * VoidEventState.GoldFactor; // The Void: Ouro em dobro // + Greed/Maldição; Random +50%
                PermanentGold.Add(gold);
                RunGold.Add(gold); // "Total" do resumo da run
                GameEvents.GoldCoinCollected(value);
                break;
            case LootKind.StatItem: GameEvents.StatItemCollected(); break;
            case LootKind.RerollDice: GameEvents.RerollDiceCollected(); break;
            case LootKind.Meat: if (HeroController.Instance != null) HeroController.Instance.HealFromPickup(HealRules.MeatHeal(HeroController.Instance.EffectiveMaxHealth)); break; // 10% da vida máxima (spec 9)
            case LootKind.Magnet: Sfx.Play(SoundId.StatItem); Instance?.CollectAll(); break;
            case LootKind.Freeze: Sfx.Play(SoundId.Frost); FreezeAllEnemies(RunSettings.Current.freezeSeconds); break;
        }
    }

    // Ímã (alpha 0.2): todo loot do chão entra no ímã e voa até o herói (mesmo caminho do ímã normal).
    public void CollectAll()
    {
        for (int i = 0; i < active.Count; i++)
        {
            active[i].attracted = true;
            if (active[i].renderer != null) active[i].renderer.enabled = true;
        }
    }

    // Congelar (alpha 0.2): Ice em todo monstro vivo — comuns e mini bosses o tempo cheio, boss a metade.
    // A imunidade a controle do boss/mini boss continua valendo (pode recusar se ele já levou 3 controles).
    public static void FreezeAllEnemies(float seconds) // também o evento Congelar do The Void
    {
        var enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            var e = enemies[i];
            if (e == null || e.IsDead) continue;
            var status = e.GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffect(StatusEffectType.Ice, LootDropRules.FreezeSeconds(e.IsBoss, seconds), 0f);
        }
    }

    private void Update()
    {
        if (active.Count == 0 || !GameplayGate.IsActive) return;
        var hero = HeroController.Instance;
        if (hero == null || HeroController.IsDying) return;

        Vector2 heroPos = hero.transform.position;
        float magnet = MagnetRadius;
        float magnetSqr = magnet * magnet;
        float step = Settings.gemFlySpeed * Time.deltaTime;
        const float collectSqr = CollectDistance * CollectDistance;
        float lifetime = MapRun.Modifiers.lootLifetime; // Ashlands em diante: loot some se ninguém pegar
        int trailBudget = MaxTrailPerFrame;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            var gem = active[i];
            Vector2 pos = gem.transform.position;
            Vector2 toHero = heroPos - pos;
            float sqr = toHero.sqrMagnitude;
            if (sqr <= collectSqr)
            {
                var kind = gem.kind;
                int value = gem.xp;
                Release(i);
                Collect(kind, value);
                continue;
            }
            if (!gem.attracted && lifetime > 0f)
            {
                gem.age += Time.deltaTime;
                if (gem.age >= lifetime) { Release(i); continue; }
                // Últimos 3 s: pisca pra avisar que vai sumir.
                if (gem.renderer != null) gem.renderer.enabled = gem.age < lifetime - 3f || ((int)(gem.age * 8f) & 1) == 0;
            }
            if (!gem.attracted && sqr > magnetSqr) continue;
            gem.attracted = true; // entrou no ímã: vai até o herói mesmo se ele se afastar (e não some mais)
            if (gem.renderer != null) gem.renderer.enabled = true;
            gem.transform.position = Vector2.MoveTowards(pos, heroPos, step);
            // Etapa 5 do polimento: rastro na cor do loot enquanto o ímã puxa (~1 pixel a cada TrailInterval por gema,
            // com teto por quadro pra não esgotar o pool de partículas com muitas gemas ao mesmo tempo).
            if (trailBudget > 0 && Random.value < Time.deltaTime / TrailInterval)
            {
                trailBudget--;
                PixelBurstPool.Emit(pos, Vector2.zero, 0f, 0.2f, LootColor(gem.kind), 1, front: true);
            }
        }
        Sparkle();
    }

    // Etapa 5 do polimento visual: brilho de 1 px piscando em gemas sorteadas (sem luz própria, por FPS).
    private const int MaxTrailPerFrame = 12;
    private const float TrailInterval = 0.04f;
    private const float SparklesPerSecond = 12f;

    private void Sparkle()
    {
        if (active.Count == 0) return;
        float expected = SparklesPerSecond * Time.deltaTime;
        for (int n = 0; n < 2 && Random.value < expected - n; n++)
        {
            var gem = active[Random.Range(0, active.Count)];
            if (gem.renderer == null || !gem.renderer.enabled) continue;
            var b = gem.renderer.bounds;
            var p = new Vector2(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y));
            PixelBurstPool.Emit(p, Vector2.zero, 0f, 0.25f, Color.white, 1, front: true);
        }
    }

    public static Color LootColor(LootKind kind) => kind switch
    {
        LootKind.Xp => new Color(0.5f, 1f, 0.8f),
        LootKind.Gold or LootKind.GoldBag => new Color(1f, 0.85f, 0.3f),
        _ => new Color(1f, 1f, 0.9f),
    };
}
