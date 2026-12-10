using UnityEngine;

// Projétil reto de herói (GDD Seção 13) — carrega uma reserva de dano em vez de aplicar o
// dano cheio de uma vez: ao acertar um monstro, gasta da reserva só o mínimo entre ela e a
// vida do alvo, e continua a mesma trajetória se sobrar. Diferente do projétil de monstro
// comum (EnemyProjectile), que aplica dano cheio e é destruído no primeiro contato.
//
// speed/maxDistance/knockbackForce NÃO são serializados aqui de propósito — são valores de
// upgrade, decididos pelo herói que instancia este prefab (hoje só o Barbarian) e recebidos
// em Launch(). Assim, upgrades futuros só editam o controlador do herói, nunca este prefab.
//
// Infra pros perks de Cima do Barbarian (Seção 11, R10 — construída com default neutro, sem
// nenhum perk escrevendo ainda, isso é conteúdo da próxima fase). Cada capacidade é um Set*()
// separado, opt-in, nunca exigido por Launch() — zero risco pro caminho existente (Launch()
// em si não mudou 1 caractere).
public class HeroProjectile : MonoBehaviour, IPooledProjectile
{
    // Opcional — 8 estados soltos (N/NE/E/SE/S/SW/W/NW), sem Blend Tree e sem parâmetro
    // nenhum: a direção não muda depois do disparo, então Launch() só dá Play() direto pelo
    // nome do estado uma vez, sem passar pelo grafo de transições.
    private Animator animator;

    // Espinho do Thornwake Armor (pedido do usuário, 2026-11-27): sprite desenhado apontando pro Norte, girado
    // pelo código na direção do voo. Desligado (Thunder Blade) = sem rotação, a animação de 8 direções cuida.
    [SerializeField] private bool rotateToDirection;

    private Vector2 direction;
    private float damageReserve;
    private float speed;
    private float maxDistance;
    private float knockbackForce;
    private float distanceTraveled;

    // Cima #26 (Renovação de Batalha — cura por inimigo atingido) e #24 (Trilha de Fúria —
    // Ground Crack no caminho) precisam saber QUEM disparou, pra devolver o efeito pro herói
    // certo. Nulo por padrão — projétil funciona idêntico a antes sem isso.
    private HeroController owner;
    public void SetOwner(HeroController owner) => this.owner = owner;

    // Cima #23 (Explosão de Impacto) — dano em área no ponto de impacto, % do dano JÁ aplicado
    // no alvo principal (não da reserva inteira, pra não dobrar o dano de perfuração). Raio 0 =
    // sem efeito (default).
    private float explosionRadius;
    private float explosionDamagePercent;
    public void SetExplosion(float radius, float damagePercentOfHit)
    {
        explosionRadius = radius;
        explosionDamagePercent = damagePercentOfHit;
    }

    // Cima #26 (Renovação de Batalha) — cura o dono, % do dano causado em CADA acerto (não só
    // no 1º). 0 = sem efeito (default).
    private float healPercentPerHit;
    public void SetHealOnHit(float percentOfDamageDealt) => healPercentPerHit = percentOfDamageDealt;

    // Etapa 4 — Barbarian Bloodlust: a lâmina (Thunder Blade) aplica Bleeding em CADA acerto. O dps vem pronto
    // (congelado no arremesso, já com o Shift). 0 = sem efeito (default).
    // Catálogo de cartas — espinho do Thornwake Armor NÃO é acerto direto do herói (sem crítico/bônus).
    private bool countsAsHeroHit = true;
    public void SetCountsAsHeroHit(bool value) => countsAsHeroHit = value;

    private float bleedDamagePerSecond;
    private float bleedDuration;
    public float BleedDamagePerSecond => bleedDamagePerSecond;
    public void SetBleed(float damagePerSecond, float duration)
    {
        bleedDamagePerSecond = damagePerSecond;
        bleedDuration = duration;
    }

    // Cima #24 (Trilha de Fúria) — rolado periodicamente (groundCrackTrailTickInterval) enquanto
    // o projétil viaja; prefab nulo = sem efeito (default). Reaproveita o MESMO prefab de
    // GroundCrack do Barbarian (passado por quem chama SetGroundCrackTrail), nunca cria um novo.
    [SerializeField] private GameObject groundCrackTrailPrefab; // pode vir null — opcional, setado via SetGroundCrackTrail
    private float groundCrackTrailChance;
    private float groundCrackTrailDamagePerSecond;
    private float groundCrackTrailTickInterval = 0.5f;
    private float groundCrackTrailDuration = 3f;
    private float groundCrackTrailElapsed;

