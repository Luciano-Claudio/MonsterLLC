using System.Collections.Generic;
using UnityEngine;

// Projétil teleguiado que ricocheteia (2026-12-18, pedidos do usuário). Era o PaladinAvengerShield; o mesmo .meta (guid)
// segue no prefab do escudo.
// - Escudo do Vingador (Shift do Julgamento): acerta, atordoa e VOLTA para o Paladin (onDone arma a recarga).
// - Espada arremessada (primário das Lâminas Despertas): acerta e SOME depois do último acerto (home nulo).
// Vai até o 1º alvo, acerta, pula para o monstro da tela mais perto ainda não atingido. Nunca erra: alvo morto no caminho
// → troca de alvo. Sem ninguém na tela: voa até `point` e volta (ou some).
public class RicochetProjectile : MonoBehaviour
{
    public static readonly List<RicochetProjectile> Alive = new();

    private const float HitDistance = 0.5f; // 🔢
    private const float MaxLife = 10f;      // 🔢 rede de segurança

    private Transform home;
    private EnemyController target;
    private Vector2? point;
    private int hitsLeft;
    private float damage, stun, speed, life;
    private CardAbility ability;
    private CloneSource source;
    private bool returning;
    private System.Action onDone;
    private readonly HashSet<EnemyController> struck = new();

    private static readonly List<EnemyController> found = new();
    private static readonly List<Vector2> positions = new();
    private static readonly List<bool> struckFlags = new();

    public int HitsDone { get; private set; }

    // Efeitos (2026-12-18, usuário): rastro + brilho no impacto, no padrão da flecha/fireball/lâmina do Rogue.
    // Escudo (Shift) = dourado com clarão de luz; espada = aço, sem luz (a Tempestade solta muitas de uma vez — WebGL).
    private static readonly Color ShieldGold = new(1f, 0.85f, 0.4f, 0.9f);
    private static readonly Color SwordSteel = new(0.8f, 0.85f, 0.95f, 0.75f);
    private PixelTrail trail;
    private bool IsShield => ability == CardAbility.Shift;

    // home nulo = não volta (some no último acerto). stun 0 = sem Stun.
    public void Launch(Transform home, EnemyController first, Vector2 fallbackPoint, int hits, float damage, float stun,
        float speed, CardAbility ability, System.Action onDone)
    {
        this.home = home;
        target = first;
        point = first == null ? fallbackPoint : (Vector2?)null;
        hitsLeft = Mathf.Max(1, hits);
        this.damage = damage;
        this.stun = stun;
        this.speed = speed;
        this.ability = ability;
        this.onDone = onDone;
        source = CloneSource.Current; // clone da carta: o acerto conta para ele
        trail = IsShield ? new PixelTrail(ShieldGold, 0.02f, 0.25f, 0f, 2) : new PixelTrail(SwordSteel, 0.03f, 0.15f, 0f);
    }

    // 1º alvo entre os monstros da tela: o mais alinhado com a mira (sem mira, o mais perto). Nulo = ninguém.
    public static EnemyController PickFirst(Vector2 from, Vector2 aim)
    {
        found.Clear();
        found.AddRange(PetController.EnemiesOnScreen());
        positions.Clear();
        foreach (var e in found) positions.Add(e.transform.position);
        int i = PaladinRules.AvengerFirstTarget(positions, from, aim, float.PositiveInfinity);
        return i >= 0 ? found[i] : null;
    }

    private void OnEnable() => Alive.Add(this);
    private void OnDisable() => Alive.Remove(this);

    private void Update()
    {
        float dt = Time.deltaTime;
        life += dt;
        if (life >= MaxLife) { Finish(); return; }
        trail?.Tick(transform.position, dt);

        if (!returning)
        {
            if (point.HasValue)
            {
                if (MoveTo(point.Value, dt)) { point = null; returning = true; }
                return;
            }
            if (target == null || target.IsDead) target = Next();
            if (target == null) { returning = true; return; }
            if (MoveTo(target.transform.position, dt))
            {
                Hit(target);
                hitsLeft--;
                target = hitsLeft > 0 ? Next() : null;
                if (target == null) returning = true;
            }
            return;
        }

        if (home == null) { Finish(); return; } // espada: some depois do último acerto
        if (MoveTo(home.position, dt)) Finish();
    }

    private bool MoveTo(Vector2 to, float dt)
    {
        Vector2 pos = transform.position;
        Vector2 next = Vector2.MoveTowards(pos, to, speed * dt);
        transform.position = new Vector3(next.x, next.y, transform.position.z);
        return (to - next).sqrMagnitude <= HitDistance * HitDistance;
    }

    private void Hit(EnemyController enemy)
    {
        struck.Add(enemy);
        HitsDone++;
        ImpactFx(enemy != null ? (Vector2)enemy.transform.position : (Vector2)transform.position);
        if (ability == CardAbility.Shift) Sfx.Play(SoundId.PaladinShieldBash); // som provisório (a espada não toca: muitas no ar)
        HeroDamage.Direct(enemy, damage, ability, from: source);
        if (stun <= 0f || enemy == null || enemy.IsDead) return;
        var status = enemy.GetComponent<StatusEffectController>();
        if (status != null) status.ApplyStatusEffect(StatusEffectType.Stun, stun, 0f);
    }

    private void ImpactFx(Vector2 at)
    {
        if (IsShield)
        {
            LightFlashPool.Flash(at, ShieldGold, 1.5f, 0.6f, 0.25f);
            PixelBurstPool.Burst(at, 12, Vector2.up, 360f, 4f, 0f, 0.3f, ShieldGold, front: true, sizePx: 2);
        }
        else PixelBurstPool.Burst(at, 6, Vector2.up, 360f, 3.5f, 0f, 0.2f, SwordSteel, front: true);
    }

    // Monstro vivo mais perto ainda não atingido, em qualquer lugar da tela.
    private EnemyController Next()
    {
        found.Clear();
        found.AddRange(PetController.EnemiesOnScreen());
        positions.Clear();
        struckFlags.Clear();
        for (int i = 0; i < found.Count; i++)
        {
            positions.Add(found[i].transform.position);
            struckFlags.Add(found[i].IsDead || struck.Contains(found[i]));
        }
        int pick = PaladinRules.AvengerNextTarget(positions, struckFlags, transform.position, float.PositiveInfinity);
        return pick >= 0 ? found[pick] : null;
    }

    private void Finish()
    {
        var cb = onDone;
        onDone = null;
        Destroy(gameObject);
        cb?.Invoke();
    }

    // Morte/troca de spec: some sem chamar o fim (quem chama zera o Shift).
    public static void ClearAll()
    {
        for (int i = Alive.Count - 1; i >= 0; i--)
        {
            var s = Alive[i];
            if (s == null) continue;
            s.onDone = null;
            Destroy(s.gameObject);
        }
        Alive.Clear();
    }
}
