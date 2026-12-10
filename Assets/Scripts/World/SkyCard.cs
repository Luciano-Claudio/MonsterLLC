using System.Collections.Generic;
using UnityEngine;

// Ashlands (entrega 2 dos mapas-desafio): a carta que cai do céu. Sombra + anel dourado pulsando crescem por
// SkyCardRules.WarnSeconds; nos últimos 0,4 s a carta despenca até o chão e fica SkyCardRules.GroundSeconds lá.
// Quando ela toca o chão, os monstros comuns mais perto correm até ela (EnemyController.LureTarget) — a sombra
// é a vantagem do herói. No chão, quem chegar
// primeiro leva: herói = escolha de cartas do baú; monstro = vira mini boss. O Ashlands é escuro (e a noite piora),
// por isso o anel dourado e a luz suave — uma sombra sozinha não se via (pedido do usuário 2026-12-08).
public class SkyCard : MonoBehaviour
{
    private const float DropHeight = 6f, DropSeconds = 0.4f;
    private const float ShadowAlpha = 0.5f, RingPulseHz = 2f, MarkerSize = 1.5f; // 1,5×: o anel 32x12 sozinho ficava pequeno no Play
    private const int RingWidthPx = 32, RingHeightPx = 12, RingThicknessPx = 2;
    private static readonly Color Gold = new(1f, 0.82f, 0.3f);

    private float age, relureTimer;
    private SpriteRenderer shadow, ring, card;
    private Sprite[] frames;
    private bool finished;
    private bool landSoundPlayed;
    private GameObject chestPrefab; // The Void (Baú do céu): cai um baú em vez da carta; sem corrida
    private readonly List<EnemyController> lured = new(SkyCardRules.MaxLured);
    private readonly List<EnemyController> candidates = new(64);
    private readonly List<Vector2> positions = new(64);
    private readonly List<int> picked = new(SkyCardRules.MaxLured);

    public static SkyCard Spawn(Vector3 position)
    {
        var go = new GameObject("SkyCard");
        go.transform.position = position;
        var sc = go.AddComponent<SkyCard>();
        sc.Build();
        return sc;
    }

    // The Void, evento Baú do céu: mesma sombra/anel/queda; ao tocar o chão vira o baú de verdade.
    public static SkyCard SpawnChest(Vector3 position, GameObject chestPrefab)
    {
        var go = new GameObject("SkyChest");
        go.transform.position = position;
        var sc = go.AddComponent<SkyCard>();
        sc.chestPrefab = chestPrefab;
        sc.Build();
        return sc;
    }

    private void Build()
    {
        Sfx.Play(SoundId.SkyCardFall);
        var settings = SkyCardSettings.Load();
        shadow = MakeRenderer("Shadow", settings != null ? settings.shadowSprite : null, BlobShadowRules.SortingOrder);
        shadow.color = new Color(0f, 0f, 0f, ShadowAlpha);
        ring = MakeRenderer("Ring", RingSprite(), BlobShadowRules.SortingOrder + 1);
        ring.color = Gold;
        frames = settings != null && settings.cardFrames != null ? settings.cardFrames : System.Array.Empty<Sprite>();
        card = MakeRenderer("Card", frames.Length > 0 ? frames[0] : null, 0);
        card.transform.localScale = Vector3.one * (settings != null ? settings.cardScale : 1f);
        card.enabled = false;
        if (chestPrefab != null)
        {
            var chestRenderer = chestPrefab.GetComponentInChildren<SpriteRenderer>();
            frames = chestRenderer != null && chestRenderer.sprite != null ? new[] { chestRenderer.sprite } : System.Array.Empty<Sprite>();
            card.sprite = frames.Length > 0 ? frames[0] : null;
            card.transform.localScale = Vector3.one;
        }
        var light = FireLight.Attach(transform, 2f, 0.5f, Gold);
        light.On = true;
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
        if (finished || !GameplayGate.IsActive) return;
        age += Time.deltaTime;
        var phase = SkyCardRules.PhaseAt(age);
        if (phase == SkyCardPhase.Gone) { Finish(); return; }

        ApplyVisuals();
        if (phase == SkyCardPhase.Landed && !landSoundPlayed) { landSoundPlayed = true; Sfx.Play(SoundId.SkyCardLand); }

        if (chestPrefab != null)
        {
            if (phase == SkyCardPhase.Landed)
            {
                Instantiate(chestPrefab, transform.position, Quaternion.identity);
                Finish();
            }
            return;
        }

        if (SkyCardRules.LuresAt(phase))
        {
            relureTimer -= Time.deltaTime;
            if (relureTimer <= 0f) { relureTimer = SkyCardRules.RelureEvery; Relure(); }
        }

        if (phase == SkyCardPhase.Landed) TryTake(phase);
    }

