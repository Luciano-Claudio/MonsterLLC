using System.Collections.Generic;
using UnityEngine;

// Magnetita (2026-12-10, usuário): toda flecha/faca do Ranger e toda vinha do Druid Floresta vira um ímã
// enquanto existe. Regras (raio, força, ímã mais perto, contato) em LodestoneRules. Sem animação: o monstro
// só desliza (EnemyController.MagnetStep).
public static class LodestoneMagnets
{
    private sealed class Magnet
    {
        public Transform transform;
        public readonly HashSet<EnemyController> released = new(); // já encostaram: este ímã não puxa mais
    }

    private static readonly List<Magnet> active = new(64);
    private static readonly List<EnemyController> scratch = new(64);
    private static readonly List<EnemyController> candidates = new(128);
    private static readonly HashSet<EnemyController> seen = new();
    private static readonly List<Vector2> positions = new(64);
    private static readonly List<bool> releasedFlags = new(64);

    // Chamado no Launch do projétil/vinha. Projétil reaproveitado da fila volta "limpo".
    public static void Add(Transform t)
    {
        if (t == null) return;
        for (int i = 0; i < active.Count; i++)
            if (active[i].transform == t) { active[i].released.Clear(); return; }
        active.Add(new Magnet { transform = t });
    }

    // Orbe da Benediction (2026-12-14): só puxa enquanto persegue — ao voltar para a órbita deixa de ser ímã.
    public static void Remove(Transform t)
    {
        for (int i = active.Count - 1; i >= 0; i--) if (active[i].transform == t) active.RemoveAt(i);
    }

    public static void Tick(float dt)
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i].transform == null || !active[i].transform.gameObject.activeInHierarchy) active.RemoveAt(i);
        int level = HeroController.Cards.Level(CardAbility.None, CardStat.Lodestone);
        if (level <= 0 || active.Count == 0 || dt <= 0f) return;

        float radius = LodestoneRules.Radius(level), speed = LodestoneRules.PullSpeed(level);
        candidates.Clear(); seen.Clear(); positions.Clear();
        for (int i = 0; i < active.Count; i++)
        {
            Vector2 p = active[i].transform.position;
            positions.Add(p);
            CardEffectsUtil.Nearby(p, radius, null, scratch);
            foreach (var e in scratch) if (seen.Add(e)) candidates.Add(e);
        }

        foreach (var enemy in candidates)
        {
            if (enemy == null || enemy.IsDead || !AbyssRules.ShouldPull(enemy.IsBoss, enemy.IsMiniBoss)) continue;
            releasedFlags.Clear();
            for (int i = 0; i < active.Count; i++) releasedFlags.Add(active[i].released.Contains(enemy));
            Vector2 at = enemy.transform.position;
            int idx = LodestoneRules.Nearest(at, positions, releasedFlags, radius);
            if (idx < 0) continue;
            if (LodestoneRules.Touching(at, positions[idx])) { active[idx].released.Add(enemy); continue; }
            enemy.MagnetStep(LodestoneRules.Step(at, positions[idx], speed, dt));
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => active.Clear(); // domain reload OFF
}
