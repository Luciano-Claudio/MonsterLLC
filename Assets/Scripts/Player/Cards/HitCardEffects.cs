using System.Collections.Generic;
using UnityEngine;

// Catálogo de cartas (docs/superpowers/specs/2026-11-25-catalogo-cartas-design.md) — cartas que reagem a
// um ACERTO direto do herói (HeroDamage.OnDirectHit) ou a um ABATE (GameEvents.OnEnemyKilledDetailed):
// Crimson Pact, Echo Fang, Shattered Fortune, Overkill, Relentless Casting, Critical Fever, Crowd
// Breaker, Predator's Focus, Reaper's Feast, Titan's Tribute (vida), Trophy Hunter, Survivor's Legacy,
// Blood Frenzy, Warrior's Feast e Unbroken. (Endless Hunger e Soul Furnace são lidos direto no dano/energia.)
// Os efeitos que causam dano extra (eco, segundo impacto, overkill) passam pelo ponto único com
// CardRunState.InEcho ligado, para nunca gerarem outro efeito em cadeia.
public class HitCardEffects : MonoBehaviour
{
    private static readonly List<EnemyController> nearby = new();
    // Chama do Mage: dano de cada alvo no ciclo atual (ticks marcados com flameTick).
    private static readonly Dictionary<EnemyController, float> cycleDamage = new();
    // Executioner's Mark: próximo raio permitido por monstro (relógio da run).
    private static readonly Dictionary<EnemyController, float> executeVfxReady = new();

    private void OnEnable()
    {
        HeroDamage.OnDirectHit += HandleHit;
        HeroDamage.OnFlameCycle += HandleFlameCycle;
        GameEvents.OnEnemyKilledDetailed += HandleKill;
        GameEvents.OnDamageTaken += HandleDamageTaken;
        GameEvents.OnMiniBossKilled += HandleMiniBossKilled;
        EnemyController.OnDamagedByEffect += HandleDamagedByEffect;
    }

    private void OnDisable()
    {
        HeroDamage.OnDirectHit -= HandleHit;
        HeroDamage.OnFlameCycle -= HandleFlameCycle;
        cycleDamage.Clear();
        executeVfxReady.Clear();
        GameEvents.OnEnemyKilledDetailed -= HandleKill;
        GameEvents.OnDamageTaken -= HandleDamageTaken;
        GameEvents.OnMiniBossKilled -= HandleMiniBossKilled;
        EnemyController.OnDamagedByEffect -= HandleDamagedByEffect;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        float dt = Time.deltaTime;
        if (CardRunState.FeverRemaining > 0f && (CardRunState.FeverRemaining -= dt) <= 0f) CardRunState.FeverStacks = 0;
        if (CardRunState.BloodFrenzyRemaining > 0f) CardRunState.BloodFrenzyRemaining -= dt;
    }

    private static float S(CardStat stat) => HeroController.Cards.Sum(CardAbility.None, stat);

