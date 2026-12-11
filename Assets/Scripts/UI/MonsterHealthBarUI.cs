using UnityEngine;
using UnityEngine.UI;

// Healthbar de monstro comum (não-boss) em world space, acima da cabeça, seguindo o monstro.
// Mesma estrutura de 3 imagens do PlayerHealthBarUI (Health_Background, Health_Bar,
// Health_Head_Bar), sem texto. Escuta EnemyController.OnHealthChanged (por instância — ao
// contrário do GameEvents.OnHealthChanged global do herói, cada monstro só reage à própria
// vida, nunca à de um vizinho).
// 2026-12-04: a mesma barra também vai nos pés do herói (filha do prefab do herói, posição editada lá).
// Sem EnemyController no pai, ela acha o HeroController e escuta o GameEvents.OnHealthChanged dele.
public class MonsterHealthBarUI : MonoBehaviour
{
    [SerializeField] private EnemyController enemy;
    private HeroController hero;
    private Vector3 heroBaseScale = Vector3.one;
    private int pixelMultiplier = 1; // 2026-12-10: 1 pixel da arte = k pixels de tela (barra comum k=1; bosses maiores k inteiro)
    [SerializeField] private Image healthBar;
    [SerializeField] private RectTransform headBar;

    // Lag (2026-12-11): a barra comum virou 3 SpriteRenderers (sem Canvas — 300 Canvas world-space custavam ~8 ms
    // por frame). Com barRenderer preenchido, usa este modo; a barra de boss (BossHealthBar) continua em Image.
    [Header("Modo sprite (barra comum)")]
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] private SpriteRenderer barRenderer;
    [SerializeField] private SpriteRenderer headRenderer;
    private Sprite barFull;
    private Vector3 prefabScale = Vector3.one;
    private bool SpriteMode => barRenderer != null;

    [Header("Posicionamento")]
    [Tooltip("Offset acima do pivô do monstro onde a barra fica (world space).")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.2f, 0f);
    [Tooltip("Barra de boss: usa a posição em que a barra foi colocada no prefab do boss (ajustada à mão, por boss), em vez do worldOffset fixo.")]
    [SerializeField] private bool usePlacedPosition = false;

    [Header("Conteúdo visível dentro do canvas das sprites")]
    [Tooltip("Fração (0-1) de onde começa o conteúdo opaco do Health_Bar dentro do próprio RectTransform. Ex.: canvas 64, conteúdo 40 centralizado = 12/64 = 0.1875.")]
    [SerializeField] private float healthBarContentLeftFraction = 0.1875f;
    [Tooltip("Fração (0-1) de onde termina o conteúdo opaco do Health_Bar. Ex.: (12+40)/64 = 0.8125.")]
    [SerializeField] private float healthBarContentRightFraction = 0.8125f;

    private Transform follow;
    private CanvasGroup visibility;

    private void Awake()
    {
        prefabScale = transform.localScale;
        if (SpriteMode) ApplyThemeToSprites();
        else
        {
            visibility = gameObject.AddComponent<CanvasGroup>();
            UITheme.Apply(gameObject); // nasce durante o jogo: já entra no tema escolhido
        }

        // Esperado como filho (direto ou aninhado) do GameObject raiz do monstro — acha o
        // EnemyController sozinho, sem precisar arrastar manualmente em cada um dos prefabs.
        if (enemy == null) enemy = GetComponentInParent<EnemyController>();
        if (enemy == null) hero = GetComponentInParent<HeroController>();
        follow = enemy != null ? enemy.transform : hero != null ? hero.transform : transform.parent;
        if (usePlacedPosition && follow != null) worldOffset = transform.position - follow.position;
        pixelMultiplier = HealthBarPixelRules.PixelMultiplier(Mathf.Abs(transform.lossyScale.x));
        if (hero != null) heroBaseScale = hero.transform.localScale;
    }

    private void OnEnable()
    {
        if (hero != null) { GameEvents.OnHealthChanged += UpdateHealth; return; }
        if (enemy == null) return;
        enemy.OnHealthChanged += UpdateHealth;
        // Desativar durante a ativação do pai dá erro no Unity: aqui só desenha quem está vivo.
        if (HealthBarPixelRules.StaysActive(enemy.stats.health)) UpdateHealth(enemy.stats.health, enemy.stats.maxHealth);
    }

    // Herói: o máximo REAL (loja/cartas) só existe depois do Start dele — mesmo cuidado do PlayerHealthBarUI.
    private void Start()
    {
        if (hero != null) UpdateHealth(hero.stats.health, hero.EffectiveMaxHealth);
    }

    private void OnDisable()
    {
        if (hero != null) GameEvents.OnHealthChanged -= UpdateHealth;
        if (enemy != null) enemy.OnHealthChanged -= UpdateHealth;
    }

    private void LateUpdate()
    {
        if (follow == null) return;
        // 2026-12-11 (usuário): na barra comum (sprite) a posição e a escala do PREFAB mandam — ela é filha do
        // monstro/herói e vai junto sozinha. Só o herói que cresce com cartas desfaz o crescimento na escala.
        if (SpriteMode)
        {
            if (hero != null && heroBaseScale.y != 0f)
                transform.localScale = HealthBarPixelRules.UndoGrowth(prefabScale, follow.localScale.y / heroBaseScale.y);
            return;
        }
        // Herói cresce com cartas (Colossus/Titan): os pés descem junto, mas a barra mantém o tamanho.
        float grow = hero != null && heroBaseScale.y != 0f ? follow.localScale.y / heroBaseScale.y : 1f;
        Vector3 pos = follow.position + worldOffset * grow;

        // Pixel-exata: o tamanho no mundo acompanha a resolução da tela (1 pixel da arte = k pixels de tela),
        // e a posição encaixa na grade de pixels da câmera — nada de pixel sumindo/dobrando em 720p.
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float step = HealthBarPixelRules.WorldPerScreenPixel(cam.orthographicSize, cam.pixelHeight);
            Vector3 camPos = cam.transform.position;
            pos.x = HealthBarPixelRules.Snap(pos.x, camPos.x, step);
            pos.y = HealthBarPixelRules.Snap(pos.y, camPos.y, step);
            SetWorldScale(pixelMultiplier * step);
        }
        transform.position = pos;
    }

    private void SetWorldScale(float world)
    {
        Transform parent = transform.parent;
        Vector3 p = parent != null ? parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(
            p.x != 0f ? world / p.x : world,
            p.y != 0f ? world / p.y : world,
            p.z != 0f ? world / p.z : world);
    }

    private void UpdateHealth(float current, float max)
    {
        // 2026-12-11 (usuário): morreu (boss, herói ou monstro) = a barra fica inativa de vez. Seguro: o monstro é
        // destruído no fim da morte e o herói renasce como objeto novo, então ninguém precisa religar a barra.
        if (!HealthBarPixelRules.StaysActive(current)) { gameObject.SetActive(false); return; }
        float fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (SpriteMode) { UpdateSprites(true, fillAmount); return; }

        visibility.alpha = 1f;
        HealthBarVisuals.Apply(healthBar, headBar, fillAmount, healthBarContentLeftFraction, healthBarContentRightFraction);
    }

    // ---------- Modo sprite ----------
    private void ApplyThemeToSprites()
    {
        var catalog = UITheme.Catalog;
        string theme = UITheme.Current;
        if (catalog != null)
        {
            if (backgroundRenderer != null) backgroundRenderer.sprite = catalog.Swap(backgroundRenderer.sprite, theme);
            barRenderer.sprite = catalog.Swap(barRenderer.sprite, theme);
            if (headRenderer != null) headRenderer.sprite = catalog.Swap(headRenderer.sprite, theme);
        }
        barFull = barRenderer.sprite;
    }

    private void UpdateSprites(bool visible, float fill)
    {
        if (backgroundRenderer != null) backgroundRenderer.enabled = visible;
        barRenderer.enabled = visible;
        if (headRenderer != null) headRenderer.enabled = visible;
        if (!visible || barFull == null) return;

        int width = Mathf.RoundToInt(barFull.rect.width);
        int left = Mathf.RoundToInt(healthBarContentLeftFraction * width);
        int content = Mathf.RoundToInt(healthBarContentRightFraction * width) - left;
        int px = HealthBarPixelRules.VisiblePixels(fill, left, content);
        barRenderer.sprite = CroppedBar(barFull, px);

        if (headRenderer != null && headRenderer.sprite != null)
        {
            float ppu = barFull.pixelsPerUnit;
            var head = headRenderer.transform;
            float x = HealthBarPixelRules.HeadCenterPx(px, width, Mathf.RoundToInt(headRenderer.sprite.rect.width)) / ppu;
            head.localPosition = new Vector3(x, head.localPosition.y, head.localPosition.z);
        }
    }

    // A barra cortada em pixels inteiros (como o fillAmount da Image), uma sprite por largura — criadas sob
    // demanda e reaproveitadas por todos os monstros (mesma textura = continuam no mesmo lote de desenho).
    private static readonly System.Collections.Generic.Dictionary<Sprite, Sprite[]> crops = new();

    private static Sprite CroppedBar(Sprite full, int px)
    {
        int width = Mathf.RoundToInt(full.rect.width);
        px = Mathf.Clamp(px, 1, width);
        if (px == width) return full;
        if (!crops.TryGetValue(full, out var list)) crops[full] = list = new Sprite[width];
        var s = list[px];
        if (s != null) return s;
        Rect r = full.rect;
        // Mesmo pivô em pixels da sprite inteira: a borda esquerda não sai do lugar quando a largura muda.
        var pivot = new Vector2(full.pivot.x / px, full.pivot.y / r.height);
        s = Sprite.Create(full.texture, new Rect(r.x, r.y, px, r.height), pivot, full.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        s.name = full.name + "_crop" + px;
        return list[px] = s;
    }

    // Domain reload OFF: as sprites cortadas não passam de um Play para o outro.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCrops()
    {
        foreach (var list in crops.Values) foreach (var s in list) if (s != null) Destroy(s);
        crops.Clear();
    }
}
