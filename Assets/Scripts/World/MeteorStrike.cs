using System.Collections.Generic;
using UnityEngine;

// Um meteoro (MeteorRules): sombra crescendo no ponto de queda, o meteoro do usuário despenca da diagonal de
// cima-direita nos últimos FallSeconds e explode (explosão da bola de fogo do Mage, Vfx_EmberBurst). Na explosão:
// dano + Stun nos monstros do raio; na chuva do The Void (hitsHero), o herói no raio também toma dano + Stun.
// O relógio para na pausa (GameplayGate), como a carta do céu.
public class MeteorStrike : MonoBehaviour
{
    private const float ShadowAlpha = 0.5f, RingPulseHz = 3f;
    private const float MarkerScale = MeteorRules.Radius * 2f / 4f; // sombra 32 px = 4 unidades -> diâmetro da explosão
    private const float StartScale = 0.4f;
    private const float ExplosionScale = 0.6f;
    private const int MeteorSortingOrder = 50;
    private static readonly Color Danger = new(1f, 0.35f, 0.2f);
    private static readonly List<EnemyController> hits = new(64);

    private float warnSeconds, age, itemDamage;
    private bool hitsHero, landed;
    private SpriteRenderer shadow, ring, meteor;
    private Sprite[] frames;

    // itemDamage > 0: dano fixo (item, dano do primário); 0: o da chuva (fração da vida máxima de cada monstro).
    public static MeteorStrike Spawn(Vector3 position, float warnSeconds, bool hitsHero, float itemDamage)
    {
        var go = new GameObject("Meteor");
        go.transform.position = position;
        var m = go.AddComponent<MeteorStrike>();
        m.warnSeconds = warnSeconds;
        m.hitsHero = hitsHero;
        m.itemDamage = itemDamage;
        m.Build();
        Sfx.Play(SoundId.MeteorFall); // aviso (sombra/anel) — som provisório
        return m;
    }

    private void Build()
    {
        var settings = SkyCardSettings.Load();
        shadow = MakeRenderer("Shadow", settings != null ? settings.shadowSprite : null, BlobShadowRules.SortingOrder);
        shadow.color = new Color(0f, 0f, 0f, ShadowAlpha);
        if (hitsHero) // a chuva marca o perigo com um anel vermelho; o item só tem a sombra
        {
            ring = MakeRenderer("Ring", SkyCard.RingSprite(), BlobShadowRules.SortingOrder + 1);
            ring.color = Danger;
        }
        frames = settings != null && settings.meteorFrames != null ? settings.meteorFrames : System.Array.Empty<Sprite>();
        meteor = MakeRenderer("Meteor", frames.Length > 0 ? frames[0] : null, MeteorSortingOrder);
        meteor.transform.localScale = Vector3.one * (settings != null ? settings.meteorScale : 1f);
        ApplyVisuals();
    }

    private SpriteRenderer MakeRenderer(string name, Sprite sprite, int order)
    {
        var child = new GameObject(name);
        child.transform.SetParent(transform, false);
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = order;
        return sr;
    }

    private void Update()
    {
        if (landed || !GameplayGate.IsActive) return;
        age += Time.deltaTime;
        if (age >= warnSeconds) { Land(); return; }
        ApplyVisuals();
    }

    private void ApplyVisuals()
    {
        float untilLand = warnSeconds - age;
        float grow = warnSeconds > 0f ? Mathf.Clamp01(age / warnSeconds) : 1f;
        float s = MarkerScale * Mathf.Lerp(StartScale, 1f, grow);
        shadow.transform.localScale = new Vector3(s, s, 1f);
        if (ring != null)
        {
            ring.transform.localScale = new Vector3(s, s, 1f);
            var c = Danger;
            c.a = 0.6f + 0.4f * Mathf.Sin(age * RingPulseHz * Mathf.PI * 2f);
            ring.color = c;
        }

        meteor.enabled = MeteorRules.Visible(untilLand);
        meteor.transform.localPosition = MeteorRules.FallOffset(untilLand);
        if (frames.Length > 0) meteor.sprite = frames[(int)(age * MeteorRules.FramesPerSecond) % frames.Length];
    }

    private void Land()
    {
        landed = true;
        Vector2 at = transform.position;
        Sfx.Play(SoundId.MeteorImpact);
        // Explosão da bola de fogo do Mage (Vfx_EmberBurst, 64 px = 8 unidades) encolhida para o raio do meteoro;
        // a fila de efeitos volta a escala do prefab a cada uso, então o Last Ember não é afetado.
        var boom = CardVfx.Play(RunSettings.Current.vfxEmberBurst, at);
        if (boom != null) boom.transform.localScale *= ExplosionScale;
        LightFlashPool.Flash(at, LightFlashPool.Fire, MeteorRules.Radius * 1.5f, 0.8f);

        CardEffectsUtil.Nearby(at, MeteorRules.Radius, null, hits);
        for (int i = 0; i < hits.Count; i++)
        {
            var e = hits[i];
            bool big = e.IsBoss || e.IsMiniBoss;
            float damage = itemDamage > 0f ? itemDamage : MeteorRules.ShowerDamage(e.stats.maxHealth, big);
            using (StatSource.Push(itemDamage > 0f ? CardSources.For(CardStat.MeteorCall) : StatSource.Environment)) e.TakeDamage(damage, isDirectPlayerHit: false); // resumo da run
            if (e.IsDead) continue;
            var status = e.GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffectAtLeast(StatusEffectType.Stun, MeteorRules.StunFor(big));
        }

        var hero = HeroController.Instance;
        if (hitsHero && hero != null && MeteorRules.InBlast(at, hero.transform.position))
        {
            using (StatSource.Push(StatSource.Environment)) hero.TakeDamage(MeteorRules.HeroDamage(hero.EffectiveMaxHealth)); // resumo: meteoro do mapa
            // Stun só se o golpe pegou (Shift/invulnerável/escudo = sem Stun).
            if (hero.LastDamageTaken > 0f)
            {
                var status = hero.GetComponent<StatusEffectController>();
                if (status != null) status.ApplyStatusEffectAtLeast(StatusEffectType.Stun, MeteorRules.StunSeconds);
            }
        }
        Destroy(gameObject);
    }
}