    private static void HandleHit(HeroHit hit)
    {
        var t = RunSettings.Current;
        var hero = HeroController.Instance;
        if (hero == null) return;
        // Clone (reflexo do herói): acerto do clone não mexe no estado próprio do herói (cura, Fever, Shift, contadores).
        bool self = CloneSource.HitAffectsHeroSelf(hit.source);

        // Crimson Pact — cura fixa = nível da carta por acerto INTEIRO (decisão do usuário 2026-11-30; a % do texto
        // é "fake"). Tick da chama do Mage vale hitWeight (1/3): junta e cura quando completa 1 de vida, então
        // cada monstro na chama dá o nível inteiro por animação, igual a 1 golpe do Barbarian/Ranger.
        int lifesteal = HeroController.Cards.Level(CardAbility.None, CardStat.Lifesteal);
        if (self && lifesteal > 0)
        {
            // A cada 10 golpes (pedido do usuário 2026-11-30).
            int batches = HealRules.Batches(ref CardRunState.LifestealCarry, hit.hitWeight, HealRules.LifestealHitsEvery);
            if (batches > 0) using (StatSource.Push(CardSources.For(CardStat.Lifesteal))) hero.HealFromCard(batches * lifesteal);
        }

        // Executioner's Mark — raio divino no alvo executado (no máximo 1 por monstro a cada executeVfxInterval).
        if (hit.executed && hit.target != null) ExecuteRay(hit.target, t);

        // Critical Fever
        if (self && hit.crit && S(CardStat.CriticalFever) > 0f)
        {
            CardRunState.FeverStacks = Mathf.Min(CardRunState.FeverStacks + 1, t.feverMaxStacks);
            CardRunState.FeverRemaining = t.feverDuration;
        }

        if (hit.ability == CardAbility.Primary)
        {
            // Relentless Casting — limite por segundo.
            if (self && S(CardStat.RelentlessCasting) > 0f)
            {
                float now = Time.time;
                if (now - CardRunState.RelentlessCastingWindowStart >= 1f) { CardRunState.RelentlessCastingWindowStart = now; CardRunState.RelentlessCastingInWindow = 0f; }
                float cut = Mathf.Min(t.relentlessCastingPerHit * hit.hitWeight, t.relentlessCastingPerSecond - CardRunState.RelentlessCastingInWindow);
                if (cut > 0f) { hero.ReduceShiftCooldown(cut); CardRunState.RelentlessCastingInWindow += cut; }
            }

            if (self && !CardRunState.InEcho && hit.flameTick && hit.target != null)
                cycleDamage[hit.target] = (cycleDamage.TryGetValue(hit.target, out float d) ? d : 0f) + hit.damage;

            if (self && !CardRunState.InEcho && !hit.flameTick)
            {
                // Crowd Breaker — o bônus fica guardado para o PRÓXIMO primário.
                CardRunState.AttackTargets++;
                if (S(CardStat.CrowdBreaker) > 0f && CardRunState.AttackTargets == t.crowdBreakerTargets)
                    CardRunState.PendingPrimaryBonus += t.crowdBreakerBonus;
                // Predator's Focus — as pilhas valem nos próximos acertos neste mesmo alvo.
                if (ReferenceEquals(CardRunState.FocusTarget, hit.target)) CardRunState.FocusStacks++;
                else { CardRunState.FocusTarget = hit.target; CardRunState.FocusStacks = 1; }
            }
        }

        if (CardRunState.InEcho) return;

        // Frostbite Charm — acerto direto (o dano de efeito chega por HandleDamagedByEffect). Tick da chama do
        // Mage: chance proporcional ao pedaço do ciclo.
        TryFreeze(hit.target, hit.flameTick ? hit.hitWeight : 1f);

        // Echo Fang — a cada N acertos inteiros do primário (no Mage, conta por ciclo em HandleFlameCycle).
        float echo = S(CardStat.EchoFang);
        if (echo > 0f && hit.ability == CardAbility.Primary && !hit.flameTick)
        {
            int hits = self ? ++CardRunState.PrimaryHits : ++hit.source.PrimaryHits; // clone conta os dele
            if (hits % Mathf.Max(1, t.echoFangEvery) == 0 && hit.target != null && !hit.target.IsDead)
                Echo(CardStat.EchoFang, hit.target, hit.damage * echo, hit.ability, hit.hitWeight, t.vfxEchoSlash);
        }

        // Shattered Fortune
        float second = S(CardStat.CritSecondImpact);
        if (hit.crit && second > 0f && Random.value < second && hit.target != null && !hit.target.IsDead)
            Echo(CardStat.CritSecondImpact, hit.target, hit.damage * t.critSecondImpactPercent, hit.ability, hit.hitWeight, t.vfxCritImpact);

        // Overkill
        if (hit.killed && hit.overkill > 0f && S(CardStat.Overkill) > 0f && hit.target != null)
        {
            CardEffectsUtil.Nearby(hit.target.transform.position, t.overkillRange, hit.target, nearby);
            if (nearby.Count > 0) Echo(CardStat.Overkill, nearby[0], hit.overkill * t.overkillPercent, hit.ability, 1f);
        }
    }

    // Fim de um ciclo da chama do Mage: o ciclo inteiro conta como 1 ataque primário.
    private static void HandleFlameCycle()
    {
        if (cycleDamage.Count == 0) return;
        var t = RunSettings.Current;
        EnemyController top = null; float topDamage = 0f; int targets = 0;
        foreach (var kv in cycleDamage)
        {
            if (kv.Key == null) continue;
            targets++;
            if (kv.Value > topDamage) { topDamage = kv.Value; top = kv.Key; }
        }
        cycleDamage.Clear();

        if (S(CardStat.CrowdBreaker) > 0f && targets >= t.crowdBreakerTargets) CardRunState.PendingPrimaryBonus += t.crowdBreakerBonus;
        if (top == null) return;
        if (ReferenceEquals(CardRunState.FocusTarget, top)) CardRunState.FocusStacks++;
        else { CardRunState.FocusTarget = top; CardRunState.FocusStacks = 1; }

        float echo = S(CardStat.EchoFang);
        if (echo > 0f)
        {
            CardRunState.PrimaryHits++;
            if (CardRunState.PrimaryHits % Mathf.Max(1, t.echoFangEvery) == 0 && !top.IsDead) Echo(CardStat.EchoFang, top, topDamage * echo, CardAbility.Primary, 1f, t.vfxEchoSlash);
        }
    }

    private static void ExecuteRay(EnemyController target, RunSettings t)
    {
        float now = CardRunState.RunSeconds;
        if (executeVfxReady.TryGetValue(target, out float ready) && now < ready) return;
        if (executeVfxReady.Count > 256) executeVfxReady.Clear(); // monstros mortos não ficam acumulando
        executeVfxReady[target] = now + t.executeVfxInterval;
        CardVfx.Play(t.vfxExecuteRay, target.transform.position);
        Sfx.Play(SoundId.ExecuteRay); // sistema de som
    }

