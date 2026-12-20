using System.Collections.Generic;
using UnityEngine;

public class BloodMage : HeroController, ICloneHero
{
    // ===================== Primário — projétil reto com reserva de dano (GDD Seção 17.10/13) =====================
    [Header("Ataque primário — projétil reto com perfuração (leque igual ao martelo do Paladin)")]
    [SerializeField] private GameObject projectilePrefab; // precisa ter BloodMageProjectile
    [SerializeField] private LayerMask enemyLayerMask;
    [SerializeField] private float projectileSpeed = 10f; // 🔢 ajustável
    [SerializeField] private float projectileMaxDistance = 8f; // 🔢 ajustável
    // Reserva de dano — quantos "hits cheios" o projétil aguenta antes de se esgotar. Padrão
    // 1 = cada projétil vale exatamente 1 hit (vida útil = o próprio dano, não perfura de
    // verdade) — pedido explícito do usuário, que achou o 3 original fazendo o projétil
    // atravessar monstros demais antes de impactar. Upgrade futuro de perfuração real sobe
    // esse número, não muda a lógica.
    [SerializeField] private float damageReserveMultiplier = 1f; // 🔢 ajustável
    // Upgrade futuro — mesma lógica do hammerCount do Paladin: a partir de 2, os projéteis
    // extras abrem em leque (±15°, ±30°...), cada um com reserva CHEIA (sem dividir entre
    // eles, mesmo critério dos martelos/flechas/balas de outros heróis).
    [SerializeField] private int projectileCount = 1; // 🔢 upgradable — 1 a 5 (ver OnValidate)
    private readonly List<float> projectileAngles = new();
    private bool projectileLaunchFired;

    // Rede de segurança genérica — mesmo padrão de todo herói.
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // ===================== Ultimate — onda de choque em anel (GDD Seção 17.10) =====================
    [Header("Ultimate — anel de dano em 3 estágios")]
    [SerializeField] private BloodMageShockwave shockwavePrefab; // filho dedicado, já no prefab
    [SerializeField] private float shockwaveDamageMultiplier = 5f; // GDD: "5x o dano" por estágio
    [SerializeField] private float shockwaveStage1Size = 2f; // 🔢 GDD: diâmetro 2 (círculo, não caixa)
    [SerializeField] private float shockwaveStage2Size = 4f; // 🔢 GDD: diâmetro 4
    [SerializeField] private float shockwaveStage3Size = 8f; // 🔢 GDD: diâmetro 8
    // Upgrade futuro — mesmo critério do ultimateSizeMultiplier do Mage: escala os 3 estágios
    // E o GameObject inteiro (visual), valor FINAL calculado aqui antes de entrar em Activate()
    // (BloodMageShockwave continua "burro", só recebe números já prontos).
    [SerializeField] private float shockwaveSizeMultiplier = 1f; // 🔢 upgradable — até 3x (ver OnValidate)
    private bool shockwaveSpawnFired;

    // ===================== Secundária (Shift) — extração de sangue =====================
    // Trava o movimento SÓ durante a animação de "sugar" (channel). Depois que o Animation
    // Event dispara (nasce a(s) orb(s) de sangue), o Blood Mage já pode se mover livremente —
    // a cura acontece quando cada orb chega nele, de forma totalmente independente (ver
    // OnBloodOrbArrived). Mesmo critério de seleção de alvo da vinha do Druid: pega até
    // extractTargetCount inimigos vivos mais próximos numa área, nunca repete.
    [Header("Habilidade Secundária (Shift) — extração de sangue (multi-alvo, igual à vinha do Druid)")]
    [SerializeField] private float extractSearchRadius = 15f; // 🔢 ajustável, mesmo critério da vinha do Druid
    [SerializeField] private int extractTargetCount = 1; // 🔢 upgradable — 1 a 15 (ver OnValidate), mesmo critério do vineCount
    [SerializeField] private GameObject bloodOrbPrefab; // precisa ter BloodOrb
    [SerializeField] private float extractDamageMultiplier = 1f; // 🔢 ajustável — GDD não dá número
    // Cura = dano causado NAQUELE alvo × este multiplicador (pedido do usuário: por padrão a
    // cura precisa ser EXATAMENTE o dano causado, não um número fixo desconectado do dano real).
    [SerializeField] private float extractHealMultiplier = 1f; // 🔢 ajustável
    [SerializeField] private float orbSpeed = 10f; // 🔢 ajustável
    // Status visual "Drain" (StatusEffectController.FlashStatus) — 1x só, sem dano/duração
    // própria (o dano aqui é sempre aplicado direto via TakeDamage, independente do flash).
    // Cancela Fire/Bleeding/etc. na tela do alvo, mas nunca escapa WordOfPain (guarda já fica
    // dentro do próprio FlashStatus).
    [SerializeField] private float drainFlashDuration = 0.5f; // 🔢 ajustável
    // Janela de debounce (pedido do usuário) — se outra orb chegar enquanto o Blood Mage ainda
    // está no meio da animação de "consumir sangue" (consume_blood) OU nos poucos milissegundos
    // logo depois dela acabar, NÃO toca outra animação — só cura silenciosamente. Sem isso, 2+
    // orbs chegando quase juntas prendiam o jogador numa sequência de poses de consumo, parado
    // tempo demais. O guard em si é só "!isAttacking" (ver OnBloodOrbArrived) — essa janela
    // cobre só a brecha de alguns frames IMEDIATAMENTE depois do isAttacking voltar a false.
    [SerializeField] private float consumeBloodCooldown = 0.15f; // 🔢 ajustável
    private float consumeCooldownRemaining;
    private bool extractHitFired;
    private readonly List<EnemyController> extractTargets = new();

