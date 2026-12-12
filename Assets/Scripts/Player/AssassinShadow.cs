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

    private float timeLeft, explodeDamage, explodeRadius, strikeTimer;
    private CardAbility ability;
    private bool freezes;
    private float bladeOnVanish; // mega do primário da Sombra: ao sumir, golpeia o monstro mais perto
    private LayerMask enemyMask;
    private readonly HashSet<EnemyController> frozen = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { alive.Clear(); UltStrikes = false; UltStrikeDamage = 0f; }

    // explodeDamage 0 = não explode (sombra das lâminas).
    public static AssassinShadow Spawn(GameObject prefab, Vector2 at, float seconds, float explodeDamage, float explodeRadius,
        CardAbility ability, LayerMask enemyMask, bool freezes = false, float bladeOnVanish = 0f)
    {
        if (prefab == null) return null;
        int remove = AssassinRules.ShadowsToRemove(alive.Count, 1, AssassinRules.MaxShadows);
        for (int i = 0; i < remove && alive.Count > 0; i++) alive[0].Vanish(); // a mais velha some (sem explodir)

        var obj = Instantiate(prefab, at, Quaternion.identity, HeroController.HerosContainer);
        var s = obj.GetComponent<AssassinShadow>() ?? obj.AddComponent<AssassinShadow>();
        s.timeLeft = seconds; s.explodeDamage = explodeDamage; s.explodeRadius = explodeRadius;
        s.ability = ability; s.enemyMask = enemyMask; s.freezes = freezes; s.bladeOnVanish = bladeOnVanish;
        s.strikeTimer = AssassinRules.UltStrikeInterval;
        alive.Add(s);
        Sfx.Play(SoundId.AssassinShadowSpawn);
        HeroDecoys.Register(obj.transform, commonsOnly: true);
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

        if (UltStrikes)
        {
            strikeTimer -= Time.deltaTime;
            if (strikeTimer <= 0f)
            {
                strikeTimer = AssassinRules.UltStrikeInterval;
                foreach (var e in EnemiesWithin(TouchRadius)) HeroDamage.Direct(e, UltStrikeDamage, CardAbility.Ultimate);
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
            if (best != null) HeroDamage.Direct(best, bladeOnVanish, CardAbility.Primary);
        }
        if (explodeDamage > 0f)
        {
            foreach (var e in EnemiesWithin(explodeRadius)) HeroDamage.Direct(e, explodeDamage, ability);
            LightFlashPool.Flash(transform.position, LightFlashPool.Fire, explodeRadius, 0.6f);
            HeroActionFx.Cloud(transform.position);
            Sfx.Play(SoundId.AssassinShadowExplode);
        }
        Vanish();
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
