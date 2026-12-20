using System.Collections.Generic;
using UnityEngine;

public abstract partial class HeroController : MonoBehaviour, IDamageable
{
    // Mesmo problema/mesma solução de EnemyController.CollectDistinct, só que pro lado do
    // herói: desde que o herói ganhou um 2º Collider2D (ProjectileHitbox, trigger, além do
    // CapsuleCollider2D físico — achado real, 2026-10-25: Physics2D.OverlapCircle sem filtro
    // agora acha o MESMO herói 2x, um por collider, e todo script que fazia
    // "for each resultado tagged Player -> TakeDamage" dentro do loop estava dando dano
    // duplo). Só existe 1 Player no jogo, então não precisa de lista — devolve o primeiro
    // HeroController achado (ou null) e quem chamou já sabe que é seguro aplicar dano/efeito
    // só 1 vez. Todo ataque em área de monstro/boss deve passar os resultados crus por aqui
    // ANTES de aplicar dano, em vez de reimplementar esse dedup a cada script novo.
    public static HeroController CollectDistinctPlayer(Collider2D[] results, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (!results[i].CompareTag("Player")) continue;
            var hero = results[i].GetComponent<HeroController>();
            if (hero != null) return hero;
        }
        return null;
    }

    // Só existe 1 Player no jogo (mesmo critério de CollectDistinctPlayer acima) — Instance
    // existe só pra sistemas estáticos (ChestRewardSystem, VendorCart) acharem o herói atual
    // sem precisar de FindObjectOfType nem de referência arrastada manualmente.
    public static HeroController Instance { get; private set; }

    // World Perks (GDD Deadline 8.1, Seção 8) — todos escritos de uma vez só por
    // WorldPerkEffects.Recompute(), nunca lidos de PerkState diretamente daqui (mesmo critério
    // de LootMultiplier/PickupRadius já existentes). Default sempre neutro (1/0/false) — sem
    // Perk nenhum comprado, nada muda pra nenhum herói.
    public static float PickupRadiusMultiplier = 1f;
    public static float MoveSpeedMultiplier = 1f;
    public static float MaxHealthMultiplier = 1f;
    public static float DamageReductionPercent = 0f;
    public static float HpRegenPercentPerSecond = 0f;
    public static bool SegundaChanceUnlocked = false;

    // Perk Central "Despertar do Poder" (5g, rank único) — escrito por WorldPerkEffects.Recompute()
    // junto dos outros multiplicadores estáticos, mesmo critério. Multiplica POR CIMA de
    // MaxHealthMultiplier/PrimaryDamageMultiplier/UltimateDamageMultiplier, nunca substitui (os
    // efeitos se acumulam) — composto em EffectiveMaxHealth aqui, e em cada fórmula de dano de
    // cada herói (ver Barbarian.AnimationAttackHitEvent/AnimationUltimateLandEvent).
    public static float CentralDamageMultiplier = 1f;
    public static float CentralHealthMultiplier = 1f;

    // Central é POR HERÓI (cada um tem seu próprio .asset/perkId — ex.: Barbarian usa
    // "central_despertar_do_poder", Ranger usa "central_awakening_ranger") — mas o cálculo
    // (WorldPerkEffects.Recompute()) é um agregador ÚNICO, compartilhado por todos. Sem este
    // hook, esse agregador só sabia ler o ID do Barbarian (hardcoded), então trocar de herói
    // nunca recomputava o Central de verdade. Default null = herói ainda sem Central ligado
    // (seguro: WorldPerkEffects trata null como "sem perk nenhum comprado").
    public virtual string CentralPerkId => null;

    // Infra pros 90 perks bespoke (Esquerda/Direita/Cima) do Barbarian (e futuros heróis) —
    // construída agora, com default neutro, SEM nenhum perk escrevendo nela ainda (isso é
    // conteúdo, próxima fase). Chance de crítico é por ÁRVORE (Esquerda ≠ Cima), nunca um campo
    // só — senão um perk de uma árvore vazaria pra outra (mesma regra de
    // Primary/Ultimate/ShiftDamageMultiplier acima).
    public static float PrimaryCritChance = 0f;
    public static float UltimateCritChance = 0f;

    // Dano x2 em crítico (GDD: "dano x2"), nunca outro valor — centralizado aqui pra não
    // duplicar o literal em cada herói que rolar crítico.
    public static float RollCritMultiplier(float critChance) => Random.value < critChance ? 2f : 1f;

    public HeroStats stats = new HeroStats();
    protected PlayerControls controls;
    protected Animator animator; // pode não existir em prefabs placeholder — sempre checar com "!= null", nunca "?." (mesma regra do EnemyController)
    private SpriteRenderer spriteRenderer;
    private Color spriteOriginalColor;
    private float damageFlashTimer;
    private const float DamageFlashDuration = 0.08f;
    private Vector2 moveInput;
    private bool isDead;

    // "Status_Gold" (GDD Deadline 8.1, Seção 8) — GameObject com Animator em loop já existente
    // em todo prefab de herói, achado por nome (igual ChestPopupUI faz com "Chest_Popup" —
    // busca recursiva em vez de transform.Find direto, pra não depender de profundidade exata
    // na hierarquia). Ativo enquanto goldStatusTimer > 0 (baú deu gold, decisão do usuário:
    // "só quando vier só gold", nunca no caminho popup) OU vendorGoldStatusActive (Vendor:
    // ativo o tempo inteiro que os itens ainda estão voando pro carrinho — ver VendorCart).
    private GameObject statusGoldIndicator;
    private float goldStatusTimer;
    private bool vendorGoldStatusActive;

    // Segunda Chance (World Perk, Seção 8, item 30) — 1x por dia, reseta em OnDayStart (mesmo
    // gatilho que WorldBossSpawnManager/WorldChestSpawnManager já usam pra "virou dia novo").
    private bool segundaChanceUsedToday;

    // Hook genérico (mesmo critério de RespawnHealthPercent/CentralPerkId — default false, só o
    // herói que precisar sobrescreve) pra perks de "ignora 1 morte" EXCLUSIVOS de 1 herói (ex.:
    // Renascimento do Mage, redesenhado 2026-11-13 pedido do usuário pra funcionar IGUAL ao
    // Segunda Chance de Mundo, só que com flag própria). Flag separada de segundaChanceUsedToday
    // de propósito — pedido explícito do usuário: "se ele tiver os 2 perks, ele aguenta morrer
    // 2x", então as 2 fontes nunca podem compartilhar o mesmo "já usado hoje".
    protected virtual bool HasExclusiveSecondChance => false;
    private bool exclusiveSecondChanceUsedToday;

    // Escudo genérico (Direita #24 do Barbarian, "Último Fôlego" — reaproveitável por qualquer
    // herói futuro com perk parecido) — absorve dano ANTES do HP, até esvaziar. AddShield() usa
    // Mathf.Max (não soma) — mesmo critério de ShowGoldStatusFor: reativar o mesmo perk não
    // deve "empilhar" escudo, só garantir o valor configurado.
    private float shieldAmount;
    public float ShieldAmount => shieldAmount;
    private string shieldSource; // resumo da run: quem deu o escudo (absorvido = evitado dessa fonte)
    public void AddShield(float amount)
    {
        shieldAmount = Mathf.Max(shieldAmount, amount);
        shieldSource = StatSource.Current ?? StatSource.Perk;
    }

    // Catálogo de cartas — escudo temporário (Unbroken, Warrior's Feast): some quando o tempo acaba.
    private float shieldRemaining = float.PositiveInfinity;
    public void AddShield(float amount, float duration, string source = null)
    {
        if (amount <= 0f) return;
        shieldSource = source ?? StatSource.Current ?? StatSource.Other;
        if (shieldAmount <= 0f) Sfx.Play(SoundId.ShieldGain); // sistema de som
        shieldAmount = Mathf.Max(shieldAmount, amount);
        shieldRemaining = duration;
    }

    // Escudo das cartas visível (pedido do usuário 2026-12-01): o escudo do Paladin (ShieldBase atrás + ShieldDome na
    // frente, RunSettings.vfxCardShield) vira filho do herói enquanto shieldAmount > 0 — DomeStart ao ganhar, DomeEnd
    // ao acabar/quebrar (os controllers seguem pra DomeCycle/None sozinhos). Filho do herói: cartas de tamanho
    // (escala do transform) já aumentam junto; formas maiores (Alce do Druid) somam CardShieldVisualScale.
    private GameObject cardShieldVisual;
    private Animator[] cardShieldAnimators;
    private bool cardShieldShown;
    protected virtual float CardShieldVisualScale => 1f;
    public bool CardShieldVisible => cardShieldShown;

    private void UpdateCardShieldVisual()
    {
        bool want = shieldAmount > 0f;
        if (want && cardShieldVisual == null && !CreateCardShieldVisual()) return;
        if (cardShieldVisual == null) return;
        float scale = CardShieldVisualScale;
        if (cardShieldVisual.transform.localScale.x != scale) cardShieldVisual.transform.localScale = Vector3.one * scale;
        if (want == cardShieldShown) return;
        cardShieldShown = want;
        string state = want ? "DomeStart" : "DomeEnd"; // mesmos nomes nos 2 controllers
        for (int i = 0; i < cardShieldAnimators.Length; i++)
            if (cardShieldAnimators[i] != null) cardShieldAnimators[i].Play(state, 0, 0f);
    }

    private bool CreateCardShieldVisual()
    {
        var prefab = RunSettings.Current != null ? RunSettings.Current.vfxCardShield : null;
        if (prefab == null) return false;
        cardShieldVisual = Instantiate(prefab, transform, false);
        cardShieldVisual.transform.localPosition = Vector3.zero;
        cardShieldAnimators = cardShieldVisual.GetComponentsInChildren<Animator>(true);
        // Na frente/atrás do sprite do herói, seja qual for a ordem dele.
        int heroOrder = spriteRenderer != null ? spriteRenderer.sortingOrder : 0;
        foreach (var sr in cardShieldVisual.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (spriteRenderer != null) sr.sortingLayerID = spriteRenderer.sortingLayerID;
            sr.sortingOrder = sr.gameObject.name == "ShieldBase" ? heroOrder - 1 : heroOrder + 1;
        }
        return true;
    }

    // Pausa (pedido do usuário 2026-12-01): a pausa do jogo é só uma flag (GameplayGate; Time.timeScale fica 1), então
    // os Animators continuavam tocando — o ataque do Mage terminava DURANTE a pausa sem dar dano (o dano é lógica
    // pausada) e o herói voltava com a habilidade em recarga. Agora todo Animator do herói e dos filhos dele (corpo,
    // chama do Mage, escudo...) congela com speed 0 enquanto pausado e volta à velocidade de antes ao despausar —
    // a animação retoma do mesmo quadro e os eventos de dano chegam depois. LateUpdate: nenhum herói sobrescreve
    // (o Update do Mage sai antes do base.Update na pausa).
    private Animator[] pausedAnimators;
    private float[] pausedAnimatorSpeeds;

    private void LateUpdate() => SyncPauseFreeze(!GameplayGate.IsActive);

    private void SyncPauseFreeze(bool paused)
    {
        if (paused == (pausedAnimators != null)) return;
        if (paused)
        {
            pausedAnimators = GetComponentsInChildren<Animator>(true);
            pausedAnimatorSpeeds = new float[pausedAnimators.Length];
            for (int i = 0; i < pausedAnimators.Length; i++)
            {
                pausedAnimatorSpeeds[i] = pausedAnimators[i].speed;
                pausedAnimators[i].speed = 0f;
            }
            return;
        }
        for (int i = 0; i < pausedAnimators.Length; i++)
            if (pausedAnimators[i] != null) pausedAnimators[i].speed = pausedAnimatorSpeeds[i];
        pausedAnimators = null;
        pausedAnimatorSpeeds = null;
    }

    // Catálogo de cartas — cura vinda de carta (Crimson Pact, Reaper's Feast, Warrior's Feast...). Cura de verdade (> 0)
    // toca o Heal dos status 1 vez no herói (pedido do usuário 2026-11-30: a oração do Cleric parecia curar várias vezes).
    // Dreadwood em diante (2026-12-05): cura das cartas e da Meat pela metade — arredonda pra cima ANTES e só
    // depois divide, então sai em meio ponto (0,5 / 2,5), que o texto flutuante mostra (pedido do usuário).
    public void HealFromCard(float amount)
    {
        if (amount <= 0f) return;
        CardVfx.HealSpark(this, Heal(HealRules.Whole(amount) * MapRun.Modifiers.healMultiplier, roundWhole: false));
    }

    // Meat do chão (2026-12-05): mesma cura com o brilho de Heal das cartas.
    public void HealFromPickup(float amount)
    {
        using var statSource = StatSource.Push(StatSource.Pickup); // resumo da run
        HealFromCard(amount);
    }

    // Catálogo de cartas — tira tempo da recarga do Shift (Relentless Casting).
    public void ReduceShiftCooldown(float seconds) => secondaryAbilityCooldown?.ReduceTimeRemaining(seconds);

    // stats.maxHealth é o valor BASE do herói (o Druid multiplica na forma Alce) — o bônus
    // de World Perk (Vigor/Fortitude/Pulso Vital/Vitalidade Suprema) é um multiplicador lido
    // em cima, igual PickupRadiusMultiplier/MoveSpeedMultiplier. Todo clamp/UI de vida usa ISTO,
    // nunca stats.maxHealth direto (ver TakeDamage/Heal/Start).
    // Etapas 1+2 — bônus das cartas da run (HeroCards), lidos na hora do uso por cada herói. Static
    // pelo mesmo motivo dos outros multiplicadores daqui (1 herói jogável por vez); zera na run nova.
    public static readonly CardBonuses Cards = new CardBonuses();

    // Chamado pelo HeroCards depois de uma carta: a vida máxima pode ter mudado (carta de vida) — a
    // vida atual sobe na mesma proporção (não cura tudo); o raio de coleta é recalculado.
    public void OnCardBonusesChanged(float oldEffectiveMaxHealth)
    {
        float newMax = EffectiveMaxHealth;
        if (oldEffectiveMaxHealth > 0f && !Mathf.Approximately(newMax, oldEffectiveMaxHealth))
            stats.health = Mathf.Min(newMax, stats.health * newMax / oldEffectiveMaxHealth);
        GameEvents.HealthChanged(stats.health, newMax);
        SetSecondaryCooldownMultiplier(1f); // heróis que não reaplicam o próprio multiplicador pegam o da carta
        SetPrimaryCooldownMultiplier(primaryCooldownPerkMultiplier); // carta de recarga do primário
        OnCardsChanged();
    }

    // Etapa 4 — heróis com coisas já em campo que dependem de carta (ex.: pet do Mage) reaplicam aqui.
    protected virtual void OnCardsChanged() { }

    public float EffectiveMaxHealth => stats.maxHealth * MaxHealthMultiplier * CentralHealthMultiplier * Cards.Get(CardAbility.None, CardStat.MaxHealth)
        * (1f + GetConditionalMaxHealthBonusPercent() / 100f) * TitanTributeFactor;

    // Resumo final da run: de onde veio cada ponto da vida máxima. Base + a parte de cada fator (regra do log,
    // RunStatsRules.SplitMultiplicative); o fator das cartas aditivas (1 + soma) é dividido entre elas na
    // proporção do que cada uma deu. As partes somam EffectiveMaxHealth.
    public void DescribeMaxHealth(List<(string src, float amount)> into)
    {
        into.Clear();
        into.Add((StatSource.Base, stats.maxHealth));
        var sources = new List<string>();
        var factors = new List<float>();
        sources.Add(StatSource.Perk); factors.Add(MaxHealthMultiplier * CentralHealthMultiplier);
        // Balanceamento ×10: toda carta de vida multiplica (HealthFactors = 1 fator por carta, inclusive a vida dos itens).
        foreach (var (cardId, factor) in Cards.HealthFactors) { sources.Add(StatSource.Card(cardId)); factors.Add(factor); }
        sources.Add(StatSource.Shop("maxhealth")); factors.Add(PermanentBonuses.MaxHealthFactor);
        sources.Add(StatSource.Skill(1)); factors.Add(1f + GetConditionalMaxHealthBonusPercent() / 100f);
        sources.Add(CardSources.For(CardStat.TitansTribute)); factors.Add(TitanTributeFactor);
        var parts = RunStatsRules.SplitMultiplicative(stats.maxHealth, factors);
        for (int i = 0; i < parts.Length; i++)
        {
            if (Mathf.Abs(parts[i]) < 0.0001f) continue;
            into.Add((sources[i], parts[i]));
        }
    }

    // Catálogo de cartas — Titan's Tribute: +1% a cada 25 abates (até +50%), sobre a vida máxima ATUAL.
    public static float TitanTributeFactor
    {
        get
        {
            if (Cards.Sum(CardAbility.None, CardStat.TitansTribute) <= 0f) return 1f;
            var t = RunSettings.Current;
            return 1f + Mathf.Min(CardRunState.Kills / Mathf.Max(1, t.titanKillsPerStep) * t.titanPerStep, t.titanCap);
        }
    }

    // Hook pra bônus de HP máximo CONDICIONAL (ex.: Direita #27 do Barbarian, "Vontade
    // Inquebrável" — HP máximo temporário enquanto o Shift estiver ativo). Default 0 — sem
    // efeito em nenhum herói que não sobrescrever isso. Cada herói decide a própria condição
    // (isUsingSecondaryAbility, etc.); aqui só o ponto de leitura central.
    protected virtual float GetConditionalMaxHealthBonusPercent() => 0f;

    // Hook pra redução de dano CONDICIONAL (ex.: Direita #21 do Barbarian, "Fúria Protetora" —
    // dano recebido -% enquanto o Shift estiver ativo). Default 0 — nunca interfere com
    // DamageReductionPercent (World Perks, incondicional), os dois se acumulam.
    protected virtual float GetConditionalDamageReductionPercent() => 0f;
    public float CurrentMoveSpeed => EffectiveMoveSpeed; // pet acompanha o herói (PetTargetRules.Speed)
    private float EffectiveMoveSpeed => stats.moveSpeed * MoveSpeedMultiplier * Cards.Get(CardAbility.None, CardStat.MoveSpeed) * CardSpeedFactor * HeroMoveSpeedFactor;
    // Bônus de velocidade do próprio herói enquanto uma ação dele dura (Coruja do Druid). Padrão 1.
    protected virtual float HeroMoveSpeedFactor => 1f;
    // Velocidade natural do herói, sem o que uma habilidade muda direto em stats.moveSpeed (Shift do Barbarian, alce
    // do Druid). O chip de Velocidade do HUD divide por isto para o bônus do Shift aparecer (UI fase 4, 2026-12-18).
    public virtual float BaseMoveSpeed => stats.moveSpeed;
    // Quanto a habilidade do herói acelera AGORA (1 = nada): Shift do Barbarian, alce do Druid, Coruja.
    public float HeroAbilitySpeedFactor => (BaseMoveSpeed > 0f ? stats.moveSpeed / BaseMoveSpeed : 1f) * HeroMoveSpeedFactor;
    // Ações em que o herói anda mesmo fora do estado "Walk" (transformação da Coruja). Padrão: nenhuma.
    protected virtual bool MovesDuringCurrentAction => false;
    // Golpe sofrido só pisca (sem a animação de dano), como durante um ataque — formas com arte própria (Coruja).
    protected virtual bool HitOnlyFlashes => false;

    // Catálogo de cartas — buffs temporários de velocidade (Golden Momentum, Adrenaline Rush, Critical
    // Fever, Blood Frenzy). Somam entre si.
    public static float CardSpeedFactor
    {
        get
        {
            var t = RunSettings.Current;
            float f = 1f;
            if (CardRunState.SpeedBuffRemaining > 0f) f += t.goldenMomentumBonus;
            if (CardRunState.AdrenalineRemaining > 0f) f += t.adrenalineBonus;
            if (Cards.Sum(CardAbility.None, CardStat.CriticalFever) > 0f) f += CardRunState.FeverStacks * t.feverPerStack;
            if (CardRunState.BloodFrenzyRemaining > 0f) f += t.bloodFrenzyBonus;
            return f;
        }
    }

    // Catálogo de cartas — tamanho do herói: Colossus Heart (+% por nível) × Titan's Tribute.
    private const float RevivalHealthPercent = 0.5f; // 🔢 loja permanente — vida ao ressuscitar
    public static float CardSizeFactor => (1f + Cards.Sum(CardAbility.None, CardStat.HeroSize)) * TitanTributeFactor * (ShopSizeApplies ? PermanentBonuses.SizeFactor : 1f) * CardRunState.AvatarScale; // + loja permanente (Size, só no Barbarian)
    // Loja Size/"Força Bárbara" (2026-12-18): nas Lâminas Despertas vira acerto da espada, não tamanho. Cada herói volta a true.
    public static bool ShopSizeApplies = true;
    // Colossus Heart nos ataques que NÃO são filhos do herói (projéteis, Ground Crack, explosões). Os filhos
    // (chama do Mage, golpe do Barbarian) já crescem com o transform do herói — não multiplicar de novo.
    public static float CardAttackSizeFactor => (1f + Cards.Sum(CardAbility.None, CardStat.HeroSize)) * CardRunState.AvatarScale; // + Avatar

    // Escala "própria" do herói antes das cartas (o Barbarian tem a dele, dos perks).
    public virtual float BaseScale => 1f;

    // Polimento: nuvem na arrancada + fantasmas enquanto true (HeroActionFx). Barbarian = Shift; Druid = Rugido.
    public virtual bool ShiftFxActive => false;

    public bool IsMovingInput => moveInput.sqrMagnitude > 0.0001f;

    // Catálogo de cartas — dano direto recebido (Thornwake, Scars, Adrenaline) e uso do Shift (Wellspring, Spirit Link).
    public static event System.Action<HeroController, float> OnHeroDirectDamaged;
    public static event System.Action<HeroController> OnShiftUsed;

    // Efeitos Nocivos de dano-ao-longo-do-tempo (GDD Seção 33) — componente compartilhado
    // com EnemyController (ver StatusEffectController.cs). Trapped continua à parte, é
    // incapacitação via SetTrapped(), não dano ao longo do tempo.
    private StatusEffectController statusEffectController;

    // Cooldown do ataque primário, compartilhado por todo herói — GDD: attackSpeed é
    // "ataques por segundo", então o cooldown em si é o inverso (attackSpeed=2 -> ataca a
    // cada 0.5s). Sem isso, segurar o botão vira uma metralhadora: nenhum Melee sobrevive
    // tempo suficiente pra chegar perto, principalmente com knockback aplicado a cada hit.
    private AttackCooldown attackCooldown;
    private bool attackHeld;
    // Clique que começou em cima da UI (UiClickGuard) — vale até soltar o botão. A checagem acontece no
    // Update (não no callback do Input System, onde IsPointerOverGameObject não é confiável).
    private bool attackPressCheckPending, attackPressedWithPointer, attackPressedOnUi;

    // Mage (Chama Eterna, perk) — precisa saber se o jogador ainda está segurando o botão de
    // ataque pra decidir se recasta na hora ou deixa a ação terminar de vez.
    // Auto Play ligado conta como botão segurado, mas só com monstro no alcance (HeroController.AutoPlay.cs).
    protected bool IsAttackHeld => AutoPlayRules.WantsPrimary(attackHeld && !attackPressedOnUi, AutoAttackOn && !autoAbilityPending, AutoEnemyInPrimaryRange);

    private void UpdateAttackPressOverUi()
    {
        if (!attackPressCheckPending) return;
        attackPressCheckPending = false;
        attackPressedOnUi = UiClickGuard.BlocksGameplay(attackPressedWithPointer, attackPressedWithPointer && PointerOverVisibleUi());
    }

    // Não usa EventSystem.IsPointerOverGameObject(): ele conta qualquer Graphic com Raycast Target, inclusive
    // painel transparente do tamanho da tela — aí todo clique virava "na UI" e o herói nunca atacava.
    private static readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> uiHits =
        new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>(16);

    private static bool PointerOverVisibleUi()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        var pointer = UnityEngine.InputSystem.Pointer.current;
        if (es == null || pointer == null) return false;
        var data = new UnityEngine.EventSystems.PointerEventData(es) { position = pointer.position.ReadValue() };
        uiHits.Clear();
        es.RaycastAll(data, uiHits);
        for (int i = 0; i < uiHits.Count; i++)
        {
            if (!(uiHits[i].module is UnityEngine.UI.GraphicRaycaster)) continue; // só UI, nunca o mundo
            var go = uiHits[i].gameObject;
            var selectable = go.GetComponentInParent<UnityEngine.UI.Selectable>();
            bool interactive = selectable != null && selectable.IsInteractable();
            var graphic = go.GetComponent<UnityEngine.UI.Graphic>();
            float alpha = graphic != null ? graphic.color.a * graphic.canvasRenderer.GetInheritedAlpha() : 0f;
            if (UiClickGuard.CountsAsUi(interactive, alpha)) return true;
        }
        return false;
    }

    // Rede de segurança — se o Animation Event de fim do "die" nunca disparar (clipe sem o
    // evento configurado), força o respawn depois desse tempo em vez de travar o herói pra
    // sempre "morto" (mesmo padrão do EnemyController — maxDieDuration/dieElapsed).
    public float maxDieDuration = 3f;
    private float dieElapsed;
    private bool dieHandled; // evita chamar AnimationDieEndEvent() duas vezes (evento + timeout de segurança)

    // Heróis com ataque real via Animation Event (ex.: Barbarian) marcam isso true/false ao
    // redor da própria janela de ataque — receber dano != interromper uma ação (mesma regra
    // do Bestiário, Seção 22/12): comprometido com o golpe, o dano vira só um flash leve em
    // vez de trocar de estado no Animator (não existe transição Attack -> Damage).
    protected bool isAttacking;

    // Rework 2026-10-30 (Seção 53 do GDD, pendência "Início do cooldown de habilidade") —
    // dedicado só ao Ataque Primário, nunca reaproveitado por Ultimate/Shift (ao contrário de
    // isAttacking, que é um "ocupado" compartilhado por qualquer ação do herói). Fica true do
    // clique até o fim de verdade da animação de ataque primário (o hero decide onde, chamando
    // isAttackResolving = false no próprio Animation Event de fim — ver cada HeroXxx.cs), e só
    // nesse instante o cooldown real começa a contar (ver Update()), mesmo critério que o
    // isUsingSecondaryAbility já usava pro Shift. Herói com fase "during" que libera isAttacking
    // no meio (ex.: Rogue) mantém isAttackResolving true até o fim de VERDADE, não até o meio.
    protected bool isAttackResolving;
    // A ação em andamento (isAttacking) é o primário? O Shift só corta o primário (AttackWalkSwap.ShiftAllowed).
    private bool actionIsPrimary;
    private bool wasAttackResolving; // detecta a transição true -> false no Update(), ver comentário lá

    // D9.1 (Atacar andando, Seção 1.1 da Deadline 9) — o herói anda durante o ataque primário.
    // Cada estado listado em walkableAttackStates (ex.: "Attack") pode ter um gêmeo
    // "<Estado>_Walk" no Animator (mesmos frames, mesmos Animation Events, sprites andando) —
    // o Update() troca entre os dois no MESMO normalizedTime quando o jogador começa/para de
    // andar (ver AttackWalkSwap). Sem gêmeo no controller atual, o herói anda tocando a
    // animação parada. Por padrão só o primário entra nesta lista (Ultimate/Shift travam); exceção
    // decidida pelo usuário: a Ultimate do Rogue (bomba) também anda — "Ultimate" no prefab dele.
    // Herói cujo estado de ataque é compartilhado com Ultimate/Shift (ex.: Attack_Start do
    // Gunslinger) sobrescreve CanWalkDuringCurrentAction.
    [SerializeField] private bool allowMoveDuringPrimaryAttack = false;
    [SerializeField, Range(0f, 1f)] private float moveSpeedMultiplierDuringPrimaryAttack = 1f; // 🔢 ajustável
    [SerializeField] private string[] walkableAttackStates = new string[0];
    private int[] walkableStandHashes; // pré-calculados no Awake() — Update() não aloca nada
    private int[] walkableTwinHashes;
    public bool IsAttackWalking { get; private set; }
    protected virtual bool CanWalkDuringCurrentAction => true;
    // Mage: o fogo do primário segue o mouse e o corpo vira junto (ver AttackWalkSwap.AimLocked).
    protected virtual bool CanAimDuringPrimaryAttack => false;

    // Movimento só é permitido durante "Walk" (Seção 16) — sem isso, tomar dano de várias
    // fontes seguidas prende o herói na animação de "Damage" indefinidamente (cada hit
    // reativa o Trigger antes do anterior terminar), impedindo ele de sair da posição e
    // causando mais dano ainda. Mesma solução do Attack dos monstros: cada hit recebido
    // enquanto já está reagindo acelera a própria animação, até um teto onde ela nem chega
    // a tocar — devolve o controle pro jogador na hora.
    private bool isReactingToDamage;
    private float damageSpeedMultiplier = 1f;
    [SerializeField] private float damageSpeedStepPerHit = 0.5f; // 🔢 ajustável
    [SerializeField] private float maxDamageSpeedMultiplier = 3f; // 🔢 ajustável — acima disso, pula a animação de dano

    // Timer, não checagem de estado do Animator — SetTrigger() arma na hora, mas o Animator
    // só processa a transição na própria passada de update dele, depois do Update() dos
    // scripts. Se o hit chega via física (antes do Update() do próprio frame), checar
    // IsInState(animator, "Damage") aqui ainda vê o estado antigo e reseta cedo demais,
    // fazendo o próximo hit reiniciar a reação em vez de acelerar (nunca acumula, nunca
    // atinge o teto, e o Trigger antigo fica armado até disparar sozinho na saída seguinte).
    [SerializeField] private float damageReactionDuration = 0.5f; // 🔢 duração normal (1x) do clipe de dano
    private float damageReactionElapsed;

    // Upgrade futuro — acelera a PLAYBACK de Attack/Ultimate (e, em alguns heróis, Shift que
    // causa dano/cura — ex.: shield bash do Paladin, cura do Cleric, buff do Barbarian; NÃO
    // Shift de sobrevivência/mobilidade como Cambalhota do Rogue, teleporte do Mage,
    // camuflagem do Ranger, Coruja do Druid). Parâmetro do Animator ("ActionSpeedMultiplier"),
    // ligado como Speed Parameter só nos estados certos no Animator Controller de cada herói
    // — não afeta Walk/Idle/Damage/Die, mesmo critério do DamageSpeedMultiplier acima. 1 =
    // velocidade normal.
    [SerializeField] private float actionSpeedMultiplier = 1f; // 🔢 upgradable no futuro

    // Energia é recurso escasso de propósito — sem essa janela, matar vários monstros com
    // a própria ultimate (comum, já que ela costuma limpar a área) já reabasteceria a
    // próxima ultimate sozinha. 🔢 2s é chute inicial, ajustável em teste. Cobre só o
    // impacto inicial (explosão/projétil) — farmar energia com a área PERSISTENTE que a
    // própria ultimate deixa no chão depois (Mage/Ranger, Seção 13) é intencional, não
    // precisa de proteção nenhuma (decisão explícita do usuário, Sprint 19).
    [SerializeField] private float ultimateEnergyLockoutDuration = 2f;
    private float ultimateEnergyLockoutRemaining;

    // Prisão (GDD Seção 33, Efeitos Nocivos — ex.: Freeze) — incapacitação total: sem
    // movimento, sem atacar, sem ultimate, até o efeito acabar. Hook público pro futuro
    // sistema de Efeitos chamar (ainda não existe em código, só a estrutura de herói já
    // fica pronta). Bool, não Trigger — vários efeitos de Prisão podem se sobrepor
    // (Seção 33), quem some por último é quem chama SetTrapped(false) de verdade.
    protected bool isTrapped;

    // Habilidade Secundária (Shift, GDD Seção 16) — terceira ação de todo herói, cooldown
    // próprio mais alto que o do primário. Só habilidades que transformam/incapacitam o
    // herói são canceláveis (Shift de novo no meio dela) — CancelSecondaryAbility() default
    // não faz nada, então heróis sem cancelamento (a maioria) simplesmente ignoram o clique
    // repetido, sem precisar checar nada a mais.
    [SerializeField] private float secondaryAbilityCooldownDuration = 8f; // 🔢 maior que o do primário, ajustável por herói
    private AttackCooldown secondaryAbilityCooldown;
    protected bool isUsingSecondaryAbility;
    // Etapa 4 do polimento visual: HeroActionFx lê pra arrancada e o fantasma do Shift.
    public bool IsUsingSecondaryAbility => isUsingSecondaryAbility;

    // Shift que só termina por Animation Event (camuflagem do Ranger, teleporte do Mage): se a cadeia
    // de animação for cortada, o evento de fim nunca chega e o herói ficava "no Shift" pra sempre:
    // imune a dano, ignorado pelos monstros e sem cooldown. Bug real (alpha, 2026-12-06): a teia/gelo
    // do chefe prende o Ranger camuflado, o Animator pula pro Trapped pelo Any State e volta pro idle.
    // Esses heróis dizem SecondaryEndsByAnimation e sabem se encerrar (InterruptSecondaryAbility):
    // a Prisão encerra na hora, e o teto de tempo (SecondaryAbilityMaxTrip) cobre qualquer outro
    // caminho que corte a animação. Heróis com Shift por tempo (Fúria do Barbarian) não entram nisso.
    protected virtual bool SecondaryEndsByAnimation => false;
    protected virtual float SecondaryAbilityMaxTrip => float.PositiveInfinity;
    protected virtual void InterruptSecondaryAbility(bool byTrap)
    {
        isAttacking = false;
        isUsingSecondaryAbility = false;
    }
    private float secondaryTripElapsed;

    private void TickSecondaryTripNet(float dt)
    {
        if (!isUsingSecondaryAbility || !SecondaryEndsByAnimation) { secondaryTripElapsed = 0f; return; }
        secondaryTripElapsed += dt;
        if (secondaryTripElapsed < SecondaryAbilityMaxTrip) return;
        Debug.LogWarning($"[{GetType().Name}] Shift passou de {SecondaryAbilityMaxTrip:0.#}s sem o Animation Event de fim — encerrando à força.");
        secondaryTripElapsed = 0f;
        InterruptSecondaryAbility(byTrap: false);
    }

    // Exposição controlada dos 2 AttackCooldown privados pra perks bespoke de cooldown (Esquerda
    // #21-22/Direita #13-16/#23/#26/#29 do Barbarian) — nenhum herói precisa saber que existe um
    // AttackCooldown por baixo, só que pode ajustar/reduzir/zerar o próprio cooldown.
    // Loja permanente — Cooldown (Primário e Shift) por cima dos perks; vale desde o nascimento (InitCooldowns).
    // 2026-12-04: carta de recarga do primário (<herói>_primary_cooldown) por cima de tudo, igual à do Shift.
    // Guarda o multiplicador dos perks pra reaplicar quando uma carta muda (OnCardBonusesChanged).
    private float primaryCooldownPerkMultiplier = 1f;
    protected void SetPrimaryCooldownMultiplier(float multiplier)
    {
        primaryCooldownPerkMultiplier = multiplier;
        if (attackCooldown == null) return;
        attackCooldown.DurationMultiplier = multiplier * PermanentBonuses.CooldownFactor * Cards.Get(CardAbility.Primary, CardStat.Cooldown);
    }

    private void InitCooldowns()
    {
        attackCooldown = new AttackCooldown(1f / stats.attackSpeed);
        secondaryAbilityCooldown = new AttackCooldown(secondaryAbilityCooldownDuration);
        SetPrimaryCooldownMultiplier(1f);
        SetSecondaryCooldownMultiplier(1f);
    }
    protected void SetSecondaryCooldownMultiplier(float multiplier)
    {
        if (secondaryAbilityCooldown == null) return;
        secondaryAbilityCooldown.DurationMultiplier = multiplier * ShiftBaseFactor * Cards.Get(CardAbility.Shift, CardStat.Cooldown); // etapas 1+2 — carta de recarga do Shift
    }
    // Fator da recarga BASE do Shift por especialização (Blood Mage Sacrifício: 4 s em vez de 8). Padrão 1.
    protected virtual float ShiftBaseFactor => 1f;
    protected float SecondaryAbilityBaseSeconds => secondaryAbilityCooldownDuration;
    // Leitura (sem consumir nem alterar nada) — pra perks condicionados a "enquanto a
    // habilidade secundária estiver em cooldown" (ex.: Ranger #24 "Instinto Caçador").
    protected bool IsSecondaryAbilityCooldownReady => secondaryAbilityCooldown.IsReady;
    // Duração BASE do cooldown (já com os multiplicadores de outros perks aplicados) — pra
    // perks que reembolsam uma FRAÇÃO do cooldown ao cancelar cedo (ex.: Ranger #15 "Retorno
    // Sombrio"). Só leitura, nunca altera o timer.
    protected float SecondaryAbilityCooldownDuration => secondaryAbilityCooldown.Duration;
    protected void ReduceSecondaryCooldownRemaining(float amount) => secondaryAbilityCooldown.ReduceTimeRemaining(amount);
    protected void ResetSecondaryCooldownRemaining() => secondaryAbilityCooldown.ResetTimeRemaining();
    private bool wasUsingSecondaryAbility; // detecta a transição true -> false no Update(), ver comentário lá

    // Teia da Spider Queen (Efeito Ice) — detecta a transição pra chamar SetTrapped() só nas
    // bordas, ver Update().
    private bool wasIceActive;
    private bool wasTrappedByStatus; // Ice ou Stun

    // Flag simples (não por-instância — só existe 1 herói jogável por vez) pra habilidades
    // tipo camuflagem/stealth: enquanto true, EnemyController trata o player como
    // inexistente (GDD Seção 16/17 — Ranger, e futuramente Druid/Assassin, reaproveitam).
    public static bool IsPlayerUntargetable;
    // 2026-12-12 (Assassin): com o herói invisível, o mini boss também enxerga (o boss sempre enxerga).
    // Só o Assassin liga — Druid (Coruja) e Ranger (camuflagem) continuam cegando o mini boss.
    public static bool MiniBossSeesUntargetable;

    // GDD Deadline 8.1, Seção 4 — "target é global e independente de hit": com isto ligado,
    // todo o mundo persegue o herói (ver EnemyController.UpdatePatrol). D9.4 (decisão do
    // usuário, 2026-11-20): DayTimer.ResetForNewDay() já liga isto no início de todo dia (retry
    // incluso) — a horda começa o dia perseguindo, e todo monstro comum nasce com alvo
    // (WorldPopulationManager.SpawnOne). O setter ainda garante o relógio ligado
    // (DayTimer.StartDayClock), por segurança.
    private static bool globalAggroActive;
    public static bool GlobalAggroActive
    {
        get => globalAggroActive;
        set
        {
            if (value && !globalAggroActive) DayTimer.Instance?.StartDayClock();
            globalAggroActive = value;
        }
    }

    // Achado real do usuário (GDD Deadline 8.1, Seção 3): DayResolver.ResolvePlayerDeath()
    // limpa monstro/projétil/loot NA HORA da morte (não espera a animação), mas o GameState só
    // muda pra Results/Shop no FIM da animação (AnimationDieEndEvent) — nesse meio-tempo
    // GameplayGate.IsActive continua true (CurrentState ainda é Gameplay), e
    // WorldPopulationManager/WorldBossSpawnManager continuavam rodando normalmente, vendo a
    // população zerada e reabastecendo tudo de novo ainda durante a animação (os monstros
    // novos ficavam vivos até dentro da Loja). Não deu pra resolver só com GameplayGate — ele
    // também gate(ia) o próprio Update() do HeroController, incluindo o timeout de segurança
    // do "die" (ver linha ~372), que PRECISA continuar rodando enquanto isDead. Por isso é um
    // flag separado, checado só pelos managers de população, não pelo GameplayGate em si.
    public static bool IsDying;

    // 2026-11-01 — Deadline 8.1, IA de perseguição inteligente (planejamento prévio no chat).
    // Velocidade real do herói, pro monstro prever ONDE ele vai estar em vez de só perseguir
    // onde ele ESTÁ agora (EnemyController.GetSmartApproachPoint). Static pelo mesmo motivo de
    // IsPlayerUntargetable/PickupRadius (só existe 1 herói jogável por vez). Atualizado no
    // mesmo lugar onde rb.linearVelocity é escrito de verdade (ver Update()).
    public static Vector2 Velocity;

    // GameObject "//HEROS" na cena — mesmo container onde o próprio herói nasce
    // (GameplayBootstrap.SpawnHero). Pets (Mage/Blood Mage) nascem aqui também: nascem no
    // mesmo lugar do "pai", mesmo padrão find-or-create do EnemyController.EnemysContainer.
    private static Transform herosContainer;
    public static Transform HerosContainer
    {
        get
        {
            if (herosContainer == null)
            {
                var existing = GameObject.Find("//HEROS");
                herosContainer = existing != null ? existing.transform : new GameObject("//HEROS").transform;
            }
            return herosContainer;
        }
    }

    // Bug real reportado pelo usuário: a #29 "Fenda Permanente" do Barbarian (Ground Crack sem
    // timer de Destroy()) sobrevivia pra sempre — nem morrer nem passar o dia limpava, porque
    // nasce como FILHO de HerosContainer (irmão do herói, nunca filho dele, ver comentário
    // acima), então destruir só o herói (Destroy(currentHeroObj) em
    // GameplayBootstrap.RespawnHeroFresh) nunca leva nada junto. Generaliza pra QUALQUER
    // efeito/projétil de QUALQUER herói, presente ou futuro (pedido explícito do usuário) — os
    // que já têm timer próprio (Destroy(obj, duration)) se limpam sozinhos de qualquer jeito,
    // isto só fecha a brecha dos que não têm. Preserva o herói ainda vivo (pode estar no meio
    // da animação de morte — ver DayResolver.ResolvePlayerDeath, chama isto ANTES da animação
    // terminar) e qualquer PetController (ciclo de vida próprio, ver PetController.DestroyAll).
    // Chamado nos mesmos 2 pontos que já limpam monstro/loot: DayResolver.ResolvePlayerDeath()
    // e ShopHandler.ProceedFromShop() (caminho de sobreviver).
    public static void DestroyAllSpawnedEffects()
    {
        if (herosContainer == null) return;

        for (int i = herosContainer.childCount - 1; i >= 0; i--)
        {
            var child = herosContainer.GetChild(i);
            if (child == null) continue;
            if (Instance != null && child == Instance.transform) continue;
            if (child.GetComponent<PetController>() != null) continue;
            Destroy(child.gameObject);
        }
    }

    // Sprint 28 (Gunslinger) — passiva de sorte/loot (GDD Seção 17.8): multiplica a
    // quantidade de Monster Essence dropada por qualquer abate, não só os do próprio
    // Gunslinger. Static pelo mesmo motivo de IsPlayerUntargetable (só existe 1 herói
    // jogável por vez); lido em EnemyController.AnimationDieEndEvent(). Default 1 = sem
    // efeito em nenhum herói existente.
    public static float LootMultiplier = 1f;

    // Sprint 32 — GDD Seção 37 (Pickup Radius). Static pelo mesmo motivo de LootMultiplier (só
    // existe 1 herói jogável por vez). Upgrade "Increase Pickup Radius" (Bonuses, Seção 41,
    // ainda não implementado) só precisa mudar este valor — o collider físico que de fato
    // detecta o loot (pickupRadius, abaixo — HeroPickupRadius, num GameObject filho) lê ele
    // todo frame.
    public static float PickupRadius = 1f;

    // 2026-10-31 — Deadline 8.1 (redesign incremental): nerf de propósito na Energia de
    // Ultimate recebida por kill, pra abrir espaço pra um perk de Baixo ("mundo") ou de Cima
    // (ultimate específica) que devolva esse valor aos poucos. Static pelo mesmo motivo de
    // LootMultiplier/PickupRadius (só existe 1 herói jogável por vez). Multiplica POR CIMA de
    // UltimateEnergyMultiplier (passiva por-herói, ex.: 4× do Rogue) em HandleEnemyKilled —
    // os dois efeitos se acumulam, não se substituem. Default 0.1 = herói começa recebendo só
    // 10% da Energia que o monstro largaria num mundo sem este nerf (hoje 20 por kill — ver
    // EnemyController.energyReward — vira 2 de verdade sem nenhum perk comprado).
    public static float EnergyGainMultiplier = 0.1f;

    // GDD Deadline 8.1, Seção 7.3 (R9) — Perks de Esquerda/Cima/Direita precisam ser 100%
    // independentes entre si. Antes deste rework, Ultimate/Shift calculavam dano como
    // multiplicador de stats.damage — o MESMO campo que o Ataque Primário usa como base — então
    // um perk de Esquerda que bufasse dano através dele vazaria de graça pra Ultimate/Shift.
    // Cada herói agora multiplica o dano de CADA habilidade por UM destes 3, nunca por
    // stats.damage sozinho nem pelos outros 2 — assim um perk de uma árvore só pode escrever no
    // multiplicador da própria árvore. Static pelo mesmo motivo de LootMultiplier/PickupRadius/
    // EnergyGainMultiplier (só existe 1 herói jogável por vez). Default 1 = sem perk comprado
    // ainda (nenhum perk escreve nestes 3 ainda — isso é conteúdo, R11+; aqui só o rework de
    // arquitetura, pra não vazar quando os perks de verdade começarem a escrever neles).
    public static float PrimaryDamageMultiplier = 1f;
    public static float UltimateDamageMultiplier = 1f;
    public static float ShiftDamageMultiplier = 1f;

    // Exposto no Inspector só pra ajustar o valor BASE acima sem precisar editar código — campo
    // comum de instância (não static), igual qualquer outro 🔢 pendente de balanceamento
    // (ex.: energyReward do EnemyController). Copiado pro PickupRadius static em Awake(); como
    // só 1 herói existe por vez, mudar isso num prefab específico é o jeito de testar valores.
    [SerializeField] private float basePickupRadius = 1f;

    // GDD Seção 11: "Mira: posição do mouse, resolvida em 8 direções (N, S, L, O, NE, NO, SE, SO)."
    protected Vector2 AimDirection { get; private set; } = Vector2.down;

    // Direção crua do mouse, sem o snap de 8 direções — Animator/animação continuam usando
    // AimDirection (só existem 8 poses), mas alguns heróis podem preferir a direção exata
    // pra mecânicas próprias (ex.: trajetória das flechas do Ranger). Congela junto com
    // AimDirection durante isAttacking/isTrapped, mesmo motivo.
    protected Vector2 RawAimDirection { get; private set; } = Vector2.down;

    // Distância crua (não normalizada) até o mouse no instante da mira — o teleporte do Mage
    // (GDD Seção 16/17.3) precisa saber A DISTÂNCIA, não só a direção, pra respeitar um
    // alcance máximo. Congela junto com RawAimDirection pelo mesmo motivo (isAttacking/
    // isTrapped), de graça, por reaproveitar o mesmo "if" de UpdateAimDirection.
    protected float RawAimDistance { get; private set; }

    // Mesma mira, só que travada nas 4 diagonais (nunca cardeal pura) — alimenta
    // DiagonalAimX/Y, usado pelos Blend Trees que só têm pose desenhada pras diagonais
    // (Idle/Walk/Damage/SummonPet). AimDirection sozinho pode devolver um cardeal puro
    // (N/E/S/W), o que nesses Blend Trees cai numa zona onde as 2 diagonais vizinhas ficam
    // exatamente equidistantes — ver DirectionUtility.SnapTo4Diagonals.
    protected Vector2 DiagonalAimDirection { get; private set; } = new Vector2(-0.70710678f, -0.70710678f);

    // Sprint 21 (Druid) — exposição read-only do vetor de movimento cru, mesmo padrão de
    // AimDirection. GDD Seção 16 diz "não existe MoveX/MoveY pro herói" de propósito, mas a
    // Coruja do Druid anda olhando pras 4 direções cardeais de pra-onde-o-jogador-está-andando,
    // não pra mira do mouse — só esse caso quebra a regra geral.
    protected Vector2 MoveInput => moveInput;

    // Collider físico (CapsuleCollider2D) — offset.x precisa espelhar conforme a direção da
    // mira, mesmo motivo do FlippedColliderOffsetX.cs do Bestiário, só que o sinal usado lá
    // (SpriteRenderer.flipX) nunca muda em herói NENHUM: a arte de cada herói é sempre um
    // clipe dedicado por diagonal (idle_ne/nw/se/sw etc.), nunca um clipe espelhado via
    // flipX. O sinal real de "olhando pra E ou pra W" é DiagonalAimDirection.x (o mesmo que
    // já alimenta o Blend Tree). offset.x já configurado no prefab é assumido tunado pra E
    // (DiagonalAimDirection.x >= 0) — nunca precisa de 2 campos, só espelha (× -1) pra W.
    private CapsuleCollider2D bodyCollider;
    private float bodyColliderOffsetXFacingEast;

    // Vive num GameObject FILHO dedicado (ver HeroPickupRadius) — NUNCA no mesmo GameObject do
    // corpo. Motivo real (achado em playtest): Unity dispara OnTriggerStay2D quando QUALQUER
    // collider do GameObject é trigger, mesmo o sólido do corpo — compartilhar o objeto faria o
    // corpo (bem maior) coletar loot sozinho, ignorando o raio configurado.
    private HeroPickupRadius pickupRadius;
    private HeroCrowdPush crowdPush; // D9.4

    // [Sprint P3] Movimento deliberado passou de transform.Translate pra rb.linearVelocity —
    // Translate ignora Collider2D sólido (o herói atravessava props sólidos, ex.: pedra/
    // árvore, achado do usuário criando os prefabs de props); rb.linearVelocity é resolvido
    // pelo motor de física de verdade, então colisão sólida passa a bloquear o herói de
    // graça. O Rigidbody2D já existe no prefab (Dynamic, Interpolate ligado pro fix de
    // jitter do Pixel Perfect/Cinemachine) só pra absorver o empurrão do RVO dos monstros
    // (Linear Damping) — reaproveitado aqui, não é um componente novo. Fallback pra Translate
    // só existe pra não quebrar um prefab placeholder antigo sem Rigidbody2D configurado.
    // Protected (não private) — Rogue.UpdateRoll() (Cambalhota) reaproveita o mesmo campo,
    // mesmo motivo (atravessava props sólidos rolando por cima).
    protected Rigidbody2D rb;

    // Druid sobrescreve pra false — ele já cuida do próprio collider físico (tem 2 formas,
    // humana e Alce, cada uma com offset/size próprios) e reaplica esse mesmo espelhamento
    // por conta própria em cima disso. Deixar os dois mecanismos ativos ao mesmo tempo faria
    // o daqui sobrescrever com um offset "humano" errado por cima do que o Druid acabou de
    // aplicar pra forma Alce.
    protected virtual bool AutoFlipBodyCollider => true;

    protected virtual void Awake()
    {
        Instance = this;
        ShopSizeApplies = true; // estático (domain reload OFF): o Barbarian das Lâminas desliga de novo na spec

        // Achado real: StartRun/ContinueGame (MainMenuUI) chamam WorldPerkEffects.Recompute()
        // ANTES do herói nascer (Instance ainda nulo lá) — o multiplicador do perk Central
        // (CentralPerkId é por-herói) fica calculado com rank 0 pra sempre, mesmo já tendo
        // ranks salvos. Recomputar de novo aqui, agora que Instance == this herói de verdade,
        // garante que Central (e todo o resto de Mundo) sempre reflita o estado real, pra
        // qualquer herói, sem precisar de chamada específica em cada subclasse.
        WorldPerkEffects.Recompute();

        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Status_Gold") continue;
            statusGoldIndicator = t.gameObject;
            break;
        }
        if (statusGoldIndicator != null) statusGoldIndicator.SetActive(false);

        animator = GetComponent<Animator>();
        walkableStandHashes = new int[walkableAttackStates.Length];
        walkableTwinHashes = new int[walkableAttackStates.Length];
        for (int i = 0; i < walkableAttackStates.Length; i++)
        {
            walkableStandHashes[i] = Animator.StringToHash(walkableAttackStates[i]);
            walkableTwinHashes[i] = Animator.StringToHash(walkableAttackStates[i] + "_Walk");
        }
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) spriteOriginalColor = spriteRenderer.color;
        bodyCollider = GetComponent<CapsuleCollider2D>();
        if (bodyCollider != null) bodyColliderOffsetXFacingEast = bodyCollider.offset.x;
        rb = GetComponent<Rigidbody2D>();
        if (GetComponent<HeroActionFx>() == null) gameObject.AddComponent<HeroActionFx>(); // poeira nos pés, fantasma do Shift (etapa 4 do polimento)

        PickupRadius = basePickupRadius;
        var pickupRadiusObj = new GameObject("PickupRadius");
        // D9.3 (lixo de memória, medido): na layer Default o trigger de coleta recebia
        // OnTriggerStay2D de todo monstro encostado, todo passo de física (74 KB/frame com 300
        // parados). A layer Pickup colide só com Default, onde o loot está.
        int pickupLayer = LayerMask.NameToLayer("Pickup");
        if (pickupLayer >= 0) pickupRadiusObj.layer = pickupLayer;
        pickupRadiusObj.transform.SetParent(transform, false);
        pickupRadius = pickupRadiusObj.AddComponent<HeroPickupRadius>();
        pickupRadius.SetRadius(PickupRadius);

        crowdPush = gameObject.AddComponent<HeroCrowdPush>(); // D9.4 — o herói empurra a horda

        InitCooldowns();
        statusEffectController = GetComponent<StatusEffectController>(); // pode não existir em prefabs placeholder
        controls = PlayerControlsFactory.Create(); // teclas trocadas na aba Controls valem aqui também
        controls.Gameplay.Move.performed += ctx => moveInput = ctx.ReadValue<Vector2>();
        controls.Gameplay.Move.canceled += ctx => moveInput = Vector2.zero;
        // Não usa .performed aqui de propósito — esse evento só dispara quando o mouse se
        // MOVE, e enquanto isAttacking/isTrapped a mira é ignorada (não fica em fila). Se o
        // jogador mexe o mouse durante uma ação longa (ex.: o teleporte do Mage) e para de
        // mexer antes dela acabar, nenhum evento novo chega pra "acordar" a mira depois —
        // ela ficava presa na direção antiga até o próximo movimento. Lendo a posição atual
        // todo frame no Update() (ver UpdateAimDirection ali embaixo) resolve isso de vez:
        // a mira sempre reflete onde o mouse ESTÁ, não só o último evento de movimento.
        // Segurar o botão continua atacando sozinho, respeitando o cooldown — mesmo padrão
        // do movimento (bool guardado aqui, lido/consumido todo frame no Update()). O clique
        // único vira só o caso onde attackHeld fica true por 1 frame só.
        controls.Gameplay.Attack.performed += ctx =>
        {
            if (!attackHeld) { attackPressCheckPending = true; attackPressedWithPointer = ctx.control.device is UnityEngine.InputSystem.Pointer; }
            attackHeld = true;
        };
        controls.Gameplay.Attack.canceled += ctx => { attackHeld = false; attackPressedOnUi = false; };
        controls.Gameplay.Ultimate.performed += ctx => { if (GameplayGate.IsActive && !isDead && !isTrapped) TryUseUltimate(); };
        // Shift: se já está usando, tenta cancelar (só faz efeito em habilidade cancelável —
        // CancelSecondaryAbility() default não faz nada); senão, tenta usar (respeitando
        // cooldown próprio, maior que o do primário).
        controls.Gameplay.SecondaryAbility.performed += ctx =>
        {
            if (!GameplayGate.IsActive || isDead || isTrapped) return;
            if (isUsingSecondaryAbility) CancelSecondaryAbility();
            else TryUseSecondaryAbility();
        };

        RefreshActionSpeedMultiplier();
    }

    // Trocar o runtimeAnimatorController inteiro (ex.: Druid virando Alce) reseta os
    // parâmetros pros defaults do controller NOVO — reaplica o valor de upgrade sempre que
    // isso acontecer (cada herói que troca de controller em runtime chama isto de novo logo
    // depois da troca).
    protected void RefreshActionSpeedMultiplier()
    {
        if (animator != null) animator.SetFloat("ActionSpeedMultiplier", actionSpeedMultiplier);
    }

    // Etapas 1+2 — carta de velocidade da animação do Shift/Ultimate. O Animator tem UM parâmetro
    // (ActionSpeedMultiplier) pros estados Attack/Attack_Walk/Shift/Ultimate; cada ação ajusta o
    // valor dela no instante em que começa. O Primário nunca tem carta de velocidade (decisão do
    // usuário: ele já anda atacando) — volta pro valor base.
    // Ultimate por clone (2026-12-11): velocidade da animação da Ultimate, aplicada no clone.
    public float UltimateAnimSpeed => AbilityAnimSpeedFactor(CardAbility.Ultimate);

    public static float AbilityAnimSpeedFactor(CardAbility ability)
        => ability == CardAbility.Shift || ability == CardAbility.Ultimate ? Cards.Get(ability, CardStat.AnimSpeed) : 1f;

    protected void ApplyAbilityAnimSpeed(CardAbility ability)
    {
        if (animator != null) animator.SetFloat("ActionSpeedMultiplier", actionSpeedMultiplier * AbilityAnimSpeedFactor(ability));
    }

    // Exposto só pra heróis com Animator FILHO independente do próprio (ex.: MageAttackHitbox)
    // repassarem o mesmo multiplicador — SetFloat não propaga entre Animators diferentes.
    protected float ActionSpeedMultiplier => actionSpeedMultiplier;

    // Clone (carta): o clone ataca no ritmo e na velocidade de animação do herói agora.
    public float PrimaryCooldownSeconds => attackCooldown != null ? attackCooldown.Duration : 1f;
    public float CloneActionSpeed => actionSpeedMultiplier;
    public float UltimateEnergyLockoutSeconds => ultimateEnergyLockoutDuration;
    // Clone: o Shift dele volta no tempo de recarga do Shift do herói agora (com as cartas de recarga).
    public float CloneShiftCooldown => secondaryAbilityCooldown != null ? secondaryAbilityCooldown.Duration : 0f;

    // Pros perks de velocidade de animação (ex.: Esquerda #18-20 do Barbarian) recomputarem o
    // valor sem precisar duplicar o SetFloat do Animator aqui — RefreshActionSpeedMultiplier()
    // já faz isso.
    protected void SetActionSpeedMultiplier(float multiplier)
    {
        actionSpeedMultiplier = multiplier;
        RefreshActionSpeedMultiplier();
    }

    // Default 100% — nenhum herói muda isto hoje. O Mage usava isto pro perk "Renascimento"
    // antigo (nascer a 50% e curar %/rank); redesenhado 2026-11-13 (pedido do usuário) pro perk
    // virar "ignora 1 morte/dia" em vez disso (ver HasExclusiveSecondChance), então ninguém
    // sobrescreve este hook por enquanto — fica como ponto de extensão genérico, mesmo critério
    // de CentralPerkId/HasExclusiveSecondChance (default neutro, só quem precisar sobrescreve).
    protected virtual float RespawnHealthPercent => 1f;

    // Massa Bruta (2026-12-10): vida máxima do prefab no nascimento — a base da carta. O Druid vira urso DEPOIS do
    // Start, então aqui fica a vida humana (o urso conta como vida extra, como pede o spec).
    public float RunStartMaxHealth { get; private set; }

    protected virtual void Start()
    {
        RunStartMaxHealth = stats.maxHealth;
        // Achado real do usuário: perk de "+%HP máximo" só mexia no TETO (EffectiveMaxHealth) —
        // stats.health (vida ATUAL) é o valor fixo serializado no prefab, nunca sincronizado
        // com o novo máximo, então o jogador nascia com a vida de sempre e só "via" o bônus se
        // regenerasse/curasse até lá. Start() roda depois de TODO Awake() (inclusive
        // RecomputePerkEffects() do herói específico, chamado no fim do Awake() de cada
        // subclasse), então aqui EffectiveMaxHealth já reflete World + Central + bônus próprios
        // do herói. Só acontece 1x aqui (spawn); comprar perk DEPOIS de nascido não deve curar
        // de graça — só aumenta o teto, como já fazia.
        //
        // DayResolver.PlayerSurvivedLastDay distingue os 2 jeitos de chegar aqui (GDD Deadline
        // 8.1, Seção 3): sobreviveu o dia (ou é o 1º spawn da run) -> nasce com 100% do teto,
        // igual sempre foi. Morreu -> usa RespawnHealthPercent (100% default, nenhum herói muda
        // hoje). Não conflita com Segunda Chance (World) nem com HasExclusiveSecondChance (ex.:
        // Mage): esses 2 perks evitam a morte inteira
        // (define stats.health = 1f dentro de TakeDamage, nunca chama OnDeath/RespawnHeroFresh),
        // então nunca passa por aqui — os 2 sistemas nunca escrevem o mesmo campo na mesma
        // chamada.
        ReapplyRunSpecialization(); // etapa 4 — herói recriado no meio da run (antes da vida: bônus de vida da spec já conta)
        float startHealthPercent = DayResolver.PlayerSurvivedLastDay ? 1f : RespawnHealthPercent;
        stats.health = EffectiveMaxHealth * startHealthPercent;

        GameEvents.HealthChanged(stats.health, EffectiveMaxHealth);
        GameEvents.EnergyChanged(stats.energy, stats.maxEnergy);
    }

    protected virtual void OnEnable()
    {
        controls.Enable();
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
        GameEvents.OnDayStart += HandleDayStartForSegundaChance;
        RunSpecialization.Chosen += HandleSpecializationChosen;
    }

    protected virtual void OnDisable()
    {
        controls.Disable();
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        GameEvents.OnDayStart -= HandleDayStartForSegundaChance;
        RunSpecialization.Chosen -= HandleSpecializationChosen;
    }

    // ===================== Etapa 4: especialização =====================
    // A escolhida na tela do começo da run (RunSpecialization). Aplicada quando é escolhida, no Start
    // (herói recriado no meio da run) e no FIM do RecomputePerkEffects de cada herói — assim ela
    // sempre ganha dos perks antigos (desligados, mas o código ainda escreve nos mesmos campos).
    public SpecializationDefinition AppliedSpecialization { get; private set; }

    protected void ApplySpecializationNow(SpecializationDefinition spec)
    {
        if (spec == null) return;
        AppliedSpecialization = spec;
        ApplySpecialization(spec);
    }

    // Escolha na tela do começo da run: a vida acompanha o bônus de vida máxima da spec na mesma proporção
    // (vida cheia continua cheia — bug do Terremoto, que começava com 600/900). Só aqui, não no
    // ReapplyRunSpecialization: o RecomputePerkEffects desliga e religa a spec, e curaria no meio da run.
    private void HandleSpecializationChosen(SpecializationDefinition spec)
    {
        float oldMax = EffectiveMaxHealth;
        ApplySpecializationNow(spec);
        float newMax = EffectiveMaxHealth;
        if (oldMax <= 0f || Mathf.Approximately(oldMax, newMax)) return;
        stats.health = Mathf.Min(newMax, stats.health * newMax / oldMax);
        GameEvents.HealthChanged(stats.health, newMax);
    }

    // Reaplica a especialização da run, se houver — chamar no fim do RecomputePerkEffects.
    protected void ReapplyRunSpecialization()
    {
        if (RunSpecialization.IsChosen) ApplySpecializationNow(RunSpecialization.Current);
    }

    // Cada herói liga/desliga o próprio comportamento pelo spec.id. Default: nada.
    protected virtual void ApplySpecialization(SpecializationDefinition spec) { }

    private void HandleDayStartForSegundaChance()
    {
        segundaChanceUsedToday = false;
        exclusiveSecondChanceUsedToday = false;
    }

    protected virtual void Update()
    {
        if (shieldAmount > 0f && !float.IsPositiveInfinity(shieldRemaining) && GameplayGate.IsActive)
        {
            shieldRemaining -= Time.deltaTime;
            if (shieldRemaining <= 0f) { shieldAmount = 0f; shieldRemaining = float.PositiveInfinity; }
        }
        UpdateCardShieldVisual();

        // Reflete qualquer upgrade de Pickup Radius no collider de verdade, todo frame — mais
        // simples que um setter dedicado, já que PickupRadius é static (qualquer sistema pode
        // mudar o valor direto, mesmo critério do LootMultiplier). PickupRadiusMultiplier
        // (World Perks) multiplica POR CIMA do próprio basePickupRadius do herói, nunca
        // substitui — cada herói mantém seu valor bespoke.
        PickupRadius = basePickupRadius * PickupRadiusMultiplier;
        if (pickupRadius != null) pickupRadius.SetRadius(PickupRadius);

        if (!GameplayGate.IsActive) return;

        // Detecta o instante em que a Habilidade Secundária termina de verdade (qualquer
        // herói, qualquer motivo — timeout ou cancelamento manual, os dois convergem pro
        // mesmo "isUsingSecondaryAbility = false" no Animation Event de fim de cada um) e só
        // AÍ arma o cooldown. Cooldown é "tempo de uso", não "tempo desde o clique" — sem
        // isso, o cooldown corria por baixo dos panos enquanto o jogador ainda estava
        // transformado/escondido, deixando o tempo de espera real mais curto que o
        // configurado. Checado antes do "if (isDead)" de propósito: morrer no meio da
        // habilidade também zera isUsingSecondaryAbility (OnDeath), e não queremos perder essa
        // transição só porque o resto do Update() retorna cedo nesse frame.
        TickSecondaryTripNet(Time.deltaTime);
        if (wasUsingSecondaryAbility && !isUsingSecondaryAbility) secondaryAbilityCooldown.Start();
        wasUsingSecondaryAbility = isUsingSecondaryAbility;

        if (wasAttackResolving && !isAttackResolving) attackCooldown.Start();
        wasAttackResolving = isAttackResolving;

        UpdateDamageFlash();
        if (BlinkRemaining > 0f) BlinkRemaining = Mathf.Max(0f, BlinkRemaining - Time.deltaTime);
        UpdateResumeGraceBlink();
        UpdateGoldStatus();
        if (!isDead) UpdateHpRegen();
        UpdateAutoPlayScan();
        UpdateAttackPressOverUi();
        UpdateAimFromInput();
        if (AutoFlipBodyCollider) ApplyBodyColliderFlip();

        if (isDead)
        {
            // O herói continua existindo (de propósito) enquanto o clipe "die" toca — a
            // transição de volta pro andar inicial só acontece via AnimationDieEndEvent
            // (Animation Event), com o mesmo timeout de segurança do EnemyController caso
            // o evento não esteja configurado.
            dieElapsed += Time.deltaTime;
            if (dieElapsed >= maxDieDuration)
            {
                Debug.LogWarning($"[{GetType().Name}] AnimationDieEndEvent nunca chegou — forçando respawn (verifique o Animator Controller).");
                AnimationDieEndEvent();
            }
            return;
        }

        if (statusEffectController != null)
        {
            statusEffectController.Tick(Time.deltaTime);

            // Teia da Spider Queen (GDD Bestiário) — "gruda no jogador e o prende". O Efeito
            // Ice em si não causa dano (ApplyStatusEffect chamado com damagePerSecond: 0, só
            // pra mostrar o ícone — ainda sem arte própria, decisão do usuário: clonar o
            // visual de outro Efeito por enquanto), a incapacitação de verdade é o
            // isTrapped/SetTrapped() já existente (o comentário de SetTrapped já antecipava
            // isso: "ex.: Freeze"). Detecta a transição (mesmo padrão de wasPlayerUntargetable
            // em EnemyController) pra chamar SetTrapped() só 1x em cada borda, nunca todo
            // frame — StatusEffectController.Tick() já remove o Efeito sozinho quando a
            // duração acaba, então IsEffectActive virar false destrava automaticamente, sem
            // precisar de um timer próprio aqui.
            // Stun (chuva de meteoros do The Void, 2026-12-09) também trava o herói, mas SEM a animação de
            // preso: quem aparece é o status Stun do StatusEffectController (pedido do usuário).
            bool iceActive = statusEffectController.IsEffectActive(StatusEffectType.Ice);
            bool trapped = iceActive || statusEffectController.IsEffectActive(StatusEffectType.Stun);
            if (trapped != wasTrappedByStatus || iceActive != wasIceActive) SetTrapped(trapped, showTrappedAnimation: iceActive);
            if (CombatSoundRules.HeroLock(iceActive, wasIceActive, trapped, wasTrappedByStatus) is SoundId lockSound) Sfx.Play(lockSound); // sistema de som (lista B)
            wasIceActive = iceActive;
            wasTrappedByStatus = trapped;
        }

        // Morreu NESTE tick (DOT): para aqui. Sem isso, o resto do Update ainda processava o ataque
        // segurado (attackHeld -> AttackTrigger) logo depois do DieTrigger, e a transição AnyState
        // tirava o herói da animação de morte (bug real, Ranger com Bleed, 2026-11-26).
        if (isDead) return;

        // Terminou sozinho (sem ter atingido o teto de aceleração) -- reseta pro próximo
        // hit começar do zero, não escalado. Escala pelo próprio multiplicador: acelerado
        // 2x, a janela "reagindo" também encolhe pela metade, pra bater com o que a
        // animação realmente está mostrando na tela.
        if (isReactingToDamage)
        {
            damageReactionElapsed += Time.deltaTime * damageSpeedMultiplier;
            if (damageReactionElapsed >= damageReactionDuration)
            {
                isReactingToDamage = false;
                damageSpeedMultiplier = 1f;
                if (animator != null) animator.SetFloat("DamageSpeedMultiplier", 1f);
            }
        }

        if (ultimateEnergyLockoutRemaining > 0f) ultimateEnergyLockoutRemaining -= Time.deltaTime;

        secondaryAbilityCooldown.Tick(Time.deltaTime);
        if (VoidEventState.Active(VoidEvent.FreeShift)) secondaryAbilityCooldown.ResetTimeRemaining(); // The Void: Shift livre
        attackCooldown.Tick(Time.deltaTime);
        GameEvents.PrimaryAttackCooldownChanged(attackCooldown.TimeRemaining, attackCooldown.Duration);
        GameEvents.SecondaryAbilityCooldownChanged(secondaryAbilityCooldown.TimeRemaining, secondaryAbilityCooldown.Duration);
        GameEvents.PrimaryAttackActiveChanged(isAttackResolving);
        GameEvents.SecondaryAbilityActiveChanged(isUsingSecondaryAbility);
        // Heróis cuja Ultimate tem duração própria (Alce do Druid, forma sombria do Assassin)
        // já sobrescrevem IsUltimateActive pra cancelamento — reaproveitado aqui pra UI
        // (Ultimate_Active fica aceso o tempo todo que ela estiver em uso, não só quando a
        // energia enche). Sem efeito em heróis sem Ultimate com duração (default false).
        GameEvents.UltimateActiveChanged(IsUltimateActive);
        // !isAttacking aqui é o que impede um attackSpeed alto de disparar um novo ataque
        // por cima de uma animação ainda tocando (ex.: attackSpeed maior que a duração do
        // próprio golpe) — cooldown cuida do ritmo, isAttacking cuida de nunca sobrepor.
        // ShouldConsumeCooldownOnAttack() vem ANTES do TryConsume() de propósito — sem isso,
        // o Cleric (primeiro herói cujo clique pode "não fazer nada" por falta de alvo no
        // raio) gastava o cooldown inteiro num clique que nem chegou a lançar o projétil.
        RunAutoPlayAbilities(); // Auto Play: Ultimate/Shift antes do primário (HeroController.AutoPlay.cs)
        // Segurando o botão OU Auto Play com monstro no alcance; guarda quem disparou (mira inteligente só no automático).
        if (IsAttackHeld && TryPrimaryAttack()) PrimaryFromAuto = !(attackHeld && !attackPressedOnUi);

        bool wantsToMove = moveInput.sqrMagnitude > 0.0001f;
        if (animator != null) animator.SetBool("IsMoving", wantsToMove);

        // GDD Seção 16: o herói só se move de verdade enquanto o Animator confirma que já
        // está no estado "Walk" — qualquer outra animação (attack, ultimate, summon etc.)
        // bloqueia o movimento até terminar. Sem Animator ainda wireado (heróis não
        // migrados), AnimatorStateCheck libera sempre, então nada muda pra eles.
        // Exceção D9.1: estados de walkableAttackStates (e os gêmeos "_Walk") — ver campo.
        bool attackMoveAllowed = allowMoveDuringPrimaryAttack && !isTrapped && CanWalkDuringCurrentAction
            && UpdateAttackWalkState(wantsToMove);
        // Animação de dano não trava mais o movimento (pedido do usuário 2026-12-11): o corpo segue na animação
        // de dano e desliza junto (sem gêmeo "_Walk").
        bool inDamageState = animator != null && (isReactingToDamage || AnimatorStateCheck.IsInState(animator, "Damage"));
        bool canMove = AttackWalkSwap.CanMove(wantsToMove, AnimatorStateCheck.IsInState(animator, "Walk") || MovesDuringCurrentAction, attackMoveAllowed, isTrapped, inDamageState);
        IsAttackWalking = canMove && attackMoveAllowed;
        float moveSpeed = attackMoveAllowed ? EffectiveMoveSpeed * moveSpeedMultiplierDuringPrimaryAttack : EffectiveMoveSpeed;
        // D9.4 — andando contra a horda, empurra os monstros da frente e anda mais devagar.
        if (canMove && crowdPush != null) moveSpeed *= crowdPush.EvaluateAndPush(moveInput);
        if (rb != null)
        {
            // rb.linearVelocity (não Translate) — resolvido pelo motor de física de verdade,
            // então Collider2D sólido (ex.: props, Sprint P3) bloqueia o herói de verdade em
            // vez de ser atravessado. Precisa zerar explicitamente quando canMove é falso —
            // diferente de Translate (que simplesmente não faz nada), velocity persiste entre
            // frames até ser trocada.
            rb.linearVelocity = canMove ? moveInput * moveSpeed : Vector2.zero;
            Velocity = rb.linearVelocity;
        }
        else if (canMove)
        {
            transform.Translate(moveInput * moveSpeed * Time.deltaTime);
            Velocity = moveInput * moveSpeed;
        }
        else
        {
            Velocity = Vector2.zero;
        }
    }

    // D9.1 — true se o Animator está num estado de walkableAttackStates ou no gêmeo dele; de
    // quebra, troca parado <-> andando no mesmo normalizedTime quando o jogador começa/para
    // de andar. Só é chamado com a flag ligada, sem Prisão e com CanWalkDuringCurrentAction.
    // Durante uma transição do Animator não troca (o estado "atual" ainda é o de saída).
    private bool UpdateAttackWalkState(bool wantsToMove)
    {
        if (animator == null || walkableStandHashes == null || walkableStandHashes.Length == 0) return false;

        var info = animator.GetCurrentAnimatorStateInfo(0);
        int current = info.shortNameHash;
        for (int i = 0; i < walkableStandHashes.Length; i++)
        {
            bool inStand = current == walkableStandHashes[i];
            bool inTwin = current == walkableTwinHashes[i];
            if (!inStand && !inTwin) continue;

            if (!animator.IsInTransition(0))
            {
                int target = inStand ? walkableTwinHashes[i] : walkableStandHashes[i];
                var action = AttackWalkSwap.Decide(wantsToMove, isTrapped, CanWalkDuringCurrentAction,
                    inStand, inTwin, animator.HasState(0, target), info.normalizedTime, info.loop);
                if (action != AttackWalkAction.None)
                    animator.Play(target, 0, AttackWalkSwap.ContinueTime(info.normalizedTime, info.loop));
            }
            return true;
        }
        return false;
    }

    // 2026-12-04 — controle (gamepad): mira twin-stick pelo analógico direito; solto, segue o movimento; parado,
    // mantém a última. Usa o último dispositivo mexido: mexeu o mouse (ou clicou), a mira volta pro mouse.
    // Teleporte/investida no controle vão no alcance máximo (não existe "distância até o cursor").
    private const float GamepadAimDeadzone = 0.25f;
    private const float GamepadAimDistance = 999f;
    private bool aimWithGamepad;

    private void UpdateAimFromInput()
    {
        if (TryAutoAim()) return;
        ReadPlayerAim();
    }

    // Mira do jogador (mouse/analógico), sem passar pelo Auto Play — usada também pelo Shift apertado à mão.
    private void ReadPlayerAim()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        var pad = UnityEngine.InputSystem.Gamepad.current;
        Vector2 stick = controls.Gameplay.AimStick.ReadValue<Vector2>();
        if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 0.01f || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            aimWithGamepad = false;
        else if (pad != null && (stick.magnitude > GamepadAimDeadzone || pad.leftStick.ReadValue().magnitude > GamepadAimDeadzone
                 || pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame))
            aimWithGamepad = true;

        if (!aimWithGamepad) { UpdateAimDirection(controls.Gameplay.Look.ReadValue<Vector2>()); return; }
        Vector2 dir = TwinStickAim.Resolve(stick, moveInput, GamepadAimDeadzone, RawAimDirection);
        ApplyAim(dir * GamepadAimDistance);
    }

    private void UpdateAimDirection(Vector2 screenPosition)
    {
        // Trava a mira durante o golpe/ultimate — mesma regra do Bestiário (Seção 22): a
        // direção de um ataque real não muda no meio da própria animação. Preso (Seção 33)
        // pelo mesmo motivo: incapacitado não vira nem olhando — AimX/AimY ficam
        // congelados na direção de quando o Trapped começou.
        // Exceção D9.1: herói com CanAimDuringPrimaryAttack (Mage) mira livre no primário.
        if (AttackWalkSwap.AimLocked(isAttacking, isAttackResolving, CanAimDuringPrimaryAttack, isTrapped)) return;
        if (Camera.main == null) return;

        Vector3 worldPoint = Camera.main.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, -Camera.main.transform.position.z));
        ApplyAim((Vector2)worldPoint - (Vector2)transform.position);
    }

    // Vetor do herói até o alvo da mira (mouse no mundo, ou direção do controle × alcance máximo).
    private void ApplyAim(Vector2 toMouse)
    {
        if (AttackWalkSwap.AimLocked(isAttacking, isAttackResolving, CanAimDuringPrimaryAttack, isTrapped)) return;
        if (toMouse.sqrMagnitude < 0.0001f) return;

        AimDirection = DirectionUtility.SnapTo8Directions(toMouse);
        DiagonalAimDirection = DirectionUtility.SnapTo4Diagonals(toMouse);
        RawAimDirection = toMouse.normalized;
        RawAimDistance = toMouse.magnitude;

        // GDD Seção 16: não existe MoveX/MoveY pro herói (ao contrário dos monstros,
        // Seção 22) — walk/attack/ultimate usam sempre a mira, nunca a direção de
        // movimento. Um único par de parâmetros cobre os 3.
        if (animator != null)
        {
            animator.SetFloat("AimX", AimDirection.x);
            animator.SetFloat("AimY", AimDirection.y);
            // Par separado, só pros Blend Trees de 4 pontos (ver DiagonalAimDirection) —
            // não substitui AimX/AimY, que continuam alimentando os Blend Trees de 8 pontos
            // (Attack/Ultimate/Teleport do Mage, que têm pose real pra cardeal).
            animator.SetFloat("DiagonalAimX", DiagonalAimDirection.x);
            animator.SetFloat("DiagonalAimY", DiagonalAimDirection.y);
        }
    }

    // Espelha offset.x do collider físico conforme DiagonalAimDirection.x — ver comentário
    // do campo bodyColliderOffsetXFacingEast. Roda toda vez que a mira for recalculada
    // (mesmo Update() de UpdateAimDirection), não precisa de LateUpdate separado porque o
    // Collider2D não depende de pose do Animator, só do valor lógico da mira.
    private void ApplyBodyColliderFlip()
    {
        if (bodyCollider == null) return;
        var offset = bodyCollider.offset;
        offset.x = DiagonalAimDirection.x < 0f ? -bodyColliderOffsetXFacingEast : bodyColliderOffsetXFacingEast;
        bodyCollider.offset = offset;
    }

    // Sprint 22 (Rogue) — multiplicador de Energia de Ultimate ganho por kill. Default 1f,
    // sem efeito em nenhum herói existente. Só o Rogue sobrescreve (passiva: "4× mais Energia
    // de Ultimate por kill").
    protected virtual float UltimateEnergyMultiplier => 1f;

    // Cima #15-17 do Barbarian ("Canalização Rápida"/"Fúria Contida"/"Explosão Iminente" —
    // carga necessária -%/rank). Multiplica o THRESHOLD de "pronto pra usar", nunca o
    // stats.maxEnergy real (que também é o teto de EnergySystem.AddEnergy) — default 1 = sem
    // efeito em nenhum herói que não sobrescrever. Valores < 1 deixam a Ultimate pronta ANTES
    // da barra visual chegar a 100% — ajuste de UI fica pra quando o perk for ligado de verdade.
    protected virtual float UltimateChargeRequiredMultiplier => 1f;

    // Chamado por PerkState.TryBuy() (qualquer compra, de qualquer árvore) e pelo próprio herói
    // no Awake() (pra aplicar ranks já salvos/comprados antes dele existir). Default no-op —
    // só heróis com perks bespoke próprios (Esquerda/Direita/Cima) sobrescrevem isso; Perks de
    // Mundo continuam 100% à parte, em WorldPerkEffects.Recompute().
    public virtual void RecomputePerkEffects() { }

    // Rework 2026-10-30 (Druid — Alce) — heróis cuja Ultimate tem uma forma/duração própria
    // podem bloquear o próprio ganho de Energia enquanto ela estiver ativa (senão o jogador
    // sairia da forma já com a próxima Ultimate pronta de graça, só de matar monstro durante
    // ela). Default true, sem efeito em nenhum herói que não sobrescrever isso.
    protected virtual bool CanGainUltimateEnergy => true;

    private void HandleEnemyKilled(int energyValue, bool isBoss)
    {
        // Janela de bloqueio pós-ultimate — sem isso, uma ultimate boa (que geralmente
        // limpa a área ou salva o jogador) já paga a energia da próxima sozinha, virando
        // ultimate infinita. Energia é recurso escasso de propósito.
        if (ultimateEnergyLockoutRemaining > 0f) return;
        if (!CanGainUltimateEnergy) return;

        int adjustedEnergy = Mathf.RoundToInt(energyValue * UltimateEnergyMultiplier * EnergyGainMultiplier * CardKillEnergyFactor);
        stats.energy = EnergySystem.AddEnergy(stats.energy, stats.maxEnergy, adjustedEnergy);
        GameEvents.EnergyChanged(stats.energy, stats.maxEnergy);
    }

    // Mage (Fôlego Arcano, perk) — ganho de Energia POR HIT do primário, diferente do ganho
    // por abate acima (HandleEnemyKilled): não passa pelo lockout pós-ultimate nem pelos
    // multiplicadores de abate (UltimateEnergyMultiplier/EnergyGainMultiplier são especificamente
    // sobre recompensa de abate) — é % FLAT do próprio maxEnergy, decidida por quem chama.
    // Catálogo de cartas — Soul Furnace (+% por nível) e Survivor's Legacy (+5% por chefe, até +50%).
    private static float CardKillEnergyFactor
    {
        get
        {
            float f = (1f + Cards.Sum(CardAbility.None, CardStat.KillEnergy)) * PermanentBonuses.UltimateChargeFactor; // + loja (Ultimate Charge)
            if (Cards.Sum(CardAbility.None, CardStat.SurvivorsLegacy) > 0f)
            {
                var t = RunSettings.Current;
                f *= 1f + Mathf.Min((CardRunState.BossesKilled + CardRunState.MiniBossesKilled) * t.survivorPerBoss, t.survivorCap);
            }
            return f;
        }
    }

    // Clone (reflexo do herói): a mesma conta de energia por abate do herói, para o clone ganhar a dele.
    public float KillEnergyFactor => UltimateEnergyMultiplier * EnergyGainMultiplier * CardKillEnergyFactor;

    // Catálogo de cartas — energia da Ultimate vinda de cartas (Affliction Harvest, Spirit Link...).
    public void AddUltimateEnergyPercent(float percent) => GainEnergyPercentOfMax(percent);

    protected void GainEnergyPercentOfMax(float percent)
    {
        if (percent <= 0f) return;
        stats.energy = EnergySystem.AddEnergy(stats.energy, stats.maxEnergy, stats.maxEnergy * percent / 100f);
        GameEvents.EnergyChanged(stats.energy, stats.maxEnergy);
    }

    // Extraído do Update() (que só chama isto enquanto attackHeld) pra também poder ser
    // chamado 1x só por um clique de UI (Right_Button_Mouse em Primary_Attack) — mesmos gates,
    // mesmo consumo de cooldown, sem duplicar a lógica.
    public bool TryPrimaryAttack()
    {
        if (isDead) return false; // morto nunca começa ação (o trigger tiraria da animação de morte)
        // TryConsume() virou IsReady (só checa, não arma mais o timer na hora do clique) —
        // o timer real só começa em Update(), quando isAttackResolving volta a false de
        // verdade (ver comentário no campo e AttackCooldown.Start()).
        // CanStartPrimary inclui isAttackResolving (D9.1, bug do Rogue clicando no meio do pulso).
        if (!(AttackWalkSwap.CanStartPrimary(isAttacking, isAttackResolving, isTrapped) && !PrimaryBlocked && ShouldConsumeCooldownOnAttack() && (IsAttackCooldownBypassed() || attackCooldown.IsReady)))
            return false;

        actionIsPrimary = true;
        isAttackResolving = true;
        PrimaryAttack();
        return true;
    }

    private bool UltimateEnergyReady => EnergySystem.IsReady(stats.energy, UltimateEnergyNeeded);

    // Energia que a ultimate pede agora (o clone usa o mesmo valor como a barra cheia dele).
    // ---------- Tooltips das skills do HUD (feedback alpha 0.3) ----------
    // slot = posição no HUD (0 primário, 1 Shift, 2 Ultimate). A base põe recarga/custo; cada herói soma as linhas
    // dele com as MESMAS contas que a skill usa (spec docs/superpowers/specs/2026-12-10-tooltips-skills-design.md).
    public virtual void DescribeSkill(int slot, List<SkillStatLine> lines)
    {
        bool comma = Loc.UsesDecimalComma;
        if (slot == 0) lines.Add(new SkillStatLine(UiStrings.SkillCooldown, SkillTooltipRules.Seconds(PrimaryCooldownSeconds, comma)));
        else if (slot == 1 && secondaryAbilityCooldown != null)
            lines.Add(new SkillStatLine(UiStrings.SkillCooldown, SkillTooltipRules.Seconds(secondaryAbilityCooldown.Duration, comma)));
        else if (slot == 2) lines.Add(new SkillStatLine(UiStrings.SkillEnergyCost, Mathf.RoundToInt(UltimateEnergyNeeded).ToString()));
    }

    private static LocString GenericSkillName(int slot) =>
        slot == 0 ? UiStrings.SkillPrimaryName : slot == 1 ? UiStrings.SkillShiftName : UiStrings.SkillUltimateName;

    // Sem especialização escolhida ainda: nome genérico e sem descrição.
    public string SkillTitle(int slot)
    {
        string generic = Loc.Ui(GenericSkillName(slot));
        var spec = AppliedSpecialization;
        if (spec == null) return generic;
        string english = spec.skillNames != null && slot < spec.skillNames.Length && !string.IsNullOrEmpty(spec.skillNames[slot]) ? spec.skillNames[slot] : generic;
        return Loc.Content(LocKeys.SkillName(spec.id, slot), english);
    }

    public string SkillDescription(int slot)
    {
        var spec = AppliedSpecialization;
        if (spec == null) return "";
        string english = spec.skillDescriptions != null && slot < spec.skillDescriptions.Length ? spec.skillDescriptions[slot] ?? "" : "";
        return Loc.Content(LocKeys.SkillDescription(spec.id, slot), english);
    }

    // Texto completo da caixa (descrição + números de agora).
    public string SkillTooltipText(int slot)
    {
        var lines = new List<SkillStatLine>();
        DescribeSkill(slot, lines);
        var shown = new List<(string, string)>(lines.Count);
        foreach (var l in lines) shown.Add((Loc.Ui(l.Label), l.Value));
        return SkillTooltipRules.Compose(SkillDescription(slot), shown);
    }

    public float UltimateEnergyNeeded => stats.maxEnergy * UltimateChargeRequiredMultiplier * Cards.Get(CardAbility.Ultimate, CardStat.Cooldown);

    // Botão/tecla do jogador (input e SkillsHUDUI) — mira com o mouse/analógico, mesmo com Auto Play.
    public void TryUseUltimate() => TryUseUltimate(AbilitySource.Player, Vector2.zero);

    // Auto Play passa AbilitySource.Auto + a mira da IA (autoAim); o mouse não entra em nada. Durante a
    // Ultimate a mira já fica travada (isAttacking -> AttackWalkSwap.AimLocked), então vale até o fim dela.
    private void TryUseUltimate(AbilitySource source, Vector2 autoAim)
    {
        if (isDead) return;
        // Sprint 21 (Druid) — só o Alce tem Ultimate com duração até hoje, então só ele
        // sobrescreve IsUltimateActive/CancelUltimate (default false/no-op, sem efeito nos
        // outros heróis). Checa ANTES do gate de energia: a energia já está zerada desde a
        // ativação (ver embaixo), então o gate bloquearia o próprio cancelamento se viesse depois.
        if (IsUltimateActive) { CancelUltimate(); return; }
        // Checa ANTES de gastar energia — sem isso, um herói que recusa a Ultimate por dentro
        // (ex.: Coruja do Druid, isAttacking de qualquer herói) ainda perdia a energia toda,
        // já que UseUltimate() é void e o "return" cedo dele é invisível pra quem chamou.
        bool byClone = UsesUltimateClone; // Ultimate por clone (2026-12-11): o herói não para nem entra na animação
        if (!(byClone ? CanCastUltimateClone() : CanUseUltimate())) return;
        if (!UltimateEnergyReady) return; // etapas 1+2 — carta de energia da Ultimate (dentro de UltimateEnergyReady)
        if (byClone && !CastUltimateClone(auto: !AutoPlayRules.ReadsPlayerAim(source)))
        {
            if (!CanUseUltimate()) return; // clone não nasceu: caminho antigo, com a trava antiga
            byClone = false;
        }
        if (!byClone)
        {
            // Releitura forçada antes de congelar — o Input System processa este clique ANTES
            // do Update() deste frame, então sem isso a mira congelaria com o valor do frame
            // ANTERIOR (podendo estar bem perto do herói se o mouse só chegou na posição final
            // no exato frame do clique), não com a posição real do mouse agora.
            if (AutoPlayRules.ReadsPlayerAim(source)) ReadPlayerAim();
            else ApplyAim(autoAim);
            UltimateFromAuto = !AutoPlayRules.ReadsPlayerAim(source);
            actionIsPrimary = false;
            UseUltimate();
        }
        GameEvents.UltimateUsed(); // Fúria Compartilhada (pets)
        stats.energy = 0f;
        GameEvents.EnergyChanged(stats.energy, stats.maxEnergy);
        ultimateEnergyLockoutRemaining = ultimateEnergyLockoutDuration;
    }

    // Ultimate Automática (carta): solta a Ultimate de graça — não gasta nem zera energia, não mexe no lockout e
    // nunca cancela uma Ultimate com duração (Alce). Mira = a do Auto Play. false = não saiu agora (tenta depois).
    public bool TryFreeUltimate()
    {
        if (isDead || isTrapped || IsUltimateActive) return false;
        if (UsesUltimateClone && CanCastUltimateClone() && CastUltimateClone(auto: true))
        {
            GameEvents.UltimateUsed(); // Fúria Compartilhada (pets)
            return true;
        }
        if (isAttacking || !CanUseUltimate()) return false;
        ApplyAim(AutoPlayUltimateAim());
        UltimateFromAuto = true;
        actionIsPrimary = false;
        UseUltimate();
        GameEvents.UltimateUsed(); // Fúria Compartilhada (pets)
        return true;
    }

    // Botão/tecla do jogador (input e SkillsHUDUI) — sempre mira com o mouse/analógico, mesmo com Auto Play.
    public void TryUseSecondaryAbility() => TryUseSecondaryAbility(AbilitySource.Player, Vector2.zero);

    // Auto Play passa AbilitySource.Auto + a mira escolhida pela IA (autoAim); o mouse não entra em nada.
    private void TryUseSecondaryAbility(AbilitySource source, Vector2 autoAim)
    {
        if (isDead) return;
        // Mesma trava que PrimaryAttack()/UseUltimate() já tinham e a Habilidade Secundária
        // não tinha — sem isso, apertar Shift em cima do fim de outra ação (Attack, Ultimate,
        // SummonPet) ainda inicia a habilidade, só que UpdateAimDirection() logo abaixo
        // também é bloqueada pela mesma isAttacking (é a mesma trava, ver o "if" dela), então
        // a releitura forçada vira no-op silencioso e a habilidade acaba usando a mira
        // CONGELADA da ação anterior (podia estar longe da mira real, ex.: o "micro-teleport"
        // do Mage e a pose errada no teleport_end — causa raiz encontrada em produção).
        // Feedback alpha 0.3: o primário é cortado (ver CutPrimaryForShift); Ultimate/outras ações seguem travando.
        if (!AttackWalkSwap.ShiftAllowed(isAttacking, actionIsPrimary)) return;
        // Só checa (IsReady), não consome mais aqui — o timer é armado depois, no Update(),
        // quando a habilidade termina de verdade (ver comentário lá e em AttackCooldown.Start()).
        if (!secondaryAbilityCooldown.IsReady) return;
        if (!HasShiftTarget()) return; // antes de tudo: não corta o primário, não dispara cartas de Shift, não gasta a recarga
        if (isAttacking && ShiftCutsPrimary) CutPrimaryForShift();
        if (AutoPlayRules.ReadsPlayerAim(source)) ReadPlayerAim();
        else ApplyAim(autoAim);
        ShiftSource = source;
        shiftAutoAim = autoAim;
        isUsingSecondaryAbility = true;
        OnShiftUsed?.Invoke(this); // catálogo de cartas
        UseSecondaryAbility();
    }

    // Shift que precisa de monstro (sugar do Blood Mage, Sangria do Ranger): false = o Shift não sai nem é consumido.
    protected virtual bool HasShiftTarget() => true;

    // Shift instantâneo (Cleric, Blood Mage, Rugido do Ranger): começa e termina na mesma chamada, então o Update() nunca
    // vê a transição ligado → desligado e a recarga não armava (bug real, 2026-12-19: o Auto Play refazia o Shift todo
    // quadro). Arma aqui. Shift recusado (Sangria sem alvo) só zera a flag, sem gastar a recarga.
    protected void EndInstantShift()
    {
        isUsingSecondaryAbility = false;
        secondaryAbilityCooldown.Start();
    }

    // Gunslinger (2026-12-19): o Shift vira o 1º tiro da próxima rajada — não corta a rajada em andamento.
    protected virtual bool ShiftCutsPrimary => true;

    // Shift no meio do ataque básico: corta o primário do mesmo jeito que a Prisão corta (cada herói já trata
    // isAttacking zerado por fora) — o cooldown do primário começa já, e a animação do Shift entra pelo Any State.
    private void CutPrimaryForShift()
    {
        isAttacking = false;
        actionIsPrimary = false;
        if (AttackWalkSwap.ClearsResolvingOnTrap(PrimaryKeepsRunningWhenTrapped)) isAttackResolving = false;
        // Bug real (Mage, 2026-12-10): Shift no mesmo quadro do clique — o AttackTrigger ainda não tinha sido
        // consumido, o Animator entrava no Shift e no quadro seguinte voltava pro ataque pelo Any State (o Shift
        // nunca terminava e caía na rede de segurança). Todo herói usa "AttackTrigger" no primário.
        if (animator != null) animator.ResetTrigger("AttackTrigger");
        OnPrimaryCutByShift();
    }

    // Herói com estado próprio no meio do primário (hitbox, fogo...) limpa aqui.
    protected virtual void OnPrimaryCutByShift() { }

    // Chamado pelo sistema de Efeitos Nocivos quando uma Prisão (ex.: teia da Spider Queen,
    // via Efeito Ice — ver Update()) começa/termina no herói — GDD Seção 33. Interrompe
    // qualquer ação em andamento na hora (igual o Die já faz hoje) e reseta as flags internas
    // de Attack/Damage, senão o jogador ficaria incapaz de agir pra sempre depois que a
    // Prisão passasse.
    // Primário que continua sozinho durante a Prisão (pulso do Rogue) — a Prisão não pode zerar
    // isAttackResolving nesse caso, senão o clique reabre no meio dele.
    protected virtual bool PrimaryKeepsRunningWhenTrapped => false;

    // showTrappedAnimation: false = só trava (Stun mostra o próprio status, não a animação de preso).
    public void SetTrapped(bool trapped, bool showTrappedAnimation = true)
    {
        isTrapped = trapped;
        if (trapped)
        {
            isAttacking = false;
            if (AttackWalkSwap.ClearsResolvingOnTrap(PrimaryKeepsRunningWhenTrapped)) isAttackResolving = false;
            isReactingToDamage = false;
            damageSpeedMultiplier = 1f;
            if (animator != null) animator.SetFloat("DamageSpeedMultiplier", 1f);
            // O Trapped corta a animação do Shift (Any State) — sem isto o evento de fim nunca chegava.
            if (isUsingSecondaryAbility && SecondaryEndsByAnimation) InterruptSecondaryAbility(byTrap: true);
        }
        if (animator != null) animator.SetBool("IsTrapped", trapped && showTrappedAnimation);
    }

    [SerializeField] private float floatingTextHeightAdjust = -0.5f; // 🔢 ajuste fino, negativo baixa o texto

    // Topo do sprite, não o pivot bruto — mesmo critério do EnemyController, pra não
    // precisar configurar um offset por herói. floatingTextHeightAdjust corrige o bounds
    // do sprite (pixel art costuma ter espaço transparente, topo "cru" fica alto demais).
    protected Vector3 GetFloatingTextSpawnPosition() =>
        spriteRenderer != null
            ? new Vector3(transform.position.x, spriteRenderer.bounds.max.y + floatingTextHeightAdjust, transform.position.z)
            : transform.position;

    // Exposto publicamente (IsDamageImmune em si é protected, cada herói sobrescreve) pra
    // quem aplica dano de fora (ex.: EnemyProjectile) saber se o TakeDamage() abaixo vai ser
    // um no-op ANTES de decidir aplicar um Efeito Nocivo (ex.: Fire) junto — sem isso, o
    // Efeito Nocivo "colava" mesmo com o dano bloqueado pela imunidade (Cambalhota do Rogue,
    // Owl do Druid, etc.), já que TakeDamage() não devolvia nenhum sinal de "bloqueei".
    // Resumo da run: a quem creditar o dano evitado pela imunidade (IsDamageImmune) deste herói.
    protected virtual string DamageImmunitySource => StatSource.Skill(1);

    public bool IsCurrentlyDamageImmune => isDead || IsDamageImmune || ResumeGrace.HeroImmune;

    // `isDirectPlayerHit` não é usado aqui (só EnemyController se importa) — existe só pra
    // bater com a assinatura de IDamageable (ver comentário lá).
    // Etapa 3: dano que o último TakeDamage de fato aplicou depois das reduções (0 se imune/morto).
    public float LastDamageTaken { get; private set; }

    public virtual void TakeDamage(float amount, bool isDirectPlayerHit = true)
    {
        LastDamageTaken = 0f;
        // Guarda contra reentrância: sem isso, dois hits antes do respawn terminar
        // disparam OnDeath() duas vezes (penalidade de -30s duplicada, PlayTransition
        // duplicado — o EasyTransition não suporta duas transições concorrentes).
        if (isDead) return;
        string attacker = StatSource.Current ?? StatSource.Other; // resumo da run: quem bateu (enemy:<prefab>)
        if (ResumeGrace.HeroImmune) return; // volta de pausa forçada (cartas/chefe): 2 s pra se situar — não conta no resumo
        // Balanceamento ×10 (spec 7): golpe do Divine God mata na hora — antes de imunidade, piscada, redução,
        // escudo, golpe único, Última Brasa e Ressurreição.
        if (DivineStrike.Active) { DieFromDivineStrike(attacker); return; }
        if (IsDamageImmune) { RunStats.AddAvoided(DamageImmunitySource, amount); return; }
        if (CardRunState.EmberInvulnerableRemaining > 0f) // catálogo de cartas — Last Ember
        {
            RunStats.AddAvoided(CardRunState.RevivalUsed && Cards.Sum(CardAbility.None, CardStat.CheatDeath) <= 0f
                ? StatSource.Shop("revival") : CardSources.For(CardStat.CheatDeath), amount);
            return;
        }

        // Balanceamento ×10 (spec 8.1): piscada visível — golpe direto durante a piscada não acerta (DoT/poça passa).
        if (HitProtectionRules.Blocks(isDirectPlayerHit, BlinkRemaining, HitVolley.Current, blinkVolleyId))
            return; // 2026-12-11 (usuário): a piscada não conta mais como "dano evitado" no resumo

        // Catálogo de cartas — Dangerous Bargain: +15% de dano recebido.
        if (Cards.Sum(CardAbility.None, CardStat.DangerousBargain) > 0f) amount *= 1f + RunSettings.Current.dangerousDamageTaken;

        // Pele Grossa/Couraça/Casco de Ferro (World Perks) — % de redução, aplicada ANTES do
        // ApplyDamage (nunca depois: reduzir o dano JÁ aplicado deixaria o herói com vida "de
        // volta", o que pareceria cura, não redução). GetConditionalDamageReductionPercent
        // (ex.: Fúria Protetora do Barbarian, só durante o Shift) se acumula com a de Mundo,
        // nunca substitui — por isso os 2 "if" separados, não um só somado antes do clamp.
        // Etapa 3: Iron Plate/Iron Will (cartas DamageTaken) somam com a de Mundo, com teto (RunSettings).
        // Balanceamento ×10 (spec 5): cada redução vale sobre o que sobra, sem teto (antes: soma com teto de 75%).
        float reductionFactor = CardReductionFactor;
        if (reductionFactor < 1f)
        {
            float before = amount;
            amount *= reductionFactor;
            RecordSummedReduction(before - amount);
        }
        float conditionalReduction = GetConditionalDamageReductionPercent();
        if (conditionalReduction > 0f)
        {
            float before = amount;
            amount *= 1f - Mathf.Clamp01(conditionalReduction / 100f);
            RunStats.AddAvoided(StatSource.Skill(1), before - amount);
        }
        float avatarFactor = AvatarRules.DamageTakenFactor(CardRunState.AvatarScale); // Avatar: gigante toma -50% (fora do teto de redução)
        if (avatarFactor < 1f) RunStats.AddAvoided(CardSources.For(CardStat.Avatar), amount * (1f - avatarFactor));
        amount *= avatarFactor;
        LastDamageTaken = amount;

        // Escudo (ex.: Último Fôlego do Barbarian) absorve ANTES do HP — mesma ordem do resto
        // (redução de % primeiro, escudo absorve o que sobrar, só então o HP perde o resto).
        if (shieldAmount > 0f)
        {
            float absorbed = Mathf.Min(shieldAmount, amount);
            shieldAmount -= absorbed;
            Sfx.Play(shieldAmount <= 0f ? SoundId.ShieldBreak : SoundId.ShieldAbsorb); // sistema de som
            amount -= absorbed;
            RunStats.AddAvoided(shieldSource, absorbed);
        }
        // Balanceamento ×10 (spec 8.2): com a vida cheia, um golpe direto sozinho tira no máximo 90% da vida máxima.
        if (isDirectPlayerHit)
        {
            float capped = HitProtectionRules.CapOneShot(amount, stats.health, EffectiveMaxHealth);
            if (capped < amount) { RunStats.AddAvoided(StatSource.OneShotGuard, amount - capped); amount = capped; }
        }
        RunStats.AddTaken(attacker, Mathf.Min(amount, stats.health)); // resumo: só o que de fato saiu da vida
        // Daqui pra baixo o golpe já foi contado: reações ao dano (espinhos, cartas de "ao levar dano") não são do
        // atacante — sem fonte, cada uma usa a própria (ou cai na regra padrão do HeroDamage).
        using var reactionSource = StatSource.Push(null);

        float healthBeforeHit = stats.health;
        stats.health = HealthSystem.ApplyDamage(stats.health, amount);
        if (HitProtectionRules.StartsBlink(isDirectPlayerHit, healthBeforeHit - stats.health))
        {
            BlinkRemaining = HitProtectionRules.BlinkSeconds;
            blinkVolleyId = HitVolley.Current;
        }

        // Segunda Chance (World Perk, Seção 8, item 30) — 1x por dia, sobrevive com 1 HP a um
        // hit que mataria. Checado AQUI (depois do ApplyDamage, antes do IsDead abaixo) pra
        // nunca interferir com hits não-fatais, só o golpe que realmente zeraria a vida.
        if (SegundaChanceUnlocked && !segundaChanceUsedToday && HealthSystem.IsDead(stats.health))
        {
            segundaChanceUsedToday = true;
            stats.health = 1f;
            RunStats.AddEscape(); // resumo da run
        }

        // Renascimento do Mage (redesenhado 2026-11-13) — mesmo efeito do Segunda Chance acima,
        // flag própria (exclusiveSecondChanceUsedToday) pra poder empilhar com ele: se o Mage
        // tiver os 2 perks, a 1ª morte do dia consome 1 flag, a 2ª consome a outra, só a 3ª mata
        // de verdade. Checado DEPOIS do Segunda Chance de propósito (não importa a ordem — os 2
        // só setam stats.health = 1f quando IsDead, nunca os dois no mesmo hit: o 1º já tira o
        // "IsDead" antes do 2º ser avaliado).
        if (HasExclusiveSecondChance && !exclusiveSecondChanceUsedToday && HealthSystem.IsDead(stats.health))
        {
            exclusiveSecondChanceUsedToday = true;
            stats.health = 1f;
            RunStats.AddEscape(); // resumo da run
        }

        // Catálogo de cartas — Last Ember: evita a morte 1x a cada N segundos de run e dá invulnerabilidade curta.
        float ember = Cards.Sum(CardAbility.None, CardStat.CheatDeath);
        if (ember > 0f && HealthSystem.IsDead(stats.health)
            && CardRunState.RunSeconds - CardRunState.LastEmberTime >= RunSettings.Current.lastEmberCooldown)
        {
            CardRunState.LastEmberTime = CardRunState.RunSeconds;
            RunStats.AddEscape(); // resumo da run
            stats.health = EffectiveMaxHealth * Mathf.Min(1f, ember);
            CardRunState.EmberInvulnerableRemaining = RunSettings.Current.lastEmberInvulnerable;
            Sfx.Play(SoundId.ExtraLife); // sistema de som
            CardVfx.Play(RunSettings.Current.vfxEmberBurst, transform.position); // explosão de fogo em volta do herói
            if (statusEffectController != null) statusEffectController.ResetTint(); // reviveu: Status volta ao branco
        }

        // Loja permanente — Ressurreição: 1x por run, depois do Last Ember (só se ele não salvou): volta
        // com 50% da vida e a mesma invulnerabilidade curta. O herói nunca entra no estado de morto.
        if (PermanentBonuses.HasRevival && !CardRunState.RevivalUsed && HealthSystem.IsDead(stats.health))
        {
            CardRunState.RevivalUsed = true;
            RunStats.AddEscape(); // resumo da run
            Sfx.Play(SoundId.ExtraLife); // sistema de som — Ressurreição
            stats.health = EffectiveMaxHealth * RevivalHealthPercent;
            CardRunState.EmberInvulnerableRemaining = RunSettings.Current.lastEmberInvulnerable;
            if (statusEffectController != null) statusEffectController.ResetTint(); // reviveu: Status volta ao branco
        }

        GameEvents.HealthChanged(stats.health, EffectiveMaxHealth);
        // isDirectPlayerHit não importa aqui (isPlayer=true) — valor fixo, nunca lido pelo HitFeelController nesse caso.
        GameEvents.DamageTaken(GetFloatingTextSpawnPosition(), amount, isPlayer: true, isDirectPlayerHit: isDirectPlayerHit);
        if (isDirectPlayerHit && amount > 0f && !HealthSystem.IsDead(stats.health)) OnHeroDirectDamaged?.Invoke(this, amount);

        // Golpe fatal vai direto pro DieTrigger — não dispara Damage no mesmo frame que
        // já vai morrer.
        if (HealthSystem.IsDead(stats.health)) { OnDeath(); return; }
        // isTrapped: sem Trapped -> Damage no grafo, um DamageTrigger disparado preso ficaria armado e só
        // dispararia (fora de hora) quando o Trapped terminasse. DoT/aura também toca a animação (2026-12-11);
        // o herói anda durante ela.
        switch (HeroHitReactionRules.For(isAttacking || HitOnlyFlashes, isTrapped, isReactingToDamage))
        {
            case HeroHitReaction.Flash: TriggerDamageFlash(); break;
            case HeroHitReaction.Accelerate: AccelerateDamageReaction(); break;
            default: StartDamageReaction(); break;
        }
    }

    // Balanceamento ×10 (spec 7 + 8): piscada após o golpe direto e morte pelo Divine God.
    public float BlinkRemaining { get; private set; }
    private int blinkVolleyId;

    private void DieFromDivineStrike(string attacker)
    {
        LastDamageTaken = stats.health;
        RunStats.AddTaken(attacker, stats.health);
        float lost = stats.health;
        stats.health = 0f;
        BlinkRemaining = 0f;
        GameEvents.HealthChanged(stats.health, EffectiveMaxHealth);
        GameEvents.DamageTaken(GetFloatingTextSpawnPosition(), lost, isPlayer: true, isDirectPlayerHit: true);
        OnDeath();
    }

    // Wrapper público só pro HeroProjectile (Cima #26 do Barbarian, "Renovação de Batalha") —
    // Heal() em si fica protected de propósito (só o próprio herói decide curar a si mesmo);
    // o projétil não é um HeroController, precisa deste ponto de entrada dedicado.
    public void HealFromProjectile(float amount)
    {
        using var statSource = StatSource.Push(StatSource.Current ?? StatSource.Perk); // resumo: perk de cura por acerto da Ultimate
        Heal(amount);
    }

    // Centraliza toda cura de qualquer herói (Cleric.ApplyHealWave, regeneração do Ranger,
    // etc.) — clamp em maxHealth, GameEvents.HealthChanged e o Floating Combat Text de cura
    // (verde, com "+") num só lugar, em vez de cada herói duplicar essa lógica.
    // showFloatingText=false pra regen PASSIVO/contínuo (tick todo frame, ver UpdateHpRegen() e
    // o regen do Shift do Barbarian) — achado real do usuário: cada frame curava uma fração de
    // HP (ex. 0,016 de 1/segundo), sempre "> 0f", então o texto flutuante disparava a CADA
    // FRAME (60x/s), cada um arredondado pra exibir "+0" (visualmente parecia bugado/não
    // curava nada) e ainda lagava o jogo de tanto spawnar objeto. Cura de verdade (Cleric,
    // lifesteal, poção) continua com texto — só o drip passivo fica silencioso (a barra de HP
    // já mostra a cura subindo suave, não precisa do texto por frame).
    // Devolve o quanto curou de verdade (clampado) — UpdateHpRegen() usa isso pra acumular e
    // mostrar 1 texto só de tempos em tempos, em vez de a cada frame.
    protected float Heal(float amount, bool showFloatingText = true, bool roundWhole = true)
    {
        // Cura de verdade (com texto) é inteira, pra cima, mínimo 1 (HealRules). O drip por frame
        // (showFloatingText=false) fica fracionado — senão 0,016/frame viraria 1/frame (60 HP/s).
        // roundWhole=false: quem chama já arredondou (cura de carta com o debuff do mapa = meio ponto).
        if (VoidEventState.Active(VoidEvent.NoHeal)) return 0f; // The Void: evento Sem cura
        if (showFloatingText && roundWhole) amount = HealRules.Whole(amount);
        float healthBefore = stats.health;
        stats.health = Mathf.Min(EffectiveMaxHealth, stats.health + amount);
        GameEvents.HealthChanged(stats.health, EffectiveMaxHealth);

        // Mostra só o que realmente curou — evita "+50" quando faltava 3 de vida.
        float actualHealed = stats.health - healthBefore;
        RunStats.AddHeal(StatSource.Current, actualHealed, amount - actualHealed); // resumo da run: cura por fonte + desperdiçada
        if (showFloatingText && actualHealed > 0f) GameEvents.HealReceived(GetFloatingTextSpawnPosition(), actualHealed);
        return actualHealed;
    }

    private void StartDamageReaction()
    {
        isReactingToDamage = true;
        damageSpeedMultiplier = 1f;
        damageReactionElapsed = 0f;
        // Não confiar no valor default do parâmetro no Animator (Unity cria Float novo com
        // default 0, não 1 — mesmo bug já visto no Bestiário) antes de disparar o Trigger.
        if (animator != null) animator.SetFloat("DamageSpeedMultiplier", 1f);
        AnimatorTrigger("DamageTrigger");
    }

    // Cada hit recebido enquanto ainda está reagindo ao anterior acelera a animação de
    // dano em vez de simplesmente reiniciá-la ou ignorá-la — passado o teto, sai da reação
    // na marra (Play direto), sem esperar o Animator: a prioridade aqui é devolver o
    // controle de movimento pro jogador o quanto antes.
    private void AccelerateDamageReaction()
    {
        damageSpeedMultiplier += damageSpeedStepPerHit;

        if (damageSpeedMultiplier >= maxDamageSpeedMultiplier)
        {
            isReactingToDamage = false;
            damageSpeedMultiplier = 1f;
            if (animator != null)
            {
                animator.SetFloat("DamageSpeedMultiplier", 1f);
                bool wantsToMove = moveInput.sqrMagnitude > 0.0001f;
                animator.Play(wantsToMove ? "Walk" : "Idle", 0, 0f);
            }
            return;
        }

        if (animator != null) animator.SetFloat("DamageSpeedMultiplier", damageSpeedMultiplier);
    }

    // Unity sobrecarrega "==" / "!=" pra detectar objetos destruídos/inexistentes, mas o
    // operador "?." do C# ignora essa sobrecarga — todo acesso ao animator passa por
    // "!= null" explícito, nunca "?." (mesma regra do EnemyController).
    // Blend tree de direção (FreeformDirectional2D): a Unity dispara o Animation Event de TODO clipe com
    // peso > 0, e as direções vizinhas da mira ficam com peso residual (1e-7 a 2e-4) — o mesmo evento chega
    // 2-3x. Bug real (Mage, 2026-11-30): teleporte soltava 3 projéteis e deixava o TeleportArriveTrigger
    // armado (próximo Shift pulava direto pro teleport_end, sem sair do lugar), e o fogo contava 3 checagens
    // por animação (Lasting Flames terminava no 1º ciclo). Handler com parâmetro AnimationEvent: só aceita
    // o evento do clipe principal. Chamada direta por código (sem evento) passa sempre.
    // Evento de blend tree: vale só o do PRIMEIRO clipe de maior peso (MainClipRules). O antigo "peso >= 0,5" descartava
    // TODOS com a mira em (0,0) (4 clipes a 0,25 — cursor em cima do herói) e o pet do Mage nunca nascia (2026-12-08).
    private readonly System.Collections.Generic.List<AnimatorClipInfo> mainClipInfos = new();
    private readonly System.Collections.Generic.List<float> mainClipWeights = new();

    protected bool FromMainClip(AnimationEvent e)
    {
        if (e == null || animator == null) return true;
        var clip = e.animatorClipInfo.clip;
        animator.GetCurrentAnimatorClipInfo(0, mainClipInfos);
        int index = IndexOfClip(clip);
        if (index < 0) { animator.GetNextAnimatorClipInfo(0, mainClipInfos); index = IndexOfClip(clip); }
        if (index < 0) return e.animatorClipInfo.weight >= 0.5f; // clipe fora do layer 0: critério antigo
        mainClipWeights.Clear();
        for (int i = 0; i < mainClipInfos.Count; i++) mainClipWeights.Add(mainClipInfos[i].weight);
        return MainClipRules.IsMain(index, mainClipWeights);
    }

    private int IndexOfClip(AnimationClip clip)
    {
        for (int i = 0; i < mainClipInfos.Count; i++) if (mainClipInfos[i].clip == clip) return i;
        return -1;
    }

    protected void AnimatorTrigger(string trigger)
    {
        // Herói morto só aceita o DieTrigger: qualquer outro (Update dos heróis depois da morte — fim
        // de camuflagem/coruja/pulso, pet, escudo automático, ataque segurado) tiraria o herói da
        // animação de morte pelas transições AnyState (bug real, Ranger com Bleed, 2026-11-26).
        // Seguro: herói morto nunca revive, é recriado do zero no respawn.
        if (isDead && trigger != "DieTrigger") return;
        if (animator == null) return;
        // Golpe sofrido no mesmo quadro: o DamageTrigger armado cortaria a ação nova (HeroHitReactionRules).
        if (HeroHitReactionRules.CancelsPendingDamage(trigger)) animator.ResetTrigger("DamageTrigger");
        animator.SetTrigger(trigger);
    }

    // Baú deu gold (ChestRewardSystem — nunca no caminho popup, decisão explícita do usuário).
    // Mathf.Max, não atribuição direta: se já estava tocando (ex.: 2 baús muito próximos, raro
    // nesta fase mas possível) não reinicia o timer pra um valor menor.
    public void ShowGoldStatusFor(float duration) => goldStatusTimer = Mathf.Max(goldStatusTimer, duration);

    // Chamado por VendorCart.Update() todo frame, refletindo se ainda tem item voando/
    // enfileirado pro carrinho — nenhum timer próprio aqui, a duração É literalmente "enquanto
    // isso for true".
    public void SetVendorGoldStatusActive(bool active) => vendorGoldStatusActive = active;

    private void UpdateGoldStatus()
    {
        if (goldStatusTimer > 0f) goldStatusTimer -= Time.deltaTime;

        bool shouldShow = goldStatusTimer > 0f || vendorGoldStatusActive;
        if (statusGoldIndicator != null && statusGoldIndicator.activeSelf != shouldShow)
            statusGoldIndicator.SetActive(shouldShow);
    }

    // Balanceamento ×10 (spec 9): curas contínuas em % da vida máxima por segundo, curadas TODO quadro (sem texto)
    // e mostradas num texto só a cada hpRegenTextInterval. Fontes: Regeneração da loja, Everliving Heart, Reaper's
    // Feast / Crimson Pact / Vital Bond (enquanto a janela de 3 s está aberta) e os World Perks antigos de regen.
    // Cartas sofrem o debuff de cura do mapa; a loja não. Tudo passa pelo teto de HealContinuous.
    [SerializeField] private float hpRegenTextInterval = 2f;
    private float hpRegenTextElapsed;
    private float hpRegenTextAccumulator;

    // Regeneração própria do herói (fração da vida máxima por segundo), somada à da loja/cartas — mesmo teto e mesmo
    // texto a cada 2 s. Ex.: Benediction do Cleric (2026-12-11). Default: nada.
    protected virtual float HeroRegenPercentPerSecond => 0f;
    // Bônus de chance de crítico que o próprio herói soma nos golpes (Gunslinger Deadeye) — a aba Status mostra igual.
    public virtual float CritChanceBonus => 0f;

    private void UpdateHpRegen()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        CardRunState.ReaperCooldown = Mathf.Max(0f, CardRunState.ReaperCooldown - dt);
        CardRunState.CrimsonWindow = HealRules.Window(CardRunState.CrimsonWindow, false, dt);
        CardRunState.VitalWindow = HealRules.Window(CardRunState.VitalWindow, false, dt);

        float max = EffectiveMaxHealth;
        float map = MapRun.Modifiers.healMultiplier;
        float healed = 0f;
        float regen = RegenPercentPerSecond;
        if (regen > 0f) using (StatSource.Push(StatSource.Regen)) healed += HealContinuous(max * regen * dt);
        healed += WindowRegen(CardRunState.CrimsonWindow, CardStat.Lifesteal, max * map * dt);
        healed += WindowRegen(CardRunState.VitalWindow, CardStat.VitalBond, max * map * dt);

        hpRegenTextAccumulator += healed;
        hpRegenTextElapsed += dt;
        if (hpRegenTextElapsed < hpRegenTextInterval) return;
        hpRegenTextElapsed = 0f;
        if (hpRegenTextAccumulator >= 1f)
        {
            GameEvents.HealReceived(GetFloatingTextSpawnPosition(), hpRegenTextAccumulator);
            CardVfx.HealSpark(this, hpRegenTextAccumulator); // Heal dos status 1 vez por texto
        }
        hpRegenTextAccumulator = 0f;
    }

    private float WindowRegen(float window, CardStat stat, float maxTimesDt)
    {
        if (window <= 0f) return 0f;
        int level = Cards.Level(CardAbility.None, stat);
        if (level <= 0) return 0f;
        using (StatSource.Push(CardSources.For(stat))) return HealContinuous(maxTimesDt * HealRules.RegenPercent(level));
    }

    // Teto das curas contínuas (spec 9): no máximo 8% da vida máxima por segundo somando TODAS as fontes contínuas
    // (inclusive as de perk dos heróis, como a regeneração do Shift do Barbarian e a do Ranger). Orçamento por quadro;
    // o que passar vai como "desperdiçada" no resumo. Sem texto (quem chama decide).
    private int continuousBudgetFrame = -1;
    private float continuousBudget;

    protected float HealContinuous(float amount)
    {
        if (amount <= 0f) return 0f;
        if (continuousBudgetFrame != Time.frameCount)
        {
            continuousBudgetFrame = Time.frameCount;
            continuousBudget = HealRules.ContinuousCapPerSecond * EffectiveMaxHealth * Time.deltaTime;
        }
        float allowed = Mathf.Min(amount, continuousBudget);
        continuousBudget -= allowed;
        if (amount > allowed) RunStats.AddHeal(StatSource.Current, 0f, amount - allowed);
        return allowed > 0f ? Heal(allowed, showFloatingText: false) : 0f;
    }

    // Etapa 3 — dano base dos efeitos de item (Blast Charm): o do ataque primário com os bônus de
    // primário e de cartas, sem crítico. Heróis com fórmula própria sobrescrevem.
    public virtual float EffectsBaseDamage => stats.damage * PrimaryDamageMultiplier * Cards.Get(CardAbility.Primary, CardStat.Damage) * CentralDamageMultiplier;

    // Resumo da run: a redução somada (Mundo + cartas DamageTaken + cartas de estado + loja) divide o evitado
    // na proporção de cada parte (RunStatsRules.SplitProportional).
    private static readonly List<float> reductionParts = new();

    // Fator do golpe recebido (perks de Mundo + efeitos de carta ligados + loja + cartas de dano recebido). Um ponto só:
    // o TakeDamage usa isto e a aba Status da pausa também (UI fase 3, 2026-12-18).
    public float CardReductionFactor
    {
        get
        {
            reductionParts.Clear();
            reductionParts.Add(DamageReductionPercent / 100f);
            foreach (var (_, value) in HeroStateCardEffects.ExtraReductionParts) reductionParts.Add(value);
            reductionParts.Add(PermanentBonuses.ArmorAdd); // loja permanente (Armor)
            return HeroStatSheet.DamageTakenFactor(reductionParts, Cards.Remainder(CardAbility.None, CardStat.DamageTaken));
        }
    }

    // Regeneração contínua (% da vida máxima por segundo) — a mesma do tick de cura e da aba Status.
    public float RegenPercentPerSecond => HeroStatSheet.RegenPercent(PermanentBonuses.RegenLevel,
        Cards.Level(CardAbility.None, CardStat.Regen), MapRun.Modifiers.healMultiplier, HpRegenPercentPerSecond, HeroRegenPercentPerSecond);

    // Recarga do ataque básico (perks × loja × cartas), a mesma do SetPrimaryCooldownMultiplier.
    public float PrimaryCooldownMultiplier => attackCooldown != null ? attackCooldown.DurationMultiplier : 1f;
    private static readonly List<string> reductionSources = new();
    private static readonly List<float> reductionWeights = new();
    private void RecordSummedReduction(float avoided)
    {
        if (avoided <= 0f) return;
        reductionSources.Clear(); reductionWeights.Clear();
        reductionSources.Add(StatSource.Perk); reductionWeights.Add(DamageReductionPercent / 100f);
        foreach (var (cardId, value) in Cards.Contributions(CardAbility.None, CardStat.DamageTaken))
        { reductionSources.Add(StatSource.Card(cardId)); reductionWeights.Add(value); }
        foreach (var (stat, value) in HeroStateCardEffects.ExtraReductionParts)
        { reductionSources.Add(CardSources.For(stat)); reductionWeights.Add(value); }
        reductionSources.Add(StatSource.Shop("armor")); reductionWeights.Add(PermanentBonuses.ArmorAdd);
        var parts = RunStatsRules.SplitProportional(avoided, reductionWeights);
        for (int i = 0; i < parts.Length; i++) RunStats.AddAvoided(reductionSources[i], parts[i]);
    }

    // Golpe melee de um inimigo no herói. Os espinhos antigos (Thorn Mail) saíram no catálogo de
    // cartas; o Thornwake Armor reage a qualquer dano direto recebido (ver HeroStateCardEffects).
    public static void HitByMelee(EnemyController attacker, HeroController hero, float amount)
    {
        if (hero == null) return;
        hero.LastDamageTaken = 0f; // override que absorve tudo sem chamar a base (escudo do Paladin) = 0
        using var statSource = StatSource.Push(attacker != null ? attacker.StatSourceId : null); // resumo: quem bateu
        hero.TakeDamage(amount);
    }

    public static readonly Color DamageFlashColor = new(1f, 0.35f, 0.35f);

    // Avatar (carta, 2026-12-10): herói dourado enquanto gigante. A cor "de repouso" troca; o flash de dano volta pra ela.
    public static readonly Color AvatarGlowColor = new(1f, 0.85f, 0.4f);
    private bool avatarGlow;
    private Color RestColor => avatarGlow ? AvatarGlowColor : spriteOriginalColor;

    public void SetAvatarGlow(bool on)
    {
        if (avatarGlow == on) return;
        avatarGlow = on;
        if (spriteRenderer != null && damageFlashTimer <= 0f) spriteRenderer.color = RestColor;
    }

    private void TriggerDamageFlash()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.color = DamageFlashColor; // etapa 5: vermelho (o branco quase não aparecia)
        damageFlashTimer = DamageFlashDuration;
    }

    // Timer manual em vez de Coroutine — Coroutine não respeita GameplayGate (Sprint 13):
    // o flash continuaria contando e revertendo a cor durante a pausa.
    // Pisca enquanto dura a proteção da volta de pausa (ResumeGrace) — só o alfa, pra não brigar
    // com a cor do flash de dano.
    private const float ResumeBlinkPeriod = 0.2f; // 🔢
    private const float HitBlinkPeriod = 0.1f;    // 🔢 piscada após o golpe (~10 Hz)
    private bool resumeBlinking;

    private void UpdateResumeGraceBlink()
    {
        if (spriteRenderer == null) return;
        // Balanceamento ×10 (spec 8.1): a piscada após o golpe usa o mesmo pisca-pisca, mais rápido.
        bool grace = ResumeGrace.HeroImmune;
        bool blink = (grace || BlinkRemaining > 0f) && Instance == this;
        if (!blink && !resumeBlinking) return;
        resumeBlinking = blink;
        float remaining = grace ? ResumeGrace.HeroImmuneRemaining : BlinkRemaining;
        float period = grace ? ResumeBlinkPeriod : HitBlinkPeriod;
        var c = spriteRenderer.color;
        c.a = blink && Mathf.Repeat(remaining, period) < period * 0.5f ? 0.35f : spriteOriginalColor.a;
        spriteRenderer.color = c;
    }

    private void UpdateDamageFlash()
    {
        if (damageFlashTimer <= 0f) return;
        damageFlashTimer -= Time.deltaTime;
        if (damageFlashTimer <= 0f && spriteRenderer != null) spriteRenderer.color = RestColor;
    }

    // GDD Seção 11 — "Morte: ordem de eventos". Os passos 1-4 são só estado/dado, acontecem
    // na hora; o passo 5 (transição + teleporte) é visual e só acontece quando o clipe "die"
    // termina de tocar de verdade — ver AnimationDieEndEvent().
    private void OnDeath()
    {
        isDead = true;
        IsDying = true; // trava WorldPopulationManager/WorldBossSpawnManager até o herói novo nascer (GameplayBootstrap.SpawnHero)
        isAttacking = false; // sem isso, um herói morto no meio de uma ação renasceria sem poder agir de novo (PrimaryAttack/UseUltimate ignoram clique enquanto isAttacking)
        isAttackResolving = false;
        isReactingToDamage = false;
        damageSpeedMultiplier = 1f;
        isTrapped = false; // mesmo motivo — morrer preso não pode renascer incapaz de agir
        isUsingSecondaryAbility = false;
        IsPlayerUntargetable = false; // sem isso, morrer camuflado deixaria os monstros cegos pro respawn inteiro
        MiniBossSeesUntargetable = false;
        // 2026-12-10 (usuário): morrer encerra o Avatar (tamanho normal, sem brilho) e some com o clone.
        CardRunState.EndAvatar();
        SetAvatarGlow(false);
        var summoner = GetComponent<CompanionSummoner>();
        if (summoner != null) summoner.DespawnClones();
        Velocity = Vector2.zero; // sem isso, o herói morto em movimento deixaria todo monstro prevendo um ponto fantasma até o respawn mexer de novo
        if (animator != null)
        {
            animator.SetFloat("DamageSpeedMultiplier", 1f);
            animator.SetBool("IsTrapped", false);
        }
        dieElapsed = 0f;
        dieHandled = false;

        // Efeito Nocivo ativo (ex.: Fire) não pode sobreviver congelado até o respawn — sem
        // isso, Update() parava de chamar Tick() (guarda de isDead acima) e o efeito voltava
        // sozinho depois do respawn, como se nunca tivesse morrido (bug real).
        if (statusEffectController != null) statusEffectController.ClearAllEffects();

        // 1. Cancela estados temporários — hook pra ultimates com duração/transformações e
        // pra pets de kit (GDD: "ao morrer o herói, o pet retorna junto na transição"). Roda
        // ANTES do DieTrigger de propósito: o Alce do Druid troca o runtimeAnimatorController
        // de volta pro humano aqui dentro — se o Trigger disparasse antes, pegaria o
        // controller errado (sem estado "Die"), viraria no-op, e a troca de controller logo
        // em seguida resetaria o Trigger já "gasto" sem nunca tocar animação de morte nenhuma.
        OnHeroDeath();
        transform.localScale = Vector3.one * BaseScale * CardSizeFactor; // Avatar acabou: tamanho normal (depois do Druid voltar a humano)

        // Todo trigger ainda armado (Attack/Ultimate/Shift/Pet disparados neste mesmo frame)
        // sai antes do DieTrigger — senão ele tira o herói do die no frame seguinte via AnyState
        // e a animação de morte nunca termina (bug real, ver AnimatorTriggerUtility). Depois do
        // OnHeroDeath() de propósito: o Druid troca de controller lá dentro.
        AnimatorTriggerUtility.ResetAllTriggers(animator);
        AnimatorTrigger("DieTrigger");
        Debug.Log("[HeroController] Morreu — aguardando Animation Event de fim do die...");

        // 2. Destrói loot carregado
        BagController.Instance.Bag.Clear();
        GameEvents.BagChanged(BagController.Instance.Bag);

        // DIAGNÓSTICO TEMPORÁRIO (2026-11-14) — usuário reportou que, depois de um retry por
        // morte, a Bag aparece cheia de loot de antes da morte. Confirma aqui, no instante exato
        // logo após Clear(), quantos slots ainda têm item (deveria ser sempre 0). Remover depois
        // de confirmado.
        int slotsAindaCheiosAposClear = 0;
        foreach (var slot in BagController.Instance.Bag.Slots)
            if (!slot.IsEmpty) slotsAindaCheiosAposClear++;
        Debug.Log($"[DEBUG Bag] Logo após Bag.Clear() em OnDeath(): {slotsAindaCheiosAposClear} slot(s) ainda com item (deveria ser 0).");

        // 3. Zera Energia da Ultimate
        stats.energy = 0f;
        GameEvents.EnergyChanged(stats.energy, stats.maxEnergy);

        // 4. Reseta o mundo (monstro/projétil/loot somem na hora) — de propósito IMEDIATO, não
        // espera a animação de morte terminar (pedido do usuário: monstro/projétil continuando
        // em cena enquanto o "Die" toca ficava estranho). NÃO abre a Loja ainda — isso é
        // DayResolver.EndRunAfterDeath(), chamado só depois que a animação termina de
        // verdade (AnimationDieEndEvent) — o jogador precisa VER o "Die" primeiro.
        DayResolver.ResolvePlayerDeath();
    }

    // Chamado por um Animation Event no último frame do clipe "die" (mesmo padrão do
    // EnemyController) — a animação é a fonte de verdade do timing.
    //
    // GDD Deadline 8.1, Seção 3 (revisado 2x — achados reais do usuário):
    // 1ª revisão: antes, isto reposicionava a MESMA instância de volta na origem com HP cheio
    // ("Respawn"). Agora só destrói — a instância que volta da Loja é sempre 100% nova
    // (GameplayBootstrap.RespawnHeroFresh(), chamado por ShopHandler.ProceedFromShop()), nunca
    // a mesma reaproveitada — evita valores só aplicados no Instantiate/Start (ex.: size)
    // ficarem presos no estado antigo até um New Game do zero.
    // 2ª revisão: o reset do MUNDO (DayResolver.ResolvePlayerDeath()) é imediato, em OnDeath()
    // (passo 4) — só a troca de GameState pra abrir a Loja (EndRunAfterDeath) mora aqui,
    // depois que a animação termina de verdade (evento real ou timeout de segurança, tanto faz).
    public virtual void AnimationDieEndEvent()
    {
        if (dieHandled) return; // proteção — evento + timeout de segurança não chamam Destroy() duas vezes
        dieHandled = true;

        DayResolver.EndRunAfterDeath(); // D9.5 — a morte encerra a run (resumo total -> menu)
        Destroy(gameObject);
    }

    protected abstract void PrimaryAttack();
    protected abstract void UseUltimate();
    protected abstract void UseSecondaryAbility();

    // Default true — cada herói que tem alguma janela em que a própria Ultimate não pode
    // rodar (isAttacking de qualquer um, isUsingSecondaryAbility do Druid enquanto Coruja)
    // sobrescreve isso, em vez de só dar "return" por dentro de UseUltimate(). TryUseUltimate()
    // checa ANTES de gastar energia — um "return" só de dentro de UseUltimate() não seria
    // visto por quem chamou, e a energia seria gasta de qualquer jeito.
    protected virtual bool CanUseUltimate() => true;

    // Default true — todo herói existente sempre "faz alguma coisa" ao atacar (projétil,
    // golpe etc.), então o clique sempre gasta o cooldown. Só o Cleric sobrescreve: sem
    // monstro no raio de ataque, PrimaryAttack() não faz nada (exceção de MVP, Sprint 23),
    // e sem esse hook o cooldown seria gasto à toa, deixando o Cleric "travado" por até 1
    // cooldown inteiro assim que um monstro aparecesse no raio logo depois do clique.
    protected virtual bool ShouldConsumeCooldownOnAttack() => true;

    // Blood Mage Sacrifício (2026-12-12): sem vida para pagar o disparo → não ataca (botão do ataque escuro no HUD).
    protected virtual bool PrimaryBlocked => false;

    // Passada de DoT (2026-12-14): pilhas de base dos DoTs do herói (DotCardEffects soma a Blight Crucible em cima).
    // Specs de DoT devolvem DotStackRules.DotSpecBaseStacks.
    public virtual int SpecDotStacks => 1;
    public bool IsPrimaryBlocked => PrimaryBlocked;

    // Perda de vida DIRETA (custo do Sacrifício): fora do TakeDamage — sem piscada, escudo, golpe único, número de dano
    // nem "dano sofrido" no resumo. Nunca mata (piso 1).
    public void LoseHealthDirect(float amount)
    {
        if (amount <= 0f || isDead) return;
        stats.health = Mathf.Max(1f, stats.health - amount);
        GameEvents.HealthChanged(stats.health, EffectiveMaxHealth);
    }

    // Default false — Sprint 29 (Assassin): permite pular o cooldown do primário INTEIRO
    // durante a forma sombria (Thousand Blades encadeia sem espera nenhuma), não só "não
    // consome num clique que não fez nada" (isso já é ShouldConsumeCooldownOnAttack). Sem
    // efeito em nenhum outro herói — !isAttacking no Update() já impede 2 ações ao mesmo tempo,
    // então isto só remove a ESPERA entre uma ação e a próxima, nunca a sobreposição.
    protected virtual bool IsAttackCooldownBypassed() => false;

    // Default false — só heróis cuja Habilidade Secundária esconde/transforma o jogador de
    // verdade (camuflagem do Ranger, teleporte do Mage, Coruja do Druid) sobrescrevem isso.
    // Cobre um caso que IsPlayerUntargetable sozinho não cobre: um Slime de dano por contato
    // não "escolhe" o jogador como alvo, só bate por estar encostado fisicamente — sem essa
    // trava direto no TakeDamage(), o dano de contato (ou de um golpe que já estava a
    // caminho) ainda contava mesmo com o jogador "escondido"/em transição.
    protected virtual bool IsDamageImmune => false;

    // Default no-op — só heróis com habilidade cancelável (ex.: camuflagem do Ranger)
    // sobrescrevem isso. Sem override, apertar Shift de novo em habilidade não-cancelável
    // simplesmente não faz nada (não reinicia, não interrompe).
    protected virtual void CancelSecondaryAbility() { }

    // Sprint 21 (Druid) — par simétrico a CancelSecondaryAbility, só que pra Ultimate. Default
    // false/no-op — só o Alce (única Ultimate com duração até hoje) sobrescreve. A GDD pede
    // "cancelamento manual" (apertar o botão de Ultimate de novo enquanto ativa cancela), mesma
    // UX que Shift já usa pra Habilidade Secundária.
    protected virtual bool IsUltimateActive => false;

    protected virtual void CancelUltimate() { }

    // Chamado no início de OnDeath(), antes de qualquer outra limpeza. Default no-op — só
    // heróis com estado que precisa ser desfeito na morte (ex.: pet do Mage/Blood Mage)
    // sobrescrevem isso.
    protected virtual void OnHeroDeath() { }

    // Gizmo de debug (Scene, objeto selecionado) — mesmo padrão do showAttackRadiusGizmo do
    // EnemyController. virtual (não private) pra heróis que já têm o próprio OnDrawGizmosSelected
    // (ex.: Cleric) poderem chamar base.OnDrawGizmosSelected() e somar os dois.
    [SerializeField] private bool showPickupRadiusGizmo = false;

    protected virtual void OnDrawGizmosSelected()
    {
        if (!showPickupRadiusGizmo) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, basePickupRadius);
    }
}
