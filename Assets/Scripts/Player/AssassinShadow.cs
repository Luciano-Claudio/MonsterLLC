using System.Collections.Generic;
using UnityEngine;

// Assassin Sombra (2026-12-12, docs/superpowers/specs/2026-12-12-assassin-ativacao-design.md): uma sombra do
// Assassin parada no chão. Isca para monstros COMUNS (HeroDecoys commonsOnly — boss e mini boss ignoram).
// Nasce onde cada lâmina para (2 s) e no ponto de saída do teleporte (explode em 2 s). Na forma sombria, as
// sombras golpeiam quem encosta (UltStrikes). Máximo de AssassinRules.MaxShadows vivas: a mais velha some.
public class AssassinShadow : MonoBehaviour
{
    private static readonly List<AssassinShadow> alive = new();
    private static readonly Collider2D[] Hits = new Collider2D[64];
    private static readonly List<EnemyController> HitEnemies = new();

    // Forma sombria da Sombra: as sombras golpeiam os monstros encostados (dano por golpe, ability Ultimate).
    public static bool UltStrikes;
    public static float UltStrikeDamage;
    public static int AliveCount => alive.Count;

    private const float TouchRadius = 0.8f;   // 🔢 golpe da Ultimate e congelamento
    private const float FreezeSeconds = 0.5f; // 🔢 carta de "lentidão" (o jogo não tem lentidão de monstro: congela)

    private float timeLeft, explodeDamage, explodeRadius, strikeTimer, popDamage, popRadius;
    private static float lastPopSound;
    private CardAbility ability;
    private bool freezes;
    private float bladeOnVanish; // mega do primário da Sombra: ao sumir, golpeia o monstro mais perto
    private LayerMask enemyMask;
    private readonly HashSet<EnemyController> frozen = new();

    // Visual (2026-12-12, usuário: "nada mostra a sombra, a explosão nem o golpe"): sombra roxa que surge numa
    // fumaça, a explosiva pisca em vermelho cada vez mais rápido e cresce até explodir (explosão de carta +
    // estilhaços de fogo). Sem luz forte (feedback_additive_lights_wash_out).
    public static readonly Color ShadowColor = new(0.45f, 0.28f, 0.8f, 0.85f);
    public static readonly Color SmokeColor = new(0.35f, 0.2f, 0.6f, 1f);
    private static readonly Color FuseColor = new(1f, 0.25f, 0.2f, 0.95f);
    private const float FuseGrow = 0.3f; // 🔢 a explosiva cresce até +30%
    private SpriteRenderer sr;
    private float age, totalSeconds;
    private Vector3 baseScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { alive.Clear(); UltStrikes = false; UltStrikeDamage = 0f; lastPopSound = -1f; }

    // explodeDamage 0 = não explode (sombra das lâminas).
    public static AssassinShadow Spawn(GameObject prefab, Vector2 at, float seconds, float explodeDamage, float explodeRadius,
        CardAbility ability, LayerMask enemyMask, bool freezes = false, float bladeOnVanish = 0f, float popDamage = 0f, float popRadius = 0f)
    {
        if (prefab == null) return null;
        int remove = AssassinRules.ShadowsToRemove(alive.Count, 1, AssassinRules.MaxShadows);
        for (int i = 0; i < remove && alive.Count > 0; i++) alive[0].Vanish(); // a mais velha some (sem explodir)

        var obj = Instantiate(prefab, at, Quaternion.identity, HeroController.HerosContainer);
        var s = obj.GetComponent<AssassinShadow>() ?? obj.AddComponent<AssassinShadow>();
        s.timeLeft = seconds; s.explodeDamage = explodeDamage; s.explodeRadius = explodeRadius;
        s.popDamage = popDamage; s.popRadius = popRadius;
        s.ability = ability; s.enemyMask = enemyMask; s.freezes = freezes; s.bladeOnVanish = bladeOnVanish;
        s.strikeTimer = AssassinRules.UltStrikeInterval;
        s.age = 0f; s.totalSeconds = seconds; s.baseScale = obj.transform.localScale;
        s.sr = obj.GetComponent<SpriteRenderer>();
        s.ApplyLook();
        Smoke(at, 12);
        alive.Add(s);
        Sfx.Play(SoundId.AssassinShadowSpawn);
        if (AssassinRules.ShadowIsDecoy) HeroDecoys.Register(obj.transform, commonsOnly: true);
        return s;
    }

