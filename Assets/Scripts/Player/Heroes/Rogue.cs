using System.Collections.Generic;
using UnityEngine;

public class Rogue : HeroController, ICloneHero
{
    // ---------- Ataque primário — Self Area Pulse (GDD Seção 17.5) ----------
    // Redesenho a pedido do usuário: 3 estágios. 1) attack_start (corpo do Rogue, 4 diagonais)
    // — no fim dele, ativa 2) RoguePulseArea (filho FIXO, nunca instanciado — ver comentário no
    // topo do próprio script): fica tocando "Cycle" em loop (igual à Ultimate do Paladin) e
    // dando dano por segundo via o próprio CircleCollider2D (trigger, não mais OverlapCircleAll
    // no próprio Rogue). O Rogue fica LIVRE pra se mover durante essa fase (isAttacking já volta
    // a false no fim do attack_start — decisão explícita do usuário) — como a área é filha dele,
    // ela segue onde ele for. 3) Quando pulseDuration esgota (ver Update()), desativa a área e o
    // Rogue toca attack_end (corpo, 4 diagonais) — só aí trava de novo brevemente.
    [Header("Ataque primário — Self Area Pulse (filho RoguePulseArea cuida do dano/raio real)")]
    [SerializeField] private LayerMask enemyLayerMask; // configurar no Inspector = layer dos monstros (mesmo padrão do Druid) — usado pela Ultimate (bomba), não mais pelo pulso (RoguePulseArea filtra por tag "Enemy")
    [SerializeField] private RoguePulseArea pulseArea; // filho fixo, já no prefab — raio/forma do trigger configurados nele
    [SerializeField] private float pulseDuration = 3f; // 🔢 ajustável — quanto tempo o Cycle do filho fica ativo
    // Cadência do tick: RogueRules.PulseTickInterval (10/s, 2026-12-11) — o antigo pulseTickInterval (1 s) saiu.
    // Upgrade futuro — RoguePulseArea tem um CircleCollider2D DE VERDADE (não um OverlapCircleAll
    // manual, como o anel do Blood Mage), então a própria Unity já escala o trigger real E o
    // visual (SpriteRenderer) sozinha a partir de transform.localScale — não precisa de nenhuma
    // lógica extra dentro do RoguePulseArea.cs, só aplicar o multiplicador aqui antes de ativar.
    [SerializeField] private float pulseSizeMultiplier = 1f; // 🔢 upgradable — até 3x (ver OnValidate)
    private bool isPulseActive;
    // D9.1 — trava contra disparo duplo do fim do attack_start (troca AttackStart <-> AttackStart_Walk
    // no mesmo normalizedTime pode reentrar no frame do evento): sem ela o pulso era religado e o
    // tempo dele recomeçava (durava mais que pulseDuration).
    private bool attackStartEndFired;
    // D9.1 — mesma trava pro lançamento da bomba (Ultimate também troca Ultimate <-> Ultimate_Walk).
    private bool bombLaunchFired;

    // O pulso segue ativo durante a Prisão — o primário continua "resolvendo" (UI vermelha, sem
    // novo clique) até o attack_end de verdade.
    protected override bool PrimaryKeepsRunningWhenTrapped => !pulseIsUltimate && (isPulseActive || attackEndPending);
    private float pulseElapsed;

    // ---------- Especializações (RogueRules) ----------
    // Bloodletter (false): o Rogue de sempre — pulso no primário, bomba na Ultimate.
    // Bombardier (true): troca os botões — bomba no primário (em leque que cresce) e o pulso
    // vira a Ultimate (maior, mais forte, mais longo). Ícones da HUD trocam junto.
    [Header("Especializações")]
    [SerializeField] private bool isBombardier = false;
    [SerializeField] private Sprite attackIcon;   // Heros_Skills/Rogue/Attack.png — vai pro slot da Ultimate no Bombardier
    [SerializeField] private Sprite ultimateIcon; // Heros_Skills/Rogue/Ult.png — vai pro slot do primário no Bombardier
    public bool IsBombardier => isBombardier;

    // Papel do pulso/bomba EM ANDAMENTO (decidido no clique, não no evento — trocar de spec no
    // meio não muda uma ação já começada).
    private bool pulseIsUltimate;
    private bool bombIsPrimary;
    private float activePulseDuration;
    private readonly List<float> fanAngles = new List<float>();
    // AttackEndTrigger é AnyState no controller — se o pulso esgotar durante a Cambalhota
    // (isAttacking fica true a viagem INTEIRA dela), disparar na hora arrancaria o Animator do
    // meio do Roll. Mesma trava de segurança do stealthEndPending do Assassin: só marca a
    // intenção aqui; Update() só dispara de verdade quando isAttacking voltar a false sozinho.
    private bool attackEndPending;

