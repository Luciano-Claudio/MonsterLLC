using UnityEngine;

// Spider Queen (Bestiário — exceção pontual, Melee/Ranged híbrido de verdade). Decisão do
// usuário: igual ao Melee comum, a mordida deixou de usar "attack radius" (distância) —
// morde de verdade quando o player toca qualquer um dos 4 triggers de ataque
// (IsPlayerTouchingAnyHitbox). stats.attackRadius sobrou só pra teia à distância (attack, 8
// direções, projétil real nascido via AnimationWebEvent) — mesmo papel que
// RangedEnemyController.InAttackRange() já usa: fora do range de toque, dispara teia se
// estiver dentro de stats.attackRadius; além dele, nenhum dos dois alcança, só persegue.
// Diferente de um RangedEnemyController comum, NUNCA foge: sempre tenta voltar a fechar
// distância pro melee (Move() só aproxima ou fica parada, nunca afasta).
// Não usa o pipeline genérico de Attack/AttackTrigger da base (hasAttackAnimation deve ficar
// FALSE no Inspector) porque esse pipeline só suporta 1 tipo de ataque por monstro — aqui são
// 2, escolhidos por toque/distância a cada frame, cada um com seu próprio trigger/cooldown/
// evento, tratados inteiramente em Move() (mesmo padrão arquitetural do Goblin Sapper/Rat
// People Royalty).
public class SpiderQueenController : EnemyController
{
    [Header("Bite (corpo a corpo — 4 direções diagonais)")]
    [SerializeField] private Collider2D attackHitboxNE;
    [SerializeField] private Collider2D attackHitboxNW;
    [SerializeField] private Collider2D attackHitboxSE;
    [SerializeField] private Collider2D attackHitboxSW;
    [SerializeField] private float biteCooldownDuration = 1.5f; // 🔢 ajustável

    [Header("Teia (à distância — 8 direções)")]
    [SerializeField] private GameObject webProjectilePrefab; // precisa ter SpiderWebProjectile
    [SerializeField] private float webCooldownDuration = 4f; // 🔢 ajustável

    private AttackCooldown biteCooldown;
    private AttackCooldown webCooldown;
    private bool isAttacking; // true durante bite OU teia — trava movimento, mesmo critério de "ação real" usado em toda outra classe do projeto

    // Bug real reportado pelo usuário (2026-11-15): Spider Queen travava parada pra sempre, sem
    // fazer nada. Causa: EnemyController.TakeDamage() dispara "DamageTrigger" (Any State, SEM
    // Exit Time) sempre que o boss leva dano fora do pipeline genérico de Attack (que ela nunca
    // usa) — se o player acerta bem no meio do clipe de Bite/Web, o Animator salta pro estado
    // Damage ANTES do Animation Event de fim (AnimationBiteEndEvent/AnimationWebEndEvent)
    // disparar, e isAttacking nunca mais volta a false. Mesmo failsafe que o pipeline genérico
    // já usa (EnemyController.maxAttackAnimationDuration, ver Update() base) — reaproveitado
    // aqui, já que a Spider Queen tem seu próprio isAttacking fora desse pipeline. Nome diferente
    // de propósito (não "attackAnimElapsed") — a base EnemyController já tem um campo privado com
    // esse nome exato, e Unity não aceita 2 campos com o mesmo nome na cadeia de herança
    // ("serialized multiple times", erro real visto no Console).
    private float customAttackElapsed;

    protected override void Awake()
    {
        base.Awake();
        LimitHitboxesToPlayer(attackHitboxNE, attackHitboxNW, attackHitboxSE, attackHitboxSW); // lag (2026-12-11)
        biteCooldown = new AttackCooldown(biteCooldownDuration);
        webCooldown = new AttackCooldown(webCooldownDuration);
    }

    protected override void Move(float deltaTime)
    {
        if (isAttacking)
        {
            SetMoving(false);

            // Failsafe (ver comentário na declaração de customAttackElapsed) — sem isso, um hit
            // que interrompe o clipe de Bite/Web no meio prende a Spider Queen parada pra
            // sempre, já que o Animation Event de fim nunca chega.
            customAttackElapsed += deltaTime;
            if (customAttackElapsed >= maxAttackAnimationDuration)
            {
                Debug.LogWarning($"[{GetType().Name}] AnimationBiteEndEvent/AnimationWebEndEvent nunca chegou — forçando fim do ataque (verifique o Animator Controller).");
                isAttacking = false;
            }
            return;
        }

        if (IsPlayerTouchingAnyHitbox())
        {
            // Colada no player -> idle_combat, tenta mordida pelo cooldown próprio.
            SetMoving(false);
            biteCooldown.Tick(deltaTime);
            if (biteCooldown.TryConsume()) StartBite();
            return;
        }

        // Fora de alcance de mordida -> SEMPRE aproxima (nunca foge, diferente de um Ranged
        // comum). Só tenta a teia se também estiver dentro do alcance dela
        // (RangedEnemyController.InAttackRange()) — além de stats.attackRadius, nem o Ranged
        // mais comum do jogo alcançaria, então a Spider Queen também não.
        Vector2 toPlayer = player.position - transform.position;
        float distance = toPlayer.magnitude;

        SetMoving(true);
        MoveInDirection(toPlayer.normalized);
        if (distance <= stats.attackRadius)
        {
            webCooldown.Tick(deltaTime);
            if (webCooldown.TryConsume()) StartWeb();
        }
    }

