using UnityEngine;

// Burning Skull (Bestiário Andar 5) — kamikaze: nunca ataca de verdade, a aproximação em
// si é a ameaça. Ao tocar o player, vai direto pra Die (explode); se for morto por dano
// antes de chegar perto, também vai direto pra Die — sem golpe real, sem pipeline de
// Attack/AttackTrigger (hasAttackAnimation deve ficar FALSE no Inspector).
public class BurningSkullController : EnemyController
{
    [Header("Contato (toque = Die instantâneo, sem golpe real)")]
    [SerializeField] private Collider2D contactHitbox;

    [Header("Área de explosão (filho — BurningSkullExplosionArea)")]
    [SerializeField] private BurningSkullExplosionArea explosionArea;
    [SerializeField] private float warningDistance = 6f; // 🔢 D9.4 — distância do herói em que o raio aparece

    protected override void Move(float deltaTime)
    {
        if (IsPlayerTouchingContact())
        {
            SetMoving(false);
            Die();
            return;
        }

        Vector2 toPlayer = player.position - transform.position;
        // D9.4 — perto do herói, mostra o raio real da explosão antes de explodir.
        if (explosionArea != null) explosionArea.SetPreview(toPlayer.sqrMagnitude <= warningDistance * warningDistance);
        SetMoving(true);
        MoveInDirection(toPlayer.normalized);
    }

    private bool IsPlayerTouchingContact()
    {
        if (contactHitbox == null) return false;
        var heroCollider = PlayerCollider;
        return heroCollider != null && contactHitbox.IsTouching(heroCollider);
    }

    // Pipeline genérico de Attack nunca é usado — a única "ação" deste monstro é Move()
    // decidir ir pra Die acima.
    protected override bool InAttackRange() => false;
    protected override bool? HitEventSoundRanged => null; // som de golpe nos próprios eventos (ou nenhum)
    protected override void ExecuteAttackHit() { }

    // Animation Event, no início do clipe Die — dispara o crescimento visual da área
    // vermelha (ver BurningSkullExplosionArea.BeginGrowth).
    public void AnimationExplosionGrowStartEvent()
    {
        if (explosionArea != null) explosionArea.BeginGrowth();
    }

    // Animation Event, no frame exato da explosão — dano real em quem estiver dentro do
    // raio. Lê o raio de BurningSkullExplosionArea.FinalRadius (fonte única — visual e
    // dano real nunca ficam dessincronizados).
    public void AnimationExplosionHitEvent()
    {
        Sfx.Play(SoundId.ExplosionBig); // sistema de som
        float radius = explosionArea != null ? explosionArea.FinalRadius : 0f;
        LightFlashPool.Flash(transform.position, LightFlashPool.Fire, Mathf.Max(2f, radius * 1.5f), 1.2f, 0.4f); // etapa 2: clarão
        if (player == null) return;

        if (Vector2.Distance(transform.position, player.position) > radius) return;

        var hero = PlayerHero;
        if (hero != null) using (StatSource.Push(StatSourceId)) hero.TakeDamage(stats.attackDamage);
    }
}