    // Rede de segurança genérica — mesmo padrão do Barbarian/Ranger/Druid. Cobre as 2 fases
    // travadas do Primário (attack_start/attack_end) e a Ultimate (ações curtas, sem fase
    // "during" nelas mesmas — a fase "during" real, o pulso em si, não trava isAttacking, por
    // isso não precisa de rede de segurança própria: Update() já controla pulseElapsed por
    // código, não por Animation Event). A Cambalhota tem teto próprio (ver
    // rollMaxSafetyDuration), suprimido daqui.
    [SerializeField] private float maxActionDuration = 3f; // 🔢 ajustável
    private float actionElapsed;

    // ---------- Ultimate — Bomba (GDD Seção 17.5) ----------
    [Header("Ultimate — Bomba")]
    [SerializeField] private GameObject bombPrefab; // precisa ter RogueBomb
    [SerializeField] private float bombDamageMultiplier = 4f; // GDD: "4× o dano"
    // Controlador decide TUDO sobre a bomba e repassa pro prefab em cada Launch() — ver
    // comentário no topo do RogueBomb.cs.
    [SerializeField] private float bombSpeed = 8f; // 🔢 ajustável
    [SerializeField] private float bombMaxDistance = 10f; // 🔢 ajustável — não escala por Tier de Arma ainda (mesmo placeholder do vineCount/arrowCount)
    [SerializeField] private float bombExplosionRadius = 2.5f; // 🔢 ajustável — maior que o Pulso, é a Ultimate

    // ---------- Habilidade Secundária (Shift) — Cambalhota (GDD Seção 16/17.5) ----------
    // Movimento livre (segue a mira de verdade, RawAimDirection) — decisão explícita do
    // usuário: a arte tem 4 poses fixas, mas em DIAGONAL (NE/NW/SE/SW — correção Sprint 22,
    // visual real funciona melhor assim que o N/E/S/W originalmente previsto no GDD), e a
    // TRAJETÓRIA não precisa ficar presa a elas. RollAimX/Y (abaixo) é só o par travado em
    // diagonal (SnapTo4Diagonals, mesma fórmula do Idle/Walk/Dmg) pra escolher qual das 4
    // poses tocar, igual o TeleportAimX/Y do Mage — não influencia o deslocamento em si.
    [Header("Habilidade Secundária (Shift) — Cambalhota")]
    [SerializeField] private float rollSpeed = 12f; // 🔢 ajustável — mais rápido que moveSpeed normal, é um dash
    [SerializeField] private float rollKnockbackForce = 5f; // 🔢 ajustável, mesma escala do elkKnockbackForce do Druid
    [SerializeField] private float rollHitRadius = 0.8f; // 🔢 ajustável — raio de detecção de monstros ao longo do trajeto
    [SerializeField] private float rollMaxSafetyDuration = 1f; // 🔢 só rede de segurança — a duração real é o clipe "Roll"
    private bool isRolling;
    private float rollSafetyElapsed;
    private Vector2 rollDirection;
    private readonly HashSet<EnemyController> rolledEnemiesThisActivation = new HashSet<EnemyController>();

#if UNITY_EDITOR
    private void OnValidate()
    {
        pulseSizeMultiplier = Mathf.Clamp(pulseSizeMultiplier, 1f, 3f);
    }
#endif

    protected override void Update()
    {
        if (!GameplayGate.IsActive) return;

        base.Update();

        // Suprimido durante a Cambalhota — ela tem o próprio teto de segurança (ver
        // UpdateRoll), mesmo raciocínio do "if (isAttacking && !isOwlForm && !isElkForm)" do Druid.
        if (isAttacking && !isRolling)
        {
            actionElapsed += Time.deltaTime;
            if (actionElapsed >= maxActionDuration)
            {
                Debug.LogWarning("[Rogue] Animation Event de fim de ação nunca chegou — forçando fim (verifique o Animator Controller).");
                isAttacking = false;
                isAttackResolving = false;
            }
        }

        // Fase "during" do pulso — NÃO trava isAttacking (Rogue fica livre, pedido do usuário),
        // por isso controlada aqui por tempo puro, não por Animation Event/rede de segurança.
        if (isPulseActive)
        {
            pulseElapsed += Time.deltaTime;
            if (pulseElapsed >= activePulseDuration) EndPulse();
        }

        // Só dispara o AttackEndTrigger de verdade quando a ação atual (ex.: Cambalhota) já
        // tiver terminado sozinha — nunca no meio dela.
        if (attackEndPending && !isAttacking && !isTrapped)
        {
            attackEndPending = false;
            BeginAttackEnd();
        }

        if (isRolling) UpdateRoll();
    }

    // ===================== PRIMÁRIO — SELF AREA PULSE =====================

