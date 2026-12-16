using System.Collections.Generic;
using UnityEngine;

// Catálogo de cartas (docs/superpowers/specs/2026-11-25-catalogo-cartas-design.md) — cartas ligadas ao
// estado do herói: Thornwake Armor, Colossus Heart (escala), Gravebound Plate, Last Ember (tempo e
// invulnerabilidade; a morte evitada fica no HeroController.TakeDamage), Wellspring Chalice, Spirit
// Link, Final Stand, Scars of Battle, Moving Fortress, Adrenaline Rush, Golden Momentum, Relentless
// Momentum e o tamanho do Titan's Tribute. A redução de dano extra vai em CardRunState.ExtraReduction.
public class HeroStateCardEffects : MonoBehaviour
{
    private static readonly List<EnemyController> nearby = new();
    private float crowdTimer;
    private bool finalStandOn, fortressOn; // som CardBuffOn só na borda de ligar (lista B)
    private int crowdCount;
    private float lastScale = -1f;

    // Cinder Halo: chamas orbitando (OrbitingEffects no herói); acerto por distância, sem collider.
    public struct CinderTouch { public int flame; public EnemyController enemy; public float until; } // público: o clone tem a lista dele
    private static readonly List<CinderTouch> cinderTouches = new();
    private static readonly Collider2D[] cinderBuffer = new Collider2D[32];
    private static readonly List<EnemyController> cinderHits = new();
    private OrbitingEffects orbit;

    public static float ExtraReduction => CardRunState.ExtraReduction;
    // Resumo da run: de qual carta veio cada pedaço do ExtraReduction (stat, valor) — recalculado no Update.
    private static readonly List<(CardStat stat, float value)> extraReductionParts = new();
    public static IReadOnlyList<(CardStat stat, float value)> ExtraReductionParts => extraReductionParts;

    private void OnEnable()
    {
        HeroController.OnHeroDirectDamaged += HandleDirectDamaged;
        HeroController.OnShiftUsed += HandleShiftUsed;
        GameEvents.OnXpCollected += HandleXpCollected;
        GameEvents.OnGoldCoinCollected += HandleGoldCoinCollected;
        GameEvents.OnStatItemCollected += HandleLootCollected;
        GameEvents.OnRerollDiceCollected += HandleLootCollected;
        GameEvents.OnBossGroupSpawned += HandleBossGroupSpawned;
    }

    private void OnDisable()
    {
        HeroController.OnHeroDirectDamaged -= HandleDirectDamaged;
        HeroController.OnShiftUsed -= HandleShiftUsed;
        GameEvents.OnXpCollected -= HandleXpCollected;
        GameEvents.OnGoldCoinCollected -= HandleGoldCoinCollected;
        GameEvents.OnStatItemCollected -= HandleLootCollected;
        GameEvents.OnRerollDiceCollected -= HandleLootCollected;
        GameEvents.OnBossGroupSpawned -= HandleBossGroupSpawned;
    }

    private void Update()
    {
        if (GameplayGate.IsActive) Tick(Time.deltaTime);
    }

    private static float S(CardStat stat) => HeroController.Cards.Sum(CardAbility.None, stat);