    // ===================== Passiva — pet Elemental de Sangue (idêntico à Phoenix do Mage) =====================
    // D9.1 (2026-11-19): quem decide "tem pet / quantos" é o PetSummoner do prefab (hasPet false
    // até o sistema de variantes existir) — mesmo mecanismo do Mage: confere no início do dia e
    // sozinho quando hasPet/quantidade mudam, invoca 1x por pet que falta com o Blood Mage
    // livre, cada pet num dos 4 PetSpawnPoints sorteado entre os livres.
    [Header("Pet — Elemental de Sangue")]
    [SerializeField] private PetSummoner petSummoner;
    [SerializeField] private float petSizeMultiplier = 1f; // 🔢 upgradable — sem teto definido ainda, mesmo critério do Mage
    [SerializeField] private float petActionSpeedMultiplier = 1f; // 🔢 upgradable — sem teto definido ainda
    // Ativação (2026-12-12): Sacrifício = o disparo custa vida, sangria, Shift na tela inteira; Invocador = Elemental fixo +
    // temporários no Shift e na Ultimate. Só ApplySpecialization muda isto (domain reload OFF: não vaza entre runs).
    private bool isSacrifice = true;
    public bool IsSacrifice => isSacrifice;

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec == null) return;
        isSacrifice = BloodMageRules.SacrificeFor(spec.id) ?? isSacrifice;
        if (petSummoner != null)
        {
            petSummoner.HasPet = !isSacrifice; // Invocador começa com 1 Elemental fixo
            if (isSacrifice) petSummoner.ClearTemporaries();
        }
        SetSecondaryCooldownMultiplier(1f); // recarga do Shift da spec (ShiftBaseFactor)
    }

    // Sacrifício: Shift de 4 s (a do prefab é 8 s).
    protected override float ShiftBaseFactor => isSacrifice ? BloodMageRules.SacrificeShiftCooldown / SecondaryAbilityBaseSeconds : 1f;

#if UNITY_EDITOR
    private void OnValidate()
    {
        projectileCount = Mathf.Clamp(projectileCount, 1, 5);
        extractTargetCount = Mathf.Clamp(extractTargetCount, 1, 15);
        shockwaveSizeMultiplier = Mathf.Clamp(shockwaveSizeMultiplier, 1f, 3f);
    }