    protected override void PrimaryAttack()
    {
        if (isAttacking) return;

        isAttacking = true;
        actionElapsed = 0f;
        if (isBombardier) BeginBombThrow(asPrimary: true);
        else BeginPulse(asUltimate: false);
    }

    private void BeginPulse(bool asUltimate)
    {
        attackStartEndFired = false;
        pulseIsUltimate = asUltimate;
        ApplyAbilityAnimSpeed(asUltimate ? CardAbility.Ultimate : CardAbility.Primary);
        AnimatorTrigger("AttackTrigger"); // Animator decide AttackStart via AnyState
    }

    // Dano base de cada botão (cartas de dano do botão + multiplicadores centrais).
    private float UltimateBaseDamage => stats.damage * UltimateDamageMultiplier * CentralDamageMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Damage);

    // Números do pulso (herói e clone). Ultimate do Bombardier: área 2× fixa (sem carta de área —
    // pedido do usuário), dano 3× e 6 s; cartas dela só de dano e duração. Primário do
    // Bloodletter: como sempre, com as cartas de área/duração do primário.
    private void PulseNumbers(bool asUltimate, out float area, out float damage, out float duration)
    {
        area = asUltimate
            ? RogueRules.PulseAreaFactor(true, 0)
            : RogueRules.PulseAreaFactor(false, PermanentBonuses.RogueExplosivesLevel) * Cards.Get(CardAbility.Primary, CardStat.Area); // loja: +10%/nível
        damage = asUltimate ? UltimateBaseDamage * RogueRules.UltPulseDamageMultiplier : EffectsBaseDamage;
        duration = asUltimate
            ? RogueRules.UltPulseDuration * Cards.Get(CardAbility.Ultimate, CardStat.BoomerangRange)
            : pulseDuration * Cards.Get(CardAbility.Primary, CardStat.BoomerangRange);
    }

    // Raio do pulso no mundo (Auto Play e clone decidem por ele).
    private float PulseWorldRadius(bool asUltimate, float bodyScale)
    {
        PulseNumbers(asUltimate, out float area, out _, out _);
        var circle = pulseArea != null ? pulseArea.GetComponent<CircleCollider2D>() : null;
        float baseRadius = circle != null ? circle.radius : 1f;
        return baseRadius * pulseSizeMultiplier * area * Mathf.Abs(bodyScale);
    }

    // Animation Event, no fim do clipe "attack_start" (4 diagonais) — libera o Rogue pra se
    // mover livremente (decisão do usuário) e ativa a área de dano (filho RoguePulseArea, que
    // segue o Rogue por ser filho de verdade). O dano em si não acontece mais aqui — é tudo
    // dano-por-segundo do próprio filho, enquanto isPulseActive durar.
    public void AnimationAttackStartEndEvent()
    {
        if (attackStartEndFired) return;
        attackStartEndFired = true;

        isAttacking = false;

        PulseNumbers(pulseIsUltimate, out float area, out float damage, out activePulseDuration);
        if (pulseArea != null)
        {
            // Escala o GameObject — RoguePulseArea já lê transform.localScale sozinho (via
            // CircleCollider2D/SpriteRenderer nativos da Unity), então só o multiplicador
            // precisa ser aplicado aqui, 1 único lugar.
            pulseArea.transform.localScale = Vector3.one * (pulseSizeMultiplier * area);
            pulseArea.Source = null;
            pulseArea.Activate(RogueRules.PulseDps(damage), RogueRules.PulseTickInterval,
                pulseIsUltimate ? CardAbility.Ultimate : CardAbility.Primary, applyPoison: !isBombardier, poisonHitDamage: damage);
        }
        isPulseActive = true;
        pulseElapsed = 0f;
    }

    // Chamado só por Update() (pulseElapsed >= pulseDuration) — desativa a área na hora (o
    // dano por segundo para imediatamente, não tem motivo pra esperar) e pede o attack_end; se
    // o Rogue estiver ocupado com outra coisa (ex.: Cambalhota), só marca a intenção, ver
    // attackEndPending.
    private void EndPulse()
    {
        isPulseActive = false;
        if (pulseArea != null) pulseArea.Deactivate();

        // Preso: o attack_end espera a Prisão acabar (senão o AnyState tirava o Rogue do Trapped).
        if (isAttacking || isTrapped) attackEndPending = true;
        else BeginAttackEnd();
    }

    private void BeginAttackEnd()
    {
        isAttacking = true;
        actionElapsed = 0f;
        AnimatorTrigger("AttackEndTrigger"); // Animator decide AttackEnd via AnyState
    }

    // Animation Event, no fim do clipe "attack_end" (4 diagonais) — fecha o primário de verdade.
    // isAttackResolving (diferente de isAttacking) fica true a sequência INTEIRA
    // attack_start+pulso+attack_end — só aqui, no fim de verdade, é que o cooldown real
    // começa a contar (Seção 53 do GDD); AnimationAttackStartEndEvent só solta isAttacking
    // (pro Rogue poder se mover durante o pulso), de propósito NÃO toca isAttackResolving.
    public void AnimationAttackEndEvent()
    {
        isAttacking = false;
        // Pulso da Ultimate (Bombardier) não é o primário — não mexe no cooldown dele.
        if (!pulseIsUltimate) isAttackResolving = false;
    }

    // ===================== ULTIMATE — BOMBA =====================

    // Sem isso, dava pra disparar a bomba no meio do Pulso ou da Cambalhota. Bombardier: o
    // pulso É a Ultimate — apertar de novo com ele ativo não reinicia nem cancela.
    // Ultimate por clone (2026-12-11): um clone parado faz a Ultimate; o herói não para. Bombardeiro: o pulso acompanha o herói, fica como antes.
    protected override bool UltimateByClone => !isBombardier;
    protected override bool UltimateCloneIsArea => false; // bomba do Sangramento = mirada
    protected override bool CanUseUltimate() => !isAttacking
        && !(isBombardier && (isPulseActive || attackEndPending));

    protected override void UseUltimate()
    {
        isAttacking = true;
        actionElapsed = 0f;
        if (isBombardier) BeginPulse(asUltimate: true);
        else BeginBombThrow(asPrimary: false);
    }

    private void BeginBombThrow(bool asPrimary)
    {
        bombLaunchFired = false;
        bombIsPrimary = asPrimary;
        // Carta de velocidade do arremesso (Ultimate do Bloodletter); no primário volta ao valor base.
        ApplyAbilityAnimSpeed(asPrimary ? CardAbility.Primary : CardAbility.Ultimate);
        AnimatorTrigger("UltimateTrigger");
    }

    // Animation Event, no frame exato em que a bomba é lançada — nasce na posição do Rogue e
    // viaja na direção REAL da mira (RawAimDirection, não o AimDirection snapado em 8 — mesmo
    // motivo do Ranger/Mage usarem a direção crua pra trajetória, só a pose do Animator usa o
    // valor snapado). RawAimDirection já está fresco aqui: TryUseUltimate() (base) força a
    // releitura da mira antes de chamar UseUltimate().
    public void AnimationBombLaunchEvent()
    {
        if (bombLaunchFired) return;
        bombLaunchFired = true;
        if (bombPrefab == null) return;
        Vector2 aim = RawAimDirection;
        float detonate = -1f;
        if (bombIsPrimary && isBombardier && PrimaryFromAuto && AutoAttackOn)
            TryAutoBombAim(bombSpeed * ProjectileCards.SpeedFactor, bombMaxDistance * ProjectileCards.SpeedFactor, ref aim, ref detonate);
        else if (!bombIsPrimary && !isBombardier && UltimateFromAuto)
            TryAutoBombAim(bombSpeed, bombMaxDistance, ref aim, ref detonate); // Ultimate do Bloodletter: mesma bomba, mesma mira
        LaunchBombs(transform.position, aim, bombIsPrimary, isBombardier, detonate);
    }

    // Auto Play do Bombardier (2026-12-10, usuário: "erra MUITA bomba", pior andando): mira refeita AQUI,
    // no frame do lançamento e da posição atual (o herói andou durante a animação), prevendo o monstro
    // (bomba lenta) e sem o desvio humano do Ranger — errar custa o cooldown inteiro. A bomba detona
    // no ponto previsto: passar raspando ainda pega na explosão.
    private bool TryAutoBombAim(float speed, float maxDistance, ref Vector2 aim, ref float detonate)
    {
        if (!autoScan.HasTarget) return false;
        Vector2 pos = transform.position;
        Vector2 target = AutoTargetPosition;
        Vector2 point = AutoPlayRules.TryInterceptPoint(pos, target, AutoTargetVelocity, speed, out Vector2 p) ? p : target;
        Vector2 dir = point - pos;
        if (dir.sqrMagnitude < 0.0001f) return false;
        aim = dir.normalized;
        detonate = RogueRules.AutoBombDistance(dir.magnitude, maxDistance);
        return true;
    }

    // Bombas do herói ou do clone (origem e mira de quem lança). asPrimary: leque do Bombardier;
    // senão a bomba da Ultimate do Bloodletter. bombardier decide o veneno.
    // detonateDistance > 0: a bomba do primário explode nessa distância (mira do Auto Play).
    private void LaunchBombs(Vector2 origin, Vector2 aim, bool asPrimary, bool bombardier, float detonateDistance = -1f)
    {
        if (bombPrefab == null) return;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.down;
        Sfx.Play(SoundId.RogueBombThrow); // 1x por arremesso (provisório)
        if (!asPrimary)
        {
            // Ultimate do Bloodletter (tag UltProjectile): itens Leque (+1 bomba por nível, 15°) e
            // Estilhaçada (3 bombas menores na explosão).
            float shatter = UltimateCardRules.ShatterPercent(Cards.Level(CardAbility.Ultimate, CardStat.UltimateShatter));
            float ultDamage = UltBombDamage;
            float ultRadius = bombExplosionRadius * UltBombAreaFactor;
            foreach (float offset in UltimateCardRules.FanOffsets(UltBombCount, UltimateCardRules.MageFanSpacing))
            {
                var ultBomb = SpawnBomb(origin, Quaternion.Euler(0f, 0f, offset) * aim, ultDamage, ultRadius, CardAbility.Ultimate, null, bombardier);
                if (ultBomb != null) { ultBomb.SetShatter(shatter); if (detonateDistance > 0f) ultBomb.SetDetonateDistance(detonateDistance); }
            }
            return;
        }

        // Bombardier: leque como os martelos do Paladin, sem teto (cartas de projétil).
        RogueRules.FanAngles(PrimaryBombCount, aim.y, fanAngles);
        float damage = PrimaryBombDamage;
        float radius = RogueRules.BombPrimaryRadius * PrimaryBombAreaFactor;
        var volley = new Volley(); // 1 leva por clique: boss/mini boss leva só 1 explosão cheia, as outras 25%
        foreach (float angle in fanAngles)
        {
            var bomb = SpawnBomb(origin, Quaternion.Euler(0f, 0f, angle) * aim, damage, radius, CardAbility.Primary, volley, bombardier);
            if (bomb != null && detonateDistance > 0f) bomb.SetDetonateDistance(detonateDistance);
        }
    }

    // Contas das bombas, compartilhadas com o tooltip do HUD (feedback alpha 0.3).
    // Bombardier: leque sem teto (cartas de projétil + loja: +1/nível).
    private int PrimaryBombCount => RogueRules.BombCount(Cards.Sum(CardAbility.Primary, CardStat.ProjectileCount), PermanentBonuses.RogueExplosivesLevel);
    private float PrimaryBombDamage => EffectsBaseDamage * RogueRules.BombPrimaryDamageMultiplier;
    private static float PrimaryBombAreaFactor => Cards.Get(CardAbility.Primary, CardStat.Area);
    // Bloodletter: 1 bomba + Ultimate em Leque.
    private static int UltBombCount => 1 + Mathf.RoundToInt(Cards.Sum(CardAbility.Ultimate, CardStat.ProjectileCount));
    private float UltBombDamage => UltimateBaseDamage * bombDamageMultiplier;
    private static float UltBombAreaFactor => Cards.Get(CardAbility.Ultimate, CardStat.Area);

    // Slot do HUD: no Bombardier o 0 é a bomba e o 2 o pulso; no Bloodletter, o contrário.
    public override void DescribeSkill(int slot, List<SkillStatLine> lines)
    {
        bool comma = Loc.UsesDecimalComma;
        bool pulseSlot = isBombardier ? slot == 2 : slot == 0;
        bool bombSlot = isBombardier ? slot == 0 : slot == 2;
        if (pulseSlot)
        {
            PulseNumbers(asUltimate: isBombardier, out float area, out float dps, out float duration);
            lines.Add(new SkillStatLine(UiStrings.SkillDamagePerSecond, LargeNumberFormatter.Format(RogueRules.PulseDps(dps))));
            lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(area)));
            lines.Add(new SkillStatLine(UiStrings.SkillDuration, SkillTooltipRules.Seconds(duration, comma)));
        }
        else if (bombSlot)
        {
            lines.Add(new SkillStatLine(UiStrings.SkillDamage, LargeNumberFormatter.Format(isBombardier ? PrimaryBombDamage : UltBombDamage)));
            lines.Add(new SkillStatLine(UiStrings.SkillArea, SkillTooltipRules.Percent(isBombardier ? PrimaryBombAreaFactor : UltBombAreaFactor)));
            lines.Add(new SkillStatLine(UiStrings.SkillCount, (isBombardier ? PrimaryBombCount : UltBombCount).ToString()));
        }
        base.DescribeSkill(slot, lines);
    }

    private RogueBomb SpawnBomb(Vector2 origin, Vector2 direction, float damage, float radius, CardAbility ability, Volley volley, bool bombardier)
    {
        var bombObj = Instantiate(bombPrefab, origin, Quaternion.identity, HeroController.HerosContainer);
        float size = RogueRules.BombSizeFactor(bombardier); // bomba e explosão maiores (2026-12-11)
        bombObj.transform.localScale *= size;
        radius *= size;
        var bomb = bombObj.GetComponent<RogueBomb>();
        if (bomb == null) return null;
        bomb.SourcePrefab = bombPrefab; // filhas (divisão/ricochete/estilhaço) nascem do mesmo prefab
        bomb.Launch(direction, damage, enemyLayerMask, bombSpeed, bombMaxDistance, radius,
            ability, applyPoison: !bombardier, volley);
        return bomb;
    }

    // Bloodletter: todo acerto envenena — 50% do dano do acerto por segundo, 3 s (mesma chamada
    // do veneno da vinha do Druid).
    public static void ApplyBloodletterPoison(EnemyController enemy, float hitDamage)
    {
        if (enemy == null || enemy.IsDead) return;
        float dps = RogueRules.PoisonDps(hitDamage);
        if (dps <= 0f) return;
        var status = enemy.GetComponent<StatusEffectController>();
        if (status != null) status.ApplyStatusEffect(StatusEffectType.Poison, RogueRules.PoisonSeconds, dps);
    }

    // Animation Event, no fim do clipe de lançar a bomba — a bomba já está viajando sozinha
    // (GameObject independente, mesmo padrão do GoblinSapperBomb/EnemyProjectile); o Rogue
    // recupera o controle assim que a animação de LANÇAR termina, não quando a bomba explode
    // (os dois são objetos/timelines diferentes, igual o Ranger não espera a flecha aterrissar).
    public void AnimationBombEndEvent()
    {
        isAttacking = false;
        // Bombardier: a bomba é o primário — o cooldown dele começa aqui.
        if (bombIsPrimary) isAttackResolving = false;
    }

    // ===================== SECUNDÁRIA (SHIFT) — CAMBALHOTA =====================

    protected override void UseSecondaryAbility()
    {
        // Bloqueia primário/ultimate durante a Cambalhota inteira — mesmo padrão da Coruja do
        // Druid ("isAttacking fica true a viagem inteira").
        isAttacking = true;
        isRolling = true;
        rollSafetyElapsed = 0f;
        rolledEnemiesThisActivation.Clear();

        // Movimento livre — decisão explícita do usuário (Sprint 22): a Cambalhota segue a
        // mira de verdade, não trava numa das 4 diagonais/cardeais. RawAimDirection já reflete
        // a releitura forçada que TryUseSecondaryAbility() (base) faz antes de chamar este
        // método.
        rollDirection = RawAimDirection;

        // Sem colisão física com monstro durante a Cambalhota inteira (não só imune a dano) —
        // mesmo padrão da Coruja do Druid: IgnoreLayerCollision em vez de desligar o collider
        // inteiro, pra não perder colisão com escada/parede (outra layer). Religado só no fim
        // de verdade, em EndRoll().
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), true);

        // Pose do Animator, sim, trava numa das 4 diagonais — é tudo que a arte tem (correção
        // Sprint 22, ver comentário no topo da classe). Par próprio (RollAimX/Y), congelado só
        // nesse instante, mesmo critério do TeleportAimX/Y do Mage — não influencia
        // rollDirection acima.
        if (animator != null)
        {
            Vector2 pose = DirectionUtility.SnapTo4Diagonals(rollDirection);
            animator.SetFloat("RollAimX", pose.x);
            animator.SetFloat("RollAimY", pose.y);
        }

        Sfx.Play(SoundId.RogueRoll); // sistema de som (provisório)
        HeroActionFx.Cloud(transform.position); // polimento: poeira na saída da Cambalhota
        AnimatorTrigger("RollTrigger");
    }

    private void UpdateRoll()
    {
        // Só desloca de verdade quando o Animator já confirmou o estado "Roll" — nunca no
        // frame em que só a intenção foi marcada (mesmo critério do "Walk" na base e do
        // "Walk_Bomb" do Goblin Sapper).
        bool canRoll = AnimatorStateCheck.IsInState(animator, "Roll");
        if (canRoll)
        {
            // rb.linearVelocity (não Translate, Sprint P3) — base.Update() já zerou a
            // velocidade neste mesmo frame (não está em "Walk"); aqui sobrescreve com a
            // velocidade do roll, agora bloqueada de verdade por Collider2D sólido (ex.:
            // props) em vez de atravessar.
            // Carta "velocidade da Cambalhota" (AnimSpeed do Shift): rola mais rápido no mesmo
            // clipe, ou seja, mais longe — o estado Roll do Animator não usa ActionSpeedMultiplier.
            float speed = rollSpeed * AbilityAnimSpeedFactor(CardAbility.Shift);
            if (rb != null) rb.linearVelocity = rollDirection * speed;
            else transform.Translate(rollDirection * speed * Time.deltaTime);

            // Empurra (sem dano) cada monstro no caminho 1x só por ativação; sem o HashSet, um
            // monstro parado no trajeto levaria um knockback por frame.
            var hits = Physics2D.OverlapCircleAll(transform.position, rollHitRadius, enemyLayerMask);
            foreach (var hit in hits)
            {
                var enemy = hit.GetComponent<EnemyController>();
                if (enemy == null || rolledEnemiesThisActivation.Contains(enemy)) continue;
                rolledEnemiesThisActivation.Add(enemy);
                enemy.ApplyKnockback(rollDirection, rollKnockbackForce);
            }
        }

        // Rede de segurança — se AnimationRollEndEvent nunca chegar, força o fim depois desse
        // tempo (mesmo padrão de maxDieDuration/owlDuration/elkFormMaxDuration).
        rollSafetyElapsed += Time.deltaTime;
        if (rollSafetyElapsed >= rollMaxSafetyDuration)
        {
            Debug.LogWarning("[Rogue] AnimationRollEndEvent nunca chegou — forçando fim (verifique o Animator Controller).");
            EndRoll();
        }
    }

    // Animation Event, no último frame do clipe "Roll" — fonte de verdade do fim da Cambalhota.
    // rollMaxSafetyDuration acima só existe pro caso desse evento faltar.
    public void AnimationRollEndEvent()
    {
        EndRoll();
    }

    private void EndRoll()
    {
        if (!isRolling) return; // evita chamar 2x (evento real + timeout de segurança)
        isRolling = false;
        isAttacking = false;
        isUsingSecondaryAbility = false; // arma o cooldown no próximo Update() da base
        Physics2D.IgnoreLayerCollision(gameObject.layer, LayerMask.NameToLayer("Enemy"), false);
    }

    // IsDamageImmune vale desde o instante em que isRolling vira true (UseSecondaryAbility),
    // não só a partir de algum Animation Event — a Cambalhota é imune a dano a viagem
    // inteira, por isso TakeDamage() nem chega a tirar vida do Rogue enquanto ela dura (ver
    // HeroController.TakeDamage: "if (IsDamageImmune) return;" acontece ANTES de qualquer
    // outra coisa). Isso também é por que a morte "durante a Cambalhota" não acontece pela
    // via normal de dano hoje — só é alcançável por uma fonte futura que ignore essa trava.
    protected override bool IsDamageImmune => isRolling;

    // Mesmo precedente do Alce do Druid (isElkForm) — sem isso, morrer no meio da Cambalhota
    // deixaria isRolling travado em true pra sempre. Chama EndRoll() (não só "isRolling =
    // false" direto) porque o estado da Cambalhota não é só a flag: IgnoreLayerCollision
    // ficou ligado lá em UseSecondaryAbility() e só EndRoll() desliga de volta — sem isso, o
    // Rogue morreria sem colisão física com monstro nenhum e continuaria assim pra sempre
    // depois do respawn (a flag reseta, a layer collision não). O Animator não precisa de
    // ajuda aqui: DieTrigger já é uma transição Any State (sem Exit Time) no Rogue.controller,
    // então interrompe o clipe "Roll" na hora, de qualquer estado, sem configuração extra.
    protected override void OnHeroDeath()
    {
        EndRoll();

        // Sem isso, morrer com o pulso ativo deixava o filho RoguePulseArea tocando dano por
        // segundo pra sempre (órfão, sem ninguém pra chamar Deactivate() depois) — mesmo
        // critério de limpeza do EndRoll acima.
        if (isPulseActive)
        {
            isPulseActive = false;
            if (pulseArea != null) pulseArea.Deactivate();
        }
        attackEndPending = false; // sem isso, o respawn (isAttacking volta a false) dispararia um AttackEndTrigger póstumo
    }

    // Passiva (GDD Seção 17.5) — "4× mais Energia de Ultimate por kill". Só o Bloodletter; o
    // Bombardier só troca os botões (pedido do usuário).
    protected override float UltimateEnergyMultiplier => RogueRules.EnergyMultiplier(isBombardier);

    // ---------- Auto Play e clone (2026-12-10) ----------
    // Bombardier: bomba no primário (alcance da bomba), pulso grande na Ultimate (sai com monstro no
    // raio dele). Bloodletter: pulso no primário (monstro no raio do pulso), bomba na Ultimate (regra padrão).
    // Bombardier mira onde tem mais monstros juntos (raio da explosão), dentro do alcance da bomba.
    // Bloodletter: o pulso não mira, então o alvo seguido serve à bomba da Ultimate (raio e alcance dela).
    protected override int AutoPlayPickTargetIndex(IReadOnlyList<Vector2> positions)
    {
        if (isBombardier)
        {
            float radius = RogueRules.BombPrimaryRadius * Cards.Get(CardAbility.Primary, CardStat.Area) * ProjectileCards.SizeFactor
                * RogueRules.BombSizeFactor(true);
            return AutoPlayRules.BestClusterIndex(positions, transform.position, AutoPlayRules.CapRange(AutoPlayPrimaryRange), radius);
        }
        float ultRadius = bombExplosionRadius * Cards.Get(CardAbility.Ultimate, CardStat.Area) * RogueRules.BombSizeFactor(false);
        return AutoPlayRules.BestClusterIndex(positions, transform.position, AutoPlayRules.CapRange(bombMaxDistance), ultRadius);
    }

    // Pose da Ultimate do Bloodletter já mira no grupo com antecipação (a bomba recalcula no lançamento).
    protected override Vector2 AutoPlayUltimateAim()
    {
        if (isBombardier || !autoScan.HasTarget) return base.AutoPlayUltimateAim();
        Vector2 pos = transform.position;
        return (AutoPlayRules.TryInterceptPoint(pos, AutoTargetPosition, AutoTargetVelocity, bombSpeed, out Vector2 p) ? p : AutoTargetPosition) - pos;
    }

    // Pose do lançamento já mira com antecipação (a bomba recalcula no frame do lançamento).
    protected override Vector2 AutoPlayAimPoint()
    {
        if (!isBombardier) return base.AutoPlayAimPoint();
        Vector2 pos = transform.position;
        return AutoPlayRules.TryInterceptPoint(pos, AutoTargetPosition, AutoTargetVelocity, bombSpeed * ProjectileCards.SpeedFactor, out Vector2 p)
            ? p : AutoTargetPosition;
    }
    protected override float AutoPlayPrimaryRange => isBombardier
        ? bombMaxDistance * ProjectileCards.SpeedFactor
        : PulseWorldRadius(false, transform.localScale.x);
    protected override bool AutoPlayWantsUltimate() => isBombardier
        ? autoScan.HasTarget && AutoPlayRules.InRange(autoScan.NearestSqr, PulseWorldRadius(true, transform.localScale.x))
        : base.AutoPlayWantsUltimate();

    // Clone: nasce com a especialização do herói (CloneSource.Feral = "nasceu Bombardier", mesmo campo
    // da forma do Druid — ver CompanionSummoner) e solta o golpe dela a partir de onde está.
    public void CloneAttack(CloneSource s, PetController clone, EnemyController target)
    {
        if (s.Feral) LaunchBombs(clone.transform.position, CloneAim(clone, target), asPrimary: true, bombardier: true);
        else ClonePulse(clone, asUltimate: false, bombardier: false);
    }

    public void CloneUltimate(CloneSource s, PetController clone, EnemyController target)
    {
        if (s.Feral) ClonePulse(clone, asUltimate: true, bombardier: true);
        else LaunchBombs(clone.transform.position, CloneAim(clone, target), asPrimary: false, bombardier: false);
    }

    public bool CloneShift(CloneSource s, PetController clone) => false; // a Cambalhota não é ofensiva

    public override float ClonePrimaryRange(CloneSource s, float cloneScale) => AutoPlayRules.CapRange(s.Feral
        ? bombMaxDistance * ProjectileCards.SpeedFactor
        : PulseWorldRadius(false, cloneScale));

    private static Vector2 CloneAim(PetController clone, EnemyController target) => target != null
        ? ((Vector2)(target.transform.position - clone.transform.position)).normalized
        : clone.Facing;

    // Pulso do clone: cópia da área do herói presa no clone, pelo tempo do pulso (some junto com ele).
    private void ClonePulse(PetController clone, bool asUltimate, bool bombardier)
    {
        if (pulseArea == null) return;
        PulseNumbers(asUltimate, out float area, out float damage, out float duration);
        var obj = Instantiate(pulseArea.gameObject, clone.transform);
        obj.transform.localPosition = pulseArea.transform.localPosition;
        obj.transform.localScale = Vector3.one * (pulseSizeMultiplier * area);
        var copy = obj.GetComponent<RoguePulseArea>();
        copy.Source = CloneSource.Current; // acerto (e abate) é do clone
        copy.Activate(RogueRules.PulseDps(damage), RogueRules.PulseTickInterval, asUltimate ? CardAbility.Ultimate : CardAbility.Primary,
            applyPoison: !bombardier, poisonHitDamage: damage);
        Destroy(obj, duration);
    }

    protected override void ApplySpecialization(SpecializationDefinition spec)
    {
        if (spec != null) isBombardier = RogueRules.BombardierFor(spec.id) ?? isBombardier;
        // Bombardier: a bomba (ícone da Ult) vai pro primário e o pulso (ícone do ataque) pra
        // Ultimate. null = volta pro ícone de fábrica (troca de spec entre runs).
        GameEvents.ActionIconOverrideChanged(0, isBombardier ? ultimateIcon : null);
        GameEvents.ActionIconOverrideChanged(2, isBombardier ? attackIcon : null);
    }
}
