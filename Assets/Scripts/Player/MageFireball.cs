using System.Collections.Generic;
using UnityEngine;

// Ultimate do Mage (GDD Seção 17.2/13) — Ground Target/Impact Area que vira Persistent Area,
// mesmo mecanismo da RangerKnife (voo -> chão), só que num objeto de 3 fases em vez de 2:
// Projectile (voo em ÂNGULO LIVRE, rotacionado de verdade — exceção do MVP, os outros
// projéteis retos travam nas 8 direções) -> Explosion (Animation Event aplica o dano de
// impacto, alto, numa área circular) -> GroundedFire (fica no chão causando dano em tick,
// igual as facas do Ranger, até acabar o tempo).
// Nenhum valor de voo/área/status é serializado aqui de propósito — todos são upgrade,
// decididos pelo Mage (controlador) e recebidos em Launch(). Upgrades futuros só editam o
// Mage.cs, nunca este prefab.
public class MageFireball : MonoBehaviour, IPooledProjectile
{
    private enum Phase { Flying, Exploding, Grounded, Disappearing }
    private FireLight fireLight;
    private Phase phase = Phase.Flying;

    // Mage (Rastro Flamejante/Chama Residual/Rastro Ardente, perks) — true enquanto esta
    // instância ainda está voando (só faz sentido consultar de fora pra decidir onde deixar
    // uma trilha de fogo no meio do caminho, ver Mage.TrySpawnGroundFirePatch).
    public bool IsFlying => phase == Phase.Flying && gameObject.activeInHierarchy; // guardada na fila nunca conta como voando

    // Mesmos perks acima — chamado no instante exato em que o objeto é destruído de verdade
    // (AnimationDisappearEndEvent), pra quem instanciou soltar a própria referência (ex.:
    // Mage.activeGroundFireTrailPatch) e poder nascer outra no lugar certo, sem nunca deixar
    // 2 trilhas da MESMA fonte ativas ao mesmo tempo.
    public System.Action OnDisappeared;

    private float flightSpeed;
    private float maxTravelDistance;
    private float explosionRadius;
    private float groundedDuration;
    private float groundedTickInterval;
    private float groundedRadius;
    private float fireStatusDuration;

    // Simulation Rings (Seção 24 do GDD, resolvido 2026-10-31) — sem jogador por perto pra se
    // importar com quem está pegando fogo aqui, não tem motivo pra ticar dano em ninguém. A
    // duração continua contando normal enquanto suspenso (o rastro ainda desaparece no tempo
    // certo) — só o tick de dano fica pausado. Mesmo raio padrão do anel próximo dos monstros
    // (EnemyController.simulationNearRingRadius), duplicado aqui de propósito (não é um
    // singleton compartilhado, cada efeito calibra o próprio).
    [SerializeField] private float simulationRingRadius = 15f; // 🔢 ajustável

    private Animator animator;
    private CircleCollider2D circleCollider;
    private Vector2 direction;
    private float impactDamage;
    private float groundedDamagePerSecond;
    private float groundedDamagePerTick;
    private float fireStatusDamagePerSecond;
    private float distanceTraveled;
    private bool explosionHitFired;
    private float groundedElapsed;
    private AttackCooldown groundedTick;
    private readonly HashSet<EnemyController> enemiesInRange = new();
    private readonly List<EnemyController> explosionTargets = new();
    private readonly List<EnemyController> groundedTickTargets = new();

    // Ultimate Estilhaçada (carta, 2026-12-10): ao explodir num monstro, 3 bolas menores saem do ponto da
    // explosão (−30°/0°/+30°) com `shatterPercent` do dano. Estilhaço nunca se divide e não acerta quem gerou ele.
    private float shatterPercent;
    private bool isShard;
    private EnemyController shatterSource, ignoreTarget;
    public void SetShatter(float percent) => shatterPercent = percent;