    // Início de run e morte do Assassin: nada de sombra (nem golpe da Ultimate) vazando para a próxima.
    public static void ClearAll()
    {
        for (int i = alive.Count - 1; i >= 0; i--) if (alive[i] != null) alive[i].Vanish();
        alive.Clear();
        UltStrikes = false;
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        timeLeft -= Time.deltaTime;
        age += Time.deltaTime;
        ApplyLook();

        if (UltStrikes)
        {
            strikeTimer -= Time.deltaTime;
            if (strikeTimer <= 0f)
            {
                strikeTimer = AssassinRules.UltStrikeInterval;
                bool slashed = false;
                foreach (var e in EnemiesWithin(TouchRadius))
                {
                    HeroDamage.Direct(e, UltStrikeDamage, CardAbility.Ultimate);
                    if (!slashed) { CardVfx.Play(RunSettings.Current.vfxEchoSlash, e.transform.position); slashed = true; } // 1 corte por sombra
                }
            }
        }
        if (freezes)
            foreach (var e in EnemiesWithin(TouchRadius))
                if (frozen.Add(e)) e.GetComponent<StatusEffectController>()?.ApplyStatusEffectAtLeast(StatusEffectType.Ice, FreezeSeconds);

        if (timeLeft <= 0f) Finish();
    }

    private List<EnemyController> EnemiesWithin(float radius)
    {
        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = enemyMask };
        int n = Physics2D.OverlapCircle(transform.position, radius, filter, Hits);
        EnemyController.CollectDistinct(Hits, n, HitEnemies);
        HitEnemies.RemoveAll(e => e == null || e.IsDead);
        return HitEnemies;
    }

    // Mega da Ultimate da Sombra: no fim da forma sombria, toda sombra viva explode.
    public static void ExplodeAll(float damage, float radius, CardAbility ability)
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            var s = alive[i];
            if (s == null) continue;
            s.explodeDamage = damage; s.explodeRadius = radius; s.ability = ability;
            s.Finish();
        }
    }

    private const float VanishBladeRange = 4f; // 🔢
    private void Finish()
    {
        if (bladeOnVanish > 0f)
        {
            EnemyController best = null; float bestSqr = float.MaxValue;
            foreach (var e in EnemiesWithin(VanishBladeRange))
            {
                float d = ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = e; }
            }
            if (best != null)
            {
                HeroDamage.Direct(best, bladeOnVanish, CardAbility.Primary);
                CardVfx.Play(RunSettings.Current.vfxEchoSlash, best.transform.position);
            }
        }
        if (explodeDamage > 0f)
        {
            foreach (var e in EnemiesWithin(explodeRadius)) HeroDamage.Direct(e, explodeDamage, ability);
            Vector2 p = transform.position;
            LightFlashPool.Flash(p, LightFlashPool.Fire, explodeRadius, 0.6f);
            CardVfx.Play(RunSettings.Current.vfxDotExplosion, p);
            PixelBurstPool.Burst(p, 24, Vector2.up, 360f, 4f * Mathf.Max(1f, explodeRadius / AssassinRules.ExplosionRadius), 0f, 0.45f,
                LightFlashPool.Fire, front: true, sizePx: 2);
            HeroActionFx.Cloud(p);
            Sfx.Play(SoundId.AssassinShadowExplode);
        }
        else if (popDamage > 0f) // sombra do ataque: estouro pequeno roxo onde a horda se juntou
        {
            foreach (var e in EnemiesWithin(popRadius)) HeroDamage.Direct(e, popDamage, ability);
            Vector2 p = transform.position;
            LightFlashPool.Flash(p, SmokeColor, popRadius, 0.4f);
            PixelBurstPool.Burst(p, 16, Vector2.up, 360f, 3.5f * Mathf.Max(1f, popRadius / AssassinRules.ShadowPopRadius), 0f, 0.4f,
                ShadowColor, front: true, sizePx: 2);
            Smoke(p, 8);
            if (Time.time - lastPopSound > 0.15f) { lastPopSound = Time.time; Sfx.Play(SoundId.AssassinShadowExplode); } // várias juntas = 1 som
        }
        else Smoke(transform.position, 8); // some numa fumaça roxa
        Vanish();
    }

    public static void Smoke(Vector2 at, int count) =>
        PixelBurstPool.Burst(at, count, Vector2.up, 360f, 2.5f, 0f, 0.4f, SmokeColor, front: true, sizePx: 2);

    private void ApplyLook()
    {
        if (sr == null) return;
        bool explosive = explodeDamage > 0f;
        float fade = AssassinRules.ShadowFade(age, explosive ? 1f : timeLeft); // a explosiva não some antes de explodir
        Color c = ShadowColor;
        if (explosive)
        {
            float period = AssassinRules.FusePeriod(timeLeft, totalSeconds);
            if (Mathf.Repeat(timeLeft, period) < period * 0.5f) c = FuseColor;
            float grow = 1f + FuseGrow * (1f - Mathf.Clamp01(totalSeconds > 0f ? timeLeft / totalSeconds : 0f));
            transform.localScale = baseScale * grow;
        }
        c.a *= fade;
        sr.color = c;
    }

    private void Vanish()
    {
        alive.Remove(this);
        HeroDecoys.Unregister(transform);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        alive.Remove(this);
        HeroDecoys.Unregister(transform);
    }
}