    // vfx: o efeito que mostra este golpe extra no alvo (Echo Fang = corte, Shattered Fortune = impacto).
    private static void Echo(CardStat stat, EnemyController target, float damage, CardAbility ability, float weight, GameObject vfx = null)
    {
        if (vfx != null && target != null) CardVfx.Play(vfx, target.transform.position);
        Sfx.Play(SoundId.CardExtraHit); // sistema de som (lista B) — golpe extra das cartas
        CardRunState.InEcho = true;
        // raw: o valor já vem de um acerto com todos os bônus — nunca reaplica multiplicadores.
        using var statSource = StatSource.Push(CardSources.For(stat)); // resumo da run: o golpe extra é da carta
        try { HeroDamage.Direct(target, damage, ability, weight, canCrit: false, raw: true); }
        finally { CardRunState.InEcho = false; }
    }

    private static void HandleKill(string enemyName, bool isBoss, int directHits, int dotTicks, float maxHealth, int energyReward, Vector3 position)
    {
        var t = RunSettings.Current;
        var hero = HeroController.Instance;
        float oldMax = hero != null ? hero.EffectiveMaxHealth : 0f;

        CardRunState.Kills++;
        CardRunState.KillsSinceDamage++;
        if (isBoss) CardRunState.BossesKilled++;
        if (hero == null) return;

        // Soul Furnace (energia por abate, lida no HeroController): gotinha voa do monstro até o herói.
        if (S(CardStat.KillEnergy) > 0f) { CardVfx.SoulDrop(position, hero.transform); Sfx.Play(SoundId.SoulDrop); } // + som

        // Titan's Tribute: a vida máxima mudou no degrau — mantém a proporção de vida atual.
        if (S(CardStat.TitansTribute) > 0f && !Mathf.Approximately(oldMax, hero.EffectiveMaxHealth)) hero.OnCardBonusesChanged(oldMax);

        float max = hero.EffectiveMaxHealth;

        // Reaper's Feast — cura fixa = nível da carta por kill, sem teto (decisão do usuário 2026-11-30; a % do
        // texto da carta é "fake").
        int killHeal = HeroController.Cards.Level(CardAbility.None, CardStat.KillHeal);
        // A cada 10 kills (pedido do usuário 2026-11-30).
        if (killHeal > 0 && HealRules.Batches(ref CardRunState.KillHealCount, 1f, HealRules.KillHealEvery) > 0) using (StatSource.Push(CardSources.For(CardStat.KillHeal))) hero.HealFromCard(killHeal); // Heal dos status 1 vez

        // Survivor's Legacy — boss morto enche parte da Ultimate na hora; flash Heal azul no Status do herói
        // (não é cura: o brilho de cura de verdade é outro).
        if (isBoss && S(CardStat.SurvivorsLegacy) > 0f)
        {
            hero.AddUltimateEnergyPercent(t.survivorBossKillEnergyPercent);
            var heroStatus = hero.GetComponent<StatusEffectController>();
            if (heroStatus != null) heroStatus.FlashStatus(StatusEffectType.Heal, t.survivorFlashSeconds, t.survivorTint);
        }

        // Blood Frenzy
        if (S(CardStat.BloodFrenzy) > 0f && max > 0f && hero.stats.health / max < t.bloodFrenzyThreshold)
            CardRunState.BloodFrenzyRemaining = t.bloodFrenzyDuration;

        // Warrior's Feast
        if (isBoss && S(CardStat.WarriorsFeast) > 0f)
        {
            using (StatSource.Push(CardSources.For(CardStat.WarriorsFeast))) hero.HealFromCard(max * t.warriorsHeal); // Heal dos status 1 vez
            hero.AddShield(max * t.warriorsShield, t.warriorsDuration, CardSources.For(CardStat.WarriorsFeast));
        }

        // Unbroken
        if (S(CardStat.Unbroken) > 0f && CardRunState.KillsSinceDamage >= t.unbrokenKills)
        {
            hero.AddShield(max * t.unbrokenShield, t.unbrokenDuration, CardSources.For(CardStat.Unbroken));
            CardRunState.KillsSinceDamage = 0;
        }
    }

    private static void HandleMiniBossKilled() => CardRunState.MiniBossesKilled++;

    // Frostbite Charm (pedido do usuário, 2026-11-28): DoT, terremoto, áreas e explosões também congelam.
    private static void HandleDamagedByEffect(EnemyController target) => TryFreeze(target, 1f);

    private static void TryFreeze(EnemyController target, float weight)
    {
        var t = RunSettings.Current;
        float frost = FrostbiteRules.Chance(Mathf.RoundToInt(S(CardStat.Frostbite)), t.frostChanceByLevel);
        if (frost <= 0f || target == null || target.IsDead || Random.value >= frost * weight) return;
        var status = target.GetComponent<StatusEffectController>();
        if (status == null) return;
        status.ApplyStatusEffect(StatusEffectType.Ice, t.frostDuration * (target.IsBoss ? t.frostBossFactor : 1f), 0f);
        Sfx.Play(SoundId.Frost); // sistema de som
    }

    // Dano recebido pelo herói zera a sequência do Unbroken.
    private static void HandleDamageTaken(Vector3 position, float amount, bool isPlayer, bool isDirectPlayerHit)
    {
        if (isPlayer && amount > 0f) CardRunState.KillsSinceDamage = 0;
    }
}
