using UnityEngine;

// Raio do Divine God (Bestiário Andar 10) — fica fixo onde nasce, nunca persegue. 2026-12-21: primeiro a luz cresce no
// chão (warnSeconds), só depois a animação do raio começa. O dano sai no Animation Event do clarão (ray_land, 0,75 s),
// em quem ainda estiver dentro do círculo.
public class DivineRayStrike : MonoBehaviour
{
    public const float LandSeconds = 0.75f; // tempo do AnimationRayLandEvent no clipe ray_land
    private const float ClipSeconds = 1.625f;

    public string AttackerSource; // resumo da run: "enemy:<prefab>" de quem criou este ataque
    [SerializeField] private CircleCollider2D hitbox; // trigger, ajustável no Editor (gizmo)
    [SerializeField] private Sprite[] glowFrames;
    [SerializeField] private Sprite areaSprite;
    [SerializeField] private int groundSortingLayerId;
    [SerializeField] private float warnSeconds = 0.8f; // 🔢

    private float damage, elapsed;
    private Transform player;
    private Animator animator;
    private SpriteRenderer body;
    private bool falling;

    public void Initialize(float rayDamage, Transform playerTransform)
    {
        damage = rayDamage;
        player = playerTransform;
        animator = GetComponent<Animator>();
        body = GetComponent<SpriteRenderer>();
        animator.enabled = false;
        body.enabled = false;
        DivineGroundLight.Create(transform.position, transform.parent, glowFrames, areaSprite, groundSortingLayerId,
            hitbox.radius * transform.localScale.x, warnSeconds + LandSeconds);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        elapsed += Time.deltaTime;
        if (!falling && elapsed >= warnSeconds)
        {
            falling = true;
            body.enabled = true;
            animator.enabled = true;
        }
        if (elapsed >= warnSeconds + ClipSeconds) Destroy(gameObject); // o clarão se desfaz antes de sumir
    }

    // Animation Event, no clarão do ray_land.
    public void AnimationRayLandEvent()
    {
        if (!GameplayGate.IsActive || hitbox == null || player == null) return;
        var heroCollider = player.GetComponent<Collider2D>();
        if (heroCollider == null || !hitbox.IsTouching(heroCollider)) return;
        var hero = player.GetComponent<HeroController>();
        if (hero != null) using (StatSource.Push(AttackerSource)) hero.TakeDamage(damage);
    }
}
