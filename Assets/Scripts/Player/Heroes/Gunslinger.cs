using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gunslinger : HeroController, ICloneHero
{
    // Rework (2026-10-30) — Primário, Ultimate e Shift agora compartilham a MESMA sequência de
    // 3 estados no Animator (Attack_Start -> Attack_Shoot (loop) -> Attack_End, cada um um Blend
    // Tree de 8 direções), em vez de 15 clipes de Attack bakeados + giro fixo de 8 direções na
    // Ultimate + chicote dedicado no Shift. activeAction decide qual lógica os 2 Animation Events
    // compartilhados (AnimationShotFireEvent/AnimationAttackEndEvent) devem executar.
    private enum ActiveAction { None, Primary, Ultimate } // Shift: 1º tiro da rajada do primário (2026-12-19)
    private ActiveAction activeAction = ActiveAction.None;

    // D9.1 — Attack_Start/Attack_Shoot/Attack_End são compartilhados pelo primário, pela
    // Ultimate e pelo Shift (mesmos estados, gatilhos diferentes). Só o primário anda (gêmeos
    // "_Walk" + movimento); Ultimate e Shift continuam travando, como em todo herói.
    // Flag própria (não activeAction): o AnimationAttackEndEvent zera activeAction no frame 1 de 2
    // do Attack_End, e o herói parava 1 frame no fim de toda rajada andando (revisão final do
    // D9.1). Só muda quando uma ação NOVA começa — primário liga, Ultimate/Shift desligam.
    private bool primaryWalkAllowed;
    protected override bool CanWalkDuringCurrentAction => primaryWalkAllowed;

    // ===================== Primário — rajada Hitscan (GDD Seção 17.8) =====================
    [Header("Ataque primário — rajada Hitscan (mira em 1 das 8 direções)")]
    [SerializeField] private LayerMask enemyLayerMask;
    [SerializeField] private float hitscanMaxRange = 10f; // 🔢 ajustável
    [SerializeField] private GameObject impactVfxPrefab; // Projectile_Impact — instanciado a cada tiro
    [SerializeField] private float impactVfxDuration = 0.5f; // 🔢 ajustável
    // Ativação (2026-12-11): a bala virou projétil pequeno e muito rápido (GunslingerBullet) — casa com as cartas de
    // projétil. hitscanMaxRange continua sendo o alcance base da bala (o Hellfire usa a metade).
    [SerializeField] private GameObject bulletPrefab; // Gunslinger_Bullet
    [SerializeField] private float bulletSpeed = 60f; // 🔢 quase instantâneo, mas visível por 1–2 quadros

    // Quantos tiros o primário dispara por ativação — agora é só um contador de repetições do
    // loop de Attack_Shoot (ver AnimationShotFireEvent), não mais uma seleção de clipe bakeado
    // (Attack_1..Attack_15 não existem mais).
    [SerializeField] private int shotCount = 1; // 🔢 upgradable — 1 a 15 (ver OnValidate)

    // Cone de imprecisão — cada tiro da rajada sorteia o próprio desvio, independente dos
    // outros. Só entra em jogo com shotCount > 1 (ou no Shift, sempre > 1). Compartilhado entre
    // Primário e Shift.
    [SerializeField] private float shotMaxDeviationAngle = 15f; // 🔢 ajustável — teto do desvio por tiro
    private const float MinShotDeviationAngle = 0.1f;

    [Header("Debug — linhas de tiro no Gizmo (Scene, objeto selecionado), não afeta gameplay")]
    [SerializeField] private bool showShotLinesGizmo = false;

    // Rede de segurança genérica — cobre Primário, Ultimate e Shift (os 3 agora passam pela
    // mesma sequência Attack_Start/Attack_Shoot/Attack_End).
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // Contador compartilhado do loop de Attack_Shoot — usado pelo Primário e pela Ultimate (o
    // Shift dispara 1x só, sem loop).
    private int shotsFiredThisAction;
    private int shotsRequiredThisAction;

    // Guarda contra o disparo duplo do Blend Tree 2D (Attack_Shoot ainda mistura 2 clipes com
    // peso > 0 quando a mira cai entre 2 das 8 direções) — mesmo bug de sempre (ver Barbarian/
    // Ranger/EnemyController), agora compartilhado pelos 3 usos do Animation Event.
    private int lastShotFireFrame = -1;

    // ===================== Ultimate — tiro teleguiado no monstro mais próximo (rework 2026-10-30) =====================
    // Sempre acerta — não é mais hitscan (sem chance de errar), e não gira mais em 8 direções
    // fixas. A cada tiro, busca de novo o monstro vivo mais próximo (pode repetir o mesmo alvo
    // se ele continuar sendo o mais próximo) e vira a pose (GunAimX/Y) pra direção dele.
    [Header("Ultimate — tiro teleguiado (sempre acerta o monstro mais próximo; sem animação própria, reaproveita Attack_Start/Shoot/End)")]
    [SerializeField] private int ultimateHitCount = 5; // 🔢 ajustável — contador PRÓPRIO, independente do shotCount do primário
    [SerializeField] private float ultimateDamageMultiplier = 1f; // 🔢 ajustável
    [SerializeField] private float ultimateSearchRadius = 20f; // 🔢 ajustável — raio de busca do monstro mais próximo
    private Vector2 currentUltimateDirection;

    // ===================== Habilidade Secundária (Shift) — rajada de pelotas + recuo (rework 2026-10-30) =====================
    // Desde 2026-12-19 é o 1º tiro da próxima rajada do primário (ver UseSecondaryAbility). Solta
    // shiftPelletCount tiros de uma vez (mesmo cone de imprecisão do primário) e empurra o
    // próprio Gunslinger pra trás (impulso físico real, respeita colisão — ver UpdateRecoil).
    [Header("Habilidade Secundária (Shift) — rajada de pelotas + recuo")]
    [SerializeField] private int shiftPelletCount = 5; // 🔢 ajustável — fixo, independente do shotCount/ultimateHitCount
    [SerializeField] private float shiftDamageMultiplier = 1f; // 🔢 ajustável
    [SerializeField] private float shiftRecoilSpeed = 8f; // 🔢 ajustável — velocidade do impulso pra trás
    [SerializeField] private float shiftRecoilDuration = 0.15f; // 🔢 ajustável — por quanto tempo o impulso dura
    private float recoilRemaining;
    private Vector2 recoilVelocity;

    // ===================== Passiva — monstros dropam 2x mais loot =====================
    [Header("Passiva — loot em dobro (requer patch em HeroController.cs/EnemyController.cs)")]
    [SerializeField] private float lootMultiplier = 2f; // 🔢 GDD: "2x mais loot", ajustável

#if UNITY_EDITOR
    private void OnValidate()
    {
        shotCount = Mathf.Clamp(shotCount, 1, 15);
        shotMaxDeviationAngle = Mathf.Max(shotMaxDeviationAngle, MinShotDeviationAngle);
    }

    // Gizmo de debug — vermelho: 1 linha por tiro da rajada do primário (nº = shotCount)
    // saindo da posição atual na direção da mira. Sorteia de novo a cada repaint da Scene view,
    // de propósito: olhando por alguns segundos dá pra ver o espalhamento completo entre as
    // linhas mais distantes e calibrar shotMaxDeviationAngle por cima disso. A Ultimate não tem
    // mais gizmo aqui — a direção real depende dos monstros vivos em campo, só visível em Play Mode.
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected(); // gizmo do Pickup Radius (HeroController), se ligado no Inspector

        if (!showShotLinesGizmo) return;

        Vector2 origin = transform.position;

        Gizmos.color = Color.red;
        if (shotCount <= 1)
        {
            Gizmos.DrawLine(origin, origin + RawAimDirection * hitscanMaxRange);
        }
        else
        {
            for (int i = 0; i < shotCount; i++)
            {
                Vector2 dir = RotateDegrees(RawAimDirection, RandomShotDeviation());
                Gizmos.DrawLine(origin, origin + dir * hitscanMaxRange);
            }
        }
    }
