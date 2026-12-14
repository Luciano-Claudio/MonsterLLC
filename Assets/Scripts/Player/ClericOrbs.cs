using System.Collections.Generic;
using UnityEngine;

// Rework do Cleric (2026-12-14, docs/superpowers/specs/2026-12-14-cleric-rework-especializacoes-design.md):
// os orbes da Benediction. Ficam girando em volta do Cleric (raio 1,5) e acertam quem encostar com o dano cheio
// (no máximo 1 acerto por monstro a cada 0,5 s, contando todos os orbes juntos). No ataque, cada orbe persegue um
// monstro diferente, acerta 1 vez e volta; o ataque fecha (onAllBack) quando o último volta.
// Criado em runtime no Cleric (ClericOrbs.For). Os orbes moram no HerosContainer, não são filhos do Cleric.
public class ClericOrbs : MonoBehaviour
{
    private readonly List<ClericOrb> orbs = new List<ClericOrb>();
    private readonly Dictionary<EnemyController, float> lastContact = new Dictionary<EnemyController, float>();
    private GameObject prefab;
    private LayerMask enemies;
    private System.Func<float> contactDamage, radius;
    private bool active;
    private int wanted;
    private float baseAngle, clock;
    private System.Action onAllBack;
    private Transform container;

    private static readonly Collider2D[] overlap = new Collider2D[32];
    private readonly List<EnemyController> found = new List<EnemyController>(16);

    public int Count => orbs.Count;
    public bool IsActive => active;
    public IReadOnlyList<ClericOrb> Orbs => orbs;

    public int Out
    {
        get
        {
            int n = 0;
            foreach (var o in orbs) if (o != null && o.Current != ClericOrb.State.Orbit) n++;
            return n;
        }
    }

    // contactDamage/radius: lidos a cada passo (as cartas mudam no meio da run). container nulo = HerosContainer.
    public void Init(GameObject orbPrefab, LayerMask enemyMask, System.Func<float> contactDamageNow, System.Func<float> radiusNow,
        Transform parent = null)
    {
        prefab = orbPrefab;
        enemies = enemyMask;
        contactDamage = contactDamageNow;
        radius = radiusNow;
        container = parent;
    }

    public void SetActive(bool on)
    {
        active = on;
        if (!on) ClearAll();
    }

    // Quantos orbes girando. Só refaz quando nenhum está fora (ataque em andamento termina com os de antes).
    public void SetCount(int n)
    {
        wanted = Mathf.Max(0, n);
        if (active && Out == 0) Rebuild();
    }

    private void Rebuild()
    {
        if (prefab == null) return;
        while (orbs.Count > wanted)
        {
            var last = orbs[orbs.Count - 1];
            orbs.RemoveAt(orbs.Count - 1);
            DestroyOrb(last);
        }
        var parent = container != null ? container : HeroController.HerosContainer;
        while (orbs.Count < wanted)
        {
            var obj = Instantiate(prefab, transform.position, Quaternion.identity, parent);
            orbs.Add(obj.GetComponent<ClericOrb>());
        }
    }

    // 1 orbe por alvo, dos que estão girando (os demais seguem girando). false = nenhum saiu.
    public bool Launch(List<EnemyController> targets, float damage, float speedMultiplier, System.Action whenAllBack)
    {
        int launched = 0;
        int t = 0;
        foreach (var orb in orbs)
        {
            if (t >= targets.Count) break;
            if (orb == null || orb.Current != ClericOrb.State.Orbit) continue;
            while (t < targets.Count && (targets[t] == null || targets[t].IsDead)) t++;
            if (t >= targets.Count) break;
            orb.Seek(targets[t++], damage, speedMultiplier);
            launched++;
        }
        if (launched == 0) return false;
        onAllBack += whenAllBack;
        return true;
    }

    // Some com todos os orbes (troca para o Julgamento, morte, fim de run). Um ataque pendente fecha na hora.
    public void ClearAll()
    {
        foreach (var o in orbs) DestroyOrb(o);
        orbs.Clear();
        lastContact.Clear();
        FireAllBack();
    }