    // Mesmo critério do MeleeEnemyController — qualquer um dos 4 (não só o da direção que
    // está olhando) já libera; o golpe de verdade (AnimationBiteEvent) continua testando só o
    // trigger de GetHitboxForFacing(), no frame exato do Animation Event.
    private bool IsPlayerTouchingAnyHitbox()
    {
        var heroCollider = PlayerCollider;
        if (heroCollider == null) return false;

        if (attackHitboxNE != null && attackHitboxNE.IsTouching(heroCollider)) return true;
        if (attackHitboxNW != null && attackHitboxNW.IsTouching(heroCollider)) return true;
        if (attackHitboxSE != null && attackHitboxSE.IsTouching(heroCollider)) return true;
        if (attackHitboxSW != null && attackHitboxSW.IsTouching(heroCollider)) return true;
        return false;
    }

    private void StartBite()
    {
        isAttacking = true;
        customAttackElapsed = 0f;
        SetMoving(false);
        if (IsBoss) Sfx.Play(SoundId.BossCharge); // sistema de som (lista B)
        if (animator != null) animator.SetTrigger("BiteTrigger");
    }

    private void StartWeb()
    {
        isAttacking = true;
        customAttackElapsed = 0f;
        SetMoving(false);
        if (IsBoss) Sfx.Play(SoundId.BossCharge); // sistema de som (lista B)
        if (animator != null) animator.SetTrigger("WebTrigger");
    }

    // Animation Event, no frame exato em que a mordida conecta (clipes bite_ne/nw/se/sw).
    public void AnimationBiteEvent()
    {
        PlayAttackSound(ranged: false); // sistema de som (lista B) — toca mesmo se errar
        var hitbox = GetHitboxForFacing();
        if (hitbox == null) return;

        var heroCollider = PlayerCollider;
        if (heroCollider == null) return;
        if (!hitbox.IsTouching(heroCollider)) return; // player fora do trigger nesse frame exato -> o golpe erra

        var hero = PlayerHero;
        if (hero != null) using (StatSource.Push(StatSourceId)) hero.TakeDamage(stats.attackDamage);
    }

    // Animation Event, no fim do clipe de mordida.
    public void AnimationBiteEndEvent()
    {
        isAttacking = false;
    }

    // Animation Event, no frame exato em que a teia nasce (clipes attack_n/ne/e/se/s/sw/w/nw).
    public void AnimationWebEvent()
    {
        if (webProjectilePrefab == null || player == null) return;
        PlayAttackSound(ranged: true); // sistema de som (lista B)

        Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
        var obj = Instantiate(webProjectilePrefab, transform.position, Quaternion.identity, EnemyController.ContainerFor(IsBoss));
        var web = obj.GetComponent<SpiderWebProjectile>();
        if (web != null) web.Launch(dir);
    }

    // Animation Event, no fim do clipe de teia.
    public void AnimationWebEndEvent()
    {
        isAttacking = false;
    }

    // Classifica AimDirection (sempre em direção ao player) num dos 4 quadrantes diagonais —
    // mesmo critério do MeleeEnemyController, pra escolher a hitbox certa da mordida.
    private Collider2D GetHitboxForFacing()
    {
        bool east = AimDirection.x >= 0f;
        bool north = AimDirection.y >= 0f;

        if (north) return east ? attackHitboxNE : attackHitboxNW;
        return east ? attackHitboxSE : attackHitboxSW;
    }

    // Pipeline genérico de Attack nunca é usado — bite e teia são tratados inteiramente em
    // Move()/StartBite()/StartWeb() acima, igual ao Goblin Sapper/Rat People Royalty.
    protected override bool InAttackRange() => false;
    protected override bool? HitEventSoundRanged => null; // som de golpe nos próprios eventos (ou nenhum)
    protected override void ExecuteAttackHit() { }

    protected override bool InOwnAction => isAttacking; // golpe do herói não corta a ação (HurtReactionRules)
}
