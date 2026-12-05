using UnityEngine;

// 2026-12-05 — etapa 4 do polimento visual (docs/superpowers/specs/2026-12-05-etapa4-particulas-rastros-design.md):
// efeitos de ação do herói, adicionados pelo próprio HeroController.
// - Poeira nos pés enquanto anda de verdade (velocidade real, não só a tecla), na cor do chão do mapa.
// - Nuvem de poeira (Cloud): arrancada do Shift do Barbarian, saída/chegada do teleporte do Mage.
// - Fantasma no Shift do Barbarian: cópias do sprite atual que somem rápido (o "rastro de dash" com a arte dele).
public class HeroActionFx : MonoBehaviour
{
    public const float DustInterval = 0.25f;
    public const float MinMoveSpeed = 0.5f;
    public const int MaxGhosts = 4;
    public const float GhostInterval = 0.06f;
    public const float GhostLife = 0.2f;
    private static readonly Color GhostColor = new(1f, 0.45f, 0.3f, 0.5f);

    private HeroController hero;
    private SpriteRenderer body;
    private float dustTimer;
    private bool wasShift;
    private float ghostTimer;

    private SpriteRenderer[] ghosts;
    private float[] ghostAge;
    private Transform ghostRoot;

    private static WeatherKind Weather => MapCatalog.WeatherOf(MainMenuUI.CurrentRun?.map);

    private void Awake()
    {
        hero = GetComponent<HeroController>();
        body = GetComponent<SpriteRenderer>();
        if (GetComponent<LevelUpFx>() == null) gameObject.AddComponent<LevelUpFx>(); // etapa 5: onda + coluna de luz no level-up
        SpriteOutline.Apply(body, OutlineKind.Hero); // etapa 7: contorno do herói
    }

    // Etapa 5: hit stop nos golpes que importam (JuiceRules.HitStopSeconds).
    private float lastUltimateHit = -10f;

    private void OnEnable() => HeroDamage.OnDirectHit += HandleDirectHit;
    private void OnDisable() => HeroDamage.OnDirectHit -= HandleDirectHit;

    private void HandleDirectHit(HeroHit hit)
    {
        if (hit.target == null || hit.damage <= 0f) return;
        bool bossLike = hit.target.IsBoss || hit.target.IsMiniBoss;
        bool ultimateFirst = false;
        if (hit.ability == CardAbility.Ultimate)
        {
            ultimateFirst = Time.unscaledTime - lastUltimateHit > 1f; // 1º acerto da Ultimate (os seguintes não travam)
            lastUltimateHit = Time.unscaledTime;
        }
        HitStop.Request(JuiceRules.HitStopSeconds(hit.killed, bossLike, ultimateFirst, hit.crit));
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return; // pausa congela
        float dt = Time.deltaTime;
        TickDust(dt);
        if (hero is Barbarian) TickShift(dt);
        TickGhosts(dt);
    }

    private void TickDust(float dt)
    {
        if (HeroController.Velocity.magnitude < MinMoveSpeed) { dustTimer = 0f; return; }
        dustTimer += dt;
        if (dustTimer < DustInterval) return;
        dustTimer -= DustInterval;
        Vector2 back = -HeroController.Velocity.normalized;
        PixelBurstPool.Burst(transform.position, Random.Range(2, 4), back + Vector2.up * 0.6f, 120f, 1.5f, 6f, 0.35f,
            PixelFxRules.DustColor(Weather), front: false);
    }

    // Nuvem em círculo nos pés.
    public static void Cloud(Vector2 feet)
    {
        PixelBurstPool.Burst(feet, 10, Vector2.up, 360f, 2.5f, 4f, 0.45f, PixelFxRules.DustColor(Weather), front: false);
    }

    private void TickShift(float dt)
    {
        bool shift = hero.IsUsingSecondaryAbility;
        if (shift && !wasShift) Cloud(transform.position); // arrancada
        wasShift = shift;
        if (!shift) { ghostTimer = 0f; return; }
        ghostTimer += dt;
        if (ghostTimer < GhostInterval) return;
        ghostTimer -= GhostInterval;
        SpawnGhost();
    }

    private void SpawnGhost()
    {
        if (body == null || body.sprite == null) return;
        EnsureGhosts();
        int slot = 0;
        for (int i = 0; i < MaxGhosts; i++)
        {
            if (ghostAge[i] >= GhostLife) { slot = i; break; }
            if (ghostAge[i] > ghostAge[slot]) slot = i;
        }
        var g = ghosts[slot];
        g.sprite = body.sprite;
        g.flipX = body.flipX;
        g.flipY = body.flipY;
        g.sharedMaterial = body.sharedMaterial;
        g.sortingLayerID = body.sortingLayerID;
        g.sortingOrder = body.sortingOrder - 1;
        g.color = GhostColor;
        g.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
        g.transform.localScale = body.transform.lossyScale;
        g.enabled = true;
        ghostAge[slot] = 0f;
    }

    private void TickGhosts(float dt)
    {
        if (ghosts == null) return;
        for (int i = 0; i < MaxGhosts; i++)
        {
            if (ghostAge[i] >= GhostLife) continue;
            ghostAge[i] += dt;
            if (ghostAge[i] >= GhostLife) { ghosts[i].enabled = false; continue; }
            var c = GhostColor;
            c.a *= PixelFxRules.AlphaStep(ghostAge[i] / GhostLife);
            ghosts[i].color = c;
        }
    }

    // Cópias ficam fora do herói (não andam junto com ele).
    private void EnsureGhosts()
    {
        if (ghosts != null) return;
        ghostRoot = new GameObject("Hero_Ghosts").transform;
        ghosts = new SpriteRenderer[MaxGhosts];
        ghostAge = new float[MaxGhosts];
        for (int i = 0; i < MaxGhosts; i++)
        {
            var go = new GameObject("Ghost_" + i);
            go.transform.SetParent(ghostRoot, false);
            ghosts[i] = go.AddComponent<SpriteRenderer>();
            ghosts[i].enabled = false;
            ghostAge[i] = GhostLife;
        }
    }

    public int VisibleGhosts
    {
        get
        {
            if (ghosts == null) return 0;
            int n = 0;
            foreach (var g in ghosts) if (g.enabled) n++;
            return n;
        }
    }

    private void OnDestroy()
    {
        if (ghostRoot == null) return;
        if (Application.isPlaying) Destroy(ghostRoot.gameObject); else DestroyImmediate(ghostRoot.gameObject);
    }
}