    public void SetGroundCrackTrail(GameObject prefab, float chancePerTick, float damagePerSecond, float tickInterval, float duration)
    {
        groundCrackTrailPrefab = prefab;
        groundCrackTrailChance = chancePerTick;
        groundCrackTrailDamagePerSecond = damagePerSecond;
        groundCrackTrailTickInterval = tickInterval;
        groundCrackTrailDuration = duration;
    }

    // Cima #30 (Fragmentação Sem Fim) — ao acertar, se divide em 2 filhos (metade do dano/
    // reserva cada, direções desviadas ±45° da atual), que podem se dividir de novo até
    // fragmentDepthRemaining chegar a 0 — CAP explícito, nunca recursão infinita.
    // fragmentOnHit=false (default) = sem efeito, comportamento idêntico a antes.
    private bool fragmentOnHit;
    private int fragmentDepthRemaining;
    private float fragmentDamageDecayPercent = 50f;
    public void SetFragmentation(bool enabled, int depthRemaining, float damageDecayPercent)
    {
        fragmentOnHit = enabled;
        fragmentDepthRemaining = depthRemaining;
        fragmentDamageDecayPercent = damageDecayPercent;
    }

    // Ultimate Estilhaçada (carta, 2026-12-10): no 1º acerto solta 3 estilhaços menores (−30°/0°/+30°) com
    // `shatterPercent` do dano daquele acerto. Estilhaço nunca se divide e não acerta quem gerou ele.
    private float shatterPercent;
    private bool isShard, shattered;
    private EnemyController ignoreTarget;
    public void SetShatter(float percent) => shatterPercent = percent;

    private readonly PixelTrail pixelTrail = PixelTrail.Arrow(); // rastro claro (etapa 4 do polimento)

    private GameObject prefabGroundCrackTrailPrefab; // valor do prefab (o campo é serializado e SetGroundCrackTrail troca)

    private void Awake()
    {
        animator = GetComponent<Animator>();
        prefabGroundCrackTrailPrefab = groundCrackTrailPrefab;
    }

    // Fila de projéteis (HeroProjectilePool): volta tudo ao que um Instantiate novo teria.
    public void ResetForReuse()
    {
        direction = Vector2.zero; damageReserve = 0f; speed = 0f; maxDistance = 0f; knockbackForce = 0f; distanceTraveled = 0f;
        owner = null;
        explosionRadius = 0f; explosionDamagePercent = 0f;
        healPercentPerHit = 0f;
        countsAsHeroHit = true;
        bleedDamagePerSecond = 0f; bleedDuration = 0f;
        groundCrackTrailPrefab = prefabGroundCrackTrailPrefab;
        groundCrackTrailChance = 0f; groundCrackTrailDamagePerSecond = 0f;
        groundCrackTrailTickInterval = 0.5f; groundCrackTrailDuration = 3f; groundCrackTrailElapsed = 0f;
        fragmentOnHit = false; fragmentDepthRemaining = 0; fragmentDamageDecayPercent = 50f;
        shatterPercent = 0f; isShard = false; shattered = false; ignoreTarget = null;
        lifetimeElapsed = 0f;
        isDestroying = false;
    }

    // Rede de segurança — bug real reportado pelo usuário: projétil nascido via fragmentação
    // (SpawnFragment, Cima #30 "Fragmentação Sem Fim") clona o GameObject AO VIVO (Instantiate
    // de "gameObject", não do prefab original) — diferente da fonte, nunca passou por teste
    // garantindo que TODO campo relevante fica correto no clone antes de Launch() rodar. Se
    // algum ficar com lixo (ex.: distanceTraveled herdado > novo maxDistance, já reduzido pela
    // decaída de "maxDistance - distanceTraveled" do pai), o projétil não anda 1 pixel e nunca
    // se autodestrói — fica "parado" na tela pra sempre. maxLifetimeSeconds é o mesmo padrão já
    // usado em EnemyController.maxDieDuration/HeroController.maxActionDuration: nunca deveria
    // disparar em uso normal (maxDistance/speed já cobre isso), só existe pra garantir que NADA
    // fica preso pra sempre, aconteça o que aconteça.
    private const float MaxLifetimeSeconds = 10f;
    private float lifetimeElapsed;

    private CloneSource cloneSource; // nulo = herói (clone: reflexo do herói)

    private string statSource; // resumo da run: fonte deste lançamento