#endif

    // Ativação (2026-12-11): Deadeye = rifle (bala que atravessa, crítico); Hellfire = escopeta de fogo (leque).
    // Só ApplySpecialization muda isto (domain reload OFF: a spec de um run não vaza para o próximo).
    private bool isDeadeye = true;
    public bool IsDeadeye => isDeadeye;
    public override float CritChanceBonus => isDeadeye ? GunslingerRules.DeadeyeCritBonus : 0f; // mesmo bônus do tiro (aba Status)

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec == null) return;
        isDeadeye = GunslingerRules.DeadeyeFor(spec.id) ?? isDeadeye;
        SetPrimaryCooldownMultiplier(GunslingerRules.Cooldown(isDeadeye, 1f)); // Hellfire: recarga ×1,5
    }

    // ===================== Balas (Deadeye e Hellfire) =====================
    private float BulletRange => GunslingerRules.Range(isDeadeye, hitscanMaxRange * Cards.GetOwn(CardAbility.Primary, CardStat.Range));
    private float BulletSpeed => bulletSpeed * Cards.GetOwn(CardAbility.Primary, CardStat.ProjectileSpeed);
    private int PrimaryVolleys => GunslingerRules.Volleys(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), ShopBulletLevel);
    private static int ShopBulletLevel => PermanentBonuses.GunslingerBulletLevel; // loja "Balas"
    private float PatchSecondsNow => GunslingerRules.PatchSeconds + Cards.Sum(CardAbility.Primary, CardStat.PatchDuration);
    private const float PatchScaleFactor = 0.5f; // 🔢 pocinha = metade da poça do Rastro de Chamas (são 5 por leque)
    private const float ChargedShotScale = 2f;   // 🔢 tiro carregado do Deadeye
    private float AbilityDamage(CardAbility ability) => stats.damage * CentralDamageMultiplier * Cards.Get(ability, CardStat.Damage);

    // Polimento (2026-12-11): som provisório + clarão curto no cano (1 por tiro/leque, não por balinha).
    private const float MuzzleOffset = 0.5f; // 🔢 distância do cano a partir do centro do herói
    private void MuzzleFx(Vector2 origin, Vector2 aim, SoundId sound)
    {
        Sfx.Play(sound);
        LightFlashPool.Flash(origin + aim * MuzzleOffset, isDeadeye ? LightFlashPool.HotWhite : LightFlashPool.Fire, 1.5f, 0.5f);
    }

    // Uma bala. Hellfire = Fogo + pocinha no fim; Deadeye = +10% de crítico. `from` = clone (nulo = herói).
    private void FireBullet(Vector2 origin, Vector2 dir, float damage, CardAbility ability, int pierce, bool forceCrit,
        float scale = 1f, CloneSource from = null, bool patch = true, float range = -1f, EnemyController lockOn = null)
    {
        if (bulletPrefab == null) return;
        var obj = HeroProjectilePool.Spawn(bulletPrefab, origin, HeroController.HerosContainer);
        if (scale != 1f) obj.transform.localScale *= scale;
        var bullet = obj.GetComponent<GunslingerBullet>();
        if (bullet == null) { HeroProjectilePool.Release(obj); return; }
        bool fire = !isDeadeye;
        bullet.Launch(dir, damage, ability, BulletSpeed, range > 0f ? range : BulletRange, pierce, forceCrit,
            CritChanceBonus, fire, fire && patch ? PatchSecondsNow : 0f,
            FlameTrailRules.PatchScaleAt(1) * PatchScaleFactor, from);
        if (lockOn != null) bullet.LockOn(lockOn);
    }

    // Rajada do Deadeye (2026-12-15): o que já foi disparado em cada monstro neste ataque. A bala demora a chegar; sem
    // essa conta, os tiros seguintes iam todos no monstro que a 1ª bala já ia matar.
    private sealed class Burst
    {
        public int Shots;
        public EnemyController Target;
        public readonly Dictionary<EnemyController, float> HealthLeft = new(); // vida no 1º tiro − dano já disparado
        public void Clear() { Shots = 0; Target = null; HealthLeft.Clear(); }
    }
    private readonly Burst heroBurst = new(), cloneBurst = new();
    private readonly List<bool> assistDoomed = new();

    // 1º tiro: mira assistida (onde o jogador/Auto Play aponta); Shift automático = boss no alcance primeiro.
    // Seguintes: GunslingerRules.NextBurstTarget (o mesmo se ainda vai sobrar vida, senão o vivo mais perto).
    // Vale pros dois (2026-12-19): Deadeye e Hellfire só mudam alcance, fogo no chão e balas por tiro.
    private EnemyController BurstTarget(Burst burst, Vector2 origin, Vector2 aim, float damage, bool shift = false)
    {
        EnemyController target;
        if (burst.Shots == 0 && shift && ShiftSource == AbilitySource.Auto) { int i = ShiftTargetIndex(); target = i >= 0 ? assistEnemies[i] : null; }
        else if (burst.Shots == 0) target = AimAssistTarget(origin, aim);
        else
        {
            CollectAssistEnemies(origin);
            assistDoomed.Clear();
            foreach (var e in assistEnemies) assistDoomed.Add(burst.HealthLeft.TryGetValue(e, out float left) && left <= 0f);
            int pick = GunslingerRules.NextBurstTarget(origin, assistPositions, assistDoomed, assistEnemies.IndexOf(burst.Target), BulletRange);
            target = pick >= 0 ? assistEnemies[pick] : null;
        }
        burst.Shots++;
        burst.Target = target;
        if (target != null)
            burst.HealthLeft[target] = (burst.HealthLeft.TryGetValue(target, out float now) ? now : target.stats.health) - damage;
        return target;
    }

    // Uma repetição da rajada do primário: Deadeye = 1 bala que atravessa; Hellfire = leque de 5 balinhas (1,5x no total).
    // false = a rajada já matou todos no alcance: não sai tiro no vazio.
    private bool FirePrimaryVolley(Vector2 origin, Vector2 aim, CloneSource from = null)
    {
        float damage = AbilityDamage(CardAbility.Primary);
        if (isDeadeye)
        {
            // Com alvo → bala travada nele (nunca erra). Sem ninguém desde o 1º tiro → reta, com o desvio da rajada.
            var burst = from == null ? heroBurst : cloneBurst;
            var target = BurstTarget(burst, origin, aim, damage);
            if (target == null && burst.HealthLeft.Count > 0) return false;
            Vector2 dir = target != null ? ((Vector2)target.transform.position - origin).normalized
                : shotsRequiredThisAction > 1 && from == null ? RotateDegrees(aim, RandomShotDeviation()) : aim;
            MuzzleFx(origin, dir, SoundId.GunslingerShot);
            if (from == null) SetGunAimDirection(dir);
            FireBullet(origin, dir, damage, CardAbility.Primary, GunslingerRules.DeadeyePierce(Cards.Sum(CardAbility.Primary, CardStat.Pierce)), false, 1f, from, lockOn: target);
            return true;
        }
        // Hellfire: o leque mira no alvo da rajada, como a bala do Deadeye (antes saíam todos na mesma direção).
        var fanBurst = from == null ? heroBurst : cloneBurst;
        float pellet = GunslingerRules.PelletDamage(damage);
        var fanTarget = BurstTarget(fanBurst, origin, aim, pellet * GunslingerRules.FanPellets);
        if (fanTarget == null && fanBurst.HealthLeft.Count > 0) return false;
        Vector2 fanDir = fanTarget != null ? ((Vector2)fanTarget.transform.position - origin).normalized : aim;
        MuzzleFx(origin, fanDir, SoundId.GunslingerFan);
        if (from == null) SetGunAimDirection(fanDir);
        FireFan(origin, fanDir, pellet, CardAbility.Primary, from);
        return true;
    }

    private static readonly Collider2D[] AssistHits = new Collider2D[512];
    private readonly List<EnemyController> assistEnemies = new();
    private readonly List<Vector2> assistPositions = new();
    // Monstros vivos no alcance da bala → assistEnemies/assistPositions.
    private void CollectAssistEnemies(Vector2 origin)
    {
        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = enemyLayerMask };
        int n = Physics2D.OverlapCircle(origin, BulletRange, filter, AssistHits);
        assistEnemies.Clear(); assistPositions.Clear();
        EnemyController.CollectDistinct(AssistHits, n, assistEnemies);
        for (int i = assistEnemies.Count - 1; i >= 0; i--) if (assistEnemies[i] == null || assistEnemies[i].IsDead) assistEnemies.RemoveAt(i);
        foreach (var e in assistEnemies) assistPositions.Add(e.transform.position);
    }

    private EnemyController AimAssistTarget(Vector2 origin, Vector2 aim)
    {
        CollectAssistEnemies(origin);
        int pick = GunslingerRules.AimAssistTarget(origin, aim, assistPositions, BulletRange, GunslingerRules.AimAssistHalfAngle);
        return pick >= 0 ? assistEnemies[pick] : null;
    }

    // centerPatchOnly (Ultimate): só a balinha do meio deixa pocinha — 8 leques × 5 × 5 tiros davam 200 poças juntas.
    private void FireFan(Vector2 origin, Vector2 aim, float pelletDamage, CardAbility ability, CloneSource from, bool centerPatchOnly = false)
    {
        int middle = GunslingerRules.FanPellets / 2;
        for (int i = 0; i < GunslingerRules.FanPellets; i++)
            FireBullet(origin, RotateDegrees(aim, GunslingerRules.FanAngle(i, GunslingerRules.FanPellets, GunslingerRules.FanSpreadDegrees)),
                pelletDamage, ability, 0, false, 1f, from, !centerPatchOnly || i == middle);
    }

    protected override void Awake()
    {
        base.Awake();
        // Passiva: sempre ativa, sem gatilho/duração — seta o multiplicador global de loot uma
        // vez e nunca mais toca nisso (só existe 1 herói jogável por vez, mesmo critério de
        // HeroController.IsPlayerUntargetable).
        LootMultiplier = lootMultiplier;
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;
        base.Update();

        if (isAttacking)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration) ForceEndAction();
        }
        UpdateShiftQueue();

        // Recuo do Shift — velocidade real no Rigidbody2D, reaplicada todo frame enquanto durar
        // (base.Update() já zera rb.linearVelocity neste mesmo frame por não estar em "Walk" —
        // mesmo critério da Cambalhota do Rogue — então sobrescreve aqui, depois do base).
        if (recoilRemaining > 0f)
        {
            recoilRemaining -= Time.deltaTime;
            if (rb != null) rb.linearVelocity = recoilVelocity;
        }
    }

    // Rede de segurança genérica — se o Animation Event de fim nunca chegar (Primário/Ultimate/
    // Shift), força o fim da ação em vez de travar isAttacking pra sempre.
    private void ForceEndAction()
    {
        Debug.LogWarning("[Gunslinger] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
        isAttacking = false;
        isAttackResolving = false;
        activeAction = ActiveAction.None;
    }

    private void SetGunAimDirection(Vector2 dir)
    {
        if (animator == null) return;
        animator.SetFloat("GunAimX", dir.x);
        animator.SetFloat("GunAimY", dir.y);
    }

    // ===================== Primário =====================

    protected override void PrimaryAttack()
    {
        if (isAttacking) return;

        isAttacking = true;
        actionElapsed = 0f;
        activeAction = ActiveAction.Primary;
        primaryWalkAllowed = true;
        shotsFiredThisAction = 0;
        // Shift na fila: a rajada ganha 1 tiro, o 1º, que é o do Shift.
        shiftInVolley = shiftQueued && isUsingSecondaryAbility;
        shiftQueued = false;
        shotsRequiredThisAction = GunslingerRules.ShotsWithShift(PrimaryVolleys, shiftInVolley); // +1 projétil = +1 bala (Deadeye) / +1 leque inteiro (Hellfire)
        lastShotFireFrame = -1;
        heroBurst.Clear();
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário

        SetGunAimDirection(RawAimDirection);
        AnimatorTrigger("AttackTrigger"); // AnyState -> Attack_Start (compartilhado com Ultimate/Shift)
    }

    // ===================== Ultimate =====================

    protected override void UseUltimate()
    {
        isAttacking = true;
        actionElapsed = 0f;
        activeAction = ActiveAction.Ultimate;
        primaryWalkAllowed = false;
        shotsFiredThisAction = 0;
        shotsRequiredThisAction = UltimateShots;
        lastShotFireFrame = -1;

        var firstTarget = FindNearestLivingEnemy(transform.position);
        currentUltimateDirection = firstTarget != null
            ? ((Vector2)firstTarget.transform.position - (Vector2)transform.position).normalized
            : RawAimDirection; // sem monstro nenhum no raio — cai pra mira atual, mesmo assim toca a sequência
        SetGunAimDirection(currentUltimateDirection);

        AnimatorTrigger("UltimateTrigger"); // AnyState -> Attack_Start (compartilhado com Primário/Shift)
    }

    // Monstro vivo mais próximo dentro de ultimateSearchRadius — reavaliado a CADA tiro (não uma
    // lista fixa no início), pra sempre perseguir o mais próximo NO MOMENTO; naturalmente pode
    // repetir o mesmo alvo várias vezes se ele continuar sendo o mais próximo e ainda não tiver
    // morrido.
    private EnemyController FindNearestLivingEnemy(Vector2 origin)
    {
        var hits = Physics2D.OverlapCircleAll(origin, ultimateSearchRadius, enemyLayerMask);
        EnemyController nearest = null;
        float nearestSqrDistance = float.MaxValue;
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy == null || HealthSystem.IsDead(enemy.stats.health)) continue;

            float sqrDistance = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (sqrDistance < nearestSqrDistance)
            {
                nearestSqrDistance = sqrDistance;
                nearest = enemy;
            }
        }
        return nearest;
    }

    private int UltimateShots => GunslingerRules.UltimateShots(Cards.Level(CardAbility.Ultimate, CardStat.ProjectileCount));

    // Um tiro da Ultimate saindo de `origin` (herói ou clone). Deadeye: bala no monstro mais perto, sempre crítica
    // (o alvo é reavaliado a cada tiro). Hellfire: um leque em cada uma das 8 direções, com Fogo.
    private void FireUltimateShot(Vector2 origin, CloneSource from = null) => FireUltimateShot(origin, shotsFiredThisAction, from);

    private void FireUltimateShot(Vector2 origin, int shotIndex, CloneSource from)
    {
        float damage = AbilityDamage(CardAbility.Ultimate) * ultimateDamageMultiplier;
        if (!isDeadeye)
        {
            MuzzleFx(origin, Vector2.zero, SoundId.GunslingerFan);
            float turn = 360f / GunslingerRules.HellfireUltDirections;
            float offset = shotIndex * turn * 0.5f; // cada volta gira meio passo: cobre os vãos da anterior
            for (int d = 0; d < GunslingerRules.HellfireUltDirections; d++)
                FireFan(origin, RotateDegrees(Vector2.right, offset + d * turn), GunslingerRules.PelletDamage(damage), CardAbility.Ultimate, from, true);
            return;
        }
        var target = FindNearestLivingEnemy(origin);
        if (target == null) return; // sem monstro nenhum no raio — este tiro específico não sai
        Vector2 toTarget = (Vector2)target.transform.position - origin;
        Vector2 dir = toTarget.normalized;
        MuzzleFx(origin, dir, SoundId.GunslingerShot);
        if (from == null) { currentUltimateDirection = dir; SetGunAimDirection(dir); }
        FireBullet(origin, dir, damage, CardAbility.Ultimate, GunslingerRules.DeadeyePierce(Cards.Sum(CardAbility.Primary, CardStat.Pierce)), true, 1f, from,
            range: GunslingerRules.UltimateBulletRange(BulletRange, toTarget.magnitude));
    }

    // ===================== Secundária (Shift) — rajada de pelotas + recuo =====================

    // Shift (2026-12-19, pedido do usuário): primário e Shift têm a mesma animação, então o Shift vira o 1º tiro da
    // próxima rajada do primário (pelotas/tiro carregado + recuo) e a rajada segue normal. Rajada em andamento não é
    // cortada: o Shift espera a próxima, que começa sem esperar a recarga do primário. A recarga do Shift arma quando
    // o tiro dele sai (isUsingSecondaryAbility = false).
    private bool shiftQueued, shiftInVolley;
    protected override bool ShiftCutsPrimary => false;
    protected override bool ShiftUsesAim => false; // a mira do tiro é lida na hora em que ele sai
    protected override bool IsAttackCooldownBypassed() => shiftQueued;

    protected override void UseSecondaryAbility()
    {
        shiftQueued = true;
        if (!isAttacking) TryPrimaryAttack();
    }

    private void UpdateShiftQueue()
    {
        if (!isUsingSecondaryAbility) { shiftQueued = false; shiftInVolley = false; return; } // morte/reset zeram o Shift
        if (shiftInVolley && !isAttacking) { shiftInVolley = false; shiftQueued = true; } // rajada cortada antes do tiro
        if (shiftQueued && !isAttacking) TryPrimaryAttack();
    }

    private readonly List<bool> assistIsBoss = new();
    private int ShiftTargetIndex()
    {
        CollectAssistEnemies(transform.position);
        assistIsBoss.Clear();
        foreach (var e in assistEnemies) assistIsBoss.Add(e.IsBoss || e.IsMiniBoss);
        return AutoPlayRules.GunslingerShiftTarget(transform.position, assistPositions, assistIsBoss, BulletRange);
    }

    // 1º tiro da rajada: entra na conta da rajada (heroBurst), então o 2º tiro vai no mesmo monstro se ele ainda
    // sobreviver, senão num vivo perto. Auto Play: boss no alcance primeiro; jogador: a mira dele.
    private void FireShiftBurst()
    {
        float damage = AbilityDamage(CardAbility.Shift) * shiftDamageMultiplier;
        int pellets = shiftPelletCount + Mathf.RoundToInt(Cards.Sum(CardAbility.Shift, CardStat.ProjectileCount));
        float total = isDeadeye ? damage * GunslingerRules.ChargedShotMultiplier : damage * pellets;
        var target = BurstTarget(heroBurst, transform.position, RawAimDirection, total, shift: true);
        Vector2 baseDirection = target != null ? ((Vector2)target.transform.position - (Vector2)transform.position).normalized : RawAimDirection;
        SetGunAimDirection(baseDirection);

        MuzzleFx(transform.position, baseDirection, isDeadeye ? SoundId.GunslingerChargedShot : SoundId.GunslingerFan);
        if (isDeadeye)
        {
            // Tiro carregado: 1 bala grande, 3x o dano, atravessa tudo em linha reta.
            FireBullet(transform.position, baseDirection, damage * GunslingerRules.ChargedShotMultiplier, CardAbility.Shift, -1, false, ChargedShotScale);
        }
        else
        {
            for (int i = 0; i < pellets; i++)
            {
                Vector2 dir = pellets <= 1 ? baseDirection : RotateDegrees(baseDirection, RandomShotDeviation());
                FireBullet(transform.position, dir, damage, CardAbility.Shift, 0, false);
            }
        }

        // Impulso pra trás — velocidade real (não um Impulse único, que seria zerado no próximo
        // frame por base.Update()); ver UpdateRecoil em Update().
        recoilVelocity = -baseDirection * shiftRecoilSpeed * Cards.GetOwn(CardAbility.Shift, CardStat.Knockback);
        recoilRemaining = shiftRecoilDuration;
    }

    // ===================== Animation Events compartilhados (Primário + Ultimate + Shift) =====================

    // Chamado 1x por repetição do loop de Attack_Shoot (Primário/Ultimate) OU 1x só (Shift, sem
    // loop). Guard de frame necessário — Attack_Shoot ainda é um Blend Tree 2D de 8 direções,
    // então mirando entre 2 direções o Animator mistura 2 clipes e dispara o evento 2x no mesmo
    // frame (mesmo bug de sempre, ver Barbarian/Ranger/EnemyController).
    public void AnimationShotFireEvent()
    {
        if (Time.frameCount == lastShotFireFrame) return;
        lastShotFireFrame = Time.frameCount;

        switch (activeAction)
        {
            case ActiveAction.Primary:
                if (shiftInVolley)
                {
                    shiftInVolley = false;
                    FireShiftBurst();
                    isUsingSecondaryAbility = false; // arma a recarga do Shift no próximo Update() da base
                    shotsFiredThisAction++;
                }
                else if (FirePrimaryVolley(transform.position, RawAimDirection)) shotsFiredThisAction++;
                else shotsFiredThisAction = shotsRequiredThisAction; // ninguém vivo no alcance: encerra a rajada
                if (shotsFiredThisAction >= shotsRequiredThisAction) AnimatorTrigger("AttackEndTrigger");
                break;

            case ActiveAction.Ultimate:
                FireUltimateShot(transform.position);
                shotsFiredThisAction++;
                if (shotsFiredThisAction >= shotsRequiredThisAction) AnimatorTrigger("AttackEndTrigger");
                break;
        }
    }

    // Chamado no fim do clipe attack_end — fecha a ação atual, seja ela qual for.
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false; // só tem efeito real se activeAction era Primary — nos outros já estava false (Seção 53 do GDD)
        activeAction = ActiveAction.None;
    }

    // Desvio angular aleatório, independente por tiro. Magnitude sorteada entre
    // MinShotDeviationAngle (nunca 0 — sempre algum desvio) e shotMaxDeviationAngle (teto
    // ajustável, calibrado pelo Gizmo); sinal sorteado 50/50 entre esquerda e direita da mira.
    // Compartilhado entre o Primário e o Shift.
    private float RandomShotDeviation()
    {
        float magnitude = Random.Range(MinShotDeviationAngle, shotMaxDeviationAngle);
        return Random.value < 0.5f ? magnitude : -magnitude;
    }

    private static Vector2 RotateDegrees(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    // ===================== Auto Play + clone + Ultimate por clone (2026-12-11) =====================
    // Ultimate por clone: um clone parado faz a Ultimate e o herói continua andando/atirando.
    protected override bool UltimateByClone => true;
    protected override bool UltimateCloneIsArea => !isDeadeye; // Hellfire gira em volta (área); Deadeye mira
    protected override float AutoPlayPrimaryRange => AutoPlayRules.CapRange(BulletRange);
    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(BulletRange);
    protected override bool AutoPlayWantsShift() => ShiftTargetIndex() >= 0;
    protected override Vector2 AutoPlayShiftAim() { int i = ShiftTargetIndex(); return i >= 0 ? assistPositions[i] - (Vector2)transform.position : RawAimDirection; }

    // Deadeye: mira no monstro com mais monstros atrás em linha (aproveita a perfuração). Hellfire: o mais perto.
    protected override int AutoPlayPickTargetIndex(IReadOnlyList<Vector2> positions) =>
        isDeadeye ? GunslingerRules.BestLineTarget(transform.position, positions, BulletRange, 0.5f) : -1;

    // Bug do clone (2026-12-19): soltava a rajada inteira no mesmo quadro e já voltava a atacar — com cartas de +bala,
    // um monte de tiros seguidos, bem mais que o herói. Agora 1 tiro por vez no ritmo do clipe de tiro do herói, e o
    // clone fica "atacando" até o último sair (a recarga dele só conta depois, como no herói).
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        if (target == null || clone == null) return;
        clone.BeginWaitForReturn();
        StartCoroutine(CloneVolleys(s, clone, target));
    }

    private IEnumerator CloneVolleys(CloneSource s, PetController clone, EnemyController target)
    {
        cloneBurst.Clear();
        int volleys = PrimaryVolleys;
        for (int i = 0; i < volleys; i++)
        {
            if (clone == null || clone.IsGone) yield break;
            Vector2 origin = clone.transform.position;
            Vector2 aim = target != null && !target.IsDead ? ((Vector2)target.transform.position - origin).normalized : clone.Facing;
            bool fired;
            using (CloneSource.Enter(s)) fired = FirePrimaryVolley(origin, aim, s);
            if (!fired) break;
            if (i < volleys - 1) yield return new WaitForSeconds(CloneShotInterval);
        }
        if (clone != null) clone.EndWaitForReturn("AttackEndTrigger");
    }

    // A Ultimate inteira sai do clone: os tiros em sequência (como a do herói), da posição em que ele está.
    // Clone da Ultimate (2026-12-14, bug "clone invisível"): o clipe de tiro dura 0,125 s e o clone sumia no 1º tiro,
    // com o resto da rajada saindo do nada. Agora ele repete o clipe 1 vez por bala (UltimateCloneCasts) e cada
    // repetição solta 1 tiro. O clone da carta Clone (não é o da Ultimate) continua soltando a rajada inteira.
    public override int UltimateCloneCasts => UltimateShots;
    private readonly Dictionary<PetController, int> ultCloneShotIndex = new Dictionary<PetController, int>();

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (clone == null || !clone.IsUltimateClone) { StartCoroutine(CloneUltimateShots(s, clone)); return; }
        var stale = new List<PetController>();
        foreach (var k in ultCloneShotIndex.Keys) if (k == null || k.IsGone) stale.Add(k);
        foreach (var k in stale) ultCloneShotIndex.Remove(k);
        ultCloneShotIndex.TryGetValue(clone, out int index);
        ultCloneShotIndex[clone] = index + 1;
        FireUltimateShot(clone.transform.position, index, s);
    }

    private IEnumerator CloneUltimateShots(CloneSource s, PetController clone)
    {
        Vector2 origin = clone.transform.position;
        int shots = UltimateShots;
        for (int i = 0; i < shots; i++)
        {
            if (clone != null) origin = clone.transform.position;
            FireUltimateShot(origin, i, s);
            yield return new WaitForSeconds(CloneShotInterval);
        }
    }
    private const float CloneShotInterval = 0.12f; // 🔢 ritmo dos tiros do clone (rajada e Ultimate) ≈ clipe de tiro do herói

    public bool CloneShift(CloneSource s, PetController clone) => false;
}
