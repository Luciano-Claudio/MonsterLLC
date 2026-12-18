using System.Collections.Generic;
using UnityEngine;

// Escudo do Vingador — Shift do Julgamento (2026-12-18, pedido do usuário; arte AvengerShield do usuário).
// Teleguiado: vai até o 1º alvo, acerta (dano do Shift + Stun), pula para o monstro mais perto ainda não atingido e,
// sem ninguém por perto ou sem ricochetes, volta para o Paladin. Nunca erra: alvo morto no caminho → troca de alvo.
// Sem alvo nenhum no arremesso: voa até `point` e volta. Ao voltar chama onReturn (o Paladin arma a recarga).
public class PaladinAvengerShield : MonoBehaviour
{
    public static readonly List<PaladinAvengerShield> Alive = new();

    private const float HitDistance = 0.5f; // 🔢
    private const float MaxLife = 10f;      // 🔢 rede de segurança

    private Transform home;
    private EnemyController target;
    private Vector2? point;
    private int hitsLeft;
    private float damage, stun, speed, life;
    private LayerMask enemyLayer;
    private bool returning;
    private System.Action onReturn;
    private readonly HashSet<EnemyController> struck = new();

    private static readonly Collider2D[] buffer = new Collider2D[128];
    private static readonly List<EnemyController> found = new();
    private static readonly List<Vector2> positions = new();
    private static readonly List<bool> struckFlags = new();

    public int HitsDone { get; private set; }

    public void Launch(Transform home, EnemyController first, Vector2 fallbackPoint, int hits, float damage, float stun,
        float speed, LayerMask enemyLayer, System.Action onReturn)
    {
        this.home = home;
        target = first;
        point = first == null ? fallbackPoint : (Vector2?)null;
        hitsLeft = Mathf.Max(1, hits);
        this.damage = damage;
        this.stun = stun;
        this.speed = speed;
        this.enemyLayer = enemyLayer;
        this.onReturn = onReturn;
    }

    private void OnEnable() => Alive.Add(this);
    private void OnDisable() => Alive.Remove(this);

    private void Update()
    {
        float dt = Time.deltaTime;
        life += dt;
        if (life >= MaxLife) { Finish(); return; }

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

        if (home == null) { Finish(); return; }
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
        Sfx.Play(SoundId.PaladinShieldBash); // som provisório
        HeroDamage.Direct(enemy, damage, CardAbility.Shift);
        if (enemy == null || enemy.IsDead) return;
        var status = enemy.GetComponent<StatusEffectController>();
        if (status != null) status.ApplyStatusEffect(StatusEffectType.Stun, stun, 0f);
    }

    // Monstro vivo mais perto ainda não atingido, a até AvengerBounceRange da posição do escudo.
    private EnemyController Next()
    {
        int count = Physics2D.OverlapCircle(transform.position, PaladinRules.AvengerBounceRange, ContactFilter2D.noFilter, buffer);
        EnemyController.CollectDistinct(buffer, count, found);
        positions.Clear();
        struckFlags.Clear();
        for (int i = 0; i < found.Count; i++)
        {
            positions.Add(found[i].transform.position);
            struckFlags.Add(found[i].IsDead || struck.Contains(found[i]));
        }
        int pick = PaladinRules.AvengerNextTarget(positions, struckFlags, transform.position, PaladinRules.AvengerBounceRange);
        return pick >= 0 ? found[pick] : null;
    }

    private void Finish()
    {
        var cb = onReturn;
        onReturn = null;
        Destroy(gameObject);
        cb?.Invoke();
    }

    // Morte/troca de spec: some sem chamar o retorno (quem chama zera o Shift).
    public static void ClearAll()
    {
        for (int i = Alive.Count - 1; i >= 0; i--)
        {
            var s = Alive[i];
            if (s == null) continue;
            s.onReturn = null;
            Destroy(s.gameObject);
        }
        Alive.Clear();
    }
}
