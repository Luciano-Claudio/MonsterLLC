using System.Collections.Generic;
using UnityEngine;

// IA genérica de pet de início de dia (GDD: "Pets de início de dia (Mage/Blood Mage)") —
// Phoenix e Elemental de Sangue usam esta MESMA classe, só trocando prefab/Animator (arte).
// Não é EnemyController nem HeroController: sem Vida própria, sem TakeDamage — o pet nunca é
// alvo válido porque EnemyController só procura GameObject.FindGameObjectWithTag("Player")
// (conferido no código atual); contanto que este prefab NÃO tenha a tag "Player", já é
// invisível pra detecção de monstro sem nenhuma flag extra.
//
// Phoenix usa só 3 estados de verdade (sem Idle/Walk separados): "Fly" cobre parado e se
// movendo ao mesmo tempo (Blend Tree 4 direções, sempre mostrando a última direção conhecida
// mesmo parado), "Attack" e "Die"/disappear (tocado quando o herói morre, não Destroy()
// instantâneo). O Elemental de Sangue (Sprint 30) já tem Idle e Move como Blend Trees
// separados — o único nome de estado que este script depende diretamente é "Summon" (ver
// MoveTowards), então qualquer Animator com Summon + o resto funciona aqui.
public class PetController : MonoBehaviour
{
    [SerializeField] private float chaseRadius = 6f; // 🔢 raio ao redor do DONO (não do pet) onde aceita perseguir
    [SerializeField] private float leashDistance = 2.5f; // 🔢 distância que tenta manter do dono sem alvo
    [SerializeField] private float moveSpeed = 3.5f; // 🔢
    [SerializeField] private float contactRange = 0.6f; // 🔢 alcance de contato, igual Melee comum

    [Header("Ataque — 4 hitboxes fixas por direção, igual golpe do Barbarian/Melee comum")]
    [SerializeField] private Collider2D attackHitboxNE;
    [SerializeField] private Collider2D attackHitboxNW;
    [SerializeField] private Collider2D attackHitboxSE;
    [SerializeField] private Collider2D attackHitboxSW;
    [SerializeField] private float attackCooldownDuration = 1f; // 🔢
    [SerializeField] private float damage = 2f; // 🔢 — cartas específicas (dano/velocidade/vel. ataque) chegam no Card Framework, Sprint 35

    private Transform owner;
    private Transform teleportPoint; // pra onde o pet salta quando o jogador muda de andar
    private Animator animator;
    private bool hasIsMovingParam;
    private bool hasActionSpeedMultiplierParam;
    private AttackCooldown attackCooldown;
    private Transform currentTarget;
    private float damageMultiplier = 1f;

    // Fênix Vingativa (Mage, Survival #27, perk) — bônus TEMPORÁRIO de dano, decaindo sozinho
    // (ver Update()), empilhado em CIMA do damageMultiplier normal (não substitui ele).
    private float temporaryDamageBonusMultiplier = 1f;
    private float temporaryDamageBonusRemaining;
    // Direção NE/NW/SE/SW só (Blend Tree de 4 pontos, mesmo esquema do quadrante do
    // Barbarian) — nunca fica em (0,0): precisa de um valor inicial não-zero pro Blend Tree
    // já nascer numa pose válida antes do primeiro movimento/ataque.
    private Vector2 facing = new Vector2(0.7f, -0.7f);
    private bool isAttacking;
    private bool attackHitFired;
    private bool isDead;
    private readonly List<EnemyController> hitTargets = new();

    // sizeMultiplier/actionSpeedMultiplier/damageMult/cooldownMult/chaseRadiusMult vêm do Mage
    // ou do Blood Mage (os 2 reaproveitam esta mesma classe) — upgrades do pet, decididos pelo
    // controlador do herói, não por este prefab (mesmo critério do resto do projeto — ver
    // comentário no PaladinHammer.cs/HeroProjectile.cs, por exemplo).
    // cooldownReductionMultiplier é um bônus EXTRA por cima do que actionSpeedMultiplier já
    // implica (Garras Ágeis/Fúria sem Pausa, perks) — os 2 se multiplicam no DurationMultiplier
    // final, mesmo critério de HeroController.SetActionSpeedMultiplier vs SetPrimaryCooldownMultiplier
    // (velocidade de ANIMAÇÃO e redução de COOLDOWN são 2 perks/upgrades diferentes).
    public void Initialize(Transform petOwner, Transform spawnPoint, float sizeMultiplier, float actionSpeedMultiplier, float damageMult = 1f, float cooldownReductionMultiplier = 1f, float chaseRadiusMultiplier = 1f)
    {
        owner = petOwner;
        teleportPoint = spawnPoint;
        damageMultiplier = damageMult;
        chaseRadius *= chaseRadiusMultiplier;
        ApplyMultipliers(sizeMultiplier, actionSpeedMultiplier, cooldownReductionMultiplier);
    }

