using System.Collections.Generic;
using UnityEngine;

// Clone (carta, 2026-12-10 — docs/superpowers/specs/2026-12-10-clone-reflexo-design.md): as cartas do herói que acontecem
// "em volta de quem tem" rodam também em volta do clone, com relógios próprios (CloneCardTimers, começam em 0 ao nascer):
// Cinder Halo, Meteoros, Abismo, Rastro de Chamas, Avatar (só o tamanho/dourado do clone). Espinhos e Adrenalina não
// esperam o clone tomar dano (ele é invulnerável): saem sozinhos na recarga da carta. Tudo dentro de CloneSource.Enter,
// então os acertos são do clone. Só roda com o jogo andando (GameplayGate).
public class CloneCardEffects : MonoBehaviour
{
    private CloneSource source;
    private HeroController hero;
    private readonly CloneCardTimers timers = new();
    private readonly List<HeroStateCardEffects.CinderTouch> cinderTouches = new();
    private OrbitingEffects orbit;
    private SpriteRenderer sprite;
    private Color restColor;
    private bool glow;
    private Vector2? lastPosition;

    public void Init(CloneSource cloneSource, HeroController owner)
    {
        source = cloneSource;
        hero = owner;
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) restColor = sprite.color;
    }

    private static float S(CardStat stat) => HeroController.Cards.Sum(CardAbility.None, stat);
    private static int L(CardStat stat) => HeroController.Cards.Level(CardAbility.None, stat);

    private void Update()
    {
        if (source == null || hero == null) return;
        if (!source.Alive) { if (orbit != null) orbit.SetCount(0); return; }
        if (!GameplayGate.IsActive) return;
        float dt = Time.deltaTime;
        var t = RunSettings.Current;
        Vector2 pos = transform.position;
        using (CloneSource.Enter(source))
        {
            UpdateCinderHalo(t);

            int meteors = MeteorRules.ItemCount(Mathf.RoundToInt(S(CardStat.MeteorCall)));
            if (meteors > 0 && (timers.Meteor += dt) >= MeteorRules.ItemInterval && HeroStateCardEffects.MeteorStrikes(pos, meteors))
                timers.Meteor = 0f;

            float abyss = AbyssRules.Radius(L(CardStat.AbyssPull));
            if (abyss > 0f && (timers.Abyss += dt) >= AbyssRules.Interval(L(CardStat.AbyssPull)) && HeroStateCardEffects.AbyssPullAt(pos, abyss, Mathf.Abs(transform.localScale.x)))
                timers.Abyss = 0f;

            float trailDps = FlameTrailRules.Dps(L(CardStat.FlameTrail));
            if (trailDps > 0f && lastPosition != null
                && FlameTrailRules.ShouldDrop(ref timers.TrailDistance, Vector2.Distance(lastPosition.Value, pos)))
                HeroStateCardEffects.DropFlamePatch(pos, hero.EffectsBaseDamage * trailDps);
            lastPosition = pos;

            UpdateAvatar(dt);

            if (S(CardStat.ThornSpikes) > 0f && CloneCardTimers.Due(ref timers.Thorns, dt, t.thornCooldown))
                HeroStateCardEffects.FireThorns(pos);
            if (S(CardStat.AdrenalineRush) > 0f && CloneCardTimers.Due(ref timers.Adrenaline, dt, t.adrenalineCooldown))
                HeroStateCardEffects.AdrenalineShock(pos);
        }
    }

    private void UpdateCinderHalo(RunSettings t)
    {
        int flames = CinderHaloRules.FlameCount(Mathf.RoundToInt(S(CardStat.CinderHalo)));
        if (flames == 0 && orbit == null) return;
        if (orbit == null) orbit = gameObject.AddComponent<OrbitingEffects>();
        if (orbit.Flames.Count != flames) orbit.SetCount(flames);
        if (flames == 0) { cinderTouches.Clear(); return; }
        HeroStateCardEffects.CinderHaloBurn(orbit, cinderTouches, hero.EffectsBaseDamage * t.cinderBurnDamagePerSecondFactor);
    }

    // Avatar do clone: relógio próprio; o tamanho entra pelo PetController (CompanionRules.CloneScale com source.AvatarScale).
    private void UpdateAvatar(float dt)
    {
        float duration = AvatarRules.Duration(L(CardStat.Avatar));
        if (duration <= 0f) { timers.AvatarElapsed = -1f; source.AvatarScale = 1f; SetGlow(false); return; }
        if (timers.AvatarElapsed < 0f)
        {
            if (!CloneCardTimers.Due(ref timers.Avatar, dt, AvatarRules.Cooldown)) return;
            timers.AvatarElapsed = 0f;
            Sfx.Play(SoundId.CardBuffOn); // som provisório (o mesmo do herói)
        }
        timers.AvatarElapsed += dt;
        source.AvatarScale = AvatarRules.ScaleAt(timers.AvatarElapsed, duration);
        SetGlow(source.AvatarScale > 1f);
        if (timers.AvatarElapsed >= duration) { timers.AvatarElapsed = -1f; source.AvatarScale = 1f; SetGlow(false); }
    }

    // Dourado do Avatar no sprite do clone, mantendo a transparência dele.
    private void SetGlow(bool on)
    {
        if (glow == on || sprite == null) return;
        glow = on;
        var gold = HeroController.AvatarGlowColor;
        sprite.color = on ? new Color(gold.r, gold.g, gold.b, restColor.a) : restColor;
    }
}