    public void Launch(Vector2 dir, float reserve, float projectileSpeed, float projectileMaxDistance, float projectileKnockbackForce)
    {
        cloneSource = CloneSource.Current; // Clone: acerto deste lançamento é de quem lançou
        statSource = StatSource.Current ?? (cloneSource != null ? StatSource.Clone : StatSource.Skill(2)); // resumo da run
        direction = dir.normalized;
        damageReserve = reserve;
        speed = projectileSpeed;
        maxDistance = projectileMaxDistance;
        knockbackForce = projectileKnockbackForce;
        distanceTraveled = 0f; // nunca assumir "já vem zerado" — este objeto pode ser um clone AO VIVO de outro projétil (ver SpawnFragment), não só uma instância fresca do prefab
        lifetimeElapsed = 0f;
        isDestroying = false;
        if (animator != null) animator.Play(DirectionUtility.GetDirectionName(direction));
        if (rotateToDirection) transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;

        lifetimeElapsed += Time.deltaTime;
        if (lifetimeElapsed >= MaxLifetimeSeconds)
        {
            Debug.LogWarning($"[{GetType().Name}] Excedeu {MaxLifetimeSeconds}s sem se autodestruir (distanceTraveled={distanceTraveled}, maxDistance={maxDistance}) — forçando destruição.");
            isDestroying = true;
            HeroProjectilePool.Release(gameObject);
            return;
        }

        float step = speed * Time.deltaTime;
        transform.Translate(direction * step, Space.World); // mundo: o espinho gira (rotateToDirection), a direção não
        distanceTraveled += step;
        pixelTrail.Tick(transform.position, Time.deltaTime);

        TickGroundCrackTrail(Time.deltaTime);

        if (distanceTraveled >= maxDistance)
        {
            isDestroying = true;
            HeroProjectilePool.Release(gameObject);
        }
    }

    private void TickGroundCrackTrail(float deltaTime)
    {
        if (groundCrackTrailPrefab == null || groundCrackTrailChance <= 0f) return;

        groundCrackTrailElapsed += deltaTime;
        if (groundCrackTrailElapsed < groundCrackTrailTickInterval) return;
        groundCrackTrailElapsed = 0f;

        if (Random.value >= groundCrackTrailChance) return;

        using var crackSource = StatSource.Push(statSource); // a fenda guarda a fonte da lâmina
        var crackObj = Instantiate(groundCrackTrailPrefab, transform.position, Quaternion.identity, HeroController.HerosContainer);
        var crack = crackObj.GetComponent<GroundCrack>();
        if (crack != null) crack.Initialize(QuadrantDirection(direction), 1f, groundCrackTrailDamagePerSecond, groundCrackTrailTickInterval);
        Destroy(crackObj, groundCrackTrailDuration);
    }