    private void ApplyVisuals()
    {
        float s = SkyCardRules.ShadowScale(age) * MarkerSize;
        shadow.transform.localScale = ring.transform.localScale = new Vector3(s, s, 1f);
        var c = Gold;
        c.a = 0.6f + 0.4f * Mathf.Sin(age * RingPulseHz * Mathf.PI * 2f);
        ring.color = c;

        float untilLand = SkyCardRules.WarnSeconds - age;
        card.enabled = untilLand <= DropSeconds;
        float y = untilLand > 0f ? DropHeight * Mathf.Clamp01(untilLand / DropSeconds) : 0f;
        card.transform.localPosition = new Vector3(0f, y, 0f);
        if (frames.Length > 0) card.sprite = frames[SkyCardRules.FrameAt(age, frames.Length)];
    }

    // Monstros comuns vivos (boss e mini boss ficam de fora — eles não correm atrás nem pegam a carta).
    private void CollectCandidates()
    {
        candidates.Clear();
        positions.Clear();
        var wpm = WorldPopulationManager.Instance;
        if (wpm == null) return;
        var list = wpm.AliveCommons;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e == null || e.IsDead || e.IsBoss || e.IsMiniBoss) continue;
            candidates.Add(e);
            positions.Add(e.transform.position);
        }
    }

    private void Relure()
    {
        CollectCandidates();
        SkyCardRules.PickLured(positions, transform.position, picked);
        Vector2 target = transform.position;
        for (int i = lured.Count - 1; i >= 0; i--)
        {
            var e = lured[i];
            bool keep = false;
            for (int k = 0; k < picked.Count; k++) if (candidates[picked[k]] == e) { keep = true; break; }
            if (!keep) { Release(e); lured.RemoveAt(i); }
        }
        for (int k = 0; k < picked.Count; k++)
        {
            var e = candidates[picked[k]];
            e.LureTarget = target;
            if (!lured.Contains(e)) lured.Add(e);
        }
    }

    private void TryTake(SkyCardPhase phase)
    {
        var hero = HeroController.Instance;
        Vector2 at = transform.position;
        float heroSqr = hero != null ? ((Vector2)hero.transform.position - at).sqrMagnitude : float.MaxValue;

        CollectCandidates();
        EnemyController nearest = null;
        float monsterSqr = float.MaxValue;
        for (int i = 0; i < candidates.Count; i++)
        {
            float d = (positions[i] - at).sqrMagnitude;
            if (d < monsterSqr) { monsterSqr = d; nearest = candidates[i]; }
        }

        switch (SkyCardRules.Taker(phase, heroSqr, monsterSqr))
        {
            case SkyCardTaker.Hero:
                Sfx.Play(SoundId.ChestOpen);
                ChestRewardSystem.GrantReward(transform.position);
                Finish();
                break;
            case SkyCardTaker.Monster:
                var wpm = WorldPopulationManager.Instance;
                if (wpm != null) wpm.PromoteToMiniBoss(nearest);
                Finish();
                break;
        }
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;
        ReleaseAll();
        Destroy(gameObject);
    }

    private void OnDestroy() => ReleaseAll();

    private void ReleaseAll()
    {
        for (int i = 0; i < lured.Count; i++) Release(lured[i]);
        lured.Clear();
    }

    private void Release(EnemyController e)
    {
        if (e != null && e.LureTarget.HasValue && e.LureTarget.Value == (Vector2)transform.position) e.LureTarget = null;
    }

    // Elipse vazada 32x12 px (PPU 8), branca — a cor vem do SpriteRenderer. Gerada uma vez.
    private static Sprite ringSprite;

    public static Sprite RingSprite() // também marca a queda dos meteoros
    {
        if (ringSprite != null) return ringSprite;
        var tex = new Texture2D(RingWidthPx, RingHeightPx, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < RingHeightPx; y++)
            for (int x = 0; x < RingWidthPx; x++)
            {
                bool outer = Inside(x, y, RingWidthPx, RingHeightPx, 0);
                bool inner = Inside(x, y, RingWidthPx, RingHeightPx, RingThicknessPx);
                tex.SetPixel(x, y, outer && !inner ? Color.white : clear);
            }
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, RingWidthPx, RingHeightPx), new Vector2(0.5f, 0.5f), BlobShadowRules.PixelsPerUnit);
        return ringSprite;
    }

    private static bool Inside(int x, int y, int w, int h, int inset)
    {
        float rx = w * 0.5f - inset, ry = h * 0.5f - inset;
        if (rx <= 0f || ry <= 0f) return false;
        float dx = (x + 0.5f - w * 0.5f) / rx, dy = (y + 0.5f - h * 0.5f) / ry;
        return dx * dx + dy * dy <= 1f;
    }
}
