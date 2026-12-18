using System.Collections.Generic;
using UnityEngine;

// Clone Ninja (2026-12-18, usuário): o primário do Assassin sai deste clone — silhueta preta que nasce numa fumaça
// escura no lugar do herói, toca o attack_start (ou ult_attack_start na forma sombria), some enquanto as lâminas vão e
// voltam (o Assassin lança as lâminas a partir daqui) e reaparece no attack_end. Depois fica AssassinRules.NinjaLingerSeconds
// como isca de monstro comum, golpeando quem encosta, e some na fumaça. O herói nunca para nem some.
// Os clipes são os do herói: os Animation Events AnimationDashStartEndEvent/AnimationDashEndEvent chegam aqui.
public class AssassinNinjaClone : MonoBehaviour
{
    private enum Phase { Start, Flying, End, Linger }

    private static readonly List<AssassinNinjaClone> alive = new();
    private static readonly Collider2D[] Hits = new Collider2D[64];
    private static readonly List<EnemyController> HitEnemies = new();

    public static readonly Color NinjaColor = new(0.07f, 0.05f, 0.1f, 0.92f); // quase preto (cartas: claro translúcido; Sombra: roxo)
    public static readonly Color NinjaSmoke = new(0.12f, 0.1f, 0.16f, 1f);
    private const float MaxActionSeconds = 3f; // 🔢 rede de segurança do ataque (start + voo + end)

    private Assassin owner;
    private Animator anim;
    private SpriteRenderer sr;
    private Phase phase;
    private Vector2 aim;
    private bool thousand, reported;
    private float elapsed, lingerLeft, strikeTimer, strikeDamage;
    private LayerMask enemyMask;

    public bool Attacking => phase != Phase.Linger;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => alive.Clear();

    public static AssassinNinjaClone Spawn(GameObject prefab, Assassin owner, Vector2 at, Vector2 aim, bool thousand,
        float scale, float actionSpeed, float strikeDamage, LayerMask enemyMask)
    {
        if (prefab == null) return null;
        alive.RemoveAll(n => n == null);
        int remove = AssassinRules.NinjasToRemove(alive.Count, 1);
        for (int i = 0; i < alive.Count && remove > 0; i++)
            if (!alive[i].Attacking) { alive[i].Vanish(); i--; remove--; } // o mais velho que já atacou some

        var obj = Instantiate(prefab, at, Quaternion.identity, HeroController.HerosContainer);
        obj.transform.localScale = Vector3.one * scale;
        var n = obj.GetComponent<AssassinNinjaClone>() ?? obj.AddComponent<AssassinNinjaClone>();
        n.owner = owner; n.aim = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down; n.thousand = thousand;
        n.strikeDamage = strikeDamage; n.enemyMask = enemyMask; n.phase = Phase.Start;
        n.sr = obj.GetComponentInChildren<SpriteRenderer>();
        if (n.sr != null) n.sr.color = NinjaColor;
        n.anim = obj.GetComponentInChildren<Animator>();
        if (n.anim != null)
        {
            Vector2 ortho = DirectionUtility.SnapTo8Directions(n.aim);
            Vector2 diag = DirectionUtility.SnapTo4Diagonals(n.aim);
            n.anim.SetFloat("AimX", ortho.x); n.anim.SetFloat("AimY", ortho.y);
            n.anim.SetFloat("DiagonalAimX", diag.x); n.anim.SetFloat("DiagonalAimY", diag.y);
            n.anim.SetFloat("ActionSpeedMultiplier", actionSpeed);
            n.anim.SetTrigger(thousand ? "UltAttackTrigger" : "AttackTrigger");
        }
        Smoke(at, 10);
        alive.Add(n);
        return n;
    }

    public static void ClearAll()
    {
        for (int i = alive.Count - 1; i >= 0; i--) if (alive[i] != null) alive[i].Vanish();
        alive.Clear();
    }

    // Animation Event (fim do attack_start / ult_attack_start): some e o Assassin lança as lâminas daqui.
    public void AnimationDashStartEndEvent()
    {
        if (phase != Phase.Start) return;
        phase = Phase.Flying;
        if (sr != null) sr.enabled = false;
        if (owner != null) owner.LaunchNinjaBlades(this, transform.position, aim, thousand);
        else BladesReturned();
    }

    // Todas as lâminas da leva voltaram: reaparece e toca o attack_end.
    public void BladesReturned()
    {
        if (phase != Phase.Flying) return;
        phase = Phase.End;
        if (sr != null) sr.enabled = true;
        if (anim != null) anim.SetTrigger("AttackReturnTrigger");
    }

    // Animation Event (fim do attack_end): o ataque acabou — vira isca por alguns segundos.
    public void AnimationDashEndEvent()
    {
        if (phase != Phase.End) return;
        BeginLinger();
    }

    private void BeginLinger()
    {
        phase = Phase.Linger;
        if (sr != null) sr.enabled = true;
        Report();
        lingerLeft = AssassinRules.NinjaLingerSeconds;
        strikeTimer = AssassinRules.NinjaStrikeInterval;
        HeroDecoys.Register(transform, commonsOnly: true);
    }

    private void Report()
    {
        if (reported) return;
        reported = true;
        if (owner != null) owner.OnNinjaAttackDone(this);
    }

    private void Update()
    {
        if (!GameplayGate.IsActive) return;
        float dt = Time.deltaTime;
        if (phase != Phase.Linger)
        {
            elapsed += dt;
            if (elapsed >= MaxActionSeconds) BeginLinger(); // evento que nunca chegou: não prende o Assassin
            return;
        }
        strikeTimer -= dt;
        if (strikeTimer <= 0f)
        {
            strikeTimer = AssassinRules.NinjaStrikeInterval;
            bool slashed = false;
            foreach (var e in EnemiesWithin(AssassinRules.NinjaTouchRadius))
            {
                HeroDamage.Direct(e, strikeDamage, CardAbility.Primary);
                if (!slashed) { CardVfx.Play(RunSettings.Current.vfxEchoSlash, e.transform.position); slashed = true; }
            }
        }
        lingerLeft -= dt;
        if (lingerLeft <= 0f) { Smoke(transform.position, 8); Vanish(); }
    }

    private List<EnemyController> EnemiesWithin(float radius)
    {
        var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = enemyMask };
        int n = Physics2D.OverlapCircle(transform.position, radius, filter, Hits);
        EnemyController.CollectDistinct(Hits, n, HitEnemies);
        HitEnemies.RemoveAll(e => e == null || e.IsDead);
        return HitEnemies;
    }

    public static void Smoke(Vector2 at, int count) =>
        PixelBurstPool.Burst(at, count, Vector2.up, 360f, 2.5f, 0f, 0.4f, NinjaSmoke, front: true, sizePx: 2);

    private void Vanish()
    {
        Report();
        alive.Remove(this);
        HeroDecoys.Unregister(transform);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        Report();
        alive.Remove(this);
        HeroDecoys.Unregister(transform);
    }
}