#endif

    protected override void OnEnable()
    {
        base.OnEnable();
        GameEvents.OnDayStart += RequestPetCheck;
        if (petSummoner != null) petSummoner.TemporaryVanished = OnTemporaryVanished;
    }

    // Mega SummonBurst: Elemental temporário que some explode em sangue (raio 1,5, 1× o golpe dele).
    private void OnTemporaryVanished(PetController pet)
    {
        if (pet == null || isSacrifice || Cards.Sum(CardAbility.Ultimate, CardStat.SummonBurst) <= 0f) return;
        Vector2 p = pet.transform.position;
        float damage = pet.HitDamageNow;
        CardVfx.Play(RunSettings.Current.vfxDotExplosion, p);
        var seen = new HashSet<EnemyController>();
        foreach (var hit in Physics2D.OverlapCircleAll(p, 1.5f, enemyLayerMask))
        {
            var e = hit.GetComponent<EnemyController>();
            if (e == null || !seen.Add(e) || HealthSystem.IsDead(e.stats.health)) continue;
            HeroDamage.Direct(e, damage, CardAbility.Ultimate);
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameEvents.OnDayStart -= RequestPetCheck;
        if (petSummoner != null) petSummoner.TemporaryVanished = null;
    }

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;
        base.Update();
        UpdatePetSummon();

        if (isAttacking)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[BloodMage] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
                isUsingSecondaryAbility = false;
            }
        }

        if (consumeCooldownRemaining > 0f) consumeCooldownRemaining -= Time.deltaTime;
    }

    // ===================== Primário =====================

    protected override void PrimaryAttack()
    {
        if (isAttacking) return;
        isAttacking = true;
        actionElapsed = 0f;
        projectileLaunchFired = false;
        HeroDamage.BeginPrimaryAttack(); // catálogo de cartas: novo ataque primário
        if (isSacrifice) PayBloodPrice();
        AnimatorTrigger("AttackTrigger");
    }

    // Animation Event, no frame exato em que o(s) projétil(eis) são lançados — direção base =
    // RawAimDirection (ângulo livre exato do mouse, não mais travado nas 8 direções: o
    // projétil já rotaciona o próprio sprite pra acompanhar qualquer ângulo — mesmo critério
    // do MageFireball/RangerArrow/PaladinHammer), com leque angular se projectileCount > 1
    // (mesma lógica do martelo do Paladin — GetFanAngles/RotateDegrees). A pose do CORPO
    // continua travada nas 8 direções via Blend Tree (AimX/AimY) — só a trajetória real do
    // projétil segue o mouse.
    public void AnimationProjectileLaunchEvent()
    {
        if (projectileLaunchFired) return;
        projectileLaunchFired = true;

        if (projectilePrefab == null) return;
        Sfx.Play(SoundId.BloodBolt);

        float damage = AbilityDamage(CardAbility.Primary) * BloodMageRules.HitShare(isSacrifice); // passada de DoT: Sacrifício 40%
        float reserve = damage * damageReserveMultiplier;
        GetFanAngles(ProjectileCountNow, RawAimDirection, projectileAngles);
        foreach (float angle in projectileAngles)
        {
            Vector2 dir = RotateDegrees(RawAimDirection, angle);
            var obj = Instantiate(projectilePrefab, transform.position, Quaternion.identity, HeroController.HerosContainer);
            var projectile = obj.GetComponent<BloodMageProjectile>();
            // Reserva CHEIA por projétil, sem dividir entre eles — mesmo critério do martelo
            // do Paladin/flechas do Ranger/balas do Gunslinger.
            if (projectile == null) continue;
            projectile.Launch(dir, damage, reserve, enemyLayerMask, projectileSpeed, ProjectileRange,
                CardAbility.Primary, BleedFractionNow, BleedSecondsNow);
            // Mega KillSummon (Invocador): projétil que mata invoca 1 Elemental temporário.
            if (!isSacrifice && Cards.Sum(CardAbility.Primary, CardStat.KillSummon) > 0f)
                projectile.OnKill = e => { if (this != null && e != null) SummonTemporary(e.transform.position, ShiftTempSeconds); };
        }
    }

    // ===================== Sacrifício — custo de vida, bloqueio, sangria =====================
    private static readonly Color BloodDropColor = new Color(0.55f, 0.02f, 0.05f, 1f);

    // Mega FreeCastBelowHalf: abaixo de 50% de vida o disparo não custa nada (o bloqueio continua valendo).
    private float BloodPriceNow => Cards.Sum(CardAbility.Primary, CardStat.FreeCastBelowHalf) > 0f && stats.health < EffectiveMaxHealth * 0.5f
        ? 0f
        : BloodMageRules.Cost(EffectiveMaxHealth, Cards.Sum(CardAbility.Primary, CardStat.HealthCost));

    // Sem vida para pagar → não ataca (nunca morre pelo próprio ataque). Botão escuro e Auto Play parado.
    protected override bool PrimaryBlocked => isSacrifice && !BloodMageRules.CanPay(stats.health, EffectiveMaxHealth, BloodPriceNow);

    // Passada de DoT (2026-12-14): Sacrifício começa com 3 pilhas de sangramento.
    public override int SpecDotStacks => isSacrifice ? DotStackRules.DotSpecBaseStacks : 1;

    private void PayBloodPrice()
    {
        float cost = BloodPriceNow;
        if (cost <= 0f) return;
        LoseHealthDirect(cost);
        Sfx.Play(SoundId.BloodCost);
        PixelBurstPool.Burst((Vector2)transform.position + Vector2.up * 0.6f, 6, Vector2.up, 120f, 2.5f, 9f, 0.5f, BloodDropColor, front: true, sizePx: 1);
    }

    private float BleedFractionNow => isSacrifice ? BloodMageRules.BleedFraction * (1f + Cards.Sum(CardAbility.Primary, CardStat.BleedDamage)) : 0f;
    private float UltBleedFractionNow => isSacrifice ? BloodMageRules.UltBleedFraction * (1f + Cards.Sum(CardAbility.Primary, CardStat.BleedDamage)) : 0f;
    private float BleedSecondsNow => BloodMageRules.BleedSeconds + Cards.Sum(CardAbility.Primary, CardStat.BleedDuration);

    // Ativação (2026-12-12): dano pelas cartas, como os outros heróis.
    private float AbilityDamage(CardAbility ability) => stats.damage * CentralDamageMultiplier * Cards.Get(ability, CardStat.Damage);
    private int ProjectileCountNow => BloodMageRules.Projectiles(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), ShopProjectileLevel);
    private static int ShopProjectileLevel => PermanentBonuses.BloodMageProjectileLevel; // loja "Sangue"
    private float ProjectileRange => projectileMaxDistance * Cards.GetOwn(CardAbility.Primary, CardStat.Range);

    // Leque de ângulos a partir da direção base — idêntico ao GetHammerAngles do Paladin. 1 =
    // só 0° (reto). A partir de 2, abre em pares simétricos (±15°, ±30°...); contagem par
    // sobra 1 projétil "solteiro" nesse par, resolvido pra cima ou pra baixo conforme o
    // quadrante da direção base (y>=0 → cima, y<0 → baixo).
    private static void GetFanAngles(int count, Vector2 baseDirection, List<float> results)
    {
        results.Clear();
        results.Add(0f);

        int fullPairs = (count - 1) / 2;
        for (int tier = 1; tier <= fullPairs; tier++)
        {
            float tierAngle = tier * 15f;
            results.Add(tierAngle);
            results.Add(-tierAngle);
        }

        if (count % 2 == 0)
        {
            float extraAngle = (fullPairs + 1) * 15f;
            results.Add(baseDirection.y >= 0f ? extraAngle : -extraAngle);
        }
    }

    private static Vector2 RotateDegrees(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    // Animation Event, no fim do clipe de ataque — só aqui o cooldown real começa a contar
    // (Seção 53 do GDD).
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
        isAttackResolving = false;
    }

    // ===================== Ultimate =====================

    protected override bool CanUseUltimate() => !isAttacking;

    protected override void UseUltimate()
    {
        isAttacking = true;
        actionElapsed = 0f;
        shockwaveSpawnFired = false;
        AnimatorTrigger("UltimateTrigger");
    }

    // Animation Event, no frame exato da queda do salto — nasce o anel, centrado na posição
    // atual. O salto é só visual (puramente de animação) — o Blood Mage NUNCA se desloca de
    // verdade, então "a posição de antes de saltar" e "a de pousar" são sempre a mesma.
    public void AnimationShockwaveSpawnEvent()
    {
        if (shockwaveSpawnFired) return;
        shockwaveSpawnFired = true;
        SpawnShockwave(transform.position, null);
        if (!isSacrifice) SummonUltimatePack(transform.position);
    }

    // O anel (herói ou clone da Ultimate). source = clone que soltou (nulo = herói).
    private void SpawnShockwave(Vector2 at, CloneSource source)
    {
        if (shockwavePrefab == null) return;

        float damagePerStage = AbilityDamage(CardAbility.Ultimate) * shockwaveDamageMultiplier;
        var wave = Instantiate(shockwavePrefab, at, Quaternion.identity, HeroController.HerosContainer);
        // Escala o GameObject — BloodMageShockwave já lê transform.localScale sozinho pra
        // calcular o raio real (dano) e o gizmo, então os 3 tamanhos base passam sem
        // pré-multiplicar (1 único lugar aplicando o multiplicador, não 2 desalinháveis).
        wave.transform.localScale = Vector3.one * shockwaveSizeMultiplier * Cards.GetOwn(CardAbility.Ultimate, CardStat.Area);
        // Mega UltBleedHeal: o anel cura 1% da vida máxima por monstro sangrando que acerta.
        if (isSacrifice && Cards.Sum(CardAbility.Ultimate, CardStat.UltBleedHeal) > 0f)
            wave.OnBleedingHit = _ => Heal(EffectiveMaxHealth * 0.01f, showFloatingText: false);
        wave.Activate(damagePerStage, shockwaveStage1Size, shockwaveStage2Size, shockwaveStage3Size, enemyLayerMask,
            UltBleedFractionNow, BleedSecondsNow, source);
    }

    // Animation Event, no fim do clipe de Ultimate (o anel já está rodando sozinho, GameObject
    // independente — mesmo critério de qualquer Ultimate que nasce um filho e devolve o
    // controle antes dele terminar, ex.: a bomba do Rogue).
    public void AnimationUltimateEndEvent()
    {
        isAttacking = false;
    }

    // ===================== Secundária (Shift) — extração de sangue =====================

    // Sem monstro para sugar (Sacrifício: na tela; Invocador: no alcance), o Shift não é consumido (2026-12-19, usuário).
    protected override bool HasShiftTarget()
    {
        if (isSacrifice) CollectOnScreen(extractTargets);
        else FindNearestLivingEnemies(1, extractTargets);
        return extractTargets.Count > 0;
    }

    protected override void UseSecondaryAbility()
    {
        // Semana da build (2026-12-18, usuário): sugar não trava mais o primário nem o andar — sem a animação do corpo,
        // o efeito sai na hora (orbs de sangue voltam até o Blood Mage onde ele estiver).
        extractHitFired = false;
        AnimationExtractBloodEvent();
        LightFlashPool.Flash(transform.position, SuckFlashColor, 2f, 0.6f, 0.3f);
        EndInstantShift();
    }
    private static readonly Color SuckFlashColor = new(0.8f, 0.1f, 0.15f, 1f);

    // Animation Event, no fim da reza — acerta até extractTargetCount monstros vivos mais
    // próximos (nunca repete, mesmo critério da vinha do Druid) e solta 1 orb de sangue por
    // alvo até o Blood Mage. A PARTIR DESTE EVENTO ele já pode se mover livremente — a cura só
    // acontece quando cada orb chegar, de forma independente (ver AnimationExtractBloodEndEvent
    // logo abaixo, que já libera o movimento sem esperar as orbs).
    public void AnimationExtractBloodEvent()
    {
        if (extractHitFired) return;
        extractHitFired = true;
        Sfx.Play(SoundId.BloodDrain);

        if (isSacrifice) { MassDrain(); return; }
        FindNearestLivingEnemies(extractTargetCount, extractTargets);
        if (bloodOrbPrefab == null) return;

        float damage = AbilityDamage(CardAbility.Shift) * extractDamageMultiplier;
        foreach (var target in extractTargets)
        {
            // Status visual primeiro (1x só, por cima de qualquer outro Efeito do alvo), dano
            // e nascimento da orb na sequência — tudo no mesmo frame, mesmo critério de
            // qualquer outro Animation Event de impacto do projeto.
            var statusEffect = target.GetComponent<StatusEffectController>();
            if (statusEffect != null) statusEffect.FlashStatus(StatusEffectType.Drain, drainFlashDuration);

            // Dano REAL causado (nunca passa da vida que o alvo tinha — mesmo critério do
            // damageReserve do RangerArrow) — a cura tem que bater com o que a vida do monstro
            // realmente desceu, não com o dano nominal (pedido explícito do usuário).
            // Ativação (2026-12-12): dano pelas cartas; a cura usa o dano real do acerto.
            var hit = HeroDamage.Direct(target, damage, CardAbility.Shift);
            float actualDamage = Mathf.Max(0f, hit.damage - hit.overkill);
            // Invocador: suga 1 só, mas cura mais (200%) e cria Elemental(is) temporário(s) onde o monstro estava.
            float healAmount = actualDamage * extractHealMultiplier * BloodMageRules.SummonerHeal * (1f + Cards.Sum(CardAbility.Shift, CardStat.DrainHeal));
            int temps = 1 + Mathf.RoundToInt(Cards.Sum(CardAbility.Shift, CardStat.ShiftExtraSummon));
            for (int k = 0; k < temps; k++)
                SummonTemporary((Vector2)target.transform.position + (k == 0 ? Vector2.zero : Random.insideUnitCircle * 0.8f), ShiftTempSeconds);

            var obj = Instantiate(bloodOrbPrefab, target.transform.position, Quaternion.identity, HeroController.HerosContainer);
            var orb = obj.GetComponent<BloodOrb>();
            if (orb != null) orb.Launch(transform, orbSpeed, healAmount, OnBloodOrbArrived);
        }
    }

    // Sacrifício: suga TODOS os monstros na tela. Cura pouco de quem não sangra e muito de quem sangra; no máximo 20 orbs,
    // com a cura total repartida entre elas.
    private readonly List<EnemyController> drainBleeding = new();
    // Monstros vivos na tela visível (Shift do Sacrifício e alvo dos anéis da Ultimate).
    private void CollectOnScreen(List<EnemyController> into)
    {
        WorldSpawnUtility.GetViewExtents(out Vector2 viewCenter, out float halfW, out float halfH);
        AutoPlayRules.SetView(halfW, halfH);
        into.Clear();
        foreach (var hit in Physics2D.OverlapCircleAll(viewCenter, AutoPlayRules.ScanRadius, enemyLayerMask))
        {
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy == null || into.Contains(enemy) || HealthSystem.IsDead(enemy.stats.health)) continue;
            if (!AutoPlayRules.OnScreen((Vector2)enemy.transform.position - viewCenter)) continue;
            into.Add(enemy);
        }
    }

    private void MassDrain()
    {
        CollectOnScreen(extractTargets);
        Vector2 me = transform.position;
        extractTargets.Sort((a, b) => ((Vector2)a.transform.position - me).sqrMagnitude.CompareTo(((Vector2)b.transform.position - me).sqrMagnitude));

        float damage = AbilityDamage(CardAbility.Shift) * BloodMageRules.DrainMultiplier;
        float healBonus = Cards.Sum(CardAbility.Shift, CardStat.DrainHeal);
        float totalHeal = 0f;
        drainBleeding.Clear();
        foreach (var target in extractTargets)
        {
            bool bleeding = BloodMageBleed.IsBleeding(target); // antes do golpe
            if (bleeding) drainBleeding.Add(target);
            var status = target.GetComponent<StatusEffectController>();
            if (status != null) status.FlashStatus(StatusEffectType.Drain, drainFlashDuration);
            var hit = HeroDamage.Direct(target, damage, CardAbility.Shift);
            totalHeal += BloodMageRules.HealPerTarget(Mathf.Max(0f, hit.damage - hit.overkill), bleeding, healBonus);
        }
        OnMassDrainBleeding(drainBleeding);

        if (bloodOrbPrefab == null) { if (totalHeal > 0f) Heal(totalHeal); return; }
        var parts = BloodMageRules.SplitHeal(totalHeal, extractTargets.Count);
        for (int i = 0; i < parts.Length; i++)
        {
            var obj = Instantiate(bloodOrbPrefab, extractTargets[i].transform.position, Quaternion.identity, HeroController.HerosContainer);
            var orb = obj.GetComponent<BloodOrb>();
            if (orb != null) orb.Launch(transform, orbSpeed, parts[i], OnBloodOrbArrived);
        }
    }

    // Mega DrainSpreadBleed: sugar quem sangra passa o sangramento (o mais forte dele) a até 3 vizinhos a 2 de distância.
    private void OnMassDrainBleeding(List<EnemyController> bleeding)
    {
        if (Cards.Sum(CardAbility.Shift, CardStat.DrainSpreadBleed) <= 0f) return;
        foreach (var source in bleeding)
        {
            if (source == null) continue;
            var st = source.GetComponent<StatusEffectController>();
            float dps = st != null ? st.StrongestDps(StatusEffectType.Bleeding) : 0f;
            if (dps <= 0f) continue;
            int spread = 0;
            foreach (var hit in Physics2D.OverlapCircleAll(source.transform.position, 2f, enemyLayerMask))
            {
                if (spread >= 3) break;
                var e = hit.GetComponent<EnemyController>();
                if (e == null || e == source || HealthSystem.IsDead(e.stats.health) || BloodMageBleed.IsBleeding(e)) continue;
                var es = e.GetComponent<StatusEffectController>();
                if (es == null) continue;
                es.ApplyStatusEffect(StatusEffectType.Bleeding, BleedSecondsNow, dps);
                spread++;
            }
        }
    }

    // Mesmo critério de busca/seleção da vinha do Druid (AnimationVineSummonEvent) — busca por
    // área, descarta mortos (collider de cadáver ainda existe até o próprio "die" terminar),
    // ordena por distância e pega os N mais próximos.
    private void FindNearestLivingEnemies(int count, List<EnemyController> results)
    {
        results.Clear();

        var hits = Physics2D.OverlapCircleAll(transform.position, extractSearchRadius, enemyLayerMask);
        var enemies = new List<EnemyController>();
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyController>();
            if (enemy == null || enemies.Contains(enemy)) continue;
            if (HealthSystem.IsDead(enemy.stats.health)) continue;
            enemies.Add(enemy);
        }

        enemies.Sort((a, b) =>
            Vector2.Distance(transform.position, a.transform.position)
                .CompareTo(Vector2.Distance(transform.position, b.transform.position)));

        int take = Mathf.Min(count, enemies.Count);
        for (int i = 0; i < take; i++) results.Add(enemies[i]);
    }

    // Callback do BloodOrb — chamado no instante exato em que CADA orb chega no Blood Mage
    // (posição ATUAL dele, não a de quando foi lançada — o jogador pode ter se movido livremente
    // durante a viagem). A cura em si é SEMPRE aplicada, mas a animação de "consumir sangue"
    // (consume_blood) só toca se o Blood Mage não estiver ocupado com nenhuma outra coisa
    // agora (isAttacking cobre tanto "já consumindo outra orb" quanto "no meio de qualquer
    // outra ação" — nunca interrompe nada) nem dentro da janela de debounce pós-consumo (ver
    // consumeCooldownRemaining). Sem isso, 2+ orbs chegando quase juntas prendiam o jogador
    // numa sequência de animações (pedido do usuário pra evitar).
    private void OnBloodOrbArrived(float healAmount)
    {
        Heal(healAmount);
        Sfx.Play(SoundId.BloodOrbArrive); // várias orbes juntas = minInterval do SoundLibrary segura
        // Semana da build (2026-12-18, usuário): o Shift não interrompe o andar nem o primário — a animação de consumir
        // sangue (que travava o Blood Mage) saiu; fica uma piscada de cura.
        if (consumeCooldownRemaining > 0f) return;
        consumeCooldownRemaining = consumeBloodCooldown;
        GetComponent<StatusEffectController>()?.FlashStatus(StatusEffectType.Heal, 0.3f);
    }

    // Animation Event, no fim do clipe "consume_blood".
    public void AnimationConsumeBloodEndEvent()
    {
        isAttacking = false;
        consumeCooldownRemaining = consumeBloodCooldown;
    }

    // Animation Event, no fim do clipe de reza — libera o movimento aqui, SEM esperar nenhuma
    // orb chegar (elas continuam viajando/curando de forma independente depois disso).
    public void AnimationExtractBloodEndEvent()
    {
        isAttacking = false;
        isUsingSecondaryAbility = false;
    }

    // Sem override de CancelSecondaryAbility — não cancelável (GDD).

    // ===================== Passiva — pet Elemental de Sangue =====================

    // Mesmo mecanismo do Mage (ver PetSummoner). Pede a conferência de pets — início do dia
    // (GameEvents.OnDayStart) e, no futuro, a escolha da variante (setar HasPet e chamar isto).
    public void RequestPetCheck()
    {
        if (petSummoner != null) petSummoner.RequestCheck();
    }

    // Todo frame (Update): se o PetSummoner pedir, toca 1 animação de invocar — só com o Blood
    // Mage livre (nunca corta ataque/habilidade).
    private void UpdatePetSummon()
    {
        if (petSummoner == null) return;
        bool busy = PetSummonRules.HeroBusy(isAttacking, isUsingSecondaryAbility, isTrapped, HealthSystem.IsDead(stats.health));
        if (!petSummoner.ShouldStartSummon(busy)) return;
        isAttacking = true;
        actionElapsed = 0f;
        AnimatorTrigger("SummonPetTrigger");
    }

    // Animation Event, no meio do clipe de invocação — 1 pet por invocação (PetSummoner sorteia o
    // ponto livre).
    public void AnimationSummonPetEvent(AnimationEvent e = null)
    {
        if (!FromMainClip(e)) return; // cópia vinda de direção vizinha da blend tree (nasciam 4 Elementais) — igual ao Mage
        if (petSummoner == null) return;
        petSummoner.SpawnOne(transform, PetSize, PetActionSpeed, PetDamage, PetCooldown, 1f);
    }

    // Ativação (2026-12-12): cartas de pet (gerais + bloodmage_pet_*) valem para o fixo e os temporários, como no Ranger.
    private static float PetBond => Cards.Sum(CardAbility.None, CardStat.PetBond);
    private float PetDamage => 1f + PetBond;
    private float PetSize => petSizeMultiplier * (1f + Cards.Sum(CardAbility.None, CardStat.PetSize)) * (1f + PetBond * 0.5f);
    private float PetActionSpeed => petActionSpeedMultiplier * (1f + Cards.Sum(CardAbility.None, CardStat.PetAttackSpeed)) * (1f + PetBond * 0.5f);
    private static float PetCooldown => Cards.Remainder(CardAbility.None, CardStat.PetCooldown);
    // Temporários: metade do tamanho e metade do dano do fixo (usuário), crescendo junto com as cartas.
    private float TempSize => PetSize * BloodMageRules.TempSizeFactor;
    private float TempDamage => PetDamage * BloodMageRules.TempDamageShare * (1f + Cards.Sum(CardAbility.None, CardStat.SummonDamage));
    private static float ShiftTempSeconds => BloodMageRules.ShiftTempSeconds + Cards.Sum(CardAbility.None, CardStat.SummonDuration);
    private static float UltTempSeconds => BloodMageRules.UltTempSeconds + Cards.Sum(CardAbility.None, CardStat.SummonDuration);

    private void SummonTemporary(Vector2 at, float seconds)
    {
        if (petSummoner == null) return;
        Sfx.Play(SoundId.BloodSummon);
        petSummoner.SpawnTemporary(transform, at, TempSize, PetActionSpeed, TempDamage, PetCooldown, 1f, seconds);
    }

    // Ultimate do Invocador: o anel + vários temporários em volta (de quem soltou: herói ou clone).
    private void SummonUltimatePack(Vector2 center)
    {
        int n = BloodMageRules.UltTemps + Mathf.RoundToInt(Cards.Sum(CardAbility.Ultimate, CardStat.SummonCount));
        foreach (var p in BloodMageRules.RingPoints(center, n, BloodMageRules.UltTempRing)) SummonTemporary(p, UltTempSeconds);
    }

    protected override void OnCardsChanged()
    {
        if (petSummoner == null) return;
        foreach (var pet in petSummoner.Pets) if (pet != null) pet.ApplyMultipliers(PetSize, PetActionSpeed, PetCooldown, PetDamage);
        foreach (var pet in petSummoner.Temporaries) if (pet != null) pet.ApplyMultipliers(TempSize, PetActionSpeed, PetCooldown, TempDamage);
    }

    protected override void OnHeroDeath()
    {
        base.OnHeroDeath();
        if (petSummoner != null) petSummoner.ClearTemporaries();
    }

    public void AnimationSummonPetEndEvent()
    {
        isAttacking = false;
    }

    // OnHeroDeath: só limpa os temporários (o fixo segue a regra do Mage — RespawnHeroFresh chama PetController.DestroyAll()).

    // ===================== Auto Play + clone + Ultimate por clone (2026-12-12) =====================
    // Ultimate por clone: um clone parado solta o anel (sem o salto); no Invocador os Elementais nascem em volta dele.
    protected override bool UltimateByClone => true;
    protected override float AutoPlayPrimaryRange => AutoPlayRules.CapRange(ProjectileRange);
    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(ProjectileRange);

    protected override bool AutoPlayWantsShift()
    {
        if (!isSacrifice) return AutoPlayRules.BloodSummonerWantsShift(autoScan.HasTarget && autoScan.NearestSqr <= extractSearchRadius * extractSearchRadius);
        int bleeding = 0;
        foreach (var e in AutoScanOnScreen) if (BloodMageBleed.IsBleeding(e)) bleeding++;
        return AutoPlayRules.BloodSacrificeWantsShift(stats.health / Mathf.Max(1f, EffectiveMaxHealth), bleeding);
    }

    // Golpe do clone: uma leva de projéteis da posição dele (sem custo de vida; sangra no Sacrifício).
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        if (target == null || projectilePrefab == null) return;
        Vector2 origin = clone.transform.position;
        Vector2 aim = ((Vector2)target.transform.position - origin).normalized;
        float damage = AbilityDamage(CardAbility.Primary) * BloodMageRules.HitShare(isSacrifice); // passada de DoT: Sacrifício 40%
        GetFanAngles(ProjectileCountNow, aim, projectileAngles);
        foreach (float angle in projectileAngles)
        {
            var obj = Instantiate(projectilePrefab, origin, Quaternion.identity, HeroController.HerosContainer);
            var projectile = obj.GetComponent<BloodMageProjectile>();
            if (projectile != null)
                projectile.Launch(RotateDegrees(aim, angle), damage, damage * damageReserveMultiplier, enemyLayerMask, projectileSpeed, ProjectileRange,
                    CardAbility.Primary, BleedFractionNow, BleedSecondsNow, s);
        }
    }

    // Ultimate em grupos (usuário, 2026-12-12): o anel nasce nos pés do maior grupo da tela; cada repetição do clone
    // (carta Mais Espinhos) procura outro grupo fora da área dos anéis anteriores. Temporários do Invocador só no 1º anel.
    // O clone da carta Clone (não é o da Ultimate) solta todos os anéis de uma vez.
    public override int UltimateCloneCasts => BloodMageRules.UltRings(Cards.Sum(CardAbility.Ultimate, CardStat.UltRings));
    private readonly Dictionary<PetController, List<Vector2>> ultRingCenters = new Dictionary<PetController, List<Vector2>>();
    private readonly List<Vector2> ringPositions = new List<Vector2>(128);
    private float RingRadius => shockwaveStage3Size * 0.5f * shockwaveSizeMultiplier * Cards.GetOwn(CardAbility.Ultimate, CardStat.Area);

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (clone == null) return;
        var stale = new List<PetController>();
        foreach (var k in ultRingCenters.Keys) if (k == null || k.IsGone) stale.Add(k);
        foreach (var k in stale) ultRingCenters.Remove(k);
        List<Vector2> used;
        if (!clone.IsUltimateClone) used = new List<Vector2>();
        else if (!ultRingCenters.TryGetValue(clone, out used)) { used = new List<Vector2>(); ultRingCenters[clone] = used; }
        int rings = clone.IsUltimateClone ? 1 : UltimateCloneCasts;
        CollectOnScreen(extractTargets);
        ringPositions.Clear();
        foreach (var e in extractTargets) ringPositions.Add(e.transform.position);
        for (int k = 0; k < rings; k++)
        {
            int i = BloodMageRules.RingTarget(ringPositions, used, RingRadius);
            Vector2 at = i >= 0 ? ringPositions[i] : (Vector2)clone.transform.position;
            bool first = used.Count == 0;
            used.Add(at);
            SpawnShockwave(at, s);
            if (!isSacrifice && first) SummonUltimatePack(at);
        }
    }

    public bool CloneShift(CloneSource s, PetController clone) => false;
}
