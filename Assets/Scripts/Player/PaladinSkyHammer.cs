using System.Collections.Generic;
using UnityEngine;

// Rework do Paladin (2026-12-14, docs/superpowers/specs/2026-12-14-paladin-rework-especializacoes-design.md):
// Ultimate do Judgment, solta pelo clone. O martelo cai do céu em `at` (Fall_Hammer em loop) durante
// PaladinRules.SkyHammerFallSeconds; no começo da queda, todos os monstros da tela (menos chefes) são puxados para o
// centro. No impacto (Impact_Hammer, 1º quadro): dano em todos no raio + Stun; depois os quadros do impacto tocam e
// ele some. Visual por troca de sprite em código (filho "Visual"), sem Animator.
public class PaladinSkyHammer : MonoBehaviour
{
    public static readonly List<PaladinSkyHammer> Active = new List<PaladinSkyHammer>();

    // Teste de Editor: troca o acerto real (HeroDamage) por um contador.
    internal static System.Action<EnemyController, float> HitOverride;

    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--) if (Active[i] != null) Active[i].Extinguish();
        Active.Clear();
    }

    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] fallFrames;
    [SerializeField] private Sprite[] impactFrames;
    [SerializeField] private float fallFps = 12f;      // 🔢 6 quadros em loop
    [SerializeField] private float impactFps = 16f;    // 🔢 15 quadros ≈ 0,94 s
    [SerializeField] private float fallHeight = 14f;   // 🔢 de onde o martelo começa a cair (unidades acima do alvo)

    private float clock, damage, radius, stun;
    private bool impacted;
    private LayerMask enemies;
    private CloneSource cloneSource;
    private string statSource;
    private readonly List<EnemyController> pulled = new List<EnemyController>(128);
    private static readonly Collider2D[] overlap = new Collider2D[256];
    private readonly List<EnemyController> found = new List<EnemyController>(128);

    public bool Impacted => impacted;

    public static PaladinSkyHammer Drop(GameObject prefab, Vector2 at, float damage, float radius, float stun,
        LayerMask enemies, Transform parent = null)
    {
        if (prefab == null) return null;
        var obj = Instantiate(prefab, at, Quaternion.identity, parent != null ? parent : HeroController.HerosContainer);
        var hammer = obj.GetComponent<PaladinSkyHammer>();
        if (hammer == null) { Kill(obj); return null; }
        hammer.cloneSource = CloneSource.Current;
        hammer.statSource = StatSource.Current ?? (hammer.cloneSource != null ? StatSource.Clone : StatSource.Skill(2));
        hammer.damage = damage;
        hammer.radius = radius;
        hammer.stun = stun;
        hammer.enemies = enemies;
        Active.Add(hammer);
        hammer.PullScreen();
        hammer.PlaceFall();
        Sfx.Play(SoundId.PaladinHammerThrow); // som provisório
        return hammer;
    }

    // Puxão: todos os vivos na tela vão para o centro durante a queda (PullAround já deixa chefes de fora).
    private void PullScreen()
    {
        if (!Application.isPlaying) return; // em edit mode não há câmera/tela
        pulled.Clear();
        pulled.AddRange(PetController.EnemiesOnScreen());
        HeroStateCardEffects.PullAround(transform.position, pulled, PaladinRules.SkyHammerFallSeconds);
        pulled.Clear();
    }

    private void Update()
    {
        if (GameplayGate.IsActive) Tick(Time.deltaTime);
    }

    // Um passo (Update em jogo; o eval de Editor chama direto com dt fixo).
    internal void Tick(float dt)
    {
        clock += dt;
        if (!impacted)
        {
            if (clock < PaladinRules.SkyHammerFallSeconds) { PlaceFall(); return; }
            Impact();
            clock = 0f;
        }
        int frame = Mathf.FloorToInt(clock * impactFps);
        if (impactFrames == null || frame >= impactFrames.Length) { Extinguish(); return; }
        if (visual != null) visual.sprite = impactFrames[frame];
    }

    // Queda acelerada (t²) de `fallHeight` acima do alvo até o chão.
    private void PlaceFall()
    {
        if (visual == null) return;
        float t = Mathf.Clamp01(clock / PaladinRules.SkyHammerFallSeconds);
        visual.transform.localPosition = new Vector3(0f, fallHeight * (1f - t * t), 0f);
        if (fallFrames != null && fallFrames.Length > 0)
            visual.sprite = fallFrames[Mathf.FloorToInt(clock * fallFps) % fallFrames.Length];
    }

    private void Impact()
    {
        impacted = true;
        if (visual != null) visual.transform.localPosition = Vector3.zero;
        Sfx.Play(SoundId.PaladinHammerImpact); // som provisório
        if (Application.isPlaying) LightFlashPool.Flash(transform.position, LightFlashPool.HotWhite, radius, 0.8f, 0.5f);

        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(enemies);
        int n = gameObject.scene.GetPhysicsScene2D().OverlapCircle(transform.position, radius, filter, overlap);
        EnemyController.CollectDistinct(overlap, n, found);
        foreach (var enemy in found)
        {
            if (enemy == null || enemy.IsDead) continue;
            if (HitOverride != null) HitOverride(enemy, damage);
            else
                using (StatSource.Push(statSource))
                using (CloneSource.Enter(cloneSource))
                    HeroDamage.Direct(enemy, damage, CardAbility.Ultimate, from: cloneSource);
            var status = enemy.GetComponent<StatusEffectController>();
            if (status != null) status.ApplyStatusEffect(StatusEffectType.Stun, stun, 0f);
        }
        found.Clear();
    }

    private void Extinguish()
    {
        Active.Remove(this);
        Kill(gameObject);
    }

    private static void Kill(GameObject obj)
    {
        if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
    }

    private void OnDestroy() => Active.Remove(this);
}