    private void Tick(float dt)
    {
        var t = RunSettings.Current;
        CardRunState.RunSeconds += dt;
        Decay(ref CardRunState.EmberInvulnerableRemaining, dt);
        Decay(ref CardRunState.SpeedBuffRemaining, dt);
        Decay(ref CardRunState.AdrenalineRemaining, dt);
        Decay(ref CardRunState.AdrenalineCooldown, dt);
        Decay(ref CardRunState.WellspringCooldown, dt);
        Decay(ref CardRunState.ThornCooldown, dt);
        if (CardRunState.ScarRemaining > 0f && (CardRunState.ScarRemaining -= dt) <= 0f) CardRunState.ScarStacks = 0;

        var hero = HeroController.Instance;
        if (hero == null) { CardRunState.ExtraReduction = 0f; extraReductionParts.Clear(); return; }

        // Movimento contínuo (Relentless Momentum, Moving Fortress).
        if (hero.IsMovingInput) CardRunState.MovingSeconds += dt;
        else { CardRunState.MovingSeconds = 0f; CardRunState.RelentlessArmed = false; }
        if (!CardRunState.RelentlessArmed && S(CardStat.RelentlessMomentum) > 0f && CardRunState.MovingSeconds >= t.relentlessMoveSeconds)
        {
            CardRunState.RelentlessArmed = true;
            Sfx.Play(SoundId.CardBuffOn); // sistema de som (lista B)
            CardRunState.PendingPrimaryBonus += t.relentlessDamage;
            CardRunState.PendingPrimaryArea += t.relentlessArea;
        }

        // Gravebound: conta os inimigos perto 4x por segundo (não por frame).
        float crowd = S(CardStat.CrowdArmor);
        if (crowd > 0f)
        {
            crowdTimer -= dt;
            if (crowdTimer <= 0f)
            {
                crowdTimer = 0.25f;
                CardEffectsUtil.Nearby(hero.transform.position, t.graveboundRadius, null, nearby);
                crowdCount = Mathf.Min(nearby.Count, t.graveboundMaxEnemies);
            }
        }
        else crowdCount = 0;

        float max = hero.EffectiveMaxHealth;
        float health01 = max > 0f ? hero.stats.health / max : 1f;
        float reduction = crowdCount * crowd;
        extraReductionParts.Clear();
        if (reduction > 0f) extraReductionParts.Add((CardStat.CrowdArmor, reduction));
        bool finalStand = S(CardStat.FinalStand) > 0f && health01 < t.finalStandThreshold;
        if (finalStand) { reduction += t.finalStandReduction; extraReductionParts.Add((CardStat.FinalStand, t.finalStandReduction)); }
        if (finalStand && !finalStandOn) Sfx.Play(SoundId.CardBuffOn); // sistema de som (lista B) — só ao ligar
        finalStandOn = finalStand;
        if (S(CardStat.ScarsOfBattle) > 0f && CardRunState.ScarStacks > 0)
        {
            reduction += CardRunState.ScarStacks * t.scarPerStack;
            extraReductionParts.Add((CardStat.ScarsOfBattle, CardRunState.ScarStacks * t.scarPerStack));
        }
        bool fortress = S(CardStat.MovingFortress) > 0f && CardRunState.MovingSeconds >= t.movingFortressSeconds;
        if (fortress) { reduction += t.movingFortressReduction; extraReductionParts.Add((CardStat.MovingFortress, t.movingFortressReduction)); }
        if (fortress && !fortressOn) Sfx.Play(SoundId.CardBuffOn); // sistema de som (lista B) — só ao ligar
        fortressOn = fortress;
        CardRunState.ExtraReduction = reduction;

        UpdateCinderHalo(hero, t);
        UpdateMeteorCall(hero, dt);
        UpdateAvatar(hero, dt);
        UpdateAbyss(hero, dt);
        UpdateAutoUltimate(hero, dt);
        LodestoneMagnets.Tick(dt); // Magnetita: flechas/facas/vinhas puxam como ímã
        UpdateFlameTrail(hero);

        // Escala (Colossus Heart / Titan's Tribute) — só quando muda.
        float scale = hero.BaseScale * HeroController.CardSizeFactor;
        if (!Mathf.Approximately(scale, lastScale))
        {
            lastScale = scale;
            hero.transform.localScale = Vector3.one * scale;
        }
    }