    private void FireAllBack()
    {
        var cb = onAllBack;
        onAllBack = null;
        cb?.Invoke();
    }

    private void OnDestroy() => ClearAll();

    private void Update()
    {
        if (GameplayGate.IsActive) Tick(Time.deltaTime);
    }

    internal void Tick(float dt)
    {
        if (!active) return;
        if (orbs.Count != wanted && Out == 0) Rebuild();
        clock += dt;
        baseAngle += ClericRules.OrbAngularSpeed * dt;
        Vector2 center = transform.position;
        float r = radius != null ? radius() : ClericRules.OrbitRadius;
        bool anyBack = false;
        for (int i = 0; i < orbs.Count; i++)
        {
            var orb = orbs[i];
            if (orb == null) continue;
            float a = ClericRules.OrbSlotAngle(i, orbs.Count, baseAngle);
            Vector2 home = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (orb.Tick(dt, home)) anyBack = true;
            if (orb.Current == ClericOrb.State.Orbit) Contact(orb);
        }
        if (anyBack && Out == 0) FireAllBack();
    }

    // Dano de contato do orbe girando: cada monstro no máximo 1x a cada 0,5 s (todos os orbes juntos).
    private void Contact(ClericOrb orb)
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(enemies);
        int n = orb.gameObject.scene.GetPhysicsScene2D().OverlapCircle(orb.transform.position, orb.HitRadius, filter, overlap);
        if (n == 0) return;
        EnemyController.CollectDistinct(overlap, n, found);
        foreach (var enemy in found)
        {
            if (enemy == null || enemy.IsDead) continue;
            if (lastContact.TryGetValue(enemy, out float last) && !ClericRules.OrbCanContactHit(last, clock)) continue;
            lastContact[enemy] = clock;
            float damage = contactDamage != null ? contactDamage() : 0f;
            if (ClericOrb.HitOverride != null) { ClericOrb.HitOverride(enemy, damage); continue; }
            using (StatSource.Push(StatSource.Skill(0)))
                HeroDamage.Direct(enemy, damage, CardAbility.Primary);
        }
        if (lastContact.Count > 256) PruneContacts();
    }

    private readonly List<EnemyController> prune = new List<EnemyController>();
    private void PruneContacts()
    {
        prune.Clear();
        foreach (var kv in lastContact) if (kv.Key == null || kv.Key.IsDead || ClericRules.OrbCanContactHit(kv.Value, clock)) prune.Add(kv.Key);
        foreach (var e in prune) lastContact.Remove(e);
    }

    private static void DestroyOrb(ClericOrb orb)
    {
        if (orb == null) return;
        if (Application.isPlaying) Destroy(orb.gameObject); else DestroyImmediate(orb.gameObject);
    }

    // ---------- Orbes soltos do clone (carta): saem do clone, acertam e voltam para ele ----------
    public class LooseFlight
    {
        public int Remaining;
        public System.Action OnAllBack;
        public void OrbBack()
        {
            if (--Remaining > 0) return;
            var cb = OnAllBack;
            OnAllBack = null;
            cb?.Invoke();
        }
    }

    public static int LaunchLoose(GameObject orbPrefab, Transform home, List<EnemyController> targets, float damage,
        float speedMultiplier, System.Action whenAllBack)
    {
        if (orbPrefab == null || home == null) return 0;
        var flight = new LooseFlight { OnAllBack = whenAllBack };
        foreach (var target in targets)
        {
            if (target == null || target.IsDead) continue;
            var obj = Instantiate(orbPrefab, home.position, Quaternion.identity, HeroController.HerosContainer);
            var orb = obj.GetComponent<ClericOrb>();
            if (orb == null) { Destroy(obj); continue; }
            flight.Remaining++;
            orb.MakeLoose(home, flight);
            orb.Seek(target, damage, speedMultiplier);
        }
        return flight.Remaining;
    }
}
