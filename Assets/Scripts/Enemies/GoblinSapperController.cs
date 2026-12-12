using UnityEngine;
using Pathfinding.RVO;

// Exceção à regra padrão (Bestiário) — ciclo armado (persegue) -> planta bomba no contato ->
// foge (sem bomba) até recarregar -> volta a perseguir. Some-se a isso uma camada de dano de
// contato passivo o tempo todo (EnemyContactDamage), armado ou não. hasAttackAnimation deve
// ficar FALSE no Inspector — a ficha não lista clipe "attack" nenhum (só idle/idle_bomb/walk/
// bomb_walk/damage/bomb_damage/die).
public class GoblinSapperController : EnemyController
{
    private enum SapperPhase { Armed, Fleeing }

    [Header("Bomba (GDD Bestiário — Goblin Sapper)")]
    [SerializeField] private GameObject bombPrefab; // precisa ter GoblinSapperBomb
    [SerializeField] private float bombExplosionDamageMultiplier = 2f; // 🔢 "deve ser maior que o de contato"

    [Header("Fuga e recarga")]
    [SerializeField] private float reloadDuration = 4f; // 🔢 ajustável
    [SerializeField] private float minSafeDistanceFromPlayer = 6f; // 🔢 até que distância foge direto do player antes de vagar sem rumo
    [SerializeField] private float safeFleeRadius = 4f; // 🔢 raio de cada ponto aleatório de vagar (uma vez já "seguro")

    [Header("Auto-explosão ao morrer")]
    [SerializeField] private float dieExplosionDamageMultiplier = 2.5f; // 🔢 ajustável
    [SerializeField] private float dieExplosionRadius = 1.8f; // 🔢 ajustável
    [SerializeField] private float dieExplosionOffsetY = 0f; // 🔢 sobe a área de explosão em relação ao pivô

    // Gizmo de debug (Editor) — mesmo raio real usado pelo Physics2D.OverlapCircle de
    // AnimationDieExplodeEvent(). Antes desenhava sempre (OnDrawGizmosSelected sem guard) —
    // agora opt-in, igual ao showAttackRadiusGizmo do EnemyController.
    [Header("Debug — gizmo da explosão ao morrer (Editor)")]
    [SerializeField] private bool showDieExplosionGizmo = false;

    private SapperPhase phase = SapperPhase.Armed;
    private float fleeElapsed;
    private PatrolAI fleeAI;

    protected override void Awake()
    {
        base.Awake();
        fleeAI = new PatrolAI(1f, 2f, 1.5f, 3f); // 🔢 timers curtos de ir/parar dentro do raio seguro
        var contactDamage = GetComponent<EnemyContactDamage>();
        if (contactDamage != null) contactDamage.Initialize(stats.attackDamage, stats.attackAnimationCooldown);

        // Sobrescreve a prioridade RVO que base.Awake() já calculou em cima de
        // stats.attackDamage — o dano real do Sapper é a bomba, não o contato base (regra do
        // usuário: quem dá mais dano tem prioridade maior no desvio, e a bomba dá muito mais
        // que qualquer ataque comum do Bestiário).
        var rvo = GetComponent<RVOController>();
        if (rvo != null) rvo.priority = DamageToRvoPriority(stats.attackDamage * bombExplosionDamageMultiplier);
    }

    protected override void Move(float deltaTime)
    {
        if (animator != null) animator.SetBool("IsArmed", phase == SapperPhase.Armed);

        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        if (phase == SapperPhase.Armed)
        {
            if (distance <= stats.attackRadius)
            {
                PlantBomb();
                return;
            }
            SetMoving(true);
            MoveInDirection(toPlayer.normalized, "Walk_Bomb"); // estado armado tem nome próprio, diferente do "Walk" default
            return;
        }

        // Fleeing — recarrega por tempo, e ativamente aumenta distância se o player alcançar.
        fleeElapsed += deltaTime;
        if (fleeElapsed >= reloadDuration)
        {
            phase = SapperPhase.Armed;
            fleeElapsed = 0f;
            return;
        }

        if (distance < minSafeDistanceFromPlayer)
        {
            SetMoving(true);
            MoveInDirection(-toPlayer.normalized); // ainda perto demais -- prioriza afastar direto
            return;
        }

        fleeAI.Tick(deltaTime, () => (Vector2)transform.position + Random.insideUnitCircle * safeFleeRadius);

        // Mesma proteção já usada em UpdatePatrol() (EnemyController) — sem isso, ao chegar
        // perto o bastante do ponto aleatório de vagar, a distância até ele encolhe perto de
        // zero e o vetor normalizado vira ruído: ultrapassa o ponto e volta a cada frame,
        // fazendo a diagonal escolhida (NE/NW/SE/SW) pular aleatoriamente entre as 4.
        Vector2 toWanderTarget = fleeAI.WalkTarget - (Vector2)transform.position;
        bool wandering = fleeAI.CurrentPhase == PatrolPhase.Walking && toWanderTarget.sqrMagnitude >= 0.0001f;
        SetMoving(wandering);
        if (wandering) MoveInDirection(toWanderTarget.normalized);
    }

    protected override string CurrentWalkState => phase == SapperPhase.Armed ? "Walk_Bomb" : "Walk";

    private void PlantBomb()
    {
        if (bombPrefab != null)
        {
            var bombObj = Instantiate(bombPrefab, player.position, Quaternion.identity, EnemyController.ContainerFor(IsBoss));
            var bomb = bombObj.GetComponent<GoblinSapperBomb>();
            if (bomb != null) bomb.AttackerSource = StatSourceId;
            if (bomb != null) bomb.Initialize(stats.attackDamage * bombExplosionDamageMultiplier);
        }
        phase = SapperPhase.Fleeing;
        fleeElapsed = 0f;
    }

    // Nunca chamados de verdade — hasAttackAnimation=false já impede o fluxo que os invocaria.
    protected override bool InAttackRange() => false;
    protected override void ExecuteAttackHit() { }

    // Animation Event no frame de explosão — só existe no clipe "die_bomb" (morreu armado,
    // ainda com a bomba em mãos). "die" normal (morreu fugindo, já sem bomba) não tem esse
    // evento. O guard de phase é rede de segurança — se o evento acabar entrando no clipe
    // errado por engano, não explode mesmo assim.
    // 2026-10-26 — mesmo critério agora usado em EnemyProjectile/GoblinSapperBomb: distância
    // direto contra o player (já disponível via `player`, herdado de EnemyController), não
    // Physics2D.OverlapCircle — elimina o ponto de falha intermitente de dano 0.
    public void AnimationDieExplodeEvent()
    {
        if (phase != SapperPhase.Armed) return;
        if (Vector2.Distance(DieExplosionCenter, player.position) > dieExplosionRadius) return;

        var hero = PlayerHero;
        if (hero != null) using (StatSource.Push(StatSourceId)) hero.TakeDamage(stats.attackDamage * dieExplosionDamageMultiplier);
    }

    private Vector3 DieExplosionCenter => transform.position + new Vector3(0f, dieExplosionOffsetY, 0f);

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected(); // gizmo do attackRadius (EnemyController), se ligado no Inspector
        if (!showDieExplosionGizmo) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(DieExplosionCenter, dieExplosionRadius);
    }
}