    // Cinder Halo: sincroniza as chamas com o nível e incendeia quem toca uma chama. A mesma chama não
    // reaplica no mesmo monstro antes de cinderReapplyInterval (relógio da run: para na pausa).
    private void UpdateCinderHalo(HeroController hero, RunSettings t)
    {
        int count = CinderHaloRules.FlameCount(Mathf.RoundToInt(S(CardStat.CinderHalo)));
        if (orbit == null || orbit.gameObject != hero.gameObject)
        {
            if (count == 0 && hero.GetComponent<OrbitingEffects>() == null) return;
            orbit = hero.GetComponent<OrbitingEffects>();
            if (orbit == null) orbit = hero.gameObject.AddComponent<OrbitingEffects>();
        }
        if (orbit.Flames.Count != count) orbit.SetCount(count);
        if (count == 0) { cinderTouches.Clear(); return; }
        CinderHaloBurn(orbit, cinderTouches, hero.EffectsBaseDamage * t.cinderBurnDamagePerSecondFactor);
    }

    // Incendeia quem toca uma chama de `orbit` (herói ou clone, cada um com a própria lista de toques).
    public static void CinderHaloBurn(OrbitingEffects orbit, List<CinderTouch> touches, float dps)
    {
        var t = RunSettings.Current;
        float now = CardRunState.RunSeconds;
        for (int i = touches.Count - 1; i >= 0; i--)
        {
            if (touches[i].until > now && touches[i].enemy != null) continue;
            touches[i] = touches[touches.Count - 1];
            touches.RemoveAt(touches.Count - 1);
        }

        var flames = orbit.Flames;
        for (int f = 0; f < flames.Count; f++)
        {
            if (flames[f] == null) continue;
            int n = Physics2D.OverlapCircle(flames[f].position, t.cinderTouchRadius, ContactFilter2D.noFilter, cinderBuffer);
            if (n == 0) continue;
            EnemyController.CollectDistinct(cinderBuffer, n, cinderHits);
            for (int k = 0; k < cinderHits.Count; k++)
            {
                var enemy = cinderHits[k];
                if (enemy == null || enemy.IsDead || CinderTouched(touches, f, enemy)) continue;
                var status = enemy.GetComponent<StatusEffectController>();
                if (status == null) continue;
                status.ApplyStatusEffect(StatusEffectType.Fire, t.cinderBurnDuration, dps);
                touches.Add(new CinderTouch { flame = f, enemy = enemy, until = now + t.cinderReapplyInterval });
            }
        }
    }

    // Chamado de Meteoros: a cada ItemInterval, 1 meteoro em cada um dos monstros mais perto (até ItemCount do
    // nível), dentro de ItemTargetRange. Dano = 100% do primário; nunca acerta o herói. Sem monstro perto, espera.
    private static readonly List<EnemyController> meteorTargets = new(64);

    private static void UpdateMeteorCall(HeroController hero, float dt)
    {
        int count = MeteorRules.ItemCount(Mathf.RoundToInt(S(CardStat.MeteorCall)));
        if (count == 0) { CardRunState.MeteorTimer = 0f; return; }
        CardRunState.MeteorTimer += dt;
        if (CardRunState.MeteorTimer < MeteorRules.ItemInterval) return;
        if (MeteorStrikes(hero.transform.position, count)) CardRunState.MeteorTimer = 0f;
    }

    // `count` meteoros nos monstros mais perto de `center` (herói ou clone). false = nenhum monstro perto (espera).
    public static bool MeteorStrikes(Vector2 center, int count)
    {
        CardEffectsUtil.Nearby(center, MeteorRules.ItemTargetRange, null, meteorTargets);
        if (meteorTargets.Count == 0) return false;
        float damage = DotCardEffects.PrimaryDamage();
        for (int i = 0; i < meteorTargets.Count && i < count; i++)
            MeteorStrike.Spawn(meteorTargets[i].transform.position, MeteorRules.ItemWarnSeconds, hitsHero: false, itemDamage: damage);
        return true;
    }