    // Bug real reportado pelo usuário (699 clones "(Clone)(Clone)(Clone)..." acumulados na
    // tela, parados): Destroy() da Unity só remove o objeto no FIM do frame — até lá, o
    // GameObject continua 100% vivo pra física. Um projétil que toca VÁRIOS inimigos ao mesmo
    // tempo (comum num enxame denso), ou até 1 inimigo só com 2 Collider2D (corpo + trigger
    // genérico — mesmo problema já documentado em EnemyController/GroundCrack), disparava
    // OnTriggerEnter2D VÁRIAS vezes pro MESMO projétil DEPOIS de já ter decidido se destruir —
    // e cada disparo extra, com a #30 "Fragmentação Sem Fim" ativa, criava mais 2 fragmentos.
    // Explosão combinatória: um projétil tocando 5 inimigos no MESMO frame em que fragmenta
    // virava 10 fragmentos em vez de 2, cada um podendo repetir o mesmo problema na geração
    // seguinte. isDestroying só trava a partir do momento em que Destroy() é chamado — nunca
    // antes, senão quebraria a perfuração normal (projétil sem fragmentação que atravessa
    // vários inimigos em sequência, ao longo de VÁRIOS frames, enquanto sobra reserva).
    private bool isDestroying;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDestroying) return;
        if (!other.CompareTag("Enemy")) return;

        var enemy = other.GetComponent<EnemyController>();
        if (enemy == null) return;
        if (ReferenceEquals(enemy, ignoreTarget)) return; // estilhaço: não acerta quem gerou ele

        float damageDealt = Mathf.Min(damageReserve, enemy.stats.health);
        if (countsAsHeroHit) using (StatSource.Push(statSource)) HeroDamage.Direct(enemy, damageDealt, CardAbility.Ultimate, pierce: true, from: cloneSource); // catálogo de cartas: ponto único
        else using (StatSource.Push(statSource)) enemy.TakeDamage(damageDealt, isDirectPlayerHit: false);
        enemy.ApplyKnockback(direction, knockbackForce);

        if (bleedDamagePerSecond > 0f)
        {
            var status = enemy.GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffect(StatusEffectType.Bleeding, bleedDuration, bleedDamagePerSecond);
        }
        if (healPercentPerHit > 0f) owner?.HealFromProjectile(damageDealt * healPercentPerHit / 100f);
        if (explosionRadius > 0f) ApplyExplosion(enemy, damageDealt);

        damageReserve -= damageDealt;

        if (shatterPercent > 0f && !isShard && !shattered && damageDealt > 0f)
        {
            shattered = true;
            SpawnShards(enemy, damageDealt * shatterPercent);
        }

        if (fragmentOnHit && fragmentDepthRemaining > 0)
        {
            isDestroying = true;
            SpawnFragments();
            HeroProjectilePool.Release(gameObject);
            return;
        }

        if (damageReserve <= 0f)
        {
            isDestroying = true;
            HeroProjectilePool.Release(gameObject);
        }
    }

    // Dano em área no ponto de impacto, % do dano JÁ aplicado no alvo principal — nunca atinge
    // o mesmo alvo 2x (Collider2D[] filtra ele fora via referência).
    private void ApplyExplosion(EnemyController hitEnemy, float mainHitDamage)
    {
        float explosionDamage = mainHitDamage * explosionDamagePercent / 100f;
        if (explosionDamage <= 0f) return;

        var results = new Collider2D[32];
        int count = Physics2D.OverlapCircle(transform.position, explosionRadius, ContactFilter2D.noFilter, results);
        for (int i = 0; i < count; i++)
        {
            var other = results[i].GetComponent<EnemyController>();
            if (other == null || other == hitEnemy) continue;
            using (StatSource.Push(statSource)) other.TakeDamage(explosionDamage);
        }
    }

    // Spawna os 2 filhos ANTES de destruir o pai — metade do dano/reserva, mesma configuração
    // (owner/explosão/cura/trilha), 1 nível mais perto do limite (fragmentDepthRemaining - 1).
    private void SpawnFragments()
    {
        float childReserve = damageReserve * (1f - fragmentDamageDecayPercent / 100f);
        if (childReserve <= 0f) return;

        Vector2 dirA = Quaternion.Euler(0, 0, 45f) * direction;
        Vector2 dirB = Quaternion.Euler(0, 0, -45f) * direction;

        SpawnFragment(dirA, childReserve);
        SpawnFragment(dirB, childReserve);
    }

    private void SpawnFragment(Vector2 dir, float reserve)
    {
        var obj = HeroProjectilePool.SpawnLike(gameObject, transform.position, transform.parent);
        obj.transform.localScale = transform.localScale; // mesma escala do pai (o clone antigo copiava)
        var projectile = obj.GetComponent<HeroProjectile>();
        projectile.Launch(dir, reserve, speed, maxDistance - distanceTraveled, knockbackForce);
        projectile.SetOwner(owner);
        projectile.SetExplosion(explosionRadius, explosionDamagePercent);
        projectile.SetHealOnHit(healPercentPerHit);
        projectile.SetGroundCrackTrail(groundCrackTrailPrefab, groundCrackTrailChance, groundCrackTrailDamagePerSecond, groundCrackTrailTickInterval, groundCrackTrailDuration);
        projectile.SetFragmentation(true, fragmentDepthRemaining - 1, fragmentDamageDecayPercent);
    }

    private void SpawnShards(EnemyController source, float reserve)
    {
        foreach (float angle in UltimateCardRules.ShardAngles)
        {
            var obj = HeroProjectilePool.SpawnLike(gameObject, transform.position, transform.parent);
            obj.transform.localScale = transform.localScale * UltimateCardRules.ShardScale;
            var shard = obj.GetComponent<HeroProjectile>();
            shard.Launch(Quaternion.Euler(0, 0, angle) * direction, reserve, speed, maxDistance * 0.5f, knockbackForce);
            shard.cloneSource = cloneSource; // estilhaço do clone continua sendo do clone
            shard.SetOwner(owner);
            shard.countsAsHeroHit = countsAsHeroHit;
            shard.isShard = true;
            shard.ignoreTarget = source;
        }
    }

    // Mesmo critério de quadrante que Barbarian.GetHitboxForFacing() já usa — pra GroundCrack
    // escolher a animação certa (NE/NW/SE/SW) a partir de uma direção qualquer de voo.
    private static GroundCrack.Direction QuadrantDirection(Vector2 dir)
    {
        bool east = dir.x >= 0f;
        bool north = dir.y >= 0f;
        if (north) return east ? GroundCrack.Direction.NE : GroundCrack.Direction.NW;
        return east ? GroundCrack.Direction.SE : GroundCrack.Direction.SW;
    }
}