    private void Awake()
    {
        fireLight = FireLight.Attach(transform, 2f, 0.25f, LightFlashPool.Fire); // etapa 2: a bola de fogo ilumina
        animator = GetComponent<Animator>();
        circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider != null) flightRadius = circleCollider.radius;
        // Ver PhysicsUtility — sem Rigidbody2D, o trigger deste projétil às vezes nunca
        // disparava (tunelamento, bug crítico reportado pelo usuário, 2026-10-25).
        PhysicsUtility.EnsureKinematicRigidbody2D(gameObject);
    }

    private float flightRadius; // raio do collider no prefab (explosão e chão trocam o raio)

    // Fila de projéteis (HeroProjectilePool): volta tudo ao que um Instantiate novo teria.
    public void ResetForReuse()
    {
        phase = Phase.Flying;
        OnDisappeared = null;
        flightSpeed = 0f; maxTravelDistance = 0f; explosionRadius = 0f;
        groundedDuration = 0f; groundedTickInterval = 0f; groundedRadius = 0f; fireStatusDuration = 0f;
        direction = Vector2.zero; impactDamage = 0f; groundedDamagePerSecond = 0f; groundedDamagePerTick = 0f; fireStatusDamagePerSecond = 0f;
        distanceTraveled = 0f; explosionHitFired = false; groundedElapsed = 0f; groundedTick = null;
        enemiesInRange.Clear(); explosionTargets.Clear(); groundedTickTargets.Clear();
        shatterPercent = 0f; isShard = false; shatterSource = null; ignoreTarget = null;
        if (circleCollider != null) circleCollider.radius = flightRadius;
    }

    // damagePerSecond/fireDamagePerSecond são TAXAS (GDD: "0,5x o dano do Mage por segundo"
    // na área, "metade do dano do Mage por segundo" no status Fire) — o dano real de cada
    // tick da área só é calculado em AnimationExplosionEndEvent(), multiplicando pela
    // duração real do tick (groundedTickInterval), pra não depender dele ser exatamente 1s;
    // o status Fire já recebe a taxa pronta, porque quem tica ele é o StatusEffectController
    // do próprio monstro, não este script (ver ApplyStatusEffect).
    private CloneSource cloneSource; // nulo = herói (clone: reflexo do herói)
    private string statSource; // resumo da run: fonte deste lançamento

    public void Launch(Vector2 dir, float impact, float damagePerSecond, float fireDamagePerSecond,
        float speed, float travelDistance, float impactRadius, float groundDuration, float groundTickInterval, float groundRadius, float burnDuration)
    {
        cloneSource = CloneSource.Current; // Clone: acerto deste lançamento é de quem lançou
        statSource = StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.Skill(2)); // resumo da run
        direction = dir.normalized;
        impactDamage = impact;
        groundedDamagePerSecond = damagePerSecond;
        fireStatusDamagePerSecond = fireDamagePerSecond;
        flightSpeed = speed;
        maxTravelDistance = travelDistance;
        explosionRadius = impactRadius;
        groundedDuration = groundDuration;
        groundedTickInterval = groundTickInterval;
        groundedRadius = groundRadius;
        fireStatusDuration = burnDuration;

        // Sprite de referência nasce apontando pra "cima" (N, +Y) — mesma técnica da
        // RangerArrow/EnemyProjectile.
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Update()
    {
        if (fireLight != null) fireLight.On = phase == Phase.Flying || phase == Phase.Grounded; // explosão = clarão do pool
        if (!GameplayGate.IsActive) return;

        if (phase == Phase.Flying) UpdateFlying();
        else if (phase == Phase.Grounded) UpdateGrounded();
    }

    private readonly PixelTrail pixelTrail = PixelTrail.Ember(); // brasas que caem (etapa 4 do polimento)

    private void UpdateFlying()
    {
        // position direto (espaço de mundo), não Translate — o Transform está rotacionado,
        // então os eixos locais giraram junto (mesmo motivo da RangerArrow/RangerKnife).
        float step = flightSpeed * Time.deltaTime;
        transform.position += (Vector3)(direction * step);
        distanceTraveled += step;
        pixelTrail.Tick(transform.position, Time.deltaTime);
        if (distanceTraveled >= maxTravelDistance) Explode();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;

        if (phase == Phase.Flying)
        {
            var hit = other.GetComponent<EnemyController>();
            if (hit != null && ReferenceEquals(hit, ignoreTarget)) return; // estilhaço: passa por quem gerou ele
            shatterSource = hit;
            Explode();
        }
        else if (phase == Phase.Grounded)
        {
            // Só entra na lista de quem toma dano no próximo tick — não aplica na hora, pra
            // não dar 2 hits (entrada + tick) no mesmo instante (mesmo padrão da RangerKnife).
            var enemy = other.GetComponent<EnemyController>();
            if (enemy != null) enemiesInRange.Add(enemy);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (phase != Phase.Grounded) return;
        if (!other.CompareTag("Enemy")) return;
        var enemy = other.GetComponent<EnemyController>();
        if (enemy != null) enemiesInRange.Remove(enemy);
    }

    private void Explode()
    {
        phase = Phase.Exploding;
        explosionHitFired = false;
        Sfx.Play(SoundId.MageFireballExplode); // sistema de som
        // A rotação em ângulo livre só faz sentido durante o voo — a partir daqui (Explosion,
        // e depois GroundedFire/Disappearing) o sprite fica na orientação normal, sem torcer
        // conforme a direção em que a bola veio voando.
        transform.rotation = Quaternion.identity;
        // Collider passa a representar a área de explosão de verdade (em vez de um
        // OverlapCircle com um raio calculado à parte, que podia dessincronizar do visual e
        // "às vezes pegava, às vezes não" — relatado pelo usuário). /scale.x pelo mesmo
        // motivo do groundedRadius abaixo: explosionRadius já é o valor FINAL, mas
        // circleCollider.radius é local e a escala do GameObject multiplica de novo.
        if (circleCollider != null) circleCollider.radius = explosionRadius / transform.localScale.x;
        if (animator != null) animator.SetTrigger("ExplodeTrigger");
    }

    // Animation Event, no frame de impacto do clipe "Explosion" — dano alto numa área
    // circular (GDD: "4x o dano do Mage"), independente de quantos monstros tem dentro.
    public void AnimationExplosionHitEvent()
    {
        if (explosionHitFired) return;
        explosionHitFired = true;
        LightFlashPool.Flash(transform.position, LightFlashPool.Fire, explosionRadius * 1.5f, 1.2f, 0.4f); // etapa 2: clarão

        if (circleCollider == null) return;

        // Overlap() do próprio collider (já redimensionado em Explode()) — mesmo padrão
        // confiável usado no golpe do Barbarian/shield bash do Paladin/fire do Mage, em vez
        // de um OverlapCircle com raio calculado à parte.
        // 128 (não 16) — monstro tem 2 Collider2D, 16 saturava com só 8 monstros aglomerados
        // perto do player, deixando o resto fora do hit sem erro nenhum (bug real, 2026-10-26).
        var results = new Collider2D[128];
        int count = circleCollider.Overlap(ContactFilter2D.noFilter, results);
        // Dedup obrigatório — mesmo bug do primário do Mage (ver EnemyController.CollectDistinct()).
        // (O dano no chão em UpdateGrounded usa enemiesInRange, que já deduplica por natureza
        // sendo HashSet — mas precisou de uma cópia própria por um motivo diferente, ver lá.)
        EnemyController.CollectDistinct(results, count, explosionTargets);
        foreach (var enemy in explosionTargets)
        {
            if (ReferenceEquals(enemy, ignoreTarget)) continue; // estilhaço não acerta quem gerou ele
            using (StatSource.Push(statSource)) HeroDamage.Direct(enemy, impactDamage, CardAbility.Ultimate, from: cloneSource); // catálogo de cartas: ponto único
        }
        if (shatterPercent > 0f && !isShard && shatterSource != null) SpawnShards();
    }

    private void SpawnShards()
    {
        float p = shatterPercent, s = UltimateCardRules.ShardScale;
        foreach (float angle in UltimateCardRules.ShardAngles)
        {
            var obj = HeroProjectilePool.SpawnLike(gameObject, transform.position, transform.parent);
            obj.transform.localScale = transform.localScale * s;
            var shard = obj.GetComponent<MageFireball>();
            if (shard == null) continue;
            shard.Launch(Quaternion.Euler(0, 0, angle) * direction, impactDamage * p, groundedDamagePerSecond * p, fireStatusDamagePerSecond * p,
                flightSpeed, maxTravelDistance * 0.5f, explosionRadius * s, groundedDuration, groundedTickInterval, groundedRadius * s, fireStatusDuration);
            shard.cloneSource = cloneSource; // estilhaço do clone continua sendo do clone
            shard.isShard = true;
            shard.ignoreTarget = shatterSource;
        }
    }

    // Animation Event, no fim do clipe "Explosion" — vira a área persistente no chão (mesmo
    // instante que a RangerKnife chama BecomeGrounded()).
    public void AnimationExplosionEndEvent() => EnterGroundedPhase();

    // Mage (Rastro Flamejante/Chama Residual/Rastro Ardente, perks) — variante "mini" desta
    // MESMA prefab, usada pelas trilhas de fogo menores que o Mage deixa pra trás (no hit do
    // primário, na origem do teleporte, no caminho da bola de fogo da Ultimate) — pedido
    // explícito do usuário: "mesmo prefab da ultimate no grounded, só que menor". Pula Flying/
    // Exploding inteiros, nasce direto em Grounded (sem voo, sem explosão de impacto —
    // impactDamage fica 0, nunca é usado). Quem chama já decidiu escala (transform.localScale)
    // ANTES de chamar isto, mesmo critério do fireball principal em Mage.AnimationUltimateLaunchEvent.
    public void LaunchGroundedOnly(float damagePerSecond, float fireDamagePerSecond, float groundDuration, float groundTickInterval, float groundRadius, float burnDuration)
    {
        cloneSource = CloneSource.Current; // Clone: acerto deste lançamento é de quem lançou
        statSource = StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.Skill(2)); // resumo da run
        groundedDamagePerSecond = damagePerSecond;
        fireStatusDamagePerSecond = fireDamagePerSecond;
        groundedDuration = groundDuration;
        groundedTickInterval = groundTickInterval;
        groundedRadius = groundRadius;
        fireStatusDuration = burnDuration;
        EnterGroundedPhase();
    }

    private void EnterGroundedPhase()
    {
        phase = Phase.Grounded;
        groundedElapsed = 0f;
        groundedTick = new AttackCooldown(groundedTickInterval);
        groundedDamagePerTick = groundedDamagePerSecond * groundedTickInterval;
        // groundedRadius já vem FINAL (ver Launch()), mas circleCollider.radius é um valor
        // LOCAL — Unity multiplica pela escala do GameObject de novo na hora de calcular a
        // forma real no mundo. Sem dividir aqui, a área ficaria ao quadrado (ex.: upgrade 2x
        // virando 4x de raio de verdade).
        if (circleCollider != null) circleCollider.radius = groundedRadius / transform.localScale.x;
        if (animator != null) animator.Play("GroundedFire");

        // Pega de graça quem já estava exatamente em cima do ponto de pouso — mudar o raio
        // do collider não reemite OnTriggerEnter2D pra quem já estava sobreposto. Overlap()
        // do próprio collider (já redimensionado acima) — mesmo motivo do fix da explosão.
        if (circleCollider != null)
        {
            // 128 (não 16) — mesmo motivo do fix em ApplyImpactExplosion acima.
            var results = new Collider2D[128];
            int count = circleCollider.Overlap(ContactFilter2D.noFilter, results);
            for (int i = 0; i < count; i++)
            {
                if (!results[i].CompareTag("Enemy")) continue;
                var enemy = results[i].GetComponent<EnemyController>();
                if (enemy != null) enemiesInRange.Add(enemy);
            }
        }
    }

    private void UpdateGrounded()
    {
        groundedElapsed += Time.deltaTime;
        if (groundedElapsed >= groundedDuration)
        {
            phase = Phase.Disappearing;
            if (animator != null) animator.SetTrigger("DisappearTrigger");
            return;
        }

        // Simulation Rings — sem jogador por perto, suspende só o tick de dano (ver campo
        // simulationRingRadius acima); a contagem de groundedDuration já aconteceu antes
        // deste if, então o rastro continua desaparecendo no tempo certo mesmo abandonado.
        if (!IsPlayerNearby()) return;

        groundedTick.Tick(Time.deltaTime);
        if (!groundedTick.TryConsume()) return;

        enemiesInRange.RemoveWhere(e => e == null); // limpa quem morreu desde o último tick

        // Cópia pro foreach — TakeDamage() pode matar o monstro ou empurrar outro (knockback)
        // fora do raio, e isso dispara OnTriggerExit2D NESTE MESMO MageFireball de volta, que
        // faz enemiesInRange.Remove() enquanto o foreach original ainda estava rodando nele
        // (InvalidOperationException: "Collection was modified").
        groundedTickTargets.Clear();
        groundedTickTargets.AddRange(enemiesInRange);

        foreach (var enemy in groundedTickTargets)
        {
            var statusEffects = enemy.GetComponent<StatusEffectController>();
            // Imune a Fire (ex.: futuro Fire Elemental) não leva o dano da superfície nem
            // pega o status — só o impacto direto da explosão (AnimationExplosionHitEvent)
            // continua acertando normal, esse aqui é o rastro "elemental" propriamente dito.
            if (statusEffects != null && statusEffects.IsImmuneTo(StatusEffectType.Fire)) continue;

            using (StatSource.Push(statSource)) enemy.TakeDamage(groundedDamagePerTick, isDirectPlayerHit: false); // rastro/DoT, sem Game Feel — só o impacto direto (linha ~150) aciona
            // Além do dano da área em si, quem está dentro no tick ganha o status Fire —
            // continua queimando por conta própria mesmo depois de sair da área.
            if (statusEffects != null) statusEffects.ApplyStatusEffect(StatusEffectType.Fire, fireStatusDuration, fireStatusDamagePerSecond);
        }
    }

    // Animation Event, no fim do clipe "Disapear" — só agora o objeto é destruído de
    // verdade (não mais Destroy() instantâneo assim que o tempo no chão acaba).
    public void AnimationDisappearEndEvent()
    {
        OnDisappeared?.Invoke();
        HeroProjectilePool.Release(gameObject);
    }

    // Único player do jogo — nunca via física, só pela tag (mesmo critério do EnemyProjectile/
    // OrcShamanTotem).
    private bool IsPlayerNearby()
    {
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        return playerObj != null && Vector2.Distance(transform.position, playerObj.transform.position) <= simulationRingRadius;
    }

    // Visualiza no Editor o raio real dos 2 círculos (impacto e área no chão) — pra montar o
    // Collider2D/sprite/posição certinho sem precisar rodar em Play Mode pra ver o tamanho.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);

        Gizmos.color = new Color(1f, 0.5f, 0f); // laranja
        Gizmos.DrawWireSphere(transform.position, groundedRadius);
    }
}