    // Avatar: a cada AvatarRules.Cooldown, o herói vira gigante dourado por Duration(nível). O bloco "Escala" do
    // Update aplica o tamanho (CardSizeFactor já multiplica AvatarScale); o dano vem do SelfInfo.avatar.
    private static void UpdateAvatar(HeroController hero, float dt)
    {
        float duration = AvatarRules.Duration(HeroController.Cards.Level(CardAbility.None, CardStat.Avatar));
        if (duration <= 0f) { CardRunState.AvatarTimer = 0f; CardRunState.AvatarElapsed = -1f; CardRunState.AvatarScale = 1f; hero.SetAvatarGlow(false); return; }
        if (CardRunState.AvatarElapsed < 0f)
        {
            CardRunState.AvatarTimer += dt;
            if (CardRunState.AvatarTimer < AvatarRules.Cooldown) return;
            CardRunState.AvatarTimer = 0f;
            CardRunState.AvatarElapsed = 0f;
            Sfx.Play(SoundId.CardBuffOn); // som provisório
        }
        CardRunState.AvatarElapsed += dt;
        CardRunState.AvatarScale = AvatarRules.ScaleAt(CardRunState.AvatarElapsed, duration);
        hero.SetAvatarGlow(CardRunState.AvatarScale > 1f);
        if (CardRunState.AvatarElapsed >= duration) { CardRunState.AvatarElapsed = -1f; CardRunState.AvatarScale = 1f; hero.SetAvatarGlow(false); }
    }

    // Abismo: a cada AbyssRules.Interval(nível) (9 s → 5 s), puxa os monstros no raio do nível até perto do herói (boss/mini boss não).
    // Sem monstro no raio, espera (não gasta o puxão à toa).
    private static readonly List<EnemyController> abyssTargets = new(64);

    private static void UpdateAbyss(HeroController hero, float dt)
    {
        int abyssLevel = HeroController.Cards.Level(CardAbility.None, CardStat.AbyssPull);
        float radius = AbyssRules.Radius(abyssLevel);
        if (radius <= 0f) { CardRunState.AbyssTimer = 0f; return; }
        CardRunState.AbyssTimer += dt;
        if (CardRunState.AbyssTimer < AbyssRules.Interval(abyssLevel)) return;
        if (AbyssPullAt(hero.transform.position, radius, Mathf.Abs(hero.transform.localScale.x))) CardRunState.AbyssTimer = 0f;
    }

    // Ultimate Automática: a cada X s a Ultimate sai de graça. Se não puder sair agora (golpe, Alce, preso...),
    // tenta de novo no frame seguinte; o relógio só zera quando ela sai.
    private static void UpdateAutoUltimate(HeroController hero, float dt)
    {
        int level = HeroController.Cards.Level(CardAbility.None, CardStat.AutoUltimate);
        if (level <= 0) { CardRunState.AutoUltimateElapsed = 0f; return; }
        CardRunState.AutoUltimateElapsed += dt;
        if (UltimateCardRules.AutoDue(CardRunState.AutoUltimateElapsed, level) && hero.TryFreeUltimate())
            CardRunState.AutoUltimateElapsed = 0f;
    }

    // Puxão do Abismo em volta de `center` (herói ou clone). false = ninguém no raio (espera).
    // Raio e onda crescem com o tamanho do corpo (usuário, 2026-12-15): cartas de tamanho, Avatar, loja, urso.
    public static bool AbyssPullAt(Vector2 center, float radius, float bodyScale)
    {
        CardEffectsUtil.Nearby(center, radius * bodyScale, null, abyssTargets);
        if (abyssTargets.Count == 0) return false;
        PullAround(center, abyssTargets);
        var wave = CardVfx.Play(RunSettings.Current != null ? RunSettings.Current.vfxShockwave : null, center);
        if (wave != null) wave.transform.localScale *= bodyScale; // a fila volta à escala do prefab a cada uso
        Sfx.Play(SoundId.CardBuffOn); // som provisório
        return true;
    }

    // Rastro de Chamas: a cada FlameTrailRules.Spacing andado, uma poça de fogo atrás do herói.
    private static void UpdateFlameTrail(HeroController hero)
    {
        Vector2 now = hero.transform.position;
        float dps = FlameTrailRules.Dps(HeroController.Cards.Level(CardAbility.None, CardStat.FlameTrail));
        Vector2? last = CardRunState.TrailLastPosition;
        CardRunState.TrailLastPosition = now;
        var prefab = RunSettings.Current != null ? RunSettings.Current.vfxFlameTrail : null;
        if (dps <= 0f || prefab == null || last == null) return;
        if (!FlameTrailRules.ShouldDrop(ref CardRunState.TrailDistance, Vector2.Distance(last.Value, now))) return;
        DropFlamePatch(now, hero.EffectsBaseDamage * dps);
    }