    // Etapa 4 — reaplicável a qualquer momento (cartas de pet pegas com o pet já em campo).
    public void ApplyMultipliers(float sizeMultiplier, float actionSpeedMultiplier, float cooldownReductionMultiplier, float damageMult = -1f)
    {
        if (damageMult >= 0f) damageMultiplier = damageMult; // catálogo de cartas — Primal Bond
        transform.localScale = Vector3.one * sizeMultiplier;
        if (hasActionSpeedMultiplierParam) animator.SetFloat("ActionSpeedMultiplier", actionSpeedMultiplier);
        // Animação mais rápida sem reduzir o cooldown de verdade deixaria o pet "animando
        // rápido mas atacando no mesmo ritmo de sempre" — igual ao Attack do herói, os 2
        // andam juntos por padrão, e a redução extra (perks/cartas) se soma em cima.
        attackCooldown ??= new AttackCooldown(attackCooldownDuration);
        attackCooldown.DurationMultiplier = cooldownReductionMultiplier / actionSpeedMultiplier;
    }

    // Fênix Vingativa (Mage, Survival #27, perk) — chamado pelo Mage quando o HERÓI leva dano.
    // Reaplicar enquanto já está ativo só reseta a duração (mesmo critério de
    // StatusEffectController.ApplyStatusEffect) — nunca empilha o bônus em cima dele mesmo.
    public void ApplyTemporaryDamageBonus(float bonusMultiplier, float duration)
    {
        temporaryDamageBonusMultiplier = bonusMultiplier;
        temporaryDamageBonusRemaining = duration;
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        // Achado real (console do usuário): Animator.SetBool/SetFloat num parâmetro que não
        // existe no Controller NÃO é silencioso — a Unity loga "Parameter 'X' does not exist"
        // toda vez. Cacheado 1x aqui (em vez de escanear animator.parameters todo frame em
        // SetMoving) pros 2 parâmetros que só o Elemental de Sangue tem de verdade (Phoenix
        // não) — ver comentário de SetMoving abaixo.
        hasIsMovingParam = HasParameter("IsMoving");
        hasActionSpeedMultiplierParam = HasParameter("ActionSpeedMultiplier");
        attackCooldown = new AttackCooldown(attackCooldownDuration);
        SpriteOutline.Apply(GetComponentInChildren<SpriteRenderer>(), OutlineKind.Pet); // etapa 7: contorno do pet
    }

    private bool HasParameter(string paramName)
    {
        if (animator == null) return false;
        foreach (var p in animator.parameters)
        {
            if (p.name == paramName) return true;
        }
        return false;
    }

    // GameEvents.OnHeroRespawned (teleportava o pet junto quando o herói respawnava no mesmo
    // lugar) removido — GDD Deadline 8.1, Seção 3: o herói nunca mais é "respawnado", é
    // destruído e reinstanciado (GameplayBootstrap.RespawnHeroFresh()), que já chama
    // PetController.DestroyAll() antes de summonar o pet novo. Este pet nunca sobrevive pra
    // precisar teleportar.

    private void Update()
    {
        if (!GameplayGate.IsActive || owner == null || isDead) return;

        if (temporaryDamageBonusRemaining > 0f)
        {
            temporaryDamageBonusRemaining -= Time.deltaTime;
            if (temporaryDamageBonusRemaining <= 0f) temporaryDamageBonusMultiplier = 1f;
        }

        attackCooldown.Tick(Time.deltaTime);
        if (isAttacking) return; // golpe em andamento -- não se move nem re-escolhe alvo

        FindTarget();

        if (currentTarget != null)
        {
            float distToTarget = Vector2.Distance(transform.position, currentTarget.position);
            if (distToTarget <= contactRange)
            {
                SetMoving(false);
                TryAttack();
            }
            else MoveTowards(currentTarget.position);
        }
        else
        {
            float distToOwner = Vector2.Distance(transform.position, owner.position);
            if (distToOwner > leashDistance) MoveTowards(owner.position);
            // Dentro do leash e sem alvo: fica parado, mantendo a última pose conhecida (Phoenix
            // cobre parado+movendo num "Fly" só — o Elemental de Sangue usa IsMoving pra
            // transicionar entre Idle e Move de verdade, ver SetMoving).
            else SetMoving(false);
        }
    }

    // Phoenix não tem esse parâmetro no Animator. Suposição antiga errada (achado real, console
    // do usuário): SetBool() num parâmetro inexistente NÃO é silencioso, a Unity loga
    // "Parameter 'IsMoving' does not exist" toda chamada — por isso o hasIsMovingParam
    // (cacheado 1x em Awake). Só o Elemental de Sangue (Sprint 30) realmente usa IsMoving pra
    // transicionar entre Idle e Move (mesmo critério do IsMoving do EnemyController/HeroController).
    private void SetMoving(bool moving)
    {
        if (hasIsMovingParam) animator.SetBool("IsMoving", moving);
    }

