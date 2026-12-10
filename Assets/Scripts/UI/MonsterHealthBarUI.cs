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
        visibility = gameObject.AddComponent<CanvasGroup>();
        UITheme.Apply(gameObject); // nasce durante o jogo: já entra no tema escolhido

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
        UpdateHealth(enemy.stats.health, enemy.stats.maxHealth);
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
        bool isDead = current <= 0f;
        visibility.alpha = isDead ? 0f : 1f;
        if (isDead) return;

        float fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        HealthBarVisuals.Apply(healthBar, headBar, fillAmount, healthBarContentLeftFraction, healthBarContentRightFraction);
    }
}