    // Uma poça do Rastro de Chamas em `at` (herói ou clone); tamanho e duração pelo nível da carta.
    public static void DropFlamePatch(Vector2 at, float damagePerSecond)
    {
        int level = HeroController.Cards.Level(CardAbility.None, CardStat.FlameTrail);
        var prefab = RunSettings.Current != null ? RunSettings.Current.vfxFlameTrail : null;
        if (prefab == null) return;
        var obj = HeroProjectilePool.Spawn(prefab, at, HeroController.HerosContainer);
        obj.transform.localScale = Vector3.one * FlameTrailRules.PatchScaleAt(level);
        var patch = obj.GetComponent<FlameTrailPatch>();
        if (patch != null) patch.Launch(damagePerSecond, FlameTrailRules.PatchSecondsAt(level));
    }

    // Também usado pelo Rugido do Feral.
    public static void PullAround(Vector2 center, List<EnemyController> targets) => PullAround(center, targets, AbyssRules.PullSeconds);

    // Cabeçada do Feral (rework 2026-12-14): puxão mais rápido.
    public static void PullAround(Vector2 center, List<EnemyController> targets, float seconds)
    {
        foreach (var enemy in targets)
            if (enemy != null && !enemy.IsDead && AbyssRules.ShouldPull(enemy.IsBoss, enemy.IsMiniBoss))
                enemy.PullTo(AbyssRules.Destination(enemy.transform.position, center), seconds);
    }

    private static bool CinderTouched(List<CinderTouch> touches, int flame, EnemyController enemy)
    {
        for (int i = 0; i < touches.Count; i++)
            if (touches[i].flame == flame && touches[i].enemy == enemy) return true;
        return false;
    }

    private static void Decay(ref float timer, float dt) { if (timer > 0f) timer = Mathf.Max(0f, timer - dt); }

    private static void HandleDirectDamaged(HeroController hero, float amount)
    {
        var t = RunSettings.Current;
        if (S(CardStat.ScarsOfBattle) > 0f)
        {
            CardRunState.ScarStacks = Mathf.Min(CardRunState.ScarStacks + 1, t.scarMaxStacks);
            CardRunState.ScarRemaining = t.scarDuration;
        }

        float max = hero.EffectiveMaxHealth;
        if (S(CardStat.AdrenalineRush) > 0f && max > 0f && hero.stats.health / max < t.adrenalineThreshold && CardRunState.AdrenalineCooldown <= 0f)
        {
            CardRunState.AdrenalineRemaining = t.adrenalineDuration;
            CardRunState.AdrenalineCooldown = t.adrenalineCooldown;
            AdrenalineShock(hero.transform.position);
        }

        float thorns = S(CardStat.ThornSpikes);
        if (thorns > 0f && CardRunState.ThornCooldown <= 0f && t.thornProjectilePrefab != null)
        {
            CardRunState.ThornCooldown = t.thornCooldown;
            FireThorns(hero.transform.position);
        }
    }

    // Onda de choque da Adrenalina (efeitos das cartas, 2026-11-27) em volta de `center` (herói ou clone): empurra e
    // dá Stun nos monstros perto (boss: metade).
    public static void AdrenalineShock(Vector2 center)
    {
        var t = RunSettings.Current;
        CardVfx.Play(t.vfxShockwave, center);
        Sfx.Play(SoundId.ExplosionSmall); // sistema de som — onda de choque
        Sfx.Play(SoundId.CardBuffOn); // sistema de som (lista B) — Adrenalina ligou
        LightFlashPool.Flash(center, LightFlashPool.HotWhite, t.adrenalineShockRadius * 1.5f, 0.8f); // etapa 2: clarão
        CardEffectsUtil.Nearby(center, t.adrenalineShockRadius, null, nearby);
        for (int i = 0; i < nearby.Count; i++)
        {
            var enemy = nearby[i];
            Vector2 away = (Vector2)enemy.transform.position - center;
            enemy.ApplyKnockback(away.sqrMagnitude > 0.0001f ? away : Vector2.right, t.adrenalineKnockbackForce);
            var status = enemy.GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffect(StatusEffectType.Stun, t.adrenalineStunDuration * (enemy.IsBoss ? 0.5f : 1f), 0f);
        }
    }