    // Raio de perseguição centrado no DONO, não no pet (GDD, explícito) — um pet que já esteja
    // longe perseguindo não passa a "enxergar" mais longe do que o próprio herói enxergaria.
    // Trava no alvo escolhido até ele morrer de verdade (GameObject destruído) — não reavalia
    // por distância a cada frame, senão o pet fica trocando de alvo toda vez que o jogador se
    // move e um monstro diferente vira "o mais próximo". currentTarget (Transform) já vira
    // null sozinho quando o GameObject é destruído (Unity sobrecarrega "!=" pra isso).
    private void FindTarget()
    {
        if (currentTarget != null) return;

        var hits = Physics2D.OverlapCircleAll(owner.position, chaseRadius);
        float closest = float.MaxValue;
        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Enemy")) continue;
            float dist = Vector2.Distance(transform.position, hit.transform.position);
            if (dist < closest)
            {
                closest = dist;
                currentTarget = hit.transform;
            }
        }
    }

    private void MoveTowards(Vector2 destination)
    {
        Vector2 dir = (destination - (Vector2)transform.position).normalized;
        facing = dir;
        SetMoving(true);
        if (animator != null)
        {
            animator.SetFloat("DirX", dir.x);
            animator.SetFloat("DirY", dir.y);
        }

        // Movimento real nunca durante "Summon" — mesmo critério do HeroController pro "Walk".
        // Sem isso, o pet deslizava durante o clipe de Summon (antes do Animator sair dele de
        // verdade), feio demais visualmente. Checagem negativa (em vez de "só durante Fly")
        // de propósito: Phoenix cobre parado+movendo num "Fly" só, mas o Elemental de Sangue
        // (Sprint 30) tem Idle e Move separados — os 2 formatos precisam funcionar aqui.
        if (AnimatorStateCheck.IsInState(animator, "Summon")) return;
        transform.position += (Vector3)(dir * moveSpeed * Time.deltaTime);
    }

    private void TryAttack()
    {
        if (!attackCooldown.TryConsume()) return;

        isAttacking = true;
        attackHitFired = false;
        if (currentTarget != null) facing = (currentTarget.position - transform.position).normalized;
        if (animator != null)
        {
            animator.SetFloat("DirX", facing.x);
            animator.SetFloat("DirY", facing.y);
            animator.SetTrigger("AttackTrigger");
        }
    }

    // Animation Event -- mesmo instante exato do golpe do Barbarian/Melee comum.
    public void AnimationAttackHitEvent()
    {
        if (attackHitFired) return;
        attackHitFired = true;

        Collider2D hitbox = GetHitboxForFacing();
        if (hitbox == null) return;

        // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
        // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
        var results = new Collider2D[128];
        int count = hitbox.Overlap(ContactFilter2D.noFilter, results);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        EnemyController.CollectDistinct(results, count, hitTargets);
        float finalDamage = damage * damageMultiplier * temporaryDamageBonusMultiplier;
        foreach (var enemy in hitTargets) enemy.TakeDamage(finalDamage, isDirectPlayerHit: false); // dano de Pet, sem Game Feel (decisão do usuário: só o hit direto do jogador aciona)
    }

    // Animation Event, fim do clipe de ataque.
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
    }

    // Mesmo critério de 4 quadrantes do Barbarian.GetHitboxForFacing().
    private Collider2D GetHitboxForFacing()
    {
        bool east = facing.x >= 0f;
        bool north = facing.y >= 0f;
        if (north) return east ? attackHitboxNE : attackHitboxNW;
        return east ? attackHitboxSE : attackHitboxSW;
    }

    // Chamado pelo Mage/Blood Mage quando o herói morre (GDD: "o pet também vai para a
    // animação de desaparecer") — toca o clipe de die/disappear e só destrói o objeto quando
    // ele termina (AnimationDieEndEvent), não Destroy() instantâneo.
    public void Disappear()
    {
        if (isDead) return;
        isDead = true;
        isAttacking = false;
        if (animator != null) animator.SetTrigger("DieTrigger");
    }

    // Animation Event, no fim do clipe de die/disappear.
    public void AnimationDieEndEvent()
    {
        Destroy(gameObject);
    }

    // GDD Deadline 8.1, Seção 3 — achado real: GameplayBootstrap.RespawnHeroFresh() agora
    // destrói e reinstancia o herói do zero a cada dia (retry ou avanço), em vez de só
    // reposicionar a mesma instância. O pet antigo (owner agora destruído) ficaria congelado
    // pra sempre na cena — Update() já tem guard de `owner == null`, mas nunca se autodestrói
    // sozinho. O herói novo já resumona seu próprio pet via AnimationSummonPetEvent, como
    // sempre fez; este método só limpa o que sobrou do herói anterior.
    public static void DestroyAll()
    {
        var pets = Object.FindObjectsByType<PetController>(FindObjectsSortMode.None);
        foreach (var pet in pets)
        {
            if (pet != null) Destroy(pet.gameObject);
        }
    }
}