    // Espinhos saindo de `center` (herói ou clone); dano = % da vida máxima do HERÓI.
    public static void FireThorns(Vector2 center)
    {
        using var statSource = StatSource.Push(CardSources.For(CardStat.ThornSpikes)); // resumo da run: espinhos são da carta
        var t = RunSettings.Current;
        float thorns = S(CardStat.ThornSpikes);
        var hero = HeroController.Instance;
        if (thorns <= 0f || t.thornProjectilePrefab == null || hero == null) return;
        float max = hero.EffectiveMaxHealth;
        Sfx.Play(SoundId.Thorns); // sistema de som
        int level = Mathf.Max(1, Mathf.RoundToInt(thorns / Mathf.Max(0.0001f, t.thornDamagePerLevel)));
        // Pedido do usuário (2026-11-27): 4/6/8/10/12 espinhos (níveis 1-5), espaçados por igual a partir do
        // Norte — 4 = N/W/S/E, 8 = as 8 direções; 6/10/12 dividem o círculo por igual. Dano = 2%/4%/.../10%
        // da vida máxima (valor da carta por nível).
        int count = t.thornBaseCount + t.thornCountPerLevel * level;
        float damage = max * thorns;
        // 2026-12-11 (usuário): o espinho cresce junto com o herói (escala base × cartas/loja/Avatar de tamanho).
        float thornScale = ThornRules.Scale(t.thornScale, hero.BaseScale * HeroController.CardSizeFactor);
        for (int i = 0; i < count; i++)
        {
            float angle = Mathf.PI * 0.5f + i * Mathf.PI * 2f / count;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var obj = HeroProjectilePool.Spawn(t.thornProjectilePrefab, center, HeroController.HerosContainer); // fila de projéteis
            obj.transform.localScale *= thornScale; // escala do prefab (a fila volta pra ela) x RunSettings x corpo do herói
            var p = obj.GetComponent<HeroProjectile>();
            if (p == null) continue;
            p.SetCountsAsHeroHit(false);
            p.Launch(dir, damage, t.thornSpeed, t.thornRange, 0f);
        }
    }

    private static void HandleShiftUsed(HeroController hero)
    {
        var t = RunSettings.Current;
        float heal = HealRules.ChalicePercent(HeroController.Cards.Level(CardAbility.None, CardStat.ShiftHeal)); // tabela 5/8/12/16/20% (spec 9)
        if (heal > 0f && CardRunState.WellspringCooldown <= 0f)
        {
            using (StatSource.Push(CardSources.For(CardStat.ShiftHeal))) hero.HealFromCard(hero.EffectiveMaxHealth * heal); // Heal dos status 1 vez (pedido do usuário 2026-11-30)
            CardRunState.WellspringCooldown = t.wellspringCooldown;
        }
        // Spirit Link: energia e raios (clipe Shock dos status) EM CIMA dos monstros perto — como as vinhas do
        // Druid: cada monstro recebe no máximo 1 raio; bosses e mini-bosses primeiro, depois os mais próximos
        // (pedido do usuário, 2026-11-28). Stun curto, sem dano. Sem monstro perto, nenhum raio.
        if (S(CardStat.SpiritLink) > 0f && GameplayGate.IsActive) SpiritLinkAt(hero.transform.position, null);
    }

    // Clone (carta): o Shift ofensivo do clone solta o Spirit Link em volta dele, com a energia para o clone. Sem cura
    // (Wellspring é do herói).
    public static void CloneShiftUsed(Vector2 center, CloneSource source)
    {
        if (S(CardStat.SpiritLink) > 0f && GameplayGate.IsActive) SpiritLinkAt(center, source);
    }

    // Spirit Link a partir de `center`: energia para quem usou o Shift (null = herói) e raios nos monstros perto.
    public static void SpiritLinkAt(Vector2 center, CloneSource source)
    {
        var t = RunSettings.Current;
        if (source != null) source.AddEnergyPercent(t.spiritLinkEnergyPercent);
        else if (HeroController.Instance != null) HeroController.Instance.AddUltimateEnergyPercent(t.spiritLinkEnergyPercent);
        CardEffectsUtil.Nearby(center, t.spiritLinkMaxRadius, null, spiritTargets); // já vem do mais perto ao mais longe
        int bolts = 0;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < spiritTargets.Count && bolts < t.spiritLinkBolts; i++)
            {
                var enemy = spiritTargets[i];
                bool priority = enemy.IsBoss || enemy.IsMiniBoss;
                if (priority != (pass == 0)) continue;
                Vector3 point = enemy.transform.position;
                EffectRain.StrikeAt(point);
                Sfx.Play(SoundId.SpiritLink); // sistema de som (limite de vozes segura a chuva)
                SpiritLinkLand(point);
                bolts++;
            }
    }

    private static readonly List<EnemyController> spiritTargets = new();

    private static readonly System.Action<Vector3> SpiritLinkLand = point =>
    {
        var t = RunSettings.Current;
        CardEffectsUtil.Nearby(point, t.spiritLinkBoltRadius, null, nearby);
        for (int i = 0; i < nearby.Count; i++)
        {
            var status = nearby[i].GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffectAtLeast(StatusEffectType.Stun, t.spiritLinkStunDuration * (nearby[i].IsBoss ? 0.5f : 1f));
        }
    };

    // Trophy Hunter: todo boss que aparece fica marcado (área de marcas) e toma mais dano por um tempo.
    private static void HandleBossGroupSpawned(IReadOnlyList<Transform> bosses)
    {
        if (S(CardStat.TrophyHunter) <= 0f || bosses == null) return;
        float seconds = RunSettings.Current.trophyMarkDuration;
        for (int i = 0; i < bosses.Count; i++)
        {
            if (bosses[i] == null) continue;
            var enemy = bosses[i].GetComponent<EnemyController>();
            if (enemy != null && enemy.IsBoss) EnemyMarkDisplay.Set(enemy, EnemyMark.Trophy, seconds);
        }
    }

    private static void HandleGoldCoinCollected(int gold) => HandleXpCollected(1);
    private static void HandleLootCollected() => HandleXpCollected(1);

    // Golden Momentum: qualquer loot coletado (gema de XP, moeda, saco, item, dado) — velocidade, e a cada
    // goldenPulseEvery coletas (1 por coleta) um pulso dourado marca os monstros perto: marcado solta 1 moeda.
    private static void HandleXpCollected(int xp)
    {
        if (S(CardStat.GoldenMomentum) <= 0f) return;
        var t = RunSettings.Current;
        CardRunState.SpeedBuffRemaining = t.goldenMomentumDuration;
        CardRunState.GoldenPickups++;
        if (CardRunState.GoldenPickups % Mathf.Max(1, t.goldenPulseEvery) != 0) return;
        var hero = HeroController.Instance;
        if (hero == null) return;
        CardEffectsUtil.Nearby(hero.transform.position, t.goldenPulseRadius, null, nearby);
        int marked = 0;
        for (int i = 0; i < nearby.Count && marked < t.goldenPulseMaxTargets; i++)
        {
            if (EnemyMarkDisplay.Has(nearby[i], EnemyMark.Gold)) continue;
            EnemyMarkDisplay.Set(nearby[i], EnemyMark.Gold, 0f);
            marked++;
        }
    }
}
